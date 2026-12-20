using System.Windows;
using System.Windows.Controls;

namespace CpuIsolation.DesktopApp.Views;

public sealed class TopologyPanel : Panel
{
    internal const double Gap = 6;
    internal const double Inset = 9;

    internal sealed record Geometry(double CacheWidth = 204, double CpuWidth = 68)
    {
        public double Pitch => CacheWidth + Gap;
        public double CoreWidth => CacheWidth - 2 * Inset;
        public double L1Width => CoreWidth - 2 * Inset;
    }

    internal static readonly DependencyProperty GeometryProperty = DependencyProperty.RegisterAttached(
        "Geometry", typeof(Geometry), typeof(TopologyPanel),
        new FrameworkPropertyMetadata(new Geometry(),
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));
    public static Thickness FramePadding => new(Inset - 2); // Two DIP border

    protected override Size MeasureOverride(Size available) => Layout(available.Width, false);

    protected override Size ArrangeOverride(Size finalSize)
    {
        Layout(finalSize.Width, true);
        return finalSize;
    }

    private Size Layout(double width, bool arrange)
    {
        var grid = (Geometry)GetValue(GeometryProperty);
        var parent = (DataContext as TopologyItem)?.Layer;
        // The L2 border has already consumed both insets. Restore them when
        // counting columns so the last core fits exactly at every breakpoint.
        bool insideCache = parent == "L2";
        double extent = width + (insideCache ? 2 * Inset : 0);
        int columns = double.IsInfinity(extent) ? int.MaxValue :
            Math.Max(1, (int)Math.Floor((extent + Gap) / grid.Pitch));
        double y = 0, height = 0, used = 0;
        int column = 0;

        void NextRow()
        {
            if (height > 0) y += height + Gap;
            height = 0;
            column = 0;
        }

        for (int i = 0; i < InternalChildren.Count; i++)
        {
            var child = (FrameworkElement)InternalChildren[i];
            var item = (TopologyItem)((ContentPresenter)child).Content;
            double x = 0, w;
            if (item.Layer == "Tile")
            {
                int count = Math.Min(2, InternalChildren.Count - i + column);
                if (i + 1 < InternalChildren.Count && column == 0 &&
                    ((ContentPresenter)InternalChildren[i + 1]).Content is not TopologyItem { Layer: "Tile" })
                    count = 1;
                double space = parent == "Core" ? grid.L1Width : grid.L1Width - 2 * Inset;
                x = (space - count * grid.CpuWidth - (count - 1) * Gap) / 2 + column * (grid.CpuWidth + Gap);
                w = grid.CpuWidth;
                column++;
            }
            else if (item.Layer is "Core" or "L2")
            {
                int span = item.Layer == "Core" ? 1 : Math.Clamp(item.Children.Count, 1, columns);
                if (column + span > columns) NextRow();
                x = column * grid.Pitch;
                w = span * grid.Pitch - Gap;
                if (item.Layer == "Core")
                {
                    if (!insideCache) x += Inset;
                    w = grid.CoreWidth;
                }
                column += span;
            }
            else
            {
                NextRow();
                w = item.Layer == "L1" ? grid.L1Width : width;
            }

            if (!arrange) child.Measure(new Size(w, double.PositiveInfinity));
            double h = child.DesiredSize.Height;
            if (double.IsInfinity(w)) w = child.DesiredSize.Width;
            if (arrange) child.Arrange(new Rect(x, y, w, h));
            used = Math.Max(used, x + w);
            height = Math.Max(height, h);
            if (item.Layer == "Tile" ? column == 2 : item.Layer is not ("Core" or "L2")) NextRow();
        }
        return new Size(used, height > 0 ? y + height : Math.Max(0, y - Gap));
    }
}


