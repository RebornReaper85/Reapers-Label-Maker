using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace LabelMaker;

public partial class CustomLabelEditor : UserControl
{
    Note? note;
    readonly string[] fontNames = CustomLabelRenderer.FontNames.Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
    public BitmapSource? Artwork { get; private set; }
    public Func<string>? ImageDirectory { get; set; }
    public event Action<string>? ImageImported;
    public event Action? CreateRequested;
    public event Action<bool>? Changed;
    public event Action<Exception>? Failed;

    public CustomLabelEditor()
    {
        InitializeComponent();
        ShapeChoice.ItemsSource = CustomLabelDesign.Shapes;
        FontChoice.ItemsSource = fontNames;
        LoadLabel(null);
    }

    public void LoadLabel(Note? selected)
    {
        if (ReferenceEquals(note, selected) && Fields.DataContext != null) return;
        note = selected;
        Artwork = note?.Artwork.Length > 0 ? Renderer.Decode(note.Artwork) : null;
        RefreshControls(true);
    }

    void RefreshControls(bool refreshBindings = false)
    {
        if (refreshBindings)
        {
            Fields.DataContext = null;
            FontChoice.ItemsSource = note?.Custom is { } design && !CustomLabelRenderer.HasFont(design.Font)
                ? new[] { design.Font }.Concat(fontNames)
                : fontNames;
            Fields.DataContext = note?.Custom;
        }
        Controls.Visibility = note?.Custom != null ? Visibility.Visible : Visibility.Collapsed;
        Empty.Visibility = note?.Custom == null ? Visibility.Visible : Visibility.Collapsed;
        CornerControls.Visibility = note?.Custom?.Shape == "Rounded rectangle" ? Visibility.Visible : Visibility.Collapsed;
        ShapeHeightControls.IsEnabled = note?.Custom?.Shape != "Circle";
        ImageControls.Visibility = Artwork != null ? Visibility.Visible : Visibility.Collapsed;
        RemoveImageButton.IsEnabled = Artwork != null;
        ImageFile.Text = Artwork == null ? "" : note?.SourceName ?? "";
        var fontMissing = note?.Custom is { } custom && !CustomLabelRenderer.HasFont(custom.Font);
        FontFallback.Visibility = fontMissing ? Visibility.Visible : Visibility.Collapsed;
        FontFallback.Text = fontMissing ? "Font unavailable on this PC. Rendering with " + CustomLabelDesign.DefaultFont + "." : "";
    }

    void DesignEdited(object sender, DataTransferEventArgs e)
    {
        if (note?.Custom == null || e.TargetObject is not FrameworkElement target) return;
        RefreshControls();
        var binding = BindingOperations.GetBinding(target, e.Property);
        Changed?.Invoke(binding?.Path.Path == nameof(CustomLabelDesign.Name));
    }

    void NewLabel(object sender, RoutedEventArgs e) => CreateRequested?.Invoke();

    void ChooseImage(object sender, RoutedEventArgs e)
    {
        if (note == null) return;
        var owner = Window.GetWindow(this);
        var file = new OpenFileDialog
        {
            Title = "Choose an image for this label",
            InitialDirectory = ProjectDirectories.Existing(ImageDirectory?.Invoke() ?? ""),
            Filter = "Artwork images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif|All files|*.*"
        };
        if (file.ShowDialog(owner) != true) return;
        try
        {
            if (new FileInfo(file.FileName).Length > 32 * 1024 * 1024)
                throw new InvalidDataException("Choose an image smaller than 32 MB.");
            var bytes = File.ReadAllBytes(file.FileName);
            var image = Renderer.Decode(bytes);
            // The printed label is at most 256 px, so 1024 px also covers the enlarged preview.
            var scale = 1024d / Math.Max(image.PixelWidth, image.PixelHeight);
            if (scale < 1)
                image = Renderer.Resize(image, Math.Max(1, (int)Math.Round(image.PixelWidth * scale)),
                    Math.Max(1, (int)Math.Round(image.PixelHeight * scale)));
            note.Artwork = Renderer.Png(image);
            note.SourceName = Path.GetFileName(file.FileName);
            Artwork = image;
            ImageImported?.Invoke(file.FileName);
            RefreshControls();
            Changed?.Invoke(false);
        }
        catch (Exception ex) { Failed?.Invoke(ex); }
    }

    void RemoveImage(object sender, RoutedEventArgs e)
    {
        if (note == null) return;
        note.Artwork = [];
        note.SourceName = "";
        Artwork = null;
        RefreshControls();
        Changed?.Invoke(false);
    }

    void PickColour(object sender, RoutedEventArgs e)
    {
        if (note?.Custom is not CustomLabelDesign design || sender is not Button button) return;
        var colour = button.Tag switch
        {
            "Fill" => design.Fill,
            "Border" => design.Border,
            "TextColour" => design.TextColour,
            _ => design.TextOutline
        };
        var picker = new ColourPicker(colour) { Owner = Window.GetWindow(this) };
        if (picker.ShowDialog() != true) return;
        switch (button.Tag)
        {
            case "Fill": design.Fill = picker.SelectedHex; break;
            case "Border": design.Border = picker.SelectedHex; break;
            case "TextColour": design.TextColour = picker.SelectedHex; break;
            default: design.TextOutline = picker.SelectedHex; break;
        }
        RefreshControls(true);
        Changed?.Invoke(false);
    }

    void ResetPositions(object sender, RoutedEventArgs e)
    {
        if (note?.Custom is not CustomLabelDesign design) return;
        var defaults = new CustomLabelDesign();
        (design.ImageX, design.ImageY) = (defaults.ImageX, defaults.ImageY);
        (design.TextX, design.TextY) = (defaults.TextX, defaults.TextY);
        Changed?.Invoke(false);
    }
}
