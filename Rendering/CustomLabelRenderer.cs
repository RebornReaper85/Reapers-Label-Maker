using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabelMaker;

public static class CustomLabelRenderer
{
    const int Size = CustomLabelDesign.CanvasSize;
    static readonly Rect CanvasBounds = new(0, 0, Size, Size);
    static readonly Lazy<Dictionary<string,FontFamily>> InstalledFonts = new(() => Fonts.SystemFontFamilies
        .GroupBy(font => font.Source, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase));

    public static IReadOnlyCollection<string> FontNames => InstalledFonts.Value.Keys;
    public static bool HasFont(string name) => InstalledFonts.Value.ContainsKey(name);

    public static BitmapSource Render(CustomLabelDesign design, BitmapSource? artwork, int size, bool preview = false)
    {
        return Renderer.Canvas(size, size, dc =>
        {
            var scale = (double)size / Size;
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushClip(new RectangleGeometry(CanvasBounds));
            if (preview) DrawCheckerboard(dc);

            var shape = Background(design);
            var fill = Renderer.Brush(design.Fill);
            fill.Opacity = design.FillOpacity;
            var border = design.BorderWidth > 0 ? new Pen(Renderer.Brush(design.Border), design.BorderWidth) : null;
            if (border != null) border.LineJoin = PenLineJoin.Round;
            dc.DrawGeometry(fill, border, shape);

            if (artwork != null) dc.DrawImage(artwork, ImageBounds(design, artwork));
            if (!string.IsNullOrWhiteSpace(design.Text))
            {
                var text = TextGeometry(design);
                if (!text.Bounds.IsEmpty)
                {
                    var target = TextBounds(design, text);
                    dc.PushTransform(new TranslateTransform(target.X - text.Bounds.X, target.Y - text.Bounds.Y));
                    var outline = design.TextOutlineWidth > 0
                        ? new Pen(Renderer.Brush(design.TextOutline), design.TextOutlineWidth) { LineJoin = PenLineJoin.Round }
                        : null;
                    dc.DrawGeometry(Renderer.Brush(design.TextColour), outline, text);
                    dc.Pop();
                }
            }

            dc.Pop();
            dc.Pop();
        });
    }

    public static Rect ImageBounds(CustomLabelDesign design, BitmapSource image)
    {
        var scale = design.ImageSize / Math.Max(image.PixelWidth, image.PixelHeight);
        return Centred(design.ImageX, design.ImageY, image.PixelWidth * scale, image.PixelHeight * scale);
    }

    public static Rect TextBounds(CustomLabelDesign design) =>
        string.IsNullOrWhiteSpace(design.Text) ? Rect.Empty : TextBounds(design, TextGeometry(design));

    static Rect TextBounds(CustomLabelDesign design, Geometry text) =>
        text.Bounds.IsEmpty ? Rect.Empty : Centred(design.TextX, design.TextY, text.Bounds.Width, text.Bounds.Height);

    static Rect Centred(double x, double y, double width, double height) =>
        new(x - width / 2, y - height / 2, width, height);

    static Geometry TextGeometry(CustomLabelDesign design)
    {
        var family = InstalledFonts.Value.GetValueOrDefault(design.Font) ?? new FontFamily(CustomLabelDesign.DefaultFont);
        var typeface = new Typeface(family, FontStyles.Normal,
            design.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        var text = new FormattedText(design.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            typeface, design.FontSize, Renderer.Brush(design.TextColour), 1)
        {
            MaxTextWidth = Size - 8,
            TextAlignment = TextAlignment.Center
        };
        return text.BuildGeometry(new Point(0, 0));
    }

    static Geometry Background(CustomLabelDesign design)
    {
        var centre = Size / 2d;
        var width = Math.Min(design.ShapeWidth, Size - design.BorderWidth);
        var height = design.Shape == "Circle" ? width : Math.Min(design.ShapeHeight, Size - design.BorderWidth);
        var rect = Centred(centre, centre, width, height);
        var corner = Math.Min(design.CornerRadius, Math.Min(width, height) / 2);
        return design.Shape switch
        {
            "Rounded rectangle" => new RectangleGeometry(rect, corner, corner),
            "Circle" or "Ellipse" => new EllipseGeometry(rect),
            "Diamond" => Polygon(new(centre, rect.Top), new(rect.Right, centre), new(centre, rect.Bottom), new(rect.Left, centre)),
            "Hexagon" => Polygon(new(rect.Left + rect.Width / 4, rect.Top), new(rect.Right - rect.Width / 4, rect.Top),
                new(rect.Right, centre), new(rect.Right - rect.Width / 4, rect.Bottom),
                new(rect.Left + rect.Width / 4, rect.Bottom), new(rect.Left, centre)),
            _ => new RectangleGeometry(rect)
        };
    }

    static StreamGeometry Polygon(params Point[] points)
    {
        var polygon = new StreamGeometry();
        using var context = polygon.Open();
        context.BeginFigure(points[0], true, true);
        context.PolyLineTo(points[1..], true, false);
        return polygon;
    }

    static void DrawCheckerboard(DrawingContext dc)
    {
        var light = Renderer.Brush("#414A50");
        var dark = Renderer.Brush("#30383E");
        dc.DrawRectangle(dark, null, CanvasBounds);
        const int tile = 16;
        for (var y = 0; y < Size; y += tile)
            for (var x = (y / tile % 2) * tile; x < Size; x += tile * 2)
                dc.DrawRectangle(light, null, new Rect(x, y, tile, tile));
    }
}
