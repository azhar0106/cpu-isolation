using System.Windows;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using CpuIsolation.Core;
using CpuIsolation.DesktopApp.Dialogs;

namespace CpuIsolation.DesktopApp.Views;

public partial class ShellViewModel : ObservableObject
{
    public bool IsAdministrator { get; } = AdminHelper.IsRunningAsAdministrator();

    public bool ShowRestartAsAdmin => !IsAdministrator;

    [RelayCommand(CanExecute = nameof(ShouldRestart))]
    private void Restart()
    {
        if (!AdminHelper.RestartAsAdministrator())
        {
            Dialog.ShowInfo(Application.Current.MainWindow,
                "Could not Restart as Administrator",
                "The application will continue without administrator privileges. " +
                "Some features may not work correctly.");
        }
    }

    private bool ShouldRestart() => !IsAdministrator;
}