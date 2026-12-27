using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace FocusBloom.Desktop.Presentation;

public sealed class GuideSpotlight : FrameworkElement
{
    private static readonly Brush Shade = new SolidColorBrush(Color.FromArgb(146, 18, 28, 38));
    private static readonly Brush Marker = new SolidColorBrush(Color.FromRgb(41, 108, 89));
    private static readonly Pen Outline = new(Brushes.White, 2);
    private IReadOnlyList<(int Number, Rect Bounds)> _targets = [];

    internal void ShowTargets(IReadOnlyList<(int Number, Rect Bounds)> targets)
    {
        _targets = targets;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        Geometry mask = new RectangleGeometry(new Rect(RenderSize));
        foreach (var (_, bounds) in _targets)
            mask = new CombinedGeometry(GeometryCombineMode.Exclude, mask, new RectangleGeometry(bounds, 7, 7));
        drawing.DrawGeometry(Shade, null, mask);
        foreach (var (number, bounds) in _targets)
        {
            drawing.DrawRoundedRectangle(null, Outline, bounds, 7, 7);
            var x = Math.Clamp(bounds.Left + 14, 15, Math.Max(15, ActualWidth - 15));
            var top = bounds.Top >= 38;
            var edge = top ? bounds.Top : bounds.Bottom;
            var center = new Point(x, edge + (top ? -20 : 20));
            var arrow = new StreamGeometry();
            using (var geometry = arrow.Open())
            {
                geometry.BeginFigure(new Point(x, edge), true, true);
                geometry.LineTo(new Point(x - 6, edge + (top ? -10 : 10)), true, false);
                geometry.LineTo(new Point(x + 6, edge + (top ? -10 : 10)), true, false);
            }
            drawing.DrawGeometry(Marker, null, arrow);
            drawing.DrawEllipse(Marker, Outline, center, 13, 13);
            var label = new FormattedText(number.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 14, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            drawing.DrawText(label, new Point(x - label.Width / 2, center.Y - label.Height / 2));
        }
    }
}
