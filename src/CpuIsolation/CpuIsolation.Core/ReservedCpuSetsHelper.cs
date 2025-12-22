namespace CpuIsolation.Core;

public class ReservedCpuSetsHelper
{
    private readonly IReservedCpuSetsStore _store;
    public int CpuCount { get; }

    public ReservedCpuSetsHelper(int cpuCount, IReservedCpuSetsStore reservedCpuSetsRegistryStore)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new NotSupportedException("Only little-endian systems are supported.");
        }

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19044))
        {
            throw new PlatformNotSupportedException(
                "This method is only supported on Windows 10 version 19044 and later.");
        }

        CpuCount = cpuCount;
        _store = reservedCpuSetsRegistryStore;
    }

    public void SetReservedCpuSets(int[]? cpusToReserve)
    {
        if (cpusToReserve is null || cpusToReserve.Length == 0)
        {
            _store.SetReservedCpuSets(null);
            return;
        }

        ulong affinity = 0;
        foreach (var cpu in cpusToReserve)
        {
            affinity |= 1UL << cpu;
        }

        var bytes = BitConverter.GetBytes(affinity);
        _store.SetReservedCpuSets(bytes);
    }

    public int[]? GetReservedCpuSets()
    {
        var bytes = _store.GetReservedCpuSets();
        if (bytes is null)
        {
            return null;
        }

        var affinity = BitConverter.ToUInt64(bytes, 0);
        var reservedCpus = new List<int>();
        for (int i = 0; i < CpuCount; i++)
        {
            if ((affinity & (1UL << i)) != 0)
            {
                reservedCpus.Add(i);
            }
        }

        return reservedCpus.ToArray();
    }
}