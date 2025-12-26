using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.Core;
using CpuIsolation.DesktopApp.Dialogs;
using CpuIsolation.DesktopApp.Helpers;

namespace CpuIsolation.DesktopApp.Views;

public partial class CpuProbeViewModel : ObservableObject
{
    private static readonly int DefaultDurationMs = 1000;

    [ObservableProperty] private List<CpuItem> _cpuItems;
    [ObservableProperty] private CpuItem? _selectedCpuItem;
    [ObservableProperty] private bool _isCpuValid;
    [ObservableProperty] private string _durationInput;
    [ObservableProperty] private bool _isDurationValid;
    [ObservableProperty] private bool _isNotProbing = true;
    [ObservableProperty] private ObservableCollection<ProcessDetail> _processDetails = new();
    private TimeSpan _duration;

    public CpuProbeViewModel()
    {
        CpuItems = CpuItem.GetCpuItems(Environment.ProcessorCount);
        SelectedCpuItem = CpuItems.FirstOrDefault();
        DurationInput = $"{DefaultDurationMs}";
    }

    partial void OnSelectedCpuItemChanged(CpuItem? value)
    {
        IsCpuValid = value != null;
        ProbeCommand.NotifyCanExecuteChanged();
    }

    partial void OnDurationInputChanged(string value)
    {
        if (int.TryParse(value.Trim(), out var duration) && duration > 0)
        {
            IsDurationValid = true;
        }
        else
        {
            IsDurationValid = false;
            duration = DefaultDurationMs;
        }

        _duration = TimeSpan.FromMilliseconds(duration);
        ProbeCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanProbe))]
    private async Task Probe()
    {
        if (!CanProbe())
        {
            return;
        }

        IsNotProbing = false;
        ProcessDetails.Clear();
        DispatcherHelper.WaitForPendingUpdates();

        try
        {
            List<ProcessDetail>? processNames = null;
            await Task.Run(async () =>
            {
                var processes = await CpuProbe.GetProcessesOnCpu(SelectedCpuItem!.CpuIndex, _duration);
                processNames = CpuProbe.GetProcessInfo(processes);
            });

            ProcessDetails = new ObservableCollection<ProcessDetail>(processNames!);
        }
        catch (Exception ex)
        {
            Dialog.ShowError(MainWindow.Instance,
                "CPU Probe Error",
                $"An error occurred while probing CPU {SelectedCpuItem!.CpuIndex}:\n{ex.Message}",
                ex);
        }

        IsNotProbing = true;
        DispatcherHelper.WaitForPendingUpdates();
    }

    private bool CanProbe()
    {
        return IsCpuValid && IsDurationValid;
    }
}