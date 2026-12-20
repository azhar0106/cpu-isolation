namespace CpuIsolation.Core.Tests;

public class CpuTopologyTests
{
    private static byte[] Record(int type, ulong mask, ushort group = 0, byte level = 0, byte efficiency = 0)
    {
        int offset = type == 2 ? 40 : 32;
        byte[] bytes = new byte[offset + IntPtr.Size + 8];
        BitConverter.GetBytes(type).CopyTo(bytes, 0);
        BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 4);
        bytes[8] = level;
        bytes[9] = efficiency;
        bytes[offset - 2] = 1;
        BitConverter.GetBytes(mask).CopyTo(bytes, offset);
        BitConverter.GetBytes(group).CopyTo(bytes, offset + IntPtr.Size);
        return bytes;
    }

    private static CpuTopology Parse(params byte[][] records) =>
        CpuTopologyProvider.Parse(records.SelectMany(r => r).ToArray(), [], "Test");

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    public void SiblingsShareCoreWithoutCacheData(int mask, int count)
    {
        var result = Parse(Record(3, (ulong)mask), Record(0, (ulong)mask));
        Assert.Empty(result.Caches);
        Assert.Equal(count, result.Processors.Length);
        Assert.All(result.Processors, cpu =>
        {
            Assert.Equal(0, cpu.Core);
            Assert.Equal(0, cpu.Socket);
            Assert.Null(cpu.Set);
        });
    }

    [Fact]
    public void HybridCoresKeepSharedCacheDomains()
    {
        var result = Parse(Record(0, 1), Record(0, 2), Record(0, 12, efficiency: 1),
            Record(2, 3, level: 2), Record(2, 3, level: 3), Record(2, 12, level: 3));
        Assert.Equal(new byte?[] { 0, 0, 1, 1 }, result.Processors.Select(c => c.Efficiency));
        Assert.Equal(2, result.Caches[0].Level);
        Assert.True(result.Caches[0].Members.SetEquals([new(0, 0), new(0, 1)]));
        Assert.False(result.Caches[1].Members.Overlaps(result.Caches[2].Members));
    }

    [Fact]
    public void CpuSetUsesGroupAndIndexAcrossSockets()
    {
        if (IntPtr.Size != 8) return;
        byte[] set = new byte[32];
        set[0] = 32;
        set[8] = 42;
        set[12] = 1;
        set[18] = 2;
        set[19] = 9;
        var result = CpuTopologyProvider.Parse([
            .. Record(3, ulong.MaxValue), .. Record(3, 1, 1),
            .. Record(1, ulong.MaxValue), .. Record(6, 1, 1, 1)], set, "Test");
        Assert.Equal(65, result.Processors.Length);
        Assert.Null(result.Processors[0].Set);
        var last = result.Processors[^1];
        Assert.Equal(new CpuAddress(1, 0), last.Address);
        Assert.Equal(1, last.Socket);
        Assert.Equal(1u, last.Node);
        Assert.Equal(new CpuSetInfo(42, 2, 9), last.Set);
    }

    [Fact]
    public void RejectsTruncationAndInvalidCounts()
    {
        Assert.Throws<InvalidDataException>(() => Parse(new byte[8]));
        Assert.Throws<InvalidDataException>(() => Parse(Record(2, 1)[..^1]));
        var core = Record(0, 1);
        core[30] = 2;
        Assert.Throws<InvalidDataException>(() => Parse(core));
        Assert.Throws<InvalidDataException>(() => CpuTopologyProvider.Parse(Record(0, 1), [8,0,0,0,0,0,0,0], ""));
    }

    [Fact]
    public void WindowsDiscoveryReturnsDistinctProcessors()
    {
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess) return;
        var snapshot = CpuTopologyProvider.GetTopology();
        Assert.NotEmpty(snapshot.Processors);
        Assert.Equal(snapshot.Processors.Length, snapshot.Processors.Select(c => c.Address).Distinct().Count());
    }
}
