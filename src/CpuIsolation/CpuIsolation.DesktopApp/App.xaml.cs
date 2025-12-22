using System.Windows;

using CpuIsolation.DesktopApp.Dialogs;

namespace CpuIsolation.DesktopApp;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var mainWindow = new MainWindow();
        Current.MainWindow = MainWindow = mainWindow;
        mainWindow.Show();
    }
}