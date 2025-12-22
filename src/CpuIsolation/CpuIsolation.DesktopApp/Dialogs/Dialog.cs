using System.Text;
using System.Windows;

namespace CpuIsolation.DesktopApp.Dialogs;

public static class Dialog
{
    public static DialogResultKind Show(
        Window? owner,
        string title,
        string message,
        string primaryButtonText,
        string? secondaryButtonText = null)
    {
        // Always show on UI thread.
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            return Application.Current.Dispatcher.Invoke(() =>
                Show(owner, title, message, primaryButtonText, secondaryButtonText));
        }

        var dlg = new DialogWindow(title, message, primaryButtonText, secondaryButtonText)
        {
            Owner = owner,
            // Owner can be null early in startup; still show centered on screen.
            WindowStartupLocation =
                owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };

        // If owner is set, make sure it's activated so the dialog isn't hidden.
        owner?.Activate();

        dlg.ShowDialog();
        return dlg.Result;
    }

    public static void ShowInfo(Window? owner, string title, string message, string okText = "OK")
    {
        _ = Show(owner, title, message, okText, secondaryButtonText: null);
    }

    public static bool ShowConfirm(Window? owner, string title, string message, string yesText = "Yes",
        string noText = "No")
    {
        var result = Show(owner, title, message, yesText, noText);
        return result == DialogResultKind.Primary;
    }

    public static void ShowError(Window? owner, string title, string message, Exception ex, string okText = "OK")
    {
        var details = FormatException(ex);
        _ = ShowWithDetails(owner, title, message, details, okText, secondaryButtonText: null);
    }

    private static DialogResultKind ShowWithDetails(
        Window? owner,
        string title,
        string message,
        string? details,
        string primaryButtonText,
        string? secondaryButtonText = null)
    {
        // Always show on UI thread.
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            return Application.Current.Dispatcher.Invoke(() =>
                ShowWithDetails(owner, title, message, details, primaryButtonText, secondaryButtonText));
        }

        var dlg = new DialogWindow(title, message, details, primaryButtonText, secondaryButtonText)
        {
            Owner = owner,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };

        owner?.Activate();

        dlg.ShowDialog();
        return dlg.Result;
    }

    private static string FormatException(Exception ex)
    {
        var sb = new StringBuilder();
        int depth = 0;

        for (Exception? current = ex; current != null; current = current.InnerException)
        {
            if (depth > 0)
            {
                sb.AppendLine();
                sb.AppendLine(new string('-', 60));
                sb.AppendLine($"Inner exception #{depth}:");
            }

            sb.AppendLine($"Type: {current.GetType().FullName}");
            sb.AppendLine($"Message: {current.Message}");

            if (!string.IsNullOrWhiteSpace(current.StackTrace))
            {
                sb.AppendLine();
                sb.AppendLine("Stack trace:");
                sb.AppendLine(current.StackTrace);
            }

            depth++;
        }

        return sb.ToString().Trim();
    }
}