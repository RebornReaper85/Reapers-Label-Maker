using System.IO;

namespace LabelMaker;

public sealed record CustomLabelDesign
{
    public const string Style = "Custom";
    public const int CanvasSize = 256;
    public static readonly string[] Shapes = ["Rectangle", "Rounded rectangle", "Circle", "Ellipse", "Diamond", "Hexagon"];
    public const string DefaultFont = "Segoe UI";

    public string Name { get; set; } = "Custom label";
    public string Shape { get; set; } = "Rounded rectangle";
    public string Fill { get; set; } = "#245842";
    public double FillOpacity { get; set; } = 1;
    public double ShapeWidth { get; set; } = 232;
    public double ShapeHeight { get; set; } = 200;
    public double CornerRadius { get; set; } = 18;
    public string Border { get; set; } = "#F6EBD4";
    public double BorderWidth { get; set; } = 3;
    public double ImageSize { get; set; } = 120;
    public double ImageX { get; set; } = 128;
    public double ImageY { get; set; } = 105;
    public string Text { get; set; } = "";
    public string Font { get; set; } = DefaultFont;
    public double FontSize { get; set; } = 30;
    public bool Bold { get; set; } = true;
    public string TextColour { get; set; } = "#FFFFFF";
    public string TextOutline { get; set; } = "#101318";
    public double TextOutlineWidth { get; set; } = 0;
    public double TextX { get; set; } = 128;
    public double TextY { get; set; } = 191;

    public void Validate()
    {
        if (Name is null || Name.Length > 80 || Text is null || Text.Length > 200)
            throw new InvalidDataException("Custom labels support names up to 80 characters and text up to 200 characters.");
        if (!Shapes.Contains(Shape) || string.IsNullOrWhiteSpace(Font) || Font.Length > 120 || Font.Any(char.IsControl))
            throw new InvalidDataException("Choose a supported custom label shape and font.");

        Renderer.Colour(Fill);
        Renderer.Colour(Border);
        Renderer.Colour(TextColour);
        Renderer.Colour(TextOutline);
        CheckRange(FillOpacity, 0, 1);
        CheckRange(ShapeWidth, 32, CanvasSize);
        CheckRange(ShapeHeight, 32, CanvasSize);
        CheckRange(CornerRadius, 0, 85);
        CheckRange(BorderWidth, 0, 24);
        CheckRange(ImageSize, 8, 256);
        CheckRange(ImageX, 0, CanvasSize);
        CheckRange(ImageY, 0, CanvasSize);
        CheckRange(FontSize, 8, 100);
        CheckRange(TextOutlineWidth, 0, 10);
        CheckRange(TextX, 0, CanvasSize);
        CheckRange(TextY, 0, CanvasSize);
    }

    static void CheckRange(double value, double min, double max)
    {
        if (!double.IsFinite(value) || value < min || value > max)
            throw new InvalidDataException("A custom label size, position or opacity is out of range.");
    }
}
