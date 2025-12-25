using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.DesktopApp.Helpers;

namespace CpuIsolation.DesktopApp.Views;

public partial class ShellViewModel : ObservableObject
{
    public bool IsAdministrator { get; } = AdminHelper.IsRunningAsAdministrator();

    public bool ShowRestartAsAdmin => !IsAdministrator;

    [RelayCommand(CanExecute = nameof(ShouldRestart))]
    private void Restart()
    {
        AdminHelper.RestartAsAdministrator();
    }

    private bool ShouldRestart() => !IsAdministrator;
}