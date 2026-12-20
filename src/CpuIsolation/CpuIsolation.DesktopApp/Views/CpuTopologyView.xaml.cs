using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;

namespace CpuIsolation.DesktopApp.Views;

public partial class CpuTopologyView : UserControl
{
    private readonly CpuTopologyViewModel model = new();

    public CpuTopologyView()
    {
        InitializeComponent();
        DataContext = model;
        Loaded += FirstLoad;
        Unloaded += (_, _) => CloseInfo();
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(model.Sockets)) return;
            CloseInfo();
            MeasureLabels();
        };
        hover.Tick += (_, _) =>
        {
            hover.Stop();
            if (tile?.IsMouseOver == true) ShowInfo();
            else if (!PanelRoot.IsMouseOver && !pinned) CloseInfo();
        };
        feedback.Tick += (_, _) =>
        {
            feedback.Stop();
            CopyButton.Content = "Copy";
        };
    }

    private int zoom = 100;

    private void DecreaseZoom(object sender, RoutedEventArgs e) => SetZoom(zoom - 10);
    private void IncreaseZoom(object sender, RoutedEventArgs e) => SetZoom(zoom + 10);
    private void ResetZoom(object sender, RoutedEventArgs e) => SetZoom(100);

    private void ZoomWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        SetZoom(zoom + Math.Sign(e.Delta) * 10);
        e.Handled = true;
    }

    private void SetZoom(int value)
    {
        value = Math.Clamp(value, 50, 200);
        if (zoom == value) return;
        CloseInfo();
        zoom = value;
        ZoomOut.IsEnabled = zoom > 50;
        ZoomIn.IsEnabled = zoom < 200;
        Percentage.Text = $"{zoom}%";
        Diagram.LayoutTransform = new ScaleTransform(zoom / 100d, zoom / 100d);
        UpdateWidth();
    }

    private void ViewportChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource == Viewport && e.ViewportWidthChange != 0) UpdateWidth();
    }

    private void UpdateWidth() => Diagram.Width = Math.Max(Diagram.MinWidth, Viewport.ViewportWidth * 100 / zoom);

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        MeasureLabels();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontFamilyProperty || e.Property == FontSizeProperty ||
            e.Property == FontStyleProperty || e.Property == FontStretchProperty)
            MeasureLabels();
    }

    private void MeasureLabels()
    {
        if (Diagram == null) return;
        const double frame = 2 * TopologyPanel.Inset;
        double cache = 204, cpu = 68, outer = 0;
        var heights = new Dictionary<string, double>();
        var items = new List<TopologyItem>();
        var face = new Typeface(FontFamily, FontStyle, FontWeights.SemiBold, FontStretch);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        void Visit(TopologyItem item, double ancestors)
        {
            items.Add(item);
            var text = new FormattedText(item.Label, Language.GetEquivalentCulture(), FlowDirection,
                face, FontSize, Brushes.Black, dpi);
            double width = Math.Ceiling(text.WidthIncludingTrailingWhitespace) + frame + 2;
            heights[item.Layer] = Math.Max(heights.GetValueOrDefault(item.Layer), Math.Ceiling(text.Height));
            switch (item.Layer)
            {
                case "Tile": cpu = Math.Max(cpu, width); break;
                case "L1": cache = Math.Max(cache, width + 2 * frame); break;
                case "Core": cache = Math.Max(cache, width + frame); break;
                case "L2": cache = Math.Max(cache, width); break;
                default:
                    ancestors += frame;
                    outer = Math.Max(outer, ancestors);
                    cache = Math.Max(cache, width);
                    break;
            }
            foreach (var child in item.Children) Visit(child, ancestors);
        }

        foreach (var socket in model.Sockets) Visit(socket, 0);
        foreach (var item in items) item.HeaderHeight = heights[item.Layer];
        // Two SMT tiles plus the L1, core and L2 frames.
        cache = Math.Max(cache, 2 * cpu + TopologyPanel.Gap + 3 * frame);
        Diagram.SetValue(TopologyPanel.GeometryProperty, new TopologyPanel.Geometry(cache, cpu));
        Diagram.MinWidth = cache + outer;
        UpdateWidth();
    }

    private void FirstLoad(object sender, RoutedEventArgs e)
    {
        Loaded -= FirstLoad;
        model.RefreshCommand.Execute(null);
    }

    private readonly System.Windows.Threading.DispatcherTimer hover = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly System.Windows.Threading.DispatcherTimer feedback = new() { Interval = TimeSpan.FromSeconds(2) };
    private Border? tile;
    private Window? owner;
    private bool pinned;

    private void EnterItem(object sender, MouseEventArgs e)
    {
        if (pinned || sender is not Border { DataContext: TopologyItem { Cpu: { } cpu } } next) return;
        hover.Stop();
        if (tile == next) return;
        CloseInfo();
        tile = next;
        model.Highlight(cpu);
        hover.Start();
    }

    private void LeaveItem(object sender, MouseEventArgs e)
    {
        if (!pinned && (sender == tile || sender == PanelRoot)) hover.Start();
    }

    private void EnterPopup(object sender, MouseEventArgs e) => hover.Stop();

    private void PinItem(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border { DataContext: TopologyItem { Cpu: { } cpu } } next) return;
        hover.Stop();
        tile = next;
        pinned = true;
        model.Highlight(cpu);
        ShowInfo();
        Details.Focus();
        e.Handled = true;
    }

    private void ShowInfo()
    {
        if (Info.IsOpen || tile?.DataContext is not TopologyItem item || !tile.IsLoaded) return;
        owner = Window.GetWindow(this);
        owner.PreviewMouseDown += OutsideClick;
        owner.PreviewKeyDown += DismissKey;
        owner.Deactivated += OwnerChanged;
        owner.LocationChanged += OwnerChanged;
        Info.PlacementTarget = tile;
        Heading.Text = item.Label;
        Details.Text = item.Details;
        Details.Select(0, 0);
        Details.ScrollToHome();
        Info.Placement = TopologyPopupLayout.Measure(PanelRoot, tile);
        Info.IsOpen = true;
    }

    private void OutsideClick(object sender, MouseButtonEventArgs e)
    {
        if (tile?.IsMouseOver != true && !PanelRoot.IsMouseOver) CloseInfo();
    }

    private void OwnerChanged(object? sender, EventArgs e) => CloseInfo();
    private void CloseClick(object sender, RoutedEventArgs e) => CloseInfo();

    private void DismissKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        CloseInfo();
        e.Handled = true;
    }

    private void CloseInfo()
    {
        hover.Stop();
        feedback.Stop();
        CopyButton.Content = "Copy";
        if (owner != null)
        {
            owner.PreviewMouseDown -= OutsideClick;
            owner.PreviewKeyDown -= DismissKey;
            owner.Deactivated -= OwnerChanged;
            owner.LocationChanged -= OwnerChanged;
            owner = null;
        }
        Info.IsOpen = false;
        Info.PlacementTarget = null;
        pinned = false;
        if (tile != null) model.Highlight(null);
        tile = null;
    }

    private void CopyClick(object sender, RoutedEventArgs e)
    {
        feedback.Stop();
        try
        {
            Clipboard.SetText(Details.Text);
            CopyButton.Content = "Copied!";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            CopyButton.Content = "Copy failed";
        }
        feedback.Start();
    }
}


