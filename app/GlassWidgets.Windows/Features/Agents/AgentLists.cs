using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Agents;

namespace GlassWidgets.Windows.Features.Agents;

/// <summary>How many prompts are being worked on, and where.</summary>
internal sealed class AIMonitorView(AIMonitorStore store) : AgentView<AIMonitorStore>(store)
{
    protected override TimeSpan? Tick => Room == Room.Large ? TimeSpan.FromSeconds(30) : null;

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var header = W.Header("aiMonitor");
        if (NotYet(room, "robot") is { } wait) return Shapes.Frame(room, header, wait);
        if (!Store.Shown.Any()) return Shapes.Frame(room, header, Shapes.Nothing(room, "robot", "Nothing to count", "Choose Claude Code or Codex in this widget's options."));
        return Shapes.Frame(room, header, room switch { Room.Small => Small(), Room.Medium => Overview(true), _ => Large() });
    }

    private static string Prompts(int n) => n == 1 ? "prompt running" : "prompts running";

    private UIElement Small()
    {
        var (n, waiting) = (Store.Running, Store.WaitingForYou);
        var idle = Store.Shown.Sum(t => Store.Of(t).Idle);
        var second = waiting > 0 ? Ui.Text(waiting == 1 ? "1 needs you" : $"{waiting} need you", 11, Ui.Alert, FontWeights.SemiBold) : Ui.Text(n == 1 && Mine().FirstOrDefault(s => s.State == AgentState.Working) is { } one ? one.Name : idle > 0 ? $"{idle} idle" : n > 0 ? "None waiting" : "None open", 11, Ui.Secondary);
        var all = Shapes.AtBottom(2, Shapes.Figure($"{n}", 54), W.Strong(Prompts(n)), second);
        return Mine().FirstOrDefault(s => s.State == AgentState.Waiting) is { } target ? Press(all, () => Go(target), $"Go to {target.Name}") : all;
    }

    private IEnumerable<AgentSession> Mine() => Store.Sessions.Where(s => Store.Shows(s.Tool));

    /// <summary>The count beside each tool, with where it's busy when there's room for it.</summary>
    private Grid Overview(bool places)
    {
        var n = Store.Running;
        var count = W.Stack(2, Shapes.Figure($"{n}", 46), W.Quiet(Prompts(n)));
        count.VerticalAlignment = VerticalAlignment.Center;
        var rows = W.Stack(places ? 12 : 6, [.. Store.Shown.Select(t => Row(t, places))]);
        rows.VerticalAlignment = VerticalAlignment.Center;
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        body.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(rows, 1);
        body.Children.Add(count);
        body.Children.Add(rows);
        return body;
    }

    private FrameworkElement Row(AgentTool tool, bool places)
    {
        var s = Store.Of(tool);
        var where = W.Quiet(s.Where ?? "");
        where.Margin = new Thickness(14, 0, 0, 0);
        var row = W.Stack(1, W.Row(AgentSession.TitleOf(tool), mark: s.Working > 0 ? Mark.Pulsing : Mark.Colored(s.Waiting > 0 ? Ui.Alert : Ui.Tertiary), value: s.Words, alert: s.Waiting > 0), s.Where == null || !places ? null : where);
        // The one that needs the person, or else the one that's busiest.
        if ((Store.Sessions.FirstOrDefault(a => a.Tool == tool && a.State == AgentState.Waiting) ?? Store.Sessions.FirstOrDefault(a => a.Tool == tool)) is not { } target) return row;
        return Press(row, () => Go(target), $"Go to {target.Name}");
    }

    /// <summary>The count on top, then every session: a few with all there is to say, many in one line each.</summary>
    private DockPanel Large()
    {
        const double top = 64, room = Shapes.Tall - top - 29;
        var now = DateTime.UtcNow;
        var all = Mine().ToList();
        var hero = Overview(false);
        hero.Height = top;
        UIElement list;
        if (all.Count == 0) list = Shapes.Nothing(Room.Large, "moon", "No sessions open", "Start Claude Code or Codex and it shows up here.");
        else if (all.Count <= 2) list = W.Stack(14, Spotlight(all[0], now, all.Count == 1 ? room : 86), all.Count == 1 ? null : Shapes.Rule(), all.Count == 1 ? null : Spotlight(all[1], now, 86));
        else if (all.Count == 3) list = W.Stack(14, [.. all.Select(s => Full(s, now))]);
        else if (all.Count <= Shapes.Fit(room, 34, 8)) list = W.Stack(8, [.. all.Select(s => Session(s, now, false))]);
        else
        {
            var fits = Shapes.Fit(room, 20, 3);
            list = W.Stack(3, [.. all.Take(all.Count > fits ? fits - 1 : fits).Select(s => Session(s, now, true)), all.Count > fits ? More(all.Count - fits + 1) : null]);
        }
        return W.Frame(W.Stack(14, hero, Shapes.Rule()), list, 14);
    }

    /// <summary>A session with how full its context is.</summary>
    private Button Full(AgentSession s, DateTime now)
    {
        var text = Shapes.Pair(s.Name, Doing(s), Light(s), Standing(s, now), ModelOf(s), s.State == AgentState.Waiting);
        if (s.ContextTokens is not > 0) return Press(text, () => Go(s), $"Go to {s.Name}");
        var size = AgentWindow.Size(s);
        var bar = W.MeterBar((double)s.ContextTokens.Value / size, 3);
        bar.Margin = new Thickness(13, 0, 0, 0);
        bar.ToolTip = $"{Format.Compact(s.ContextTokens.Value)} of {Format.Compact(size)} tokens of context used";
        return Press(W.Stack(6, text, bar), () => Go(s), $"Go to {s.Name}");
    }
}

/// <summary>Sessions and downloads in one short list.</summary>
internal sealed class TasksView(TasksStore store) : AgentView<TasksStore>(store)
{
    protected override TimeSpan? Tick => Room == Room.Large ? TimeSpan.FromSeconds(30) : null;

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        if (Store.Sessions.Count + Store.Downloads.Count > 0) return room switch { Room.Small => Small(), Room.Medium => Medium(), _ => Large() };
        return Shapes.Frame(room, W.Header("tasks"), (Store.Failed ? NotYet(room, "checklist") : null)
            ?? (Store.FolderOpens == false ? Shapes.Nothing(room, "warning", "Couldn't open your Downloads folder", Store.Loaded ? "No Claude Code or Codex session is open." : null)
            : !Store.Loaded || Store.FolderOpens == null ? Shapes.Nothing(room, "checklist", "Looking for tasks")
            : Shapes.Nothing(room, "check", "Nothing running", room == Room.Small ? "Downloads and agents show up here." : "Downloads in your Downloads folder and Claude Code or Codex sessions show up here.")));
    }

    private UIElement Small()
    {
        var (agents, downloads, waiting) = (Store.Working.Count(), Store.Downloads.Count(d => d.Running), Store.Sessions.Count(s => s.State == AgentState.Waiting));
        static FrameworkElement? Line(string icon, int n, string one, string many, bool alert = false)
        {
            if (n == 0) return null;
            var i = Icons.Make(icon, 11, alert ? Ui.Alert : Ui.Secondary);
            i.Width = 14;
            return W.Line(6, i, Ui.Text(AgentWords.Count(n, one, many), 11, alert ? Ui.Alert : Ui.Secondary));
        }
        var lines = new[] { Line("robot", agents, "agent", "agents"), Line("download", downloads, "download", "downloads"), Line("robot", waiting, "needs you", "need you", true) }.OfType<FrameworkElement>().ToList();
        if (lines.Count == 0) lines.Add(W.Quiet(Store.Sessions.Count > 0 ? AgentWords.Count(Store.Sessions.Count, "agent is idle", "agents are idle") : "All downloads are done"));
        return Shapes.Frame(Room.Small, W.Header("tasks"), Shapes.AtBottom(3, [Shapes.Figure($"{agents + downloads}", lines.Count > 2 ? 34 : 46), W.Strong("running now"), .. lines]));
    }

    private Button? Clear() => Store.Downloads.Any(d => !d.Running) ? W.Flat(W.Quiet("Clear"), Store.ClearFinished, "Clear finished downloads") : null;

    private DockPanel Medium()
    {
        var (sessions, downloads) = (Store.Sessions, Store.Downloads);
        if (sessions.Count == 1 && downloads.Count == 0 && Store.FolderOpens != false) return Shapes.Frame(Room.Medium, W.Header("tasks"), Spotlight(sessions[0], DateTime.UtcNow, 86));
        // Room for a line that says so when the folder doesn't open.
        var room = Store.FolderOpens == false ? 3 : 4;
        var first = sessions.Take(downloads.Count == 0 ? room : Math.Max(2, room - downloads.Count)).ToList();
        var second = downloads.Take(room - first.Count).ToList();
        var header = W.Header("tasks", More(sessions.Count - first.Count + downloads.Count - second.Count), Clear());
        var rows = first.Select(s => Row(s)).Concat(second.Select(d => Row(d, false))).ToList<UIElement?>();
        if (Store.FolderOpens == false) rows.Add(W.Quiet("Couldn't open your Downloads folder"));
        return Shapes.Frame(Room.Medium, header, W.Stack(7, [.. rows]));
    }

    /// <summary>Agents and downloads each under their own name.</summary>
    private DockPanel Large()
    {
        var (sessions, downloads, now) = (Store.Sessions, Store.Downloads, DateTime.UtcNow);
        var parts = (sessions.Count > 0 ? 1 : 0) + (downloads.Count > 0 || Store.FolderOpens == false ? 1 : 0);
        var room = Shapes.Tall - parts * 24 - (parts - 1) * 14 - (Store.FolderOpens == false ? 20 : 0);
        var total = sessions.Count + downloads.Count;
        var roomy = total <= Shapes.Fit(room, 34, 8);
        // Two lines for each agent still, when that leaves one for each download.
        var slim = !roomy && sessions.Count * 39 + downloads.Count * 24 > room + 9;
        var fits = slim ? Shapes.Fit(room, 20, 4) : total;
        // A third for downloads when both are long.
        var first = sessions.Take(Math.Max(fits - downloads.Count, fits - fits / 3)).ToList();
        var second = downloads.Take(fits - first.Count).ToList();
        var gap = roomy ? Shapes.Gap(room, 34, total, 8, 12) : slim ? Shapes.Gap(room, 20, fits, 4, 10) : 5;
        // One or two agents get what the downloads leave.
        var free = room - downloads.Count * 42;
        var each = sessions.Count switch { 1 => free, 2 => (free - 29) / 2, _ => 0 };
        var agents = sessions.Count == 0 ? null : W.Stack(8, Shapes.Section("Agents", More(sessions.Count - first.Count)), each < 86 ? W.Stack(gap, [.. first.Select(s => Session(s, now, slim))])
            : W.Stack(14, Spotlight(sessions[0], now, each), sessions.Count == 1 ? null : Shapes.Rule(), sessions.Count == 1 ? null : Spotlight(sessions[1], now, each)));
        var files = parts == (agents == null ? 0 : 1) ? null : W.Stack(8, Shapes.Section("Downloads", More(downloads.Count - second.Count), Clear()),
            second.Count == 0 ? null : W.Stack(gap, [.. second.Select(d => Row(d, roomy))]), Store.FolderOpens == false ? W.Quiet("Couldn't open your Downloads folder") : null);
        return Shapes.Frame(Room.Large, W.Header("tasks"), W.Stack(14, agents, files));
    }

    private FrameworkElement Row(AgentSession s)
    {
        var words = s.State switch { AgentState.Working => s.Helpers > 0 ? $"working · {AgentWords.Count(s.Helpers, "helper", "helpers")}" : "working", AgentState.Waiting => "needs you", _ => "idle" };
        return W.Row(s.Name, mark: new("robot", s.State == AgentState.Idle ? null : Ui.Primary), value: words, alert: s.State == AgentState.Waiting, onClick: () => Go(s), tip: "Go to this session");
    }

    private FrameworkElement Row(Download d, bool tall)
    {
        void Show()
        {
            if (Store.IsSample) return;
            var folder = Native.DownloadsFolder();
            if (d.Running || !OpenIn.Explorer(System.IO.Path.Combine(folder, d.Name))) OpenIn.Folder(folder);
        }
        var tip = d.Running ? "Open your Downloads folder" : "Show it in File Explorer";
        var took = Format.Duration(((d.Done ?? d.Grew) - d.Started).TotalSeconds);
        if (!tall)
        {
            var words = d.Done != null ? $"done · {took}" : d.Size > 0 ? $"{Format.Size(d.Size)} so far" : "starting";
            return W.Row(d.Name, mark: new(d.Running ? "download" : "check", d.Running ? Ui.Primary : null), value: words, tip: tip, onClick: Show);
        }
        var seconds = (d.Grew - d.Started).TotalSeconds;
        var speed = d.Running && seconds > 5 && d.Size > 0 ? $"about {Format.Size(d.Size / seconds)}/s" : null;
        return Press(Shapes.Pair(d.Name, d.Size > 0 ? Format.Size(d.Size) + (d.Running ? " so far" : "") : "Starting", new(Dot: d.Running ? Ui.Primary : Ui.Tertiary), d.Running ? took : "done", speed ?? (d.Running ? null : $"took {took}")), Show, tip);
    }
}

/// <summary>Finished work, until it's been looked at.</summary>
internal sealed class DoneNeedsReviewView(DoneNeedsReviewStore store) : AgentView<DoneNeedsReviewStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var items = Store.Items;
        if (items.Count == 0) return Shapes.Frame(room, W.Header("doneNeedsReview"), NotYet(room, "eye") ?? CaughtUp(room));
        if (room == Room.Small) return Shapes.Frame(room, W.Header("doneNeedsReview"), Small(items));
        var all = items.Count > 1 ? W.Chip("All seen", Store.SeenAll) : null;
        if (all != null) all.Height = 16;
        if (items.Count == 1) return Shapes.Frame(room, W.Header("doneNeedsReview"), Alone(items[0], room));
        if (room == Room.Medium) return Shapes.Frame(room, W.Header("doneNeedsReview", More(items.Count - 3), all), W.Stack(8, [.. items.Take(3).Select(i => Row(i, false))]));
        var roomy = items.Count <= 4;
        var fits = roomy ? items.Count : Shapes.Fit(Shapes.Tall, 30, 8);
        var list = W.Stack(roomy ? 16 : 8, [.. items.Take(fits).Select(i => Row(i, roomy))]);
        var left = Shapes.Tall - (roomy ? items.Count * 50 + (items.Count - 1) * 16 : Shapes.Tall);
        return Shapes.Frame(room, W.Header("doneNeedsReview", More(items.Count - fits), all), AtWork(left - 24) is { } busy ? Shapes.Above(list, busy) : list);
    }

    private FrameworkElement CaughtUp(Room room)
    {
        var n = Store.Working.Count();
        var words = Shapes.Nothing(room, "check", "All caught up", n > 0 ? $"{AgentWords.Count(n, "agent is", "agents are")} still working." : "When an agent finishes, it waits here until you've looked.");
        return room == Room.Large && AtWork(130) is { } busy ? Shapes.Above(words, busy) : words;
    }

    /// <summary>The agents that will be done next, as many as fit. Null when none do.</summary>
    private StackPanel? AtWork(double height)
    {
        var (working, now) = (Store.Working.ToList(), DateTime.UtcNow);
        var fits = Math.Min(working.Count, Shapes.Fit(height - 41, 20, 4));
        return fits == 0 ? null : W.Stack(12, Shapes.Rule(), W.Stack(8, Shapes.Section("Still working", More(working.Count - fits)), W.Stack(4, [.. working.Take(fits).Select(s => Session(s, now, true))])));
    }

    private Button Small(IReadOnlyList<DoneNeedsReviewStore.Item> items)
    {
        var first = items[0];
        return Press(Shapes.AtBottom(2, Shapes.Figure($"{items.Count}", 54), W.Strong(items.Count == 1 ? first.Failure == null ? "finished" : "stopped" : "to look at"),
            W.Split(Ui.Text(Store.NameOf(first), 11, Ui.Secondary), W.Number(DateText.Short(first.At)))), () => Open(first), $"Open {Store.NameOf(first)}");
    }

    private void Open(DoneNeedsReviewStore.Item item)
    {
        if (Store.SessionOf(item) is { } s) Go(s); else if (!Store.IsSample) OpenIn.Folder(item.Folder);
        Store.Seen(item);
    }

    private string WordsOf(DoneNeedsReviewStore.Item item) => item.FailureWords ?? Store.SessionOf(item)?.LastMessage ?? "Finished";

    /// <summary>The only one: what it said in full, and what to do with it.</summary>
    private FrameworkElement Alone(DoneNeedsReviewStore.Item item, Room room)
    {
        var large = room == Room.Large;
        var head = W.Split(Ui.Text(Store.NameOf(item), large ? 17 : 13, null, FontWeights.SemiBold), W.Number(DateText.Short(item.At) is "now" ? "just now" : DateText.Short(item.At) + " ago", 11));
        var said = W.Wrapped(WordsOf(item), large ? 13 : 12, item.Failure == null ? Ui.Secondary : Ui.Alert, large ? 5 : 2);
        var text = Press(W.Stack(large ? 8 : 4, head, said), () => Open(item), "Open it");
        text.VerticalAlignment = VerticalAlignment.Top;
        var buttons = W.Line(6, W.Chip("Open", () => Open(item), prominent: true), W.Chip("Mark as seen", () => Store.Seen(item)));
        if (!large) return Shapes.Above(text, buttons);
        var s = Store.SessionOf(item);
        var facts = s == null ? null : Shapes.Facts((s.TurnStarted is { } t ? AgentWords.Elapsed(item.At - t) : "–", "it took", false), (Format.Compact(s.TurnOutput), "tokens written", false), (ModelOf(s), "model", false));
        var all = W.Stack(18, text, facts, buttons);
        return AtWork(Shapes.Tall - 200) is { } busy ? Shapes.Above(all, busy) : all;
    }

    private DockPanel Row(DoneNeedsReviewStore.Item item, bool roomy)
    {
        var words = WordsOf(item);
        var time = W.Number(DateText.Short(item.At));
        var said = roomy ? W.Wrapped(words, 11, Ui.Secondary, 2) : W.Quiet(words);
        if (item.Failure != null) said.Foreground = Ui.Alert;
        var text = W.Stack(roomy ? 3 : 0, W.Split(roomy ? Ui.Text(Store.NameOf(item), 13, null, FontWeights.SemiBold) : W.Strong(Store.NameOf(item)), time), said);
        if (roomy) text.Height = 50;
        var open = Press(text, () => Open(item), "Open it");
        var row = W.Split(open, W.IconButton("check", "Mark as seen", () => Store.Seen(item), 12));
        row.Height = roomy ? 50 : 30;
        return row;
    }
}

/// <summary>Which step each agent is on.</summary>
internal sealed class AgentPlanView(AgentPlanStore store) : AgentView<AgentPlanStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(15);

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var rows = Store.Rows;
        if (rows.Count == 0)
        {
            var n = Store.Sessions.Count;
            return Shapes.Frame(room, W.Header("agentPlan"), NotYet(room, "list") ?? Shapes.Nothing(room, "moon", "No agents working",
                n > 0 ? $"{AgentWords.Count(n, "session is", "sessions are")} open and idle." : room == Room.Small ? "Start one and its steps show up here." : "Start Claude Code or Codex and its steps show up here."));
        }
        var now = DateTime.UtcNow;
        if (room == Room.Small) return Shapes.Frame(room, W.Header("agentPlan", rows.Count > 1 ? W.Quiet($"+{rows.Count - 1}") : null), Small(rows, now));
        if (room == Room.Medium && rows.Count == 1) return Shapes.Frame(room, W.Header("agentPlan"), Open(Plan(rows[0], 3, now), rows[0]));
        if (room == Room.Medium) return Shapes.Frame(room, W.Header("agentPlan", More(rows.Count - 4)), W.Stack(rows.Count switch { > 3 => 6, 3 => 16, _ => 12 }, [.. rows.Take(4).Select(r => Open(rows.Count > 2 ? Slim(r, now) : Roomy(r, now), r))]));
        if (rows.Count <= 4) return Shapes.Frame(room, W.Header("agentPlan"), Plans(rows, now));
        var (few, fits) = (rows.Count == 5, Shapes.Fit(Shapes.Tall, 22, 11));
        return Shapes.Frame(room, W.Header("agentPlan", More(few ? 0 : rows.Count - fits)), W.Stack(few ? 15 : 11, [.. rows.Take(few ? 5 : fits).Select(r => Open(few ? Roomy(r, now) : Slim(r, now), r))]));
    }

    private Button Open(UIElement content, AgentPlanStore.Row r) => Press(content, () => Go(r.Session), "Go to this session");

    /// <summary>The first one with a plan: how far it is and with what.</summary>
    private Button Small(List<AgentPlanStore.Row> rows, DateTime now)
    {
        var r = rows.Find(r => r.Session.Steps.Count > 0) ?? rows[0];
        var figure = r.Session.Steps.Count > 0 ? Shapes.Figure($"{r.Position}", 44, $"/{r.Session.Steps.Count}") : Shapes.Figure(r.Started is { } s ? AgentWords.Elapsed(now - s).Split(' ')[0] : "–", 40);
        var bar = Segments(r);
        var all = Shapes.AtBottom(2, figure, W.Strong(r.Session.Name), Ui.Text(r.Now, 11, Ui.Secondary));
        if (bar != null) { bar.Margin = new Thickness(0, 7, 0, 1); all.Children.Add(bar); }
        return Open(all, r);
    }

    /// <summary>Up to four agents with their steps written out, as many of them as fit.</summary>
    private FrameworkElement Plans(List<AgentPlanStore.Row> rows, DateTime now)
    {
        const double step = 20;
        var alone = rows.Count == 1;
        // Everyone gets a line, and what's left goes around until it's used up.
        var left = (int)((Shapes.Tall - rows.Count * 33 - (rows.Count - 1) * 16 - (alone ? 104 : 0)) / step) - rows.Count;
        var lines = rows.Select(_ => 1).ToArray();
        for (var more = true; more && left > 0;)
        {
            more = false;
            for (var i = 0; i < rows.Count && left > 0; i++) if (lines[i] < rows[i].Session.Steps.Count) { lines[i]++; left--; more = true; }
        }
        var all = W.Stack(16, [.. rows.Select((r, i) => Open(Plan(r, lines[i], now, alone ? Math.Clamp((Shapes.Tall - 33 - 120) / lines[i], step, 32) : step), r))]);
        if (!alone) return all;
        var s = rows[0].Session;
        var facts = Shapes.Facts((rows[0].Started is { } t ? AgentWords.Elapsed(now - t) : "–", "on this turn", false), (Format.Compact(s.TurnOutput), "tokens written", false), (ModelOf(s), "model", false));
        return Shapes.Above(all, W.Stack(14, Shapes.Rule(), facts, s.ContextTokens is > 0 and var used ? Context(s, used) : null));
    }

    private static StackPanel Plan(AgentPlanStore.Row r, int lines, DateTime now, double step = 20)
    {
        var name = W.Row(r.Session.Name, mark: Mark.Pulsing, trailing: Figures(r, now));
        name.Height = 18;
        var steps = r.Session.Steps;
        if (steps.Count == 0)
        {
            var doing = Ui.Text(r.Now, 11.5, Ui.Secondary);
            doing.Margin = new Thickness(14, 0, 0, 0);
            return W.Stack(4, name, doing);
        }
        var list = Steps(r.Session, lines, step);
        list.Margin = new Thickness(14, 0, 0, 0);
        return W.Stack(6, name, Segments(r), list);
    }

    private static UIElement?[] Figures(AgentPlanStore.Row r, DateTime now) =>
        [r.Started is { } s ? W.Number(AgentWords.Elapsed(now - s)) : null, r.Session.Steps.Count > 0 ? W.Number($"{r.Position}/{r.Session.Steps.Count}", 10.5, Ui.Primary) : null];

    private static StackPanel Roomy(AgentPlanStore.Row r, DateTime now)
    {
        var doing = W.Quiet(r.Now);
        doing.Margin = new Thickness(14, 0, 0, 0);
        var name = W.Row(r.Session.Name, mark: Mark.Pulsing, trailing: Figures(r, now));
        name.Height = 17;
        return W.Stack(4, name, doing, Segments(r));
    }

    private static StackPanel Slim(AgentPlanStore.Row r, DateTime now)
    {
        var name = W.Row(AgentWords.Cut(r.Session.Name, 20), r.Now, Mark.Pulsing, trailing: Figures(r, now));
        name.Height = 16;
        return W.Stack(3, name, Segments(r));
    }

    /// <summary>One piece per step; long plans become a plain bar.</summary>
    private static FrameworkElement? Segments(AgentPlanStore.Row r)
    {
        var steps = r.Session.Steps;
        if (steps.Count == 0) return null;
        FrameworkElement bar = steps.Count > 16 ? W.MeterBar((double)r.Done / steps.Count, 3)
            : W.Columns(3, [.. steps.Select(s => new Border { Height = 3, CornerRadius = new CornerRadius(1.5), Background = s.State switch { AgentStepState.Done => Ui.White(0.88), AgentStepState.Doing => Ui.White(0.45), _ => Ui.Track } })]);
        bar.Margin = new Thickness(14, 0, 0, 0);
        return bar;
    }
}
