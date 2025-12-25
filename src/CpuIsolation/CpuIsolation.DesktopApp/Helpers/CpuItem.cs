namespace CpuIsolation.DesktopApp.Helpers;

public class CpuItem
{
    public int CpuIndex { get; init; }

    public string DisplayText { get; init; }

    private CpuItem(int cpuIndex)
    {
        CpuIndex = cpuIndex;
        DisplayText = $"CPU {cpuIndex:D2}";
    }

    public static List<CpuItem> GetCpuItems(int cpuCount)
    {
        return Enumerable.Range(0, cpuCount)
            .Select(i => new CpuItem(i))
            .ToList();
    }
}