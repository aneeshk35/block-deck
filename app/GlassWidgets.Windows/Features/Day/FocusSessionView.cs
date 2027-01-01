using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Day;
using Phase = GlassWidgets.Features.Day.FocusSessionStore.Phase;

namespace GlassWidgets.Windows.Features.Day;

internal sealed class FocusSessionView : FeatureView<FocusSessionStore>
{
    private readonly TextBox _field;
    private string _task;

    private (Room, FocusSessionStore.Choices, string?, string, int)? _ready;
    private UIElement? _setup;

    // Made once per state and shape, then only counted down.
    private (Phase, bool, string, Room)? _shown;
    private UIElement? _running;
    private RingGauge? _ring;
    private TextBlock? _time;

    public FocusSessionView(FocusSessionStore store) : base(store)
    {
        _task = store.Current.Task;
        _field = W.Field("Name your task", Store.Start, _task);
        _field.MaxLength = 200;
    }

    // "3 today" goes at midnight, which a minute's look notices.
    protected override TimeSpan? Tick => Store.IsSample ? null : Store.NextTick ?? (Store.Current.Phase == Phase.Idle ? TimeSpan.FromMinutes(1) : null);

    protected override UIElement Build() => Build(Room)!;
    protected override UIElement? Build(Room room) => Store.Current.Phase == Phase.Idle ? Setup(room) : Running(room);

    // ---- Before a session

    /// <summary>Made again only when something on it changed, so the field stays where it is while someone types.</summary>
    private UIElement Setup(Room room)
    {
        (_shown, _running) = (null, null);
        if (_task != Store.Current.Task) _field.Text = _task = Store.Current.Task;
        var now = (room, Store.Chosen, Store.CommandProblem, FocusSessionStore.DayKey(DateTime.UtcNow), Store.Today(DateTime.UtcNow));
        if (_setup != null && _ready == now) return _setup;
        _ready = now;
        return _setup = Start(room);
    }

    private UIElement Start(Room room)
    {
        var minutes = Store.Chosen.Minutes;
        void Begin() => Store.Start(_field.Text);
        var field = Keep("task", () => _field);
        if (room == Room.Small)
        {
            var number = W.Line(5, DayUi.Big($"{minutes}", 38), Ui.Text("min", 12, Ui.Secondary));
            return DayUi.Dock(W.Stack(8, Header(), field), W.Split(W.Chip("Start", Begin, "play", true), Problem()), W.Split(number, Steps()));
        }
        var dial = Dial(room == Room.Medium ? 132 : 150, "play", "Start", Begin);
        (_time!.Text, _ring!.Value, _ring.Color) = (DayCountdown.Text(minutes * 60), 1, Ui.White(0.3));
        var side = W.Stack(14, field, W.Split(Lengths(), Steps()));
        if (room == Room.Medium) return Beside(DayUi.Dock(Header(), null, Middle(side)), dial, 132);
        var chosen = Store.Chosen;
        side.Children.Add(Spaced(W.Quiet(chosen.TakesBreak ? $"Then a {FocusSessionStore.BreakAfter(minutes * 60) / 60:0} minute break" : "No break afterwards"), 14));
        return DayUi.Dock(W.Stack(14, Header(), Beside(dial, Middle(side), 150)), null, Week());
    }

    private FrameworkElement Header()
    {
        var today = Store.Today(DateTime.UtcNow);
        return W.HeaderNamed("Focus", Icons.Of("focusSession"), today > 0 ? W.Quiet($"{today} today") : null, Room == Room.Small ? null : Problem());
    }

    private FrameworkElement? Problem()
    {
        if (Store.CommandProblem == null) return null;
        var icon = Icons.Make("warning", 11, Ui.Alert);
        icon.ToolTip = $"Your command for the {Store.CommandProblem} didn't run";
        return icon;
    }

    private StackPanel Lengths()
    {
        var c = Store.Chosen;
        Button Length(int minutes, bool chosen, string? tip = null) => W.Chip($"{minutes}", () => Store.Choose(Store.Chosen with { Minutes = minutes }), prominent: chosen, tip: tip ?? $"{minutes} minutes");
        return W.Line(5, Length(25, c.Minutes == 25), Length(50, c.Minutes == 50), Length(c.Custom, c.Minutes is not (25 or 50), "Your own length. Change it with the buttons beside it."));
    }

    /// <summary>Five minutes less or more than what's chosen. Anything but the two usual lengths becomes your own one.</summary>
    private StackPanel Steps()
    {
        void Step(int by)
        {
            var now = Store.Chosen;
            var next = Math.Clamp(by > 0 ? (now.Minutes / 5 + 1) * 5 : ((now.Minutes + 4) / 5 - 1) * 5, 5, 180);
            Store.Choose(next is 25 or 50 ? now with { Minutes = next } : now with { Minutes = next, Custom = next });
        }
        return W.Line(2, W.IconButton("minus", "Five minutes less", () => Step(-5)), W.IconButton("plus", "Five minutes more", () => Step(5)));
    }

    // ---- During one

    private UIElement Running(Room room)
    {
        var s = Store.Current;
        (_task, _setup) = (s.Task, null);
        if (_field.Text != s.Task) _field.Text = s.Task;
        if (_running == null || _shown != (s.Phase, s.Paused, s.Task, room)) { _shown = (s.Phase, s.Paused, s.Task, room); _running = Make(s, room); }
        var left = s.SecondsLeft(DateTime.UtcNow);
        _time!.Text = DayCountdown.Text(left);
        _ring!.Value = s.Span > 0 ? left / s.Span : 0;
        _ring.InvalidateVisual();
        return _running;
    }

    private UIElement Make(FocusSessionStore.Session s, Room room)
    {
        var (icon, tip) = s.Paused ? ("play", "Resume") : ("pause", "Pause");
        var title = s.Phase == Phase.Rest ? "Break" : s.Task.Length == 0 ? "Focus" : s.Task;
        var stop = s.Phase == Phase.Rest ? "Skip the break" : "End this session";
        if (room == Room.Small)
        {
            var label = Ui.Text(title, 12, s.Paused ? Ui.Secondary : Ui.Primary, FontWeights.SemiBold);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var all = W.Stack(6, Dial(108, icon, tip, Store.PauseOrResume), label);
            all.VerticalAlignment = VerticalAlignment.Center;
            var end = W.IconButton("x", stop, Store.Stop, 9);
            (end.HorizontalAlignment, end.VerticalAlignment, end.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, -5, -5, 0));
            return new Grid { Children = { all, end } };
        }
        var large = room == Room.Large;
        var name = W.Wrapped(title, large ? 17 : 15, null, large ? 3 : 2);
        name.FontWeight = FontWeights.SemiBold;
        name.ToolTip = title;
        var then = s.Phase == Phase.Focus && s.BreakLength > 0 ? $"Then a {s.BreakLength / 60:0} minute break" : null;
        var when = W.Stack(2, Ui.Text(s.Paused ? "Paused" : $"Until {DayClock.Full(s.End!.Value)}", 12, Ui.Secondary), then == null ? null : Ui.Text(then, 12, Ui.Secondary));
        var buttons = W.Line(6, W.Chip(tip, Store.PauseOrResume, icon, s.Paused), W.Chip(s.Phase == Phase.Rest ? "Skip" : "End", Store.Stop, tip: stop));
        var words = W.Stack(5, name, when);
        if (!large) return Beside(DayUi.Dock(Header(), buttons, Middle(words)), Dial(132, icon, tip, Store.PauseOrResume), 132);
        words.Children.Add(Spaced(buttons, 16));
        return DayUi.Dock(W.Stack(14, Header(), Beside(Dial(150, icon, tip, Store.PauseOrResume), Middle(words), 150)), null, Week());
    }

    // ---- Parts

    /// <summary>The ring with the time and a button in it.</summary>
    private Grid Dial(double size, string icon, string tip, Action press)
    {
        _ring = W.Ring(0, size, size > 120 ? 6 : 5);
        _time = DayUi.Big("", size * 0.25);
        var fit = DayUi.Shrink(_time, HorizontalAlignment.Center);
        fit.MaxWidth = size * 0.74;
        var inside = W.Stack(size * 0.04, fit, DayUi.Round(icon, tip, press, Math.Round(size * 0.23)));
        inside.VerticalAlignment = VerticalAlignment.Center;
        inside.Margin = new Thickness(0, size * 0.08, 0, 0);
        return new Grid { Width = size, Height = size, Children = { _ring, inside } };
    }

    /// <summary>The last seven days as bars, today's lit.</summary>
    private UIElement Week()
    {
        var week = Store.Week(DateTime.UtcNow);
        var (most, total) = (Math.Max(week.Max(d => d.Count), 1), week.Sum(d => d.Count));
        const double tall = 54;
        var bars = W.Columns(12, [.. week.Select((d, i) =>
        {
            var today = i == week.Count - 1;
            var bar = new Border { Height = d.Count == 0 ? 3 : Math.Max(8, tall * d.Count / most), Background = Ui.White(today ? 0.92 : d.Count == 0 ? 0.14 : 0.34), CornerRadius = new CornerRadius(d.Count == 0 ? 1.5 : 4) };
            var number = W.Number(d.Count > 0 ? $"{d.Count}" : "", 10.5, today ? Ui.Primary : Ui.Secondary);
            var day = Ui.Text(d.Day.ToString("ddd", DayClock.Gregorian()), 10, today ? Ui.Primary : Ui.Tertiary, FontWeights.Medium);
            number.HorizontalAlignment = day.HorizontalAlignment = HorizontalAlignment.Center;
            var all = W.Stack(3, number, bar, day);
            all.VerticalAlignment = VerticalAlignment.Bottom;
            return (UIElement)all;
        })]);
        return DayUi.Dock(W.Stack(0, DayUi.Hair(13), DayUi.Section("Last 7 days", W.Number($"{total} {(total == 1 ? "session" : "sessions")}", 11))), bars, new Grid());
    }

    private static FrameworkElement Middle(FrameworkElement e) { e.VerticalAlignment = VerticalAlignment.Center; return e; }
    private static FrameworkElement Spaced(FrameworkElement e, double above) { e.Margin = new Thickness(0, above, 0, 0); return e; }

    /// <summary>Two parts with a wide gap. `fixedWidth` is the dial's, whichever side it's on.</summary>
    private static Grid Beside(FrameworkElement left, FrameworkElement right, double fixedWidth)
    {
        var g = new Grid { ColumnDefinitions = { new() { Width = left.Width > 0 ? new GridLength(fixedWidth) : new GridLength(1, GridUnitType.Star) }, new() { Width = new GridLength(22) }, new() { Width = left.Width > 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(fixedWidth) } } };
        Grid.SetColumn(right, 2);
        g.Children.Add(left);
        g.Children.Add(right);
        return g;
    }
}

internal static class FocusSessionOptions
{
    public static UIElement Make(FocusSessionStore store)
    {
        var c = store.Chosen;
        void Length(int by)
        {
            var now = store.Chosen;
            var next = Math.Clamp(now.Custom + by, 1, 180);
            store.Choose(now with { Custom = next, Minutes = now.Minutes == now.Custom ? next : now.Minutes });
        }
        TextBox Command(string name, string text, Func<FocusSessionStore.Choices, string, FocusSessionStore.Choices> set)
        {
            var f = O.Field("PowerShell command", text);
            System.Windows.Automation.AutomationProperties.SetName(f, name);
            // Kept once it's finished, not letter by letter: half a command could be a different one.
            f.LostKeyboardFocus += (_, _) => store.Choose(set(store.Chosen, f.Text.Trim()));
            f.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) store.Choose(set(store.Chosen, f.Text.Trim())); };
            f.Unloaded += (_, _) => { if (f.Text.Trim() != text) store.Choose(set(store.Chosen, f.Text.Trim())); };
            return f;
        }
        return O.Stack(
            O.Setting("Your own length", $"{c.Custom} minutes", W.Line(6, O.Button("−", () => Length(-1)), O.Button("+", () => Length(1)))),
            O.Toggle("Break afterwards", c.TakesBreak, on => store.Choose(store.Chosen with { TakesBreak = on }), "5 minutes, 10 after a long session, 2 after a short one"),
            O.Toggle("Ring at the end", c.Sound, on => store.Choose(store.Chosen with { Sound = on }), "Beside the notification, and also while Do not disturb hides it"),
            DayUi.Divider(),
            W.Stack(6, O.Text("Run a command at the start"), Command("Command at the start", c.OnStart, (o, t) => o with { OnStart = t })),
            W.Stack(6, O.Text("Run a command at the end"), Command("Command at the end", c.OnEnd, (o, t) => o with { OnEnd = t })),
            store.CommandProblem != null ? O.Text($"Your command for the {store.CommandProblem} didn't run. Try it in a terminal.", 11.5, Ui.Alert) : null,
            O.Note("Windows doesn't let apps turn on Do not disturb. You can do that yourself:"),
            O.Link("Open notification settings", () => OpenIn.Settings("notifications")));
    }
}
