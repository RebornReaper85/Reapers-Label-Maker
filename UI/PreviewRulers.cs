using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabelMaker;

public sealed class PreviewRulers : FrameworkElement
{
    const int Size = CustomLabelDesign.CanvasSize;
    const double Centre = Size / 2d;
    const double SnapDistance = 6;
    static readonly Brush RulerBackground = Frozen(new SolidColorBrush(Color.FromRgb(38, 44, 50)));
    static readonly Brush RulerInk = Frozen(new SolidColorBrush(Color.FromRgb(206, 216, 204)));
    static readonly Brush Accent = Frozen(new SolidColorBrush(Color.FromRgb(150, 255, 67)));
    static readonly Typeface RulerFont = new("Segoe UI");
    static readonly Pen Tick = Frozen(new Pen(RulerInk, 1));
    static readonly Pen Guide = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromArgb(180, 210, 222, 207))), 1)
    {
        DashStyle = DashStyles.Dash
    });
    static readonly Pen SnappedGuide = Frozen(new Pen(Accent, 1.5));

    internal Image? Preview { get; set; }
    bool verticalSnap, horizontalSnap;

    static T Frozen<T>(T resource) where T : Freezable
    {
        resource.Freeze();
        return resource;
    }

    internal static Rect CanvasBounds(Image preview)
    {
        var width = preview.ActualWidth;
        var height = preview.ActualHeight;
        if (preview.Stretch == Stretch.Fill) return new Rect(0, 0, width, height);
        var side = Math.Min(width, height);
        return new Rect((width - side) / 2, (height - side) / 2, side, side);
    }

    internal static Point Snap(Point point, Rect bounds) => new(
        bounds.Width > 0 && Math.Abs(point.X - Centre) * bounds.Width / Size <= SnapDistance ? Centre : point.X,
        bounds.Height > 0 && Math.Abs(point.Y - Centre) * bounds.Height / Size <= SnapDistance ? Centre : point.Y);

    internal void ShowSnap(bool vertical = false, bool horizontal = false)
    {
        if (verticalSnap == vertical && horizontalSnap == horizontal) return;
        verticalSnap = vertical;
        horizontalSnap = horizontal;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Preview?.Source == null || !Preview.IsArrangeValid) return;
        var canvas = CanvasBounds(Preview);
        if (canvas.IsEmpty || canvas.Width <= 0 || canvas.Height <= 0) return;
        canvas.Location = Preview.TranslatePoint(canvas.Location, this);
        var top = new Rect(canvas.Left, canvas.Top - 23, canvas.Width, 23);
        var left = new Rect(canvas.Left - 28, canvas.Top, 28, canvas.Height);
        dc.DrawRectangle(RulerBackground, null, top);
        dc.DrawRectangle(RulerBackground, null, left);

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (var value = 0; value <= Size; value += 16)
        {
            var x = canvas.Left + value * canvas.Width / Size;
            var y = canvas.Top + value * canvas.Height / Size;
            var major = value % 64 == 0;
            var length = major ? 7 : 4;
            var pen = value == Centre ? SnappedGuide : Tick;
            dc.DrawLine(pen, new Point(x, canvas.Top), new Point(x, canvas.Top - length));
            dc.DrawLine(pen, new Point(canvas.Left, y), new Point(canvas.Left - length, y));
            if (!major) continue;
            var label = new FormattedText(value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, RulerFont, 10, value == Centre ? Accent : RulerInk, pixelsPerDip);
            dc.DrawText(label, new Point(Math.Clamp(x - label.Width / 2, top.Left, top.Right - label.Width), top.Top + 1));
            dc.DrawText(label, new Point(left.Left + 2, Math.Clamp(y - label.Height / 2, left.Top, left.Bottom - label.Height)));
        }

        dc.PushClip(new RectangleGeometry(canvas));
        dc.DrawLine(verticalSnap ? SnappedGuide : Guide,
            new Point(canvas.Left + canvas.Width / 2, canvas.Top), new Point(canvas.Left + canvas.Width / 2, canvas.Bottom));
        dc.DrawLine(horizontalSnap ? SnappedGuide : Guide,
            new Point(canvas.Left, canvas.Top + canvas.Height / 2), new Point(canvas.Right, canvas.Top + canvas.Height / 2));
        dc.Pop();
    }
}
