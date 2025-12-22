using System.Windows;

using CpuIsolation.DesktopApp.Dialogs;

namespace CpuIsolation.DesktopApp.Helpers;

public static class AdminHelper
{
    public static bool IsRunningAsAdministrator()
    {
        var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    public static void RestartAsAdministrator()
    {
        var exeName = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
        var startInfo = new System.Diagnostics.ProcessStartInfo(exeName!)
        {
            UseShellExecute = true, Verb = "runas" // This will prompt for elevation
        };

        try
        {
            System.Diagnostics.Process.Start(startInfo);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // User declined the elevation
            Dialog.ShowInfo(
                Application.Current.MainWindow,
                "Could not Restart as Administrator",
                "The application will continue without administrator privileges. " +
                "Some features may not work correctly.");
            return;
        }

        Application.Current.Shutdown();
        Environment.Exit(0);
    }
}