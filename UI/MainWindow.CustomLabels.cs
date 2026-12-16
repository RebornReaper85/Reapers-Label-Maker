using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LabelMaker;

public partial class MainWindow
{
    enum LabelPart { None, Image, Text }

    LabelPart selectedPart;
    Vector dragOffset;
    bool dragMoved;

    void AddCustomLabel()
    {
        var note = new Note { Template = CustomLabelDesign.Style, Custom = new CustomLabelDesign() };
        project.AddLabel(note, CurrentSet);
        RefreshLists();
        NotesList.SelectedItem = note;
        NotesList.ScrollIntoView(note);
        SetsList.SelectedItem = project.Sets.First(set => set.NoteIds.Contains(note.Id));
        SettingsTabs.SelectedItem = CustomTab;
        MarkDirty();
    }

    void LoadCustomLabel(Note? note)
    {
        var custom = note?.IsCustom == true;
        if (MainPreview.IsMouseCaptured) MainPreview.ReleaseMouseCapture();
        selectedPart = LabelPart.None;
        MainPreview.Cursor = Cursors.Arrow;
        MainPreview.Focusable = custom;
        RulersToggle.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        ApplyRulers();
        CustomEditor.LoadLabel(custom ? note : null);
        if (custom && SettingsTabs.SelectedItem == TemplateTab)
            SettingsTabs.SelectedItem = CustomTab;
        else if (note != null && !custom && SettingsTabs.SelectedItem == CustomTab)
            SettingsTabs.SelectedItem = TemplateTab;
    }

    void CustomLabelChanged(bool nameChanged)
    {
        if (loading || Current?.IsCustom != true) return;
        if (nameChanged)
        {
            RefreshLists();
            LoadSet();
        }
        MarkDirty();
        RenderPreview();
    }

    void RenderCustomPreview()
    {
        try
        {
            MainPreview.Source = CustomLabelRenderer.Render(Current!.Custom!, CustomEditor.Artwork,
                GamePreview ? 256 : 512, preview: true);
            PreviewCaption.Text = (GamePreview ? "256 × 256 game view. " : "") +
                "Drag the text or image. Shift-drag to grab an image under text. Use arrow keys to nudge.";
            Welcome.Visibility = Visibility.Collapsed;
            StatusText.Text = Current.Display;
        }
        catch (Exception ex)
        {
            MainPreview.Source = null;
            StatusText.Text = ex.Message;
        }
    }

    Point PreviewPoint(Point mouse)
    {
        var bounds = PreviewRulers.CanvasBounds(MainPreview);
        return new Point((mouse.X - bounds.X) * CustomLabelDesign.CanvasSize / Math.Max(1, bounds.Width),
            (mouse.Y - bounds.Y) * CustomLabelDesign.CanvasSize / Math.Max(1, bounds.Height));
    }

    void RulersClicked(object sender, RoutedEventArgs e) => ApplyRulers();

    void ApplyRulers()
    {
        var visible = RulersToggle.Visibility == Visibility.Visible && RulersToggle.IsChecked == true;
        MainPreview.Margin = new Thickness(visible ? 32 : 14);
        RulersOverlay.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        RulersOverlay.ShowSnap();
        if (visible) RulersOverlay.InvalidateVisual();
    }

    LabelPart PartAt(CustomLabelDesign design, Point point, bool preferImage)
    {
        var overImage = CustomEditor.Artwork is { } image && CustomLabelRenderer.ImageBounds(design, image).Contains(point);
        if (preferImage && overImage) return LabelPart.Image;
        var text = CustomLabelRenderer.TextBounds(design);
        if (!text.IsEmpty)
        {
            text.Inflate(2, 2);
            if (text.Contains(point)) return LabelPart.Text;
        }
        return overImage ? LabelPart.Image : LabelPart.None;
    }

    void PreviewPressed(object sender, MouseButtonEventArgs e)
    {
        if (Current?.Custom is not { } design || !Current.IsCustom) return;
        var point = PreviewPoint(e.GetPosition(MainPreview));
        selectedPart = PartAt(design, point, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        if (selectedPart == LabelPart.None) return;
        dragOffset = point - Position(design);
        dragMoved = false;
        MainPreview.Focus();
        MainPreview.CaptureMouse();
        e.Handled = true;
    }

    void PreviewMoved(object sender, MouseEventArgs e)
    {
        if (Current?.Custom is not { } design || !Current.IsCustom) return;
        var point = PreviewPoint(e.GetPosition(MainPreview));
        if (MainPreview.IsMouseCaptured)
        {
            if (e.LeftButton != MouseButtonState.Pressed) MainPreview.ReleaseMouseCapture();
            else MoveDragged(design, point - dragOffset);
        }
        else
            MainPreview.Cursor = PartAt(design, point, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) != LabelPart.None
                ? Cursors.SizeAll : Cursors.Arrow;
    }

    void PreviewReleased(object sender, MouseButtonEventArgs e)
    {
        if (!MainPreview.IsMouseCaptured) return;
        if (Current?.Custom is { } design) MoveDragged(design, PreviewPoint(e.GetPosition(MainPreview)) - dragOffset);
        MainPreview.ReleaseMouseCapture();
        e.Handled = true;
    }

    void PreviewCaptureLost(object sender, MouseEventArgs e)
    {
        MainPreview.Cursor = Cursors.Arrow;
        RulersOverlay.ShowSnap();
    }

    void MoveDragged(CustomLabelDesign design, Point position)
    {
        if (!dragMoved && (position - Position(design)).LengthSquared < .01) return;
        dragMoved = true;
        if (RulersOverlay.Visibility == Visibility.Visible)
        {
            position = PreviewRulers.Snap(position, PreviewRulers.CanvasBounds(MainPreview));
            const double centre = CustomLabelDesign.CanvasSize / 2d;
            RulersOverlay.ShowSnap(position.X == centre, position.Y == centre);
        }
        MoveSelected(design, position);
    }

    void PreviewNudge(object sender, KeyEventArgs e)
    {
        if (Current?.Custom is not { } design || selectedPart == LabelPart.None) return;
        var direction = e.Key switch
        {
            Key.Left => new Vector(-1, 0),
            Key.Right => new Vector(1, 0),
            Key.Up => new Vector(0, -1),
            Key.Down => new Vector(0, 1),
            _ => new Vector()
        };
        if (direction.LengthSquared == 0) return;
        MoveSelected(design, Position(design) + direction * (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1));
        e.Handled = true;
    }

    Point Position(CustomLabelDesign design) => selectedPart == LabelPart.Text
        ? new Point(design.TextX, design.TextY) : new Point(design.ImageX, design.ImageY);

    void MoveSelected(CustomLabelDesign design, Point position)
    {
        if (selectedPart == LabelPart.None) return;
        position.X = Math.Clamp(position.X, 0, CustomLabelDesign.CanvasSize);
        position.Y = Math.Clamp(position.Y, 0, CustomLabelDesign.CanvasSize);
        if (position == Position(design)) return;
        if (selectedPart == LabelPart.Text) (design.TextX, design.TextY) = (position.X, position.Y);
        else (design.ImageX, design.ImageY) = (position.X, position.Y);
        CustomLabelChanged(false);
    }

    internal void CaptureCustomLabelSmokeTest(string output)
    {
        ShowActivated = false;
        Opacity = 0;
        Show();
        try
        {
            AddCustomLabel();
            var design = Current?.Custom ?? throw new InvalidOperationException("The Custom labels tab did not create a design.");
            UpdateLayout();
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
            CustomEditor.LabelName.SetCurrentValue(TextBox.TextProperty, "Sorting station");
            CustomEditor.LabelText.SetCurrentValue(TextBox.TextProperty, "SORTING\nSTATION");
            CustomEditor.ShapeWidthSlider.SetCurrentValue(Slider.ValueProperty, 208d);
            CustomEditor.FillOpacitySlider.SetCurrentValue(Slider.ValueProperty, .6);
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
            UpdateLayout();
            if (SettingsTabs.SelectedItem != CustomTab || design.Name != "Sorting station" || design.ShapeWidth != 208 ||
                Math.Abs(design.FillOpacity - .6) > .001 || MainPreview.Source == null)
                throw new InvalidOperationException($"The custom editor controls were not applied. Tab: {SettingsTabs.SelectedItem == CustomTab}, name: {design.Name}, shape width: {design.ShapeWidth}, fill opacity: {design.FillOpacity}, preview: {MainPreview.Source != null}.");

            var centre = new Point(design.TextX, design.TextY);
            selectedPart = PartAt(design, centre, false);
            if (selectedPart != LabelPart.Text) throw new InvalidOperationException("Text could not be selected on the custom preview.");
            MoveSelected(design, new Point(108, 128));
            if (design.TextX != 108 || design.TextY != 128)
                throw new InvalidOperationException("Moving text on the preview did not update the project position.");
            PreviewModeChoice.SelectedIndex = 1;
            UpdateLayout();
            Snapshot(this, System.IO.Path.Combine(output, "Custom-label-editor.png"));
            CheckPreviewRulers(design, output);
        }
        finally
        {
            dirty = false;
            Close();
        }
    }

    void CheckPreviewRulers(CustomLabelDesign design, string output)
    {
        const double centre = CustomLabelDesign.CanvasSize / 2d;
        if (RulersOverlay.Visibility != Visibility.Visible)
            throw new InvalidOperationException("Custom label rulers were hidden by default.");

        foreach (var gameView in new[] { false, true })
        {
            PreviewModeChoice.SelectedIndex = gameView ? 1 : 0;
            UpdateLayout();
            var bounds = PreviewRulers.CanvasBounds(MainPreview);
            var beforeCentre = centre - 3 * CustomLabelDesign.CanvasSize / bounds.Width;
            var afterCentre = centre + 3 * CustomLabelDesign.CanvasSize / bounds.Height;
            MoveDragged(design, new Point(beforeCentre, 96));
            if (Position(design) != new Point(centre, 96))
                throw new InvalidOperationException("The vertical ruler did not snap the text independently.");
            MoveDragged(design, new Point(96, afterCentre));
            if (Position(design) != new Point(96, centre))
                throw new InvalidOperationException("The horizontal ruler did not snap the text independently.");
            if (gameView)
            {
                selectedPart = LabelPart.Image;
                MoveDragged(design, new Point(beforeCentre, afterCentre));
                if (Position(design) != new Point(centre, centre))
                    throw new InvalidOperationException("The artwork did not snap to both centre lines.");
            }
        }

        RulersToggle.IsChecked = false;
        RulersToggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        MoveDragged(design, new Point(127, 129));
        if (RulersOverlay.Visibility != Visibility.Collapsed || Position(design) != new Point(127, 129))
            throw new InvalidOperationException("Turning rulers off did not restore free placement.");
        RulersToggle.IsChecked = true;
        RulersToggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        UpdateLayout();
        Snapshot(this, System.IO.Path.Combine(output, "Custom-label-rulers.png"));
    }
}
