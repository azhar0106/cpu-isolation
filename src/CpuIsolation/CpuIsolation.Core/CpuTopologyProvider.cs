using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("CpuIsolation.Core.Tests")]

namespace CpuIsolation.Core;

public readonly record struct CpuAddress(ushort Group, int Index);
public sealed record CpuSetInfo(uint Id, byte Efficiency, byte Flags);
public sealed record LogicalCpu(CpuAddress Address, int? Socket, uint? Node, int? Core,
    int? Die, int? Module, byte? Efficiency, CpuSetInfo? Set);
public sealed record CpuCache(int Id, byte Level, string Kind, uint Bytes, ushort LineSize,
    byte Ways, ImmutableHashSet<CpuAddress> Members);
public sealed record CpuTopology(string Model, ImmutableArray<LogicalCpu> Processors,
    ImmutableArray<CpuCache> Caches);

public static class CpuTopologyProvider
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetLogicalProcessorInformationEx(int relation, [Out] byte[]? data, ref uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemCpuSetInformation([Out] byte[]? data, uint length,
        out uint required, nint process, uint flags);

    private delegate bool Query(byte[]? buffer, ref uint size);

    private static byte[] Read(Query query)
    {
        byte[]? data = null;
        uint size = 0;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            if (query(data, ref size))
                return data.AsSpan(0, checked((int)size)).ToArray();
            int error = Marshal.GetLastWin32Error();
            if (error != 122 || size == 0 || size > 64 * 1024 * 1024)
                throw new Win32Exception(error);
            data = new byte[size];
        }
        throw new IOException("Processor information changed during discovery. Please refresh.");
    }

    [SupportedOSPlatform("windows")]
    public static CpuTopology GetTopology()
    {
        if (!Environment.Is64BitProcess && Environment.Is64BitOperatingSystem)
            throw new PlatformNotSupportedException("Use a 64-bit build to read Windows processor masks.");

        var records = Read((byte[]? b, ref uint n) => GetLogicalProcessorInformationEx(0xffff, b, ref n));
        byte[] sets = [];
        try
        {
            sets = Read((byte[]? b, ref uint n) => GetSystemCpuSetInformation(b, n, out n, 0, 0));
        }
        catch (Exception e) when (e is Win32Exception or EntryPointNotFoundException or IOException)
        {
            // CPU sets are optional on older Windows versions.
        }

        string model = "Unknown";
        try
        {
            if (Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0",
                "ProcessorNameString", null) is string name && !string.IsNullOrWhiteSpace(name))
                model = name.Trim();
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            // Hardware registry may be restricted.
        }
        return Parse(records, sets, model);
    }

    private static IEnumerable<ArraySegment<byte>> Records(byte[] data, int sizeOffset)
    {
        for (int pos = 0; pos < data.Length;)
        {
            if (data.Length - pos < 8) throw new InvalidDataException("Incomplete processor header.");
            int size = BitConverter.ToInt32(data, pos + sizeOffset);
            if (size < 8 || size > data.Length - pos) throw new InvalidDataException("Invalid processor record size.");
            yield return new(data, pos, size);
            pos += size;
        }
    }

    private static IEnumerable<CpuAddress> Mask(ReadOnlySpan<byte> data, ushort group)
    {
        ulong bits = IntPtr.Size == 8 ? BitConverter.ToUInt64(data) : BitConverter.ToUInt32(data);
        var members = new List<CpuAddress>();
        while (bits != 0)
        {
            members.Add(new(group, System.Numerics.BitOperations.TrailingZeroCount(bits)));
            bits &= bits - 1;
        }
        return members;
    }

    internal static CpuTopology Parse(byte[] records, byte[] sets, string model)
    {
        var addresses = new HashSet<CpuAddress>();
        var domains = new Dictionary<(int Type, CpuAddress Cpu), uint>();
        var efficiency = new Dictionary<CpuAddress, byte>();
        var caches = new List<CpuCache>();
        var ids = new uint[8];
        foreach (var record in Records(records, 4))
        {
            var r = record.AsSpan();
            int type = BitConverter.ToInt32(r);
            if (type is < 0 or > 7) continue;
            // Offsets include the eight-byte SYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX header.
            if (r.Length < 32) throw new InvalidDataException("Incomplete relationship.");
            if (type == 4) // RelationGroup: PROCESSOR_GROUP_INFO ends with KAFFINITY.
            {
                int count = BitConverter.ToUInt16(r[10..]);
                int stride = 40 + IntPtr.Size;
                if (count > (r.Length - 32) / stride) throw new InvalidDataException("Incomplete groups.");
                for (ushort g = 0; g < count; g++)
                    addresses.UnionWith(Mask(r[(72 + g * stride)..], g));
                continue;
            }

            int start = type == 2 ? 40 : 32;
            int width = IntPtr.Size + 8;
            if (r.Length < start) throw new InvalidDataException("Incomplete cache.");
            int groups = BitConverter.ToUInt16(r[(start - 2)..]);
            if (groups == 0 && type is 1 or 2) groups = 1; // Legacy single GroupMask
            if (groups == 0 || groups > (r.Length - start) / width)
                throw new InvalidDataException("Invalid affinity count.");
            var members = new HashSet<CpuAddress>();
            for (int i = 0; i < groups; i++)
            {
                var affinity = r[(start + i * width)..];
                members.UnionWith(Mask(affinity, BitConverter.ToUInt16(affinity[IntPtr.Size..])));
            }
            addresses.UnionWith(members);
            if (type == 2)
            {
                string kind = BitConverter.ToInt32(r[16..]) switch
                {
                    0 => "Unified", 1 => "Instruction", 2 => "Data", 3 => "Trace", _ => "Unknown"
                };
                caches.Add(new(caches.Count, r[8], kind, BitConverter.ToUInt32(r[12..]),
                    BitConverter.ToUInt16(r[10..]), r[9], members.ToImmutableHashSet()));
                continue;
            }
            if (type == 6) type = 1; // RelationNumaNodeEx
            uint id = type == 1 ? BitConverter.ToUInt32(r[8..]) : ids[type]++;
            foreach (var cpu in members)
            {
                domains[(type, cpu)] = id;
                if (type == 0) efficiency[cpu] = r[9];
            }
        }

        var info = new Dictionary<CpuAddress, CpuSetInfo>();
        foreach (var record in Records(sets, 0))
        {
            var r = record.AsSpan();
            if (BitConverter.ToInt32(r[4..]) != 0) continue;
            if (r.Length < 32) throw new InvalidDataException("Incomplete CPU set.");
            info[new(BitConverter.ToUInt16(r[12..]), r[14])] = new(BitConverter.ToUInt32(r[8..]), r[18], r[19]);
        }
        if (addresses.Count == 0) throw new InvalidDataException("No processors reported.");
        var processors = addresses.OrderBy(a => a.Group).ThenBy(a => a.Index).Select(a =>
        {
            uint? Domain(int type) => domains.TryGetValue((type, a), out var id) ? id : null;
            var set = info.GetValueOrDefault(a);
            return new LogicalCpu(a, (int?)Domain(3), Domain(1), (int?)Domain(0), (int?)Domain(5),
                (int?)Domain(7), set?.Efficiency ?? (efficiency.TryGetValue(a, out var value) ? value : null), set);
        });
        return new(model, processors.ToImmutableArray(), caches.ToImmutableArray());
    }
}
