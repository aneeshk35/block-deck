using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Upkeep;

namespace GlassWidgets.Windows.Features.Upkeep;

internal sealed class KeepAwakeView(KeepAwakeStore store) : FeatureView<KeepAwakeStore>(store)
{
    /// <summary>So the time left counts down.</summary>
    protected override TimeSpan? Tick => Store.Reason == KeepAwakeStore.Why.Timed ? TimeSpan.FromSeconds(20) : Room == Room.Large ? TimeSpan.FromMinutes(1) : null;

    private bool Alert => Store.Reason is KeepAwakeStore.Why.LowBattery or KeepAwakeStore.Why.Failed;

    protected override UIElement? Build(Room room) => room switch { Room.Medium => Medium(), Room.Large => Large(), _ => null };

    // ---- Medium: how it is on the left, what it could be on the right

    private UIElement Medium()
    {
        var left = W.Frame(W.Header("agentKeepAwake"), Parts.Over(new Border(), Status(30)));
        var right = W.Stack(4, [.. KeepAwakeStore.Modes.Select(m => Option(m.Mode, null, 30))]);
        right.VerticalAlignment = VerticalAlignment.Center;
        return W.Columns(16, left, right);
    }

    /// <summary>"Awake", and why. With a timer, the time that's left.</summary>
    private FrameworkElement Status(double size)
    {
        var timed = Store.Reason == KeepAwakeStore.Why.Timed && Store.Until is { } u ? u - DateTime.UtcNow : (TimeSpan?)null;
        TextBlock head;
        if (timed is { } left)
        {
            var minutes = Math.Max(0, (int)Math.Ceiling(left.TotalMinutes));
            head = minutes >= 60 ? Parts.Big($"{minutes / 60}:{minutes % 60:00}", " h", size) : Parts.Big($"{minutes}", " min", size);
        }
        else head = Parts.Headline(Store.Headline, Store.Awake ? size : size * 0.66, 2, Alert ? Ui.Alert : null);
        return W.Stack(2, head, Ui.Text(timed != null ? "Awake " + char.ToLowerInvariant(Store.Detail[0]) + Store.Detail[1..] : Store.Detail, 12, Ui.Secondary));
    }

    private static string Title(KeepAwakeStore.Mode mode) => mode switch { KeepAwakeStore.Mode.Off => "Off", KeepAwakeStore.Mode.Agents => "While agents work", KeepAwakeStore.Mode.OneHour => "For 1 hour", _ => "For 2 hours" };

    private Button Option(KeepAwakeStore.Mode mode, string? detail, double height)
    {
        var on = Store.Chosen == mode;
        var title = Ui.Text(Title(mode), 12, on ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold);
        title.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(title, detail != null ? W.Quiet(detail) : null, on ? Icons.Make("check", 11) : null);
        var b = W.Flat(row, () => Store.Set(mode), KeepAwakeStore.Modes.First(m => m.Mode == mode).Help);
        (b.Height, b.Padding, b.HorizontalContentAlignment, b.Background) = (height, new Thickness(10, 0, 10, 0), HorizontalAlignment.Stretch, on ? Ui.Chip : Brushes.Transparent);
        b.ToolTip = KeepAwakeStore.Modes.First(m => m.Mode == mode).Help;
        return b;
    }

    // ---- Large: the choices explained, and who it's staying awake for

    private UIElement Large()
    {
        var icon = Icons.Make(Alert ? "warning" : Store.Awake ? "sun" : "moon", 44, Alert ? Ui.Alert : Store.Awake ? Ui.Primary : Ui.Secondary);
        icon.Margin = new Thickness(0, 0, 4, 0);
        var status = Status(34);
        status.VerticalAlignment = VerticalAlignment.Center;
        var hero = W.Split(status, icon);
        hero.Height = 62;
        var options = W.Stack(2, Option(KeepAwakeStore.Mode.Off, "Sleeps as usual", 28), Option(KeepAwakeStore.Mode.Agents, "Lets go when they finish", 28),
            Option(KeepAwakeStore.Mode.OneHour, Until(KeepAwakeStore.Mode.OneHour), 28), Option(KeepAwakeStore.Mode.TwoHours, Until(KeepAwakeStore.Mode.TwoHours), 28));
        // The words line up with everything else; only the chosen one's shape goes a little further out.
        options.Margin = new Thickness(-10, 0, -10, 0);
        UIElement rest;
        if (Store.Chosen == KeepAwakeStore.Mode.Agents && Store.Agents.Count > 0)
            rest = Parts.Fill(LargeRest, 2, [.. Store.Agents.Select(a => ("Agents", W.Row(a.Name, a.State == AgentState.Working ? a.Action ?? "Working" : a.State == AgentState.Waiting ? "Waits for you" : "Done for now",
                a.State == AgentState.Working ? Mark.Pulsing : Mark.Colored(a.State == AgentState.Waiting ? Ui.Alert : Ui.Tertiary), tip: a.Folder)))]);
        else
            rest = W.Stack(2, Parts.Section("Good to know"), Fact("computer", "Leave the lid open, or it sleeps anyway"), Fact("screen", "The screen can still turn off"), Fact("battery", "On battery it lets go below 15%"));
        return W.Frame(W.Header("agentKeepAwake"), W.Stack(12, hero, options, Parts.Rule(), rest));
    }

    private string Until(KeepAwakeStore.Mode mode) => $"Until {(Store.Chosen == mode && Store.Until is { } u ? u.ToLocalTime() : DateTime.Now + KeepAwakeStore.Length(mode)!.Value):t}";

    private const double LargeRest = Parts.LargeBody - 62 - 118 - 1 - 36;

    private static FrameworkElement Fact(string icon, string text) => W.Row(text, mark: Mark.Of(icon), strong: false);

    // ---- Small

    protected override UIElement Build()
    {
        var alert = Alert;
        var words = W.Stack(2, Ui.Text(Store.Headline, Store.Awake ? 22 : 15, alert ? Ui.Alert : Ui.Primary, FontWeights.SemiBold, Ui.Display), W.Quiet(Store.Detail));
        words.VerticalAlignment = VerticalAlignment.Center;

        var modes = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (mode, title, help) in KeepAwakeStore.Modes)
        {
            var on = Store.Chosen == mode;
            var b = W.Flat(Ui.Text(title, 10, on ? Ui.Ink : Ui.Secondary, FontWeights.SemiBold), () => Store.Set(mode), help);
            (b.Width, b.Height, b.ToolTip, b.Background) = (mode == KeepAwakeStore.Mode.Agents ? 45 : 28, 18, help, on ? Ui.White(0.9) : Brushes.Transparent);
            modes.Children.Add(b);
        }
        var bar = new Border { Child = modes, Background = Ui.Chip, CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Left };
        var body = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(bar, Dock.Bottom);
        body.Children.Add(bar);
        body.Children.Add(words);
        return W.Frame(W.Header("agentKeepAwake"), body);
    }

    public static UIElement Options(KeepAwakeStore store) => O.Stack(
        O.Text("Leave the lid open. Closing it puts most laptops to sleep, and this widget can't prevent that.", 12.5, Ui.Primary),
        O.Text("\"Agents\" keeps your PC awake while Claude Code or Codex is working, and lets go the moment they finish or wait for you. The screen can still turn off."),
        O.Text("On battery power it stops below 15%, so a long run can't drain your PC."),
        O.Note("Some newer laptops go to sleep on battery a few minutes after the screen turns off, whatever an app asks for. Plug yours in for long runs."));
}

internal sealed class McpHealthView(McpHealthStore store) : FeatureView<McpHealthStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(60);

    private static Mark MarkOf(McpHealthStore.Server s) => Mark.Colored(s.Problem ? Ui.Alert : s.State == McpHealthStore.ServerState.Connected ? Ui.Primary : Ui.Tertiary);

    protected override UIElement Build() => Shape(Room.Small);
    protected override UIElement? Build(Room room) => Shape(room);

    private UIElement Shape(Room room)
    {
        var header = W.Header("mcpHealth", Store.Servers != null && !Store.Checking ? W.IconButton("refresh", "Check again", Store.Check, 10) : null);
        if (Store.Installed == false) return W.Frame(header, Parts.Nothing(room, "plug", room == Room.Small ? "Needs Claude Code" : "Do your agent's tools work?", "Shows the ones that stopped working or need a sign-in.", "Get Claude Code", () => OpenIn.Url(CommandTool.Claude.Website)));
        if (Store.Servers is not { } servers)
        {
            if (Store.Checking) return W.Frame(header, Parts.Nothing(room, "plug", "Checking", "This can take a minute."));
            var failed = Store.Problem != null;
            return W.Frame(header, Parts.Nothing(room, failed ? "warning" : "plug", Store.Problem ?? "Not checked yet", "A check starts your tool servers for a moment to see if they connect.", failed ? "Try again" : "Check", Store.Check, failed));
        }
        if (servers.Count == 0) return W.Frame(header, Parts.Nothing(room, "plug", "No tools added", "Claude Code has no tool servers in this folder."));
        if (room == Room.Small) return W.Frame(header, Parts.Over(new Border(), Summary(servers, 44)), 4);
        if (room == Room.Medium)
        {
            var some = servers.Take(servers.Count > 6 ? 5 : 6).Select(s => Parts.Tall(Line(s, false), 20)).ToList();
            if (servers.Count > some.Count) some.Add(Parts.More($"+{servers.Count - some.Count} more", () => Parts.ShowOptions("mcpHealth")));
            var list = W.Stack(2, [.. some]);
            list.VerticalAlignment = VerticalAlignment.Center;
            return W.Columns(20, W.Frame(header, Parts.Over(new Border(), Summary(servers, 44)), 4), list);
        }
        var meter = W.MeterBar(servers.Count(s => s.State == McpHealthStore.ServerState.Connected) / (double)Math.Max(1, servers.Count(s => s.State != McpHealthStore.ServerState.Off)), 5);
        var place = Store.Folder ?? Store.Recents.FirstOrDefault();
        // Those with nothing to say about them go side by side.
        List<(string Section, FrameworkElement Row)> rows = [];
        List<int> held = [];
        foreach (var part in servers.GroupBy(s => s.Problem ? "Need a look" : s.State == McpHealthStore.ServerState.Connected ? "Connected" : "Not in use"))
            foreach (var pair in part.Chunk(part.First().Problem ? 1 : 2))
            {
                var s = pair[0];
                rows.Add((part.Key, s.Problem && s.Detail.Length > 0 ? Parts.Two(s.Name, s.Detail, MarkOf(s), tip: s.Id, trailing: W.Number(s.Word, 10.5, Ui.Alert))
                    : s.Problem ? Line(s, true) : Parts.Tall(W.Columns(20, Line(s, true), pair.Length > 1 ? Line(pair[1], true) : new Border()), 20)));
                held.Add(pair.Length);
            }
        // The number with its words, the meter, the line at the bottom, and the gaps between.
        var room2 = Parts.LargeBody - 46 - 5 - 24 - (place == null ? 0 : 24);
        return W.Frame(header, Parts.Over(W.Stack(12, Parts.Tall(Hero(servers), 46), meter, Parts.Fill(room2, 2, rows, n => Parts.More($"+{held.TakeLast(n).Sum()} more", () => Parts.ShowOptions("mcpHealth")))),
            place == null ? null : Parts.Tall(W.Split(W.Line(0, W.Quiet("Checked from")), Parts.FolderMenu(place, Store.Recents, Store.PickFolder)), 20)));
    }

    private static FrameworkElement Line(McpHealthStore.Server s, bool words) =>
        W.Row(s.Name, null, MarkOf(s), s.Word.Length > 0 ? s.Word : null, s.Problem, s.Problem || words, tip: s.Detail.Length == 0 ? s.Id : $"{s.Id}\n{s.Detail}");

    /// <summary>How many connect, what needs a look, and how long ago that was.</summary>
    private (TextBlock Number, TextBlock Words, TextBlock Age) Said(List<McpHealthStore.Server> servers, double size)
    {
        var g = Store.Glance(DateTime.UtcNow);
        var used = servers.Count(s => s.State != McpHealthStore.ServerState.Off);
        var say = Store.Checking ? "Checking" : servers.Count(s => s.Problem) == 1 ? g.Caption : g.Caption.Length > 0 ? char.ToUpperInvariant(g.Caption[0]) + g.Caption[1..] : "";
        var age = Store.Checked is { } c ? DateText.Short(c, DateTime.UtcNow) is var s && s == "now" ? "Just now" : s + " ago" : "";
        var words = Ui.Text(say, 12, g.Alert && !Store.Checking ? Ui.Alert : Ui.Primary, FontWeights.SemiBold);
        words.ToolTip = Store.Footer(DateTime.UtcNow);
        return (Parts.Big($"{servers.Count(x => x.State == McpHealthStore.ServerState.Connected)}", $" of {used}", size), words, W.Quiet(age));
    }

    private FrameworkElement Summary(List<McpHealthStore.Server> servers, double size)
    {
        var (number, words, age) = Said(servers, size);
        return W.Stack(2, number, words, age);
    }

    private FrameworkElement Hero(List<McpHealthStore.Server> servers)
    {
        var (number, words, age) = Said(servers, 42);
        words.HorizontalAlignment = age.HorizontalAlignment = HorizontalAlignment.Right;
        var right = W.Stack(1, words, age);
        right.VerticalAlignment = VerticalAlignment.Center;
        return W.Split(number, right);
    }

    public static UIElement Options(McpHealthStore store) => O.Stack(
        O.Text("A check asks Claude Code to connect to each tool server, which starts the ones that run on your PC for a moment."),
        O.Toggle("Check every 30 minutes while the widget is on screen", store.EveryHalfHour, store.SetEveryHalfHour),
        O.Setting("Check from", null, Parts.FolderMenu(store.Folder ?? store.Recents.FirstOrDefault(), store.Recents, store.PickFolder)),
        store.Folder != null ? O.Button("Use latest project", () => store.PickFolder(null)) : null,
        O.Note("Projects can have their own tools. \"Unchecked\" means Claude Code hasn't been opened in that folder yet."),
        store.Servers is { Count: > 0 } ? Parts.Divider() : null,
        store.Servers is { Count: > 0 } servers ? Parts.List(200, servers.Select(s => W.Row(s.Name, s.State == McpHealthStore.ServerState.Failed ? s.Detail : null, MarkOf(s), s.Word.Length > 0 ? s.Word : "connected", s.Problem, false, tip: s.Detail.Length > 0 ? s.Detail : null))) : null);
}

internal sealed class JanitorView(JanitorStore store) : FeatureView<JanitorStore>(store)
{
    /// <summary>Names exactly these processes, so another list is another question.</summary>
    private static string Key(IEnumerable<JanitorStore.Leftover> list) => string.Join(",", list.Select(l => $"{l.Id.Pid}:{l.Id.Start}"));

    protected override UIElement Build() => Shape(Room.Small);
    protected override UIElement? Build(Room room) => Shape(room);

    private UIElement Shape(Room room)
    {
        var header = W.Header("agentJanitor");
        if (!Store.Looked) return W.Frame(header, Parts.Nothing(room, "trash", "Looking"));
        if (Store.Leftovers.Count == 0) return W.Frame(header, Parts.Nothing(room, "check", "Nothing left over", "Closed agents haven't left anything running."));
        var all = Store.Leftovers;
        // Nothing is ended from here, because there's no room to name it.
        if (room == Room.Small) return Parts.Small(header, Count(40), new Border { Height = 3 }, Store.Cleaning ? W.Quiet("Cleaning up") : W.Chip("Review", () => Parts.ShowOptions("agentJanitor"), prominent: true, tip: "See what they are and end them"));
        if (room == Room.Medium)
        {
            var some = all.Take(all.Count > 5 ? 4 : 5).ToList();
            var list = W.Stack(2, [.. some.Select(l => Parts.Tall(W.Row(l.Name, value: l.Why ?? Format.Size(l.Memory), strong: l.Kept == null, tip: Tip(l)), 20))]);
            if (all.Count > some.Count) list.Children.Add(Parts.More($"+{all.Count - some.Count} more", () => Parts.ShowOptions("agentJanitor")));
            list.VerticalAlignment = VerticalAlignment.Center;
            return W.Columns(20, Parts.Small(header, Count(40), new Border { Height = 3 }, Act(some, all.Count)), list);
        }
        var now = DateTime.UtcNow;
        List<JanitorStore.Leftover> shown = [.. all.Take(all.Count > 6 ? 5 : 6)];
        var rows = shown.Select(l => ("", Parts.Two(l.Name, string.Join(" · ", new[] { l.Project, DateText.Short(l.Id.Started, now) is var age && age == "now" ? "just started" : "running " + age, l.Kept switch { JanitorStore.Kept.Service => "may be on purpose", JanitorStore.Kept.Busy => "busy", JanitorStore.Kept.Window => "has a window", _ => "" } }.Where(s => s.Length > 0)),
            tip: Tip(l), trailing: [W.Number(Format.Size(l.Memory), 11.5, Ui.Primary), new Border { Width = 46, Child = Store.Cleaning ? null : Right(Parts.Sure("janitor.one." + Key([l]), "End", () => Store.CleanUp([l]), tip: "Ends just this one")) }]))).ToList();
        var body = Parts.Fill(Parts.LargeBody - 46 - 25 - 35, 4, rows);
        if (all.Count > shown.Count) body.Children.Add(Parts.More($"+{all.Count - shown.Count} more", () => Parts.ShowOptions("agentJanitor")));
        var foot = W.Stack(10, Parts.Rule(), Parts.Tall(W.Split(Act(shown, all.Count), W.Quiet(Store.Note != null ? "" : "Leaves alone what may be on purpose")), 20));
        var hero = W.Split(Parts.Big($"{all.Count}", " left over", 42), Parts.Big(Format.Size(Store.Memory).Split(' ')[0], " " + Format.Size(Store.Memory).Split(' ')[1], 22));
        return W.Frame(header, Parts.Over(W.Stack(12, Parts.Tall(hero, 46), Parts.Rule(), body), foot));
    }

    private static Button Right(Button b) { b.HorizontalAlignment = HorizontalAlignment.Right; return b; }

    private static string Tip(JanitorStore.Leftover l) => $"{l.Name}{(l.Project.Length > 0 ? " in " + l.Project : "")}\n{l.Path}{(l.Kept == null ? "" : "\nMay be running on purpose, so Clean up leaves it alone")}";

    private FrameworkElement Count(double size) => W.Stack(1, Parts.Big($"{Store.Leftovers.Count}", size: size), W.Strong("left over"), W.Quiet("using " + Format.Size(Store.Memory)));

    /// <summary>Ends what's named on show and nothing else. The next ones move up for another look.</summary>
    private UIElement Act(List<JanitorStore.Leftover> shown, int all)
    {
        if (Store.Cleaning) return W.Quiet("Cleaning up");
        if (Store.Note is { } note) return Ui.Text(note, 11, Ui.Alert, FontWeights.SemiBold);
        var ends = shown.Where(l => l.Kept == null).ToList();
        return ends.Count == 0 ? W.Chip("Review", () => Parts.ShowOptions("agentJanitor"))
            : Parts.Sure("janitor." + Key(ends), "Clean up", () => Store.CleanUp(ends), ends.Count == all ? $"End {ends.Count}?" : $"End these {ends.Count}?");
    }

    public static UIElement Options(JanitorStore store) => O.Stack(
        O.Text("Dev servers, tool servers and hidden browsers that an agent started and left running after it closed. Only processes this widget saw under a Claude Code, Codex or Gemini session that has since quit are listed."),
        !store.Looked ? O.Note("Looking.") : store.Leftovers.Count == 0 ? O.Note("Nothing is left over right now.") : Parts.List(220, store.Leftovers.Select(l =>
            Parts.Entry(l.Name, string.Join(" · ", new[] { l.Project, l.Why ?? "", Format.Size(l.Memory), "running " + DateText.Short(l.Id.Started, DateTime.UtcNow) }.Where(s => s.Length > 0)), false, l.Path,
                store.Cleaning ? null : Parts.Sure("options.janitor." + Key([l]), "End", () => store.CleanUp([l]))))),
        O.Note("Clean up only ends what's named in the widget, and leaves databases, other services, anything busy and anything with a window alone. End those here one by one."),
        O.Note("Windows has no way to ask a program without a window to quit, so these are ended right away and can't save anything first. Leftovers from before this widget was turned on aren't listed."));
}

/// <summary>Shares from 0 to 1 over time as a filled line. Unlike a Spark it's measured against the whole, so a quiet PC looks quiet.</summary>
internal sealed class ShareLine : FrameworkElement
{
    public IReadOnlyList<double> Values { get; set; } = [];

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        // Clear, but the pointer finds it, for the tooltip.
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
        foreach (var at in new[] { 0.5, h / 2, h - 0.5 }) dc.DrawLine(new Pen(Ui.White(0.07), 1), new Point(0, at), new Point(w, at));
        if (Values.Count < 2) return;
        var points = Values.Select((v, i) => new Point(i * w / (Values.Count - 1), h - 1 - Math.Clamp(v, 0, 1) * (h - 2))).ToList();
        StreamGeometry Shape(bool fill)
        {
            var g = new StreamGeometry();
            using var s = g.Open();
            s.BeginFigure(points[0], fill, fill);
            s.PolyLineTo(points.Skip(1).ToList(), true, true);
            if (fill) s.PolyLineTo([new Point(w, h), new Point(0, h)], false, false);
            return g;
        }
        dc.DrawGeometry(Ui.White(0.14), null, Shape(true));
        dc.DrawGeometry(null, new Pen(Ui.White(0.9), 1.5) { LineJoin = PenLineJoin.Round }, Shape(false));
    }
}

internal sealed class ProcessKillerView(ProcessKillerStore store) : FeatureView<ProcessKillerStore>(store)
{
    /// <summary>The rows under the pointer. They keep their places, so a click lands on what was read.</summary>
    private List<string>? _frozen;

    protected override UIElement Build()
    {
        var header = W.Header("processKiller", W.Tabs([(false, "Processor"), (true, "Memory")], Store.ByMemory, m => { _frozen = null; Store.Show(m); }));
        if (!Store.Looked) return W.Frame(header, Parts.Nothing(Room.Medium, "bolt", "Measuring"));
        var list = List(Store.Note == null ? 5 : 4, 1, Line);
        if (Store.Note is not { } note) return W.Frame(header, list, 6);
        return W.Frame(header, W.Stack(5, list, Ui.Text(note, 10.5)), 6);
    }

    protected override UIElement? Build(Room room) => room switch { Room.Small => Small(), Room.Large => Large(), _ => null };

    private StackPanel List(int limit, double gap, Func<ProcessKillerStore.Row, UIElement> line)
    {
        if (!IsMouseOver) _frozen = null;
        var rows = (_frozen is { } f ? f.Select(id => Store.Rows.Find(r => r.Id == id)).OfType<ProcessKillerStore.Row>() : Store.Sorted).Take(limit).ToList();
        var list = W.Stack(gap, [.. rows.Select(line)]);
        list.Background = Brushes.Transparent;
        List<string> ids = [.. rows.Select(r => r.Id)];
        list.MouseEnter += (_, _) => _frozen = ids;
        // Not a redraw: that would replace the rows, which counts as leaving them again.
        list.MouseLeave += (_, _) => _frozen = null;
        return list;
    }

    // ---- Small: the one that uses the most

    private UIElement Small()
    {
        if (!Store.Looked) return W.Frame(W.Header("processKiller"), Parts.Nothing(Room.Small, "bolt", "Measuring"));
        var list = List(1, 0, r =>
        {
            var (number, unit) = Store.Value(r) is var v && v.Split(' ') is [var n, var u] ? (n, " " + u) : (v.TrimEnd('%'), "%");
            var said = Store.Note is { } note ? (FrameworkElement)W.Wrapped(note, 10.5, lines: 2) : W.Stack(2, W.Strong(r.Name), W.Quiet(Store.ByMemory ? "of memory" : "of one processor core"));
            var words = W.Stack(2, Parts.Big(number, unit, 40), said, new Border { Height = 2 }, Act(r));
            words.ToolTip = r.Path.Length > 0 ? $"{r.Name}\n{r.Path}" : r.Name;
            return words;
        });
        list.VerticalAlignment = VerticalAlignment.Bottom;
        return W.Frame(W.Header("processKiller"), list, 4);
    }

    // ---- Large: the whole PC over the last minutes, then twice as many rows

    private UIElement Large()
    {
        var header = W.Header("processKiller", W.Tabs([(false, "Processor"), (true, "Memory")], Store.ByMemory, m => { _frozen = null; Store.Show(m); }));
        if (!Store.Looked) return W.Frame(header, Parts.Nothing(Room.Large, "bolt", "Measuring"));
        FrameworkElement? hero = null;
        if (Store.Past.LastOrDefault() is { } last)
        {
            var size = Format.Size(last.Memory).Split(' ');
            var number = Store.ByMemory ? Parts.Big(size[0], " " + size[1], 36) : Parts.Big($"{Math.Round(last.Cpu * 100):0}", "%", 36);
            var words = W.Stack(0, number, W.Quiet(!Store.ByMemory ? "of all processor cores" : Store.TotalMemory > 0 ? $"of {Format.Size(Store.TotalMemory)} in use" : "in use"));
            var line = new ShareLine { Values = [.. Store.Past.Select(p => Store.ByMemory ? Store.TotalMemory > 0 ? (double)p.Memory / Store.TotalMemory : 0 : p.Cpu)], Height = 48, ToolTip = "The last few minutes" };
            hero = W.Columns(16, words, line);
            hero.Height = 56;
        }
        var list = List((hero == null ? 13 : 10) - (Store.Note == null ? 0 : 1), 2, Line);
        return W.Frame(header, W.Stack(hero == null ? 0 : 12, hero, W.Stack(5, list, Store.Note is { } note ? Ui.Text(note, 10.5) : null)), 8);
    }

    private static UIElement Act(ProcessKillerStore store, ProcessKillerStore.Row r)
    {
        if (r.CanQuit)
        {
            var app = r.Kind == ProcessKillerStore.Kind.App;
            var b = Parts.Sure($"killer.{r.Id}.{string.Join(",", r.Targets.Select(t => $"{t.Pid}:{t.Start}"))}", app ? "Quit" : "End", () => store.Quit(r), tip: app ? "Asks it to close, so it can still save" : "Ends it right away, without saving");
            return b;
        }
        else
        {
            var i = Icons.Make("lock", 9, Ui.Tertiary);
            i.HorizontalAlignment = HorizontalAlignment.Left;
            i.ToolTip = r.Kind == ProcessKillerStore.Kind.Rest ? "Task Manager can show what this is" : r.Id == "self" ? "Quit it from its icon next to the clock" : "Part of Windows, so it can't be quit here";
            return i;
        }
    }

    private FrameworkElement Act(ProcessKillerStore.Row r) => (FrameworkElement)Act(Store, r);

    private UIElement Line(ProcessKillerStore.Row r)
    {
        var act = Act(r);
        act.HorizontalAlignment = HorizontalAlignment.Right;
        return W.Row(r.Name, r.Detail, tip: r.Path.Length > 0 ? $"{r.Name}\n{r.Path}" : r.Name, trailing: [W.Number(Store.Value(r), 11.5, Ui.Primary), new Border { Child = act, Width = 48 }]);
    }

    public static UIElement Options(ProcessKillerStore store) => O.Stack(
        O.Text("100% is one full processor core, so a busy app can go above that. Task Manager counts all cores together, so its numbers are smaller."),
        O.Text("Quit asks an app to close, like clicking its X, so it can still ask you to save. A few apps then stay next to the clock. End is for programs without a window: it stops them right away, and they can't save anything first."),
        O.Text("Parts of Windows can't be quit here. What Windows, security tools and other users take is added up as \"Everything else\"."));
}
