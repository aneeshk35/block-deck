using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Day;
using Item = GlassWidgets.Features.Day.MultiTimerStore.Item;

namespace GlassWidgets.Windows.Features.Day;

/// <summary>One timer: a small ring, its name, what's left and two buttons. Made once and then only counted down.</summary>
internal sealed class TimerLine
{
    private readonly Item _item;
    private readonly RingGauge? _ring;
    private readonly TextBlock _time;
    public FrameworkElement Element { get; }

    /// <summary>`tall` has room for a second line, with how long it is and when it ends.</summary>
    public TimerLine(MultiTimerStore store, Item item, DateTime now, bool tall = false)
    {
        _item = item;
        var done = item.Finished != null;
        var size = tall ? 26 : 14;
        FrameworkElement mark;
        if (done) mark = Icons.Make("bell", tall ? 16 : 11, Ui.Alert);
        else { mark = _ring = W.Ring(0, size, tall ? 3.5 : 2.5); _ring.Opacity = item.End == null ? 0.5 : 1; }
        mark.Width = size;
        mark.Margin = new Thickness(0, 0, tall ? 12 : 8, 0);
        FrameworkElement name = Ui.Text(item.Title, tall ? 13 : 12, done || item.End != null ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold);
        if (tall)
        {
            var length = item.Name.Length == 0 ? null : TimerText.Describe((int)item.Length);
            var when = done ? null : item.End is { } end ? $"ends {DayClock.Full(end)}" : "paused";
            var detail = string.Join(", ", new[] { length, when }.OfType<string>());
            name = W.Stack(0, name, detail.Length == 0 ? null : W.Quiet(char.ToUpperInvariant(detail[0]) + detail[1..]));
        }
        name.VerticalAlignment = VerticalAlignment.Center;
        var left = new DockPanel { Children = { mark, name } };
        var color = done ? Ui.Alert : item.End == null ? Ui.Tertiary : Ui.Primary;
        _time = tall && !done ? Ui.Text("", 19, color, FontWeights.Normal, Ui.Display) : W.Number("", 12.5, color);
        var row = W.Split(left, _time, Buttons(store, item));
        row.Height = tall ? 36 : 20;
        Element = row;
        Show(now);
    }

    /// <summary>Pause, go on or start again, and delete.</summary>
    public static StackPanel Buttons(MultiTimerStore store, Item item)
    {
        var done = item.Finished != null;
        var main = done ? W.IconButton("refresh", $"Start {item.Title} again", () => store.Restart(item.Id), 9.5)
            : W.IconButton(item.End == null ? "play" : "pause", $"{(item.End == null ? "Resume" : "Pause")} {item.Title}", () => store.PauseOrResume(item.Id), 9.5);
        return W.Line(2, main, W.IconButton("x", $"{(done ? "Clear" : "Delete")} {item.Title}", () => store.Remove(item.Id), 9));
    }

    public void Show(DateTime now)
    {
        var left = _item.SecondsLeft(now);
        _time.Text = _item.Finished != null ? MultiTimerStore.DoneText(_item, now) : DayCountdown.Text(left);
        if (_ring == null) return;
        _ring.Value = _item.Length > 0 ? left / _item.Length : 0;
        _ring.InvalidateVisual();
    }
}

/// <summary>Timers that count down by themselves, as often as they need to.</summary>
internal sealed class TimerList(MultiTimerStore store, int most, int mostTall = 0) : FeatureView<MultiTimerStore>(store)
{
    private List<Item> _items = [];
    private List<TimerLine> _lines = [];
    private StackPanel? _panel;

    // Every second while one runs, and every minute for "Done 5m ago".
    protected override TimeSpan? Tick => Store.Still != null ? null : Store.NextTick ?? (_items.Any(i => i.Finished != null) ? TimeSpan.FromMinutes(1) : null);

    protected override UIElement Build()
    {
        var now = Store.Still ?? DateTime.UtcNow;
        var items = MultiTimerStore.Shown(Store.Items, most);
        if (_panel != null && items.SequenceEqual(_items)) { foreach (var l in _lines) l.Show(now); return _panel; }
        _items = items;
        // A few get a second line each; more than that only fit with one.
        var tall = items.Count <= mostTall;
        _lines = [.. items.Select(i => new TimerLine(Store, i, now, tall))];
        return _panel = W.Stack(tall ? 3 : mostTall > 0 ? 2 : 0, [.. _lines.Select(l => l.Element)]);
    }
}

internal sealed class MultiTimerView : FeatureView<MultiTimerStore>
{
    /// <summary>How many have room, and how many of those with two lines each.</summary>
    private const int WideRows = 4, LargeRows = 10, LargeTall = 5;
    private readonly TextBox _field;
    private readonly Border _top = new();
    private UIElement? _root;
    private (Room, bool)? _rooted;
    private string? _problem;
    /// <summary>In the small shape: the page for a new timer instead of the next one to end.</summary>
    private bool _adding;

    public MultiTimerView(MultiTimerStore store) : base(store)
    {
        _field = W.Field("tea 4m, 10:30, 1h 20m deploy", text =>
        {
            if (text.Trim().Length == 0) return;
            switch (Store.Add(text))
            {
                case MultiTimerStore.Added.Yes: _field!.Text = ""; _adding = false; Queue(); break;
                case MultiTimerStore.Added.Full: Say("Remove a timer first"); break;
                default: Say("Add a time, like 4m"); break;
            }
        });
        _field.TextChanged += (_, _) => { if (_problem != null) Say(null); };
    }

    private void Say(string? problem) { _problem = problem; Queue(); }

    // The lists of the bigger shapes count by themselves.
    protected override TimeSpan? Tick => Room != Room.Small || Store.Still != null || _adding ? null : Store.NextTick ?? (Store.Items.Any(i => i.Finished != null) ? TimeSpan.FromMinutes(1) : null);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var field = _field;
        field.Tag = room == Room.Small ? "tea 4m" : "tea 4m, 10:30, 1h 20m deploy";
        var some = Store.Items.Count > 0;
        if (room == Room.Small && some && !_adding) { _rooted = null; return Next(Store.Items[0]); }

        var rows = room == Room.Medium ? WideRows : LargeRows;
        var more = Store.Items.Count - rows;
        if (room != Room.Small) _top.Child = W.HeaderNamed("Timers", Icons.Of("multiTimer"), _problem != null ? Ui.Text(_problem, 10.5, Ui.Alert) : more > 0 ? DayUi.Link($"+{more} more", () => DayUi.OpenOptions(Store), "See them all") : null);
        else _top.Child = W.HeaderNamed(_problem ?? "Timers", Icons.Of("multiTimer"), some ? DayUi.InHeader(W.IconButton("x", "Back to the next timer", () => { _adding = false; Queue(); }, 9)) : null);
        // Put together once, so the field stays where it is while someone types and after a timer was added.
        if (_root != null && _rooted == (room, some)) return _root;
        _rooted = (room, some);
        foreach (var part in new FrameworkElement[] { _top, _field }) (part.Parent as Panel)?.Children.Remove(part);
        return _root = Compose(room, _top, field, some, rows);
    }

    private UIElement Compose(Room room, FrameworkElement header, TextBox field, bool some, int rows)
    {
        if (room == Room.Small) return Add(header, field);
        if (room == Room.Medium)
        {
            if (some) return DayUi.Dock(header, field, List(rows, 0, 5));
            var start = W.Stack(8, Ui.Text("Start one now, or type your own", 12, Ui.Secondary), Quick());
            start.VerticalAlignment = VerticalAlignment.Center;
            return DayUi.Dock(header, field, start);
        }
        var quick = Quick();
        quick.Margin = new Thickness(0, 0, 0, 8);
        if (some) return DayUi.Dock(header, W.Stack(0, DayUi.Hair(10), quick, field), List(rows, LargeTall, 10));
        quick.HorizontalAlignment = HorizontalAlignment.Center;
        return DayUi.Dock(header, W.Stack(0, quick, field), DayUi.Ask(room, "stopwatch", "No timers", "Start one now, or type a name and a time. It rings when it's done."));
    }

    private TimerList List(int rows, int tall, double above)
    {
        var list = Keep("list" + rows, () => new TimerList(Store, rows, tall) { VerticalAlignment = VerticalAlignment.Top });
        list.Margin = new Thickness(0, above, 0, 0);
        return list;
    }

    /// <summary>A timer that starts with one click.</summary>
    private Button Start(string time) => W.Chip(time, () => { Store.Add(time); _adding = false; Queue(); }, tip: $"Start a timer for {time}");
    private StackPanel Quick() => W.Line(6, [.. new[] { "5m", "10m", "15m", "25m", "45m", "1h" }.Select(Start)]);

    /// <summary>Small: the one that ends next, or the one that just did.</summary>
    private UIElement Next(Item item)
    {
        var now = Store.Still ?? DateTime.UtcNow;
        var (done, left, more) = (item.Finished != null, item.SecondsLeft(now), Store.Items.Count - 1);
        var header = W.HeaderNamed("Timers", Icons.Of("multiTimer"), DayUi.InHeader(W.IconButton("plus", "Start another timer", () => { _adding = true; Queue(); }, 10)));
        var name = Ui.Text(item.Title, 13, item.End == null && !done ? Ui.Secondary : Ui.Primary, FontWeights.SemiBold);
        var time = DayUi.Shrink(DayUi.Big(done ? "Done" : DayCountdown.Text(left), 42, done ? Ui.Alert : item.End == null ? Ui.Secondary : Ui.Primary));
        var bar = W.MeterBar(done || item.Length <= 0 ? 0 : left / item.Length, 4, done ? Ui.Alert : null);
        var note = done && MultiTimerStore.DoneText(item, now) is { Length: > 4 } ago ? ago[5..] : item.End == null && !done ? "Paused" : more > 0 ? $"+{more} more" : $"Ends {DayClock.Full(item.End ?? now)}";
        var foot = W.Split(W.Quiet(note), TimerLine.Buttons(Store, item));
        ((FrameworkElement)foot.Children[^1]).VerticalAlignment = VerticalAlignment.Center;
        foot.Height = 18;
        var middle = W.Stack(0, name, time);
        middle.VerticalAlignment = VerticalAlignment.Center;
        return DayUi.Dock(header, W.Stack(6, bar, foot), middle);
    }

    /// <summary>Small: a new timer.</summary>
    private UIElement Add(FrameworkElement header, TextBox field)
    {
        UIElement Pair(string a, string b)
        {
            var g = W.Columns(6, Start(a), Start(b));
            foreach (Button c in g.Children) (c.HorizontalAlignment, c.Height) = (HorizontalAlignment.Stretch, 24);
            return g;
        }
        var chips = W.Stack(6, Pair("5m", "10m"), Pair("25m", "1h"));
        chips.VerticalAlignment = VerticalAlignment.Center;
        return DayUi.Dock(header, field, chips);
    }
}

internal static class MultiTimerOptions
{
    public static UIElement Make(MultiTimerStore store) => O.Stack(
        store.Items.Count > 0 ? DayUi.Scroll(new TimerList(store, MultiTimerStore.Most), 190) : null,
        store.Items.Count > 0 ? DayUi.Divider() : null,
        O.Toggle("Ring when a timer ends", store.Sound, store.SetSound, "Beside the notification, and also while Do not disturb hides it"),
        O.Note("Type a name and a length in any order: tea 4m, 90s, 1h20, 10:30. A number by itself is minutes."),
        O.Note("Timers keep time while your PC sleeps, but can only ring once it's awake."));
}
