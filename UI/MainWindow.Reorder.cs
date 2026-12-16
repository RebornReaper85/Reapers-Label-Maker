using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace LabelMaker;

public partial class MainWindow
{
    sealed class InsertionLine(ListBoxItem row, bool below) : Adorner(row)
    {
        public bool Below => below;

        protected override void OnRender(DrawingContext drawing)
        {
            double y = below ? ActualHeight - 2 : 0;
            drawing.DrawRectangle(Renderer.Brush("#96FF43"), null, new Rect(0, y, ActualWidth, 2));
        }
    }

    Point dragOrigin;
    Note? pressedLabel;
    bool pendingSingleClick;
    Note? draggedLabel;
    InsertionLine? insertionLine;
    long lastScroll;

    void EnableLabelReordering()
    {
        NotesList.AllowDrop = true;
        NotesList.PreviewMouseLeftButtonDown += (_, args) =>
        {
            dragOrigin = args.GetPosition(NotesList);
            pressedLabel = LabelRow(args.OriginalSource)?.Content as Note;
            pendingSingleClick = pressedLabel != null && Keyboard.Modifiers == ModifierKeys.None &&
                NotesList.SelectedItems.Count > 1 && NotesList.SelectedItems.Contains(pressedLabel);
            if (pendingSingleClick)
            {
                args.Handled = true;
                NotesList.CaptureMouse();
            }
        };
        NotesList.PreviewMouseLeftButtonUp += (_, args) =>
        {
            var label = pressedLabel;
            pressedLabel = null;
            if (!pendingSingleClick) return;
            pendingSingleClick = false;
            NotesList.ReleaseMouseCapture();
            args.Handled = true;
            if (label != null) SelectMovedLabels([label], label);
        };
        NotesList.LostMouseCapture += (_, args) =>
        {
            if (args.OriginalSource != NotesList) return;
            pendingSingleClick = false;
            pressedLabel = null;
        };
        NotesList.PreviewMouseMove += StartLabelDrag;
        NotesList.PreviewDragOver += ShowLabelDestination;
        NotesList.PreviewDragLeave += (_, _) => ClearInsertionLine();
        NotesList.PreviewDrop += DropLabel;
    }

    ListBoxItem? LabelRow(object source) => source is DependencyObject element
        ? ItemsControl.ContainerFromElement(NotesList, element) as ListBoxItem
        : null;

    void StartLabelDrag(object sender, MouseEventArgs args)
    {
        if (pressedLabel == null || args.LeftButton != MouseButtonState.Pressed) return;
        var distance = args.GetPosition(NotesList) - dragOrigin;
        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        if (!NotesList.SelectedItems.Contains(pressedLabel)) return;
        pendingSingleClick = false;
        draggedLabel = pressedLabel;
        pressedLabel = null;
        try
        {
            NotesList.ReleaseMouseCapture();
            var data = new DataObject("LabelMaker.Reorder", draggedLabel.Id);
            DragDrop.DoDragDrop(NotesList, data, DragDropEffects.Move);
        }
        finally
        {
            draggedLabel = null;
            ClearInsertionLine();
        }
    }

    void ClearInsertionLine()
    {
        if (insertionLine == null) return;
        if (VisualTreeHelper.GetParent(insertionLine) is AdornerLayer layer) layer.Remove(insertionLine);
        insertionLine = null;
    }

    (ListBoxItem Row, bool Below)? LabelDestination(DragEventArgs args)
    {
        args.Handled = true;
        args.Effects = DragDropEffects.None;
        if (draggedLabel == null) return null;
        var row = LabelRow(args.OriginalSource);
        if (row == null)
        {
            row = NotesList.ItemContainerGenerator.ContainerFromIndex(NotesList.Items.Count - 1) as ListBoxItem;
            if (row == null || args.GetPosition(row).Y < row.ActualHeight) return null;
        }
        args.Effects = DragDropEffects.Move;
        return (row, args.GetPosition(row).Y >= row.ActualHeight / 2);
    }

    void ShowLabelDestination(object sender, DragEventArgs args)
    {
        if (LabelDestination(args) is not { } target)
        {
            ClearInsertionLine();
            return;
        }
        var y = args.GetPosition(NotesList).Y;
        if ((y < 28 || y > NotesList.ActualHeight - 28) && Environment.TickCount64 - lastScroll >= 150)
        {
            lastScroll = Environment.TickCount64;
            var index = NotesList.ItemContainerGenerator.IndexFromContainer(target.Row);
            var next = index + (y < 28 ? -1 : 1);
            if (next >= 0 && next < NotesList.Items.Count)
            {
                ClearInsertionLine();
                NotesList.ScrollIntoView(NotesList.Items[next]);
                return;
            }
        }
        if (insertionLine?.AdornedElement == target.Row && insertionLine.Below == target.Below) return;
        ClearInsertionLine();
        insertionLine = new InsertionLine(target.Row, target.Below) { IsHitTestVisible = false };
        AdornerLayer.GetAdornerLayer(target.Row)?.Add(insertionLine);
    }

    void DropLabel(object sender, DragEventArgs args)
    {
        ClearInsertionLine();
        if (LabelDestination(args) is { } target && draggedLabel != null && target.Row.Content is Note destination)
            MoveLabel(draggedLabel, destination, target.Below);
    }

    void MoveLabel(Note label, Note destination, bool below)
    {
        int index = project.Notes.IndexOf(destination);
        if (index < 0 || !project.Notes.Contains(label)) return;
        var selected = NotesList.SelectedItems.Cast<Note>().ToHashSet();
        if (!selected.Contains(label)) selected = [label];
        var moving = project.Notes.Where(selected.Contains).ToArray();
        int boundary = index + (below ? 1 : 0);
        int insertAt = boundary - project.Notes.Take(boundary).Count(selected.Contains);
        if (project.Notes.Skip(insertAt).Take(moving.Length).SequenceEqual(moving)) return;

        project.Notes.RemoveAll(selected.Contains);
        project.Notes.InsertRange(insertAt, moving);
        SelectMovedLabels(moving, label, true);
        LoadSet();
        MarkDirty();
    }

    void SelectMovedLabels(Note[] labels, Note anchor, bool refresh = false)
    {
        loading = true;
        try
        {
            NotesList.UnselectAll();
            if (refresh) NotesList.Items.Refresh();
            NotesList.SelectedItem = anchor;
            foreach (var item in labels)
                if (item != anchor) NotesList.SelectedItems.Add(item);
            NotesList.ScrollIntoView(anchor);
        }
        finally { loading = false; }
        LoadLabel();
    }
}
