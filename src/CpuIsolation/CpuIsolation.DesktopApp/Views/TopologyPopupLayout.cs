using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

[assembly: InternalsVisibleTo("TopologyLayoutTests")]

namespace CpuIsolation.DesktopApp.Views;

internal static class TopologyPopupLayout
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect MonitorBounds;
        public NativeRect WorkBounds;
        public int Flags;
    }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(System.Drawing.Point point, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    internal static PlacementMode Measure(Border panel, FrameworkElement tile)
    {
        // PointToScreen includes the diagram zoom. Popup dimensions use only display DPI.
        var bounds = new Rect(tile.PointToScreen(new Point()), tile.PointToScreen(
            new Point(tile.ActualWidth, tile.ActualHeight)));
        var center = new System.Drawing.Point((int)(bounds.X + bounds.Width / 2),
            (int)(bounds.Y + bounds.Height / 2));
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        var dpi = VisualTreeHelper.GetDpi(tile);
        if (!GetMonitorInfo(MonitorFromPoint(center, 2), ref info))
        {
            panel.MaxHeight = SystemParameters.WorkArea.Height;
            return PlacementMode.Bottom;
        }

        // Native RECT fields are left, top, right and bottom (absolute pixels).
        var r = info.WorkBounds;
        var work = new Rect(new Point(r.Left, r.Top), new Point(r.Right, r.Bottom));
        return Measure(panel, bounds, work, dpi);
    }

    internal static PlacementMode Measure(Border panel, Rect tile, Rect work, DpiScale dpi)
    {
        panel.MaxHeight = Math.Floor(work.Height / dpi.DpiScaleY);
        panel.MaxWidth = Math.Floor(work.Width / dpi.DpiScaleX);
        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double height = Math.Ceiling(panel.DesiredSize.Height * dpi.DpiScaleY);
        double width = Math.Ceiling(panel.DesiredSize.Width * dpi.DpiScaleX);
        if (work.Bottom - tile.Bottom >= height) return PlacementMode.Bottom;
        if (tile.Top - work.Top >= height) return PlacementMode.Top;
        if (work.Right - tile.Right >= width) return PlacementMode.Right;
        if (tile.Left - work.Left >= width) return PlacementMode.Left;
        // WPF slides the popup onto the screen when every side would overlap.
        return work.Bottom - tile.Bottom >= tile.Top - work.Top ? PlacementMode.Bottom : PlacementMode.Top;
    }
}

