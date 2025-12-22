using CpuIsolation.Core;

namespace CpuIsolation.DesktopApp.Helpers;

public class CpuStatesGuiHelper
{
    private readonly ReservedCpuSetsHelper _helper;

    public bool IsAdministrator { get; set; }

    public CpuStatesGuiHelper()
    {
        var cpuCount = Environment.ProcessorCount;
        var store = new ReservedCpuSetsRegistryStore();
        _helper = new ReservedCpuSetsHelper(cpuCount, store);

        IsAdministrator = AdminHelper.IsRunningAsAdministrator();
    }

    public List<CpuState> GetCpuStates()
    {
        var existingReservedCpus = _helper.GetReservedCpuSets() ?? [];
        var cpuStates = new List<CpuState>();
        for (int i = 0; i < _helper.CpuCount; i++)
        {
            var isReserved = existingReservedCpus.Contains(i);
            var reservedText = isReserved ? " (Isolated)" : string.Empty;
            cpuStates.Add(new CpuState
            {
                CpuIndex = i,
                DisplayText = $"CPU {i:D2}{reservedText}", //
                ExistingReserved = isReserved,
                NewReserved = isReserved
            });
        }

        return cpuStates;
    }

    public void SetCpuStates(List<CpuState> cpuStates)
    {
        var newReservedCpus = cpuStates
            .Where(cs => cs.NewReserved)
            .Select(cs => cs.CpuIndex)
            .ToArray();
        _helper.SetReservedCpuSets(newReservedCpus);
    }
}