namespace CpuIsolation.Core;

public static class AdminHelper
{
    public static bool IsRunningAsAdministrator()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This method is only supported on Windows.");
        }

        var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    public static bool RestartAsAdministrator()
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
            return false;
        }

        Environment.Exit(0);
        return true;
    }
}