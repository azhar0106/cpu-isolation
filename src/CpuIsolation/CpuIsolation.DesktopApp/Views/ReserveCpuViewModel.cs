using System.Diagnostics.CodeAnalysis;
using System.Security;
using System.Windows;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.DesktopApp.Dialogs;
using CpuIsolation.DesktopApp.Helpers;

// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace CpuIsolation.DesktopApp.Views;

public partial class ReserveCpuViewModel : ObservableObject
{
    private readonly CpuStatesGuiHelper _helper;
    public List<CpuState> CpuStates { get; set; }
    public RelayCommand Apply { get; set; }
    public RelayCommand Refresh { get; set; }

    public ReserveCpuViewModel()
    {
        _helper = new CpuStatesGuiHelper();

        Apply = new RelayCommand(ApplyCpuStates);
        Refresh = new RelayCommand(RefreshCpuStates);

        RefreshCpuStates();
    }

    private void ApplyCpuStates()
    {
        InvokeWithTryCatch(() =>
            {
                _helper.SetCpuStates(CpuStates);
            },
            "Applying CPU Isolation",
            "CPU state updated. A system restart may be required for changes to take effect.",
            "Failed to apply CPU isolation.",
            "Failed to apply CPU isolation. May require Administrator privileges.");


        RefreshCpuStates();
    }

    [MemberNotNull(nameof(CpuStates))]
    private void RefreshCpuStates()
    {
        List<CpuState> cpuStates = new();
        InvokeWithTryCatch(() =>
            {
                cpuStates = _helper.GetCpuStates();
            }, "Loading CPU Isolation State", null,
            "Failed to refresh CPU isolation state.",
            "Failed to refresh CPU isolation state. May require Administrator privileges.");

        CpuStates = cpuStates;
        OnPropertyChanged(nameof(CpuStates));
    }

    private void InvokeWithTryCatch(Action action, string title, string? okMessage, string errorMessage,
        string securityErrorMessage)
    {
        try
        {
            action();
        }
        catch (SecurityException ex)
        {
            Dialog.ShowError(Application.Current?.MainWindow,
                title,
                securityErrorMessage,
                ex);
            return;
        }
        catch (Exception ex)
        {
            Dialog.ShowError(Application.Current?.MainWindow,
                title,
                errorMessage,
                ex);
            return;
        }

        if (okMessage is not null)
        {
            Dialog.ShowInfo(Application.Current?.MainWindow,
                title,
                okMessage);
        }
    }

    [RelayCommand(CanExecute = nameof(ShouldRestart))]
    private void Restart()
    {
        AdminHelper.RestartAsAdministrator();
    }

    private bool ShouldRestart() => !_helper.IsAdministrator;
}