namespace CpuIsolation.DesktopApp.Helpers;

public static class DispatcherHelper
{
    public static void WaitForPendingUpdates()
    {
        var dispatcher = System.Windows.Application.Current.Dispatcher;
        dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => { }));
    }
}