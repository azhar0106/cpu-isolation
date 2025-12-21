using Microsoft.Win32;

namespace CpuIsolation.Core;

public interface IReservedCpuSetsStore
{
    byte[]? GetReservedCpuSets();
    void SetReservedCpuSets(byte[]? cpuSetBytes);
}

public class ReservedCpuSetsRegistryStore : IReservedCpuSetsStore
{
    private static readonly string ReservedCpuSetsRegistryPath =
        "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel";

    private static readonly string ReservedCpuSetsRegistryName = "ReservedCpuSets";

    public byte[]? GetReservedCpuSets()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        using var key = Registry.LocalMachine.OpenSubKey(ReservedCpuSetsRegistryPath);
        if (key is null)
        {
            throw new InvalidOperationException("Could not open registry key for ReservedCpuSets.");
        }

        var reservedCpuSetValue = key.GetValue(ReservedCpuSetsRegistryName) as byte[];
        return reservedCpuSetValue;
    }

    public void SetReservedCpuSets(byte[]? cpuSetBytes)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var key = Registry.LocalMachine.OpenSubKey(ReservedCpuSetsRegistryPath, true);
        if (key is null)
        {
            throw new InvalidOperationException("Could not open registry key for ReservedCpuSets.");
        }

        if (cpuSetBytes is null || cpuSetBytes.Length == 0)
        {
            key.DeleteValue(ReservedCpuSetsRegistryName, false);
        }
        else
        {
            key.SetValue(ReservedCpuSetsRegistryName, cpuSetBytes, RegistryValueKind.Binary);
        }
    }
}

public class MockReservedCpuSetsStore : IReservedCpuSetsStore
{
    private byte[]? _cpuSetBytes;

    public byte[]? GetReservedCpuSets()
    {
        return _cpuSetBytes;
    }

    public void SetReservedCpuSets(byte[]? cpuSetBytes)
    {
        _cpuSetBytes = cpuSetBytes;
    }
}