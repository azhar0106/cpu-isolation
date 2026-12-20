using System;
using System.Windows.Controls.Primitives;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CpuIsolation.DesktopApp.Views;

class Program
{
    static TopologyItem Core(int threads)
    {
        var core = new TopologyItem("Core", "Core");
        var l1 = new TopologyItem("L1", "L1");
        core.Children.Add(l1);
        for (int i = 0; i < threads; i++)
            l1.Children.Add(new("CPU", "Tile"));
        return core;
    }

    static IEnumerable<Border> Frames(DependencyObject root)
    {
        if (root is Border { Name: "Frame" } frame) yield return frame;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var b in Frames(VisualTreeHelper.GetChild(root, i))) yield return b;
    }

    [STAThread]
    static void Main()
    {
        var app = new Application();
        app.Resources["BoolToVisibility"] = new BooleanToVisibilityConverter();
        var view = new CpuTopologyView();
        var panel = (Border)view.FindName("PanelRoot");
        var details = (TextBox)view.FindName("Details");
        details.FontSize = 16;
        details.Text = string.Join("\n", new string[30]).Replace("\n", "CPU information\n");
        void CheckPopup(Rect tile, Rect work, double dpi, PlacementMode expected, bool overflow)
        {
            var mode = TopologyPopupLayout.Measure(panel, tile, work, new DpiScale(dpi, dpi));
            panel.Arrange(new Rect(panel.DesiredSize));
            panel.UpdateLayout();
            if (mode != expected || panel.ActualHeight * dpi > work.Height ||
                (details.ExtentHeight > details.ViewportHeight + 0.1) != overflow ||
                (!overflow && panel.ActualHeight <= 460))
                throw new Exception($"Popup {mode}, height {panel.ActualHeight}, details {details.ExtentHeight}/{details.ViewportHeight}");
        }
        var screen = new Rect(0, 0, 1600, 1000);
        CheckPopup(new Rect(10, 10, 80, 40), screen, 1, PlacementMode.Bottom, false);
        CheckPopup(new Rect(1500, 920, 80, 40), screen, 1, PlacementMode.Top, false);
        CheckPopup(new Rect(10, 480, 80, 40), screen, 1, PlacementMode.Right, false);
        CheckPopup(new Rect(-220, 680, 160, 80), new Rect(-2400, -40, 2400, 1500), 1.5, PlacementMode.Left, false);
        CheckPopup(new Rect(10, 100, 80, 40), new Rect(0, 0, 1200, 400), 1, PlacementMode.Right, true);
        CheckPopup(new Rect(10, 10, 80, 40), screen, 1, PlacementMode.Bottom, false);

        var node = new TopologyItem("Node", "Node");
        var shared = new TopologyItem("Shared", "L2");
        for (int i = 0; i < 6; i++)
        {
            node.Children.Add(new("Dedicated", "L2") { Children = { Core(2) } });
            shared.Children.Add(Core(1));
        }
        node.Children.Add(shared);
        node.Children.Add(new("Bare", "Core") { Children = { new("CPU", "Tile") } });
        var host = new ContentPresenter
        {
            Content = node,
            Resources = view.Resources
        };
        foreach (int n in new[] { 6, 1, 3, 2, 5, 4, 6 })
        {
            double width = n * 210 - 6 + 18;
            host.Measure(new Size(width, double.PositiveInfinity));
            host.Arrange(new Rect(0, 0, width, host.DesiredSize.Height));
            host.UpdateLayout();
            int cores = 0, caches = 0, first = 0, tiles = 0;
            foreach (var b in Frames(host))
            {
                var item = (TopologyItem)b.DataContext;
                double x = b.TranslatePoint(new Point(), host).X - 9;
                void Check(double left, double size)
                {
                    if (x != left || x + b.ActualWidth != left + size)
                        throw new Exception($"{n} columns {item.Label}: {x}, {b.ActualWidth} expected {left}, {size}");
                }
                switch (item.Layer)
                {
                    case "L2":
                        Check(item == shared ? 0 : caches++ % n * 210, item == shared ? n * 210 - 6 : 204);
                        break;
                    case "Core":
                        first = cores++ % 6 % n * 210;
                        Check(first + 9, 186);
                        tiles = 0;
                        break;
                    case "L1": Check(first + 18, 168); break;
                    case "Tile": Check(first + (cores <= 6 ? 31 + 74 * tiles++ : 68), 68); break;
                }
            }
            if (cores != 13 || caches != 6) throw new Exception("Missing frames");
        }
        var scroll = new ScrollViewer { Content = host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        foreach (double scale in new[] { 1.25, 1.5, 1.0 })
        {
            VisualTreeHelper.SetRootDpi(scroll, new DpiScale(scale, scale));
            scroll.Measure(new Size(880, 300));
            scroll.Arrange(new Rect(0, 0, 880, 300));
            scroll.UpdateLayout();
            scroll.ScrollToBottom();
            scroll.UpdateLayout();
            if (scroll.VerticalOffset <= 0) throw new Exception("Expected vertical scrolling");
            foreach (var b in Frames(host))
            {
                if (b.DataContext is TopologyItem { Layer: "Core" } &&
                    (b.TranslatePoint(new Point(), host).X - 18) % 210 != 0)
                    throw new Exception("Column shifted after scrolling");
            }
        }
        var diagramView = new CpuTopologyView();
        var model = (CpuTopologyViewModel)diagramView.DataContext;
        var group = new TopologyItem("L2 Unified #1234 · 2 MB (Shared)", "L2");
        var socket = new TopologyItem("Socket 0", "Socket");
        for (int i = 0; i < 6; i++)
        {
            var core = new TopologyItem($"Core {i}", "Core");
            core.Children.Add(new("L1 Instruction #12345 · 128 KB\nL1 Data #12346 · 64 KB", "L1")
            {
                Children = { new("G123 CPU 63", "Tile") }
            });
            socket.Children.Add(new("L2", "L2") { Children = { core } });
            group.Children.Add(Core(2));
        }
        socket.Children.Add(group);
        model.Sockets = [socket];
        var diagram = (ItemsControl)diagramView.FindName("Diagram");
        var viewport = (ScrollViewer)diagramView.FindName("Viewport");
        void LayoutView()
        {
            diagramView.Measure(new Size(1150, 600));
            diagramView.Arrange(new Rect(0, 0, 1150, 600));
            diagramView.UpdateLayout();
        }
        void Click(string name) => ((Button)diagramView.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        LayoutView();
        double pitch = diagram.MinWidth - 18 + 6;
        if (pitch <= 210) throw new Exception("Long labels did not expand columns");
        foreach (int percent in new[] { 50, 100, 150, 200, 100 })
        {
            Click("ResetZoomButton");
            for (int i = 0; i < Math.Abs(percent - 100); i += 10)
                Click(percent < 100 ? "ZoomOut" : "ZoomIn");
            LayoutView();
            double scale = percent / 100d;
            if (Math.Abs(diagram.Width * scale - viewport.ViewportWidth) > 1 ||
                diagram.LayoutTransform.Value.M11 != scale) throw new Exception($"Zoom failed at {percent}%");
            int count = 0;
            int columns = (int)((diagram.Width - 18 + 6) / pitch);
            foreach (var b in Frames(diagram))
            {
                var item = (TopologyItem)b.DataContext;
                var title = (TextBlock)((StackPanel)b.Child).Children[0];
                if (title.DesiredSize.Width > b.ActualWidth - 18 ||
                    title.ActualHeight > item.HeaderHeight + 1) throw new Exception($"Label overflow {item.Label}");
                if (item.Layer != "Core") continue;
                double expected = 18 + count++ % 6 % columns * pitch;
                if (Math.Abs(b.TranslatePoint(new Point(), diagram).X - expected) > 0.01 ||
                    b.ActualWidth != pitch - 24) throw new Exception($"Misaligned at {percent}%");
            }
            if (count != 12) throw new Exception($"Missing cores {count}");
        }
        diagramView.FontSize *= 1.5;
        LayoutView();
        if (diagram.MinWidth <= pitch + 12) throw new Exception("Font change ignored");
        Console.WriteLine("Topology layout passed");
    }
}




