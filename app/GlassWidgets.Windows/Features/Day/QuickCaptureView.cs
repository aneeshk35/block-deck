using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Day;

/// <summary>A list of notes: click one to copy it.</summary>
internal sealed class NoteLines
{
    private readonly QuickCaptureStore _store;
    private readonly Action _changed;
    private (Guid Id, bool Worked)? _copied;

    public NoteLines(QuickCaptureStore store, Action changed) => (_store, _changed) = (store, changed);

    public FrameworkElement Make(Note note, int lines)
    {
        var copied = _copied is { } c && c.Id == note.Id ? c : ((Guid Id, bool Worked)?)null;
        var color = copied != null ? Ui.Primary : Ui.Secondary;
        var words = lines == 1 ? Ui.Text(note.Text.ReplaceLineEndings(" "), 12, color) : W.Wrapped(note.Text, 12, color, lines);
        var row = W.Split(Press(words, note), copied is { } said ? W.Quiet(said.Worked ? "Copied" : "Try again") : null, W.IconButton("x", "Delete this note", () => _store.Remove(note), 9));
        if (lines == 1) row.Height = 20;
        return row;
    }

    /// <summary>The newest note by itself, as large as it's worth reading.</summary>
    public FrameworkElement Newest(Note note)
    {
        var copied = _copied is { } c && c.Id == note.Id ? c.Worked ? "Copied" : "Try again" : DateText.Short(note.Created) is var t && t == "now" ? "Just now" : t + " ago";
        var words = W.Wrapped(note.Text, 14, null, 3);
        words.FontWeight = FontWeights.SemiBold;
        return Press(W.Stack(2, words, W.Quiet(copied)), note);
    }

    /// <summary>A note on up to two lines with its age, and a hairline under it.</summary>
    public FrameworkElement Full(Note note)
    {
        var said = _copied is { } c && c.Id == note.Id ? c.Worked ? "Copied" : "Try again" : DateText.Short(note.Created);
        var words = W.Wrapped(note.Text.ReplaceLineEndings(" "), 12.5, null, 2);
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(Press(words, note), W.Quiet(said), W.IconButton("x", "Delete this note", () => _store.Remove(note), 9));
        row.Margin = new Thickness(0, 5, 0, 5);
        return new Border { Child = row, BorderBrush = Ui.White(0.08), BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    private Button Press(UIElement words, Note note)
    {
        var press = W.Flat(words, () => Copy(note), "Copy " + DayText.Short(note.Text, 60));
        press.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        press.ToolTip = note.Text.Length > 45 ? DayText.Short(note.Text, 600) : "Click to copy";
        return press;
    }

    private void Copy(Note note)
    {
        if (_store.IsSample) return;
        var mine = _copied = (note.Id, Clip.Copy(note.Text));
        _changed();
        W.Later(1.5, () => { if (_copied == mine) { _copied = null; _changed(); } });
    }
}

internal sealed class QuickCaptureView : FeatureView<QuickCaptureStore>
{
    private readonly NoteLines _lines;
    private readonly TextBox _field;
    private readonly Border _top = new(), _body = new();
    private DockPanel? _root;
    private Room _rooted;
    private bool _tooLong;

    public QuickCaptureView(QuickCaptureStore store) : base(store)
    {
        _lines = new NoteLines(store, Queue);
        TextBox field = null!;
        field = _field = W.Field("Type a thought, press Enter", text => { Store.Add(text); field.Text = ""; });
        field.MaxLength = QuickCaptureStore.MostText;
        // A field of one line keeps only the first line of what's pasted, and says nothing about the rest.
        DataObject.AddPastingHandler(field, (_, e) =>
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is not string s) return;
            // Nor does it say anything when there's more than it takes.
            if (field.Text.Length - field.SelectionLength + s.Length > QuickCaptureStore.MostText) { e.CancelCommand(); _tooLong = true; Queue(); return; }
            if (s.Contains('\n')) e.DataObject = new DataObject(DataFormats.UnicodeText, s.Trim().ReplaceLineEndings(" "));
        });
        field.TextChanged += (_, _) => { if (_tooLong) { _tooLong = false; Queue(); } };
    }

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        if (_root == null || _rooted != room)
        {
            // Put together once for each shape, so the field stays where it is while someone types.
            foreach (var part in new FrameworkElement[] { _top, _field, _body }) (part.Parent as Panel)?.Children.Remove(part);
            _rooted = room;
            _field.Tag = room == Room.Small ? "New note" : "Type a thought, press Enter";
            _field.Margin = new Thickness(0, 6, 0, 0);
            _body.Margin = new Thickness(0, room == Room.Large ? 12 : 6, 0, 0);
            _root = room == Room.Small ? DayUi.Dock(_top, _field, _body) : DayUi.Dock(_top, null, DayUi.Dock(_field, null, _body));
        }
        var notes = Store.Notes;
        var rows = room switch
        {
            Room.Small => [.. notes.Take(1).Select(n => _lines.Newest(n))],
            Room.Medium => [.. notes.Take(3).Select(n => _lines.Make(n, 1))],
            _ => DayUi.Fitting(notes.Take(12).Select(n => _lines.Full(n)), 326, 326 - 16 - 6 - 26 - 12, 0),
        };
        var (more, problem) = (notes.Count - rows.Count, Store.Problem ?? (_tooLong ? "Too long for one note" : null));
        UIElement? end = Store.Deleted != null ? DayUi.InHeader(W.Chip("Undo", Store.Undo, "undo", tip: "Bring the deleted note back")) : more > 0 ? DayUi.Link(room == Room.Small ? $"+{more}" : $"+{more} more", () => DayUi.OpenOptions(Store), "See them all") : null;
        _top.Child = room == Room.Small ? W.HeaderNamed("Notes", problem == null ? Icons.Of("quickCapture") : "warning", end) : W.Header("quickCapture", problem != null ? Ui.Text(problem, 10.5, Ui.Alert) : null, end);
        if (problem != null) _top.ToolTip = problem; else _top.ClearValue(ToolTipProperty);
        var (title, detail) = Store.Loaded ? ("No notes yet", "Notes stay on this PC. Click one to copy it.") : Store.Problem == null ? ("Opening your notes", null) : ("Couldn't open your notes", "They're still on this PC. This tries again by itself.");
        _body.Child = rows.Count > 0 ? Listed(rows, room == Room.Medium ? 3 : 0) : room == Room.Medium ? W.Hint(detail ?? title) : DayUi.Ask(room, "edit", title, detail);
        return _root;
    }

    private static StackPanel Listed(List<FrameworkElement> rows, double gap) => W.Stack(gap, [.. rows]);
}

internal sealed class NoteList : FeatureView<QuickCaptureStore>
{
    private const int Most = 200;
    private readonly NoteLines _lines;
    private readonly ScrollViewer _scroll = new() { MaxHeight = 340, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    private readonly Border _top = new();
    private readonly UIElement _root;

    public NoteList(QuickCaptureStore store) : base(store)
    {
        _lines = new NoteLines(store, Queue);
        _root = O.Stack(_top, _scroll);
    }

    protected override UIElement Build()
    {
        var count = Store.Notes.Count;
        var title = Ui.Text(!Store.Loaded ? "Opening your notes" : count == 0 ? "No notes yet" : count > Most ? $"The newest {Most} of {count} notes" : count == 1 ? "1 note" : $"{count} notes", 13);
        title.VerticalAlignment = VerticalAlignment.Center;
        var top = W.Split(title, Store.Deleted != null ? W.Chip("Undo", Store.Undo, "undo", tip: "Bring the deleted note back") : null);
        top.Height = 18;
        _top.Child = Store.Problem == null ? top : W.Stack(6, top, O.Text(Store.Problem, 11.5, Ui.Alert));
        var rows = W.Stack(10, [.. Store.Notes.Take(Most).Select(n => _lines.Make(n, 3))]);
        rows.Margin = new Thickness(0, 0, 12, 0);
        // The same scroll view each time, so deleting one doesn't jump back to the top.
        _scroll.Content = rows;
        return _root;
    }
}

internal static class QuickCaptureOptions
{
    public static UIElement Make(QuickCaptureStore store) => O.Stack(new NoteList(store), O.Note("Click a note to copy it. Notes are saved on this PC only."));
}
