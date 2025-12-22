namespace CpuIsolation.DesktopApp.Helpers;

public class CpuState
{
    public int CpuIndex { get; init; }
    public string DisplayText { get; init; } = string.Empty;
    public bool ExistingReserved { get; init; }
    public bool NewReserved { get; set; }
}