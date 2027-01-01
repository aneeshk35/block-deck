using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Accounts;
using GlassWidgets.Features.Agents;

namespace GlassWidgets.Windows.Features.Agents;

/// <summary>How full each session is.</summary>
internal sealed class ContextGaugeView(ContextGaugeStore store) : AgentView<ContextGaugeStore>(store)
{
    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var rows = Store.Rows;
        Button? copy = null;
        if (room != Room.Small && rows.Exists(r => r.Session.Tool == AgentTool.Claude))
        {
            // Kept, so "Copied" isn't lost to a redraw.
            copy = Keep("copy", () => W.Copy("Copy /compact", () => "/compact"));
            copy.Height = 16;
        }
        var header = W.Header("contextGauge", copy);
        if (rows.Count == 0)
            return Shapes.Frame(room, header, NotYet(room, "gauge") ?? (Store.Sessions.Count == 0 ? Shapes.Nothing(room, "gauge", "No sessions open", room == Room.Small ? "Open one to see how full it is." : "Each open Claude Code or Codex session shows how full it is.")
                : Shapes.Nothing(room, "gauge", "Nothing to measure yet", "The open sessions haven't logged how full they are.")));
        return Shapes.Frame(room, header, room switch { Room.Small => Small(rows[0]), Room.Medium => Medium(rows), _ => Large(rows) });
    }

    private Button Ring(ContextGaugeStore.Row top, double size, double line, double words, bool tokens = true)
    {
        var ring = Press(Shapes.Ring(top.Fraction, size, line, Shapes.Inside(Shapes.Figure(Format.Percent(top.Fraction), words), tokens ? Format.Compact(top.Used) : null), top.Full), () => Go(top.Session), $"Go to {top.Session.Name}");
        ring.VerticalAlignment = VerticalAlignment.Center;
        return ring;
    }

    private StackPanel Small(ContextGaugeStore.Row top)
    {
        var name = Ui.Text(top.Session.Name, 11, Ui.Secondary);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        var all = W.Stack(7, Ring(top, 82, 7, 21), name);
        all.VerticalAlignment = VerticalAlignment.Bottom;
        return all;
    }

    private DockPanel Medium(List<ContextGaugeStore.Row> rows)
    {
        if (rows.Count == 1) return Hero(rows[0], 94);
        var lines = rows.Take(rows.Count > 4 ? 3 : 4).Select(r => Line(r, false)).ToList<UIElement?>();
        if (rows.Count > 4) lines.Add(More(rows.Count - 3));
        var list = W.Stack(rows.Count > 3 ? 5 : 9, [.. lines]);
        list.VerticalAlignment = VerticalAlignment.Center;
        list.Margin = new Thickness(16, 0, 0, 0);
        var body = new DockPanel();
        body.Children.Add(Ring(rows[0], 94, 7, 20));
        body.Children.Add(list);
        return body;
    }

    /// <summary>The fullest one written out, then the others.</summary>
    private FrameworkElement Large(List<ContextGaugeStore.Row> rows)
    {
        var top = rows[0];
        var left = Format.Compact(Math.Max(0, top.Limit - top.Used));
        if (rows.Count == 1)
        {
            var name = Ui.Text(top.Session.Name, 15, null, FontWeights.SemiBold);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            var middle = W.Stack(14, Ring(top, 156, 11, 40, false), name);
            middle.VerticalAlignment = VerticalAlignment.Center;
            return Shapes.Above(middle, Shapes.FactsInMiddle((Format.Compact(top.Used), "tokens used", top.Full), (left, "left", false), (top.LimitWords, "in all", false)));
        }
        if (rows.Count == 2) return W.Stack(20, Hero(top, 124), Shapes.Rule(), Hero(rows[1], 124));
        var hero = Hero(top, 106);
        const double room = Shapes.Tall - 106 - 29;
        var others = rows.Skip(1).ToList();
        var tall = others.Count <= Shapes.Fit(room, 42, 10);
        var fits = tall ? others.Count : Shapes.Fit(room, 22, 7);
        var cut = others.Count > fits ? fits - 1 : fits;
        return W.Stack(14, hero, Shapes.Rule(), W.Stack(tall ? Shapes.Gap(room, 42, cut, 10) : Shapes.Gap(room, 22, others.Count > cut ? cut + 1 : cut, 7, 20), [.. others.Take(cut).Select(r => Line(r, tall)), More(others.Count - cut)]));
    }

    /// <summary>The ring with its session's name and numbers beside it.</summary>
    private DockPanel Hero(ContextGaugeStore.Row top, double size)
    {
        var about = W.Stack(2, Ui.Text(top.Session.Name, size > 100 ? 15 : 13, null, FontWeights.SemiBold), W.Quiet(ModelOf(top.Session)),
            Shapes.Fact("Used", $"{Format.Compact(top.Used)} of {top.LimitWords}", top.Full), Shapes.Fact("Left", Format.Compact(Math.Max(0, top.Limit - top.Used))));
        ((FrameworkElement)about.Children[2]).Margin = new Thickness(0, 7, 0, 0);
        about.VerticalAlignment = VerticalAlignment.Center;
        about.Margin = new Thickness(18, 0, 0, 0);
        return new DockPanel { Height = size, Children = { Ring(top, size, size > 100 ? 8 : 7, size > 100 ? 25 : 22, false), about } };
    }

    private Button Line(ContextGaugeStore.Row r, bool tall)
    {
        var words = W.Split(tall ? W.Strong(r.Session.Name) : W.Body(r.Session.Name), W.Number(tall ? Format.Percent(r.Fraction) : $"{Format.Percent(r.Fraction)} of {r.LimitWords}", tall ? 12 : 10.5, r.Full ? Ui.Alert : tall ? Ui.Primary : null));
        words.Height = 16;
        var bar = W.MeterBar(r.Fraction, tall ? 4 : 3, r.Full ? Ui.Alert : null);
        return Press(tall ? W.Stack(4, words, W.Stack(6, W.Split(W.Quiet($"{Format.Compact(r.Used)} of {r.LimitWords}"), W.Quiet(ModelOf(r.Session))), bar)) : W.Stack(3, words, bar), () => Go(r.Session), "Go to this session");
    }
}

/// <summary>Counts down to when the prompt cache goes cold.</summary>
internal sealed class CacheCountdownView(CacheCountdownStore store) : AgentView<CacheCountdownStore>(store)
{
    protected override TimeSpan? Tick => CacheCountdownStore.Ticks(Store.At(DateTime.UtcNow)) ?? TimeSpan.FromSeconds(30);

    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room)
    {
        var header = W.Header("cacheCountdown");
        var now = DateTime.UtcNow;
        var p = Store.At(now);
        if (p is CacheCountdownStore.Phase.None || Store.Session is not { } s)
            return Shapes.Frame(room, header, NotYet(room, "stopwatch") ?? Shapes.Nothing(room, "stopwatch", "No Claude session", room == Room.Small ? "Open one to see its cache" : "Open Claude Code to see how long its next message stays fast and cheap."));
        return Shapes.Frame(room, header, room switch { Room.Small => Press(Small(p), () => Go(s), Tip(p)), Room.Medium => Press(Both(s, p, now, 94), () => Go(s), Tip(p)), _ => Large(s, p, now) });
    }

    private static string Tip(CacheCountdownStore.Phase p) => p switch
    {
        CacheCountdownStore.Phase.Compacted c => $"Compacting {c.Name} ended its old cache.",
        CacheCountdownStore.Phase.Cold => "The next message reads the whole conversation again, so it's slower and uses more.",
        CacheCountdownStore.Phase.Warm w => $"Send a message before this runs out and the conversation is read from the {(w.Life > TimeSpan.FromMinutes(10) ? "one-hour" : "five-minute")} cache.",
        _ => "Go to this session",
    };

    private static FrameworkElement Small(CacheCountdownStore.Phase p)
    {
        switch (p)
        {
            case CacheCountdownStore.Phase.Warm w:
                var name = Ui.Text(w.Name, 11, Ui.Secondary);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                var all = W.Stack(7, Ring(p, 82, 7, 23), name);
                all.VerticalAlignment = VerticalAlignment.Bottom;
                return all;
            case CacheCountdownStore.Phase.Cold c: return Shapes.Nothing(Room.Small, "snow", "Cache is cold", c.Since < TimeSpan.FromDays(1) ? $"{c.Name}, {AgentWords.Elapsed(c.Since)} ago" : c.Name);
            case CacheCountdownStore.Phase.Compacted: return Shapes.Nothing(Room.Small, "stopwatch", "Compacted", "New cache with your next message");
            default: return Shapes.Nothing(Room.Small, "stopwatch", "No cache yet", ((CacheCountdownStore.Phase.Unknown)p).Name);
        }
    }

    private static Grid Ring(CacheCountdownStore.Phase p, double size, double line, double words)
    {
        if (p is not CacheCountdownStore.Phase.Warm w) return Shapes.Ring(0, size, line, Icons.Make(p is CacheCountdownStore.Phase.Cold ? "snow" : "stopwatch", Math.Round(size * 0.3), Ui.Secondary));
        var (value, unit) = CacheCountdownStore.Clock(w.Left);
        return Shapes.Ring(w.Left / w.Life, size, line, Shapes.Inside(Shapes.Figure(value, words, color: w.Low ? Ui.Alert : null), unit), w.Low);
    }

    /// <summary>The ring, and beside it what it means for this session.</summary>
    private static DockPanel Both(AgentSession s, CacheCountdownStore.Phase p, DateTime now, double size)
    {
        var cached = s.ContextTokens is > 0 and var t ? Format.Compact(t) : null;
        var facts = new List<UIElement?>();
        string state;
        switch (p)
        {
            case CacheCountdownStore.Phase.Warm w:
                state = w.Low ? "Cache runs out soon" : "Cache is warm";
                facts.Add(Shapes.Fact("Goes cold at", Usage.Time(now + w.Left, now), w.Low));
                break;
            case CacheCountdownStore.Phase.Cold c:
                state = "Cache is cold";
                facts.Add(Shapes.Fact("Went cold", AgentWords.Elapsed(c.Since) + " ago"));
                break;
            case CacheCountdownStore.Phase.Compacted: state = "Compacted, new cache with your next message"; break;
            default: state = "No cache yet"; break;
        }
        if (cached != null) facts.Add(Shapes.Fact(p is CacheCountdownStore.Phase.Warm ? "Kept ready" : "To read again", cached + " tokens"));
        var about = W.Stack(0, Ui.Text(s.Name, size > 100 ? 15 : 13, null, FontWeights.SemiBold), W.Wrapped(state, 11, Ui.Secondary, 2), facts.Count == 0 ? null : W.Stack(0, [.. facts]));
        if (facts.Count > 0) ((FrameworkElement)about.Children[2]).Margin = new Thickness(0, 7, 0, 0);
        about.VerticalAlignment = VerticalAlignment.Center;
        about.Margin = new Thickness(18, 0, 0, 0);
        var all = new DockPanel { Height = size };
        all.Children.Add(Ring(p, size, size > 100 ? 8 : 7, size > 100 ? 30 : 25));
        all.Children.Add(about);
        return all;
    }

    /// <summary>The session used last, then the others that are open.</summary>
    private FrameworkElement Large(AgentSession s, CacheCountdownStore.Phase p, DateTime now)
    {
        var others = Store.Others(now);
        var note = W.Wrapped(p is CacheCountdownStore.Phase.Warm ? "A message sent before the time is up is quicker and uses less of your limit." : "The next message reads the whole conversation again, so it's slower and uses more.", 11, Ui.Secondary, 2);
        if (others.Count == 0)
        {
            var middle = W.Stack(12, Ring(p, 144, 10, 42), Ui.Text(s.Name, 15, null, FontWeights.SemiBold));
            foreach (FrameworkElement c in middle.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            middle.VerticalAlignment = VerticalAlignment.Center;
            note.TextAlignment = TextAlignment.Center;
            var when = p switch { CacheCountdownStore.Phase.Warm w => (Usage.Time(now + w.Left, now), "goes cold", w.Low), CacheCountdownStore.Phase.Cold c => (AgentWords.Elapsed(c.Since), "since it went cold", false), _ => ("–", "no cache", false) };
            var facts = Shapes.FactsInMiddle(when, (s.ContextTokens is > 0 and var t ? Format.Compact(t) : "–", "tokens", false), (ModelOf(s), "model", false));
            return Press(Shapes.Above(middle, W.Stack(14, note, facts)), () => Go(s), Tip(p));
        }
        if (others.Count == 1)
        {
            var (o, its) = others[0];
            return Shapes.Above(W.Stack(14, Press(Both(s, p, now, 106), () => Go(s), Tip(p)), Shapes.Rule(), Press(Both(o, its, now, 106), () => Go(o), Tip(its))), note);
        }
        const double room = Shapes.Tall - 106 - 29 - 24;
        var fits = Shapes.Fit(room, 24, 7);
        var cut = Math.Min(others.Count, fits);
        var tall = others.Count <= 3;
        var list = W.Stack(8, Shapes.Section("Other sessions", More(others.Count - cut)), W.Stack(tall ? 14 : Shapes.Gap(room, 24, fits, 7, 10), [.. others.Take(cut).Select(o => Line(o.Session, o.Phase))]));
        note.MaxHeight = others.Count < 3 ? note.LineHeight * 2 : note.LineHeight;
        if (others.Count == 3) note.Text = p is CacheCountdownStore.Phase.Warm ? "Write before it runs out to save time and usage." : "The next message takes longer and uses more.";
        var all = W.Stack(14, Press(Both(s, p, now, 106), () => Go(s), Tip(p)), Shapes.Rule(), list);
        return tall ? Shapes.Above(all, note) : all;
    }

    private Button Line(AgentSession s, CacheCountdownStore.Phase p)
    {
        var (words, left, low) = p switch
        {
            CacheCountdownStore.Phase.Warm w => (CacheCountdownStore.Clock(w.Left) is var (v, u) && u != null ? $"{v} {u} left" : $"{v} left", w.Left / w.Life, w.Low),
            CacheCountdownStore.Phase.Cold c => ($"cold for {AgentWords.Elapsed(c.Since)}", 0, false),
            CacheCountdownStore.Phase.Compacted => ("compacted", 0, false),
            _ => ("no cache yet", 0.0, false),
        };
        var line = W.Split(W.Body(s.Name), W.Number(words, 10.5, low ? Ui.Alert : null));
        line.Height = 16;
        return Press(W.Stack(5, line, W.MeterBar(left, 3, low ? Ui.Alert : null)), () => Go(s), Tip(p));
    }
}

/// <summary>Agents that look out of hand, or that none does.</summary>
internal sealed class RunawayAlarmView(RunawayAlarmStore store) : AgentView<RunawayAlarmStore>(store)
{
    private const double Settle = 0.7;
    /// <summary>How many flags fit in a large one.</summary>
    private const int Slims = 6;
    private string? _flag;
    private DateTime _since;

    protected override TimeSpan? Tick => Room == Room.Small ? null : TimeSpan.FromSeconds(30);

    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room)
    {
        var header = W.Header("runawayAlarm", room == Room.Large && Store.Flags.Count > Slims ? More(Store.Flags.Count - Slims) : null);
        if (NotYet(room, "eye") is { } wait) { _flag = null; return Shapes.Frame(room, header, wait); }
        if (Store.Current is not { } f) { _flag = null; return Shapes.Frame(room, header, Quiet(room)); }
        // Another agent can slide in under the pointer, so nothing here can be pressed for a moment.
        var now = DateTime.UtcNow;
        var shown = room == Room.Large ? string.Join('|', Store.Flags.Select(x => x.Id)) : f.Id;
        if (_flag != shown) { (_flag, _since) = (shown, now); W.Later(Settle + 0.05, Queue); }
        FrameworkElement body = room switch { Room.Small => Card(f, true), Room.Medium => Both(f, now), _ => Large(now) };
        body.IsHitTestVisible = (now - _since).TotalSeconds >= Settle;
        return Shapes.Frame(room, header, body);
    }

    // ---- Something is up

    private string WordsOf(RunawayAlarmStore.Flag f) => Store.Note is { } note && note.Id == f.Id ? note.Text : f.Words;

    private StackPanel Buttons(RunawayAlarmStore.Flag f)
    {
        UIElement second = !Store.CanStop(f) ? W.Chip("Open", () => Go(Store.SessionOf(f))) : Store.Stopping == f.Id ? W.Quiet("Stopping")
            : Confirm("stop." + f.Id, "Stop", () => Store.Stop(f), "Stop it?", "Stops this background session. The chat is kept.");
        return W.Line(6, W.Chip("Fine", () => Store.MarkFine(f), tip: "Don't flag this turn again"), second);
    }

    /// <summary>One agent: its name, what's wrong and what to do about it. `next`: with a way to the other ones.</summary>
    private DockPanel Card(RunawayAlarmStore.Flag f, bool next)
    {
        var name = new DockPanel();
        var dot = W.Dot(Ui.Alert);
        dot.Margin = new Thickness(0, 1, 6, 0);
        name.Children.Add(dot);
        name.Children.Add(W.Strong(f.Name));
        var more = next && Store.Flags.Count > 1 ? W.Flat(W.Quiet($"+{Store.Flags.Count - 1} more"), Store.ShowNext, "Show the next one") : null;
        if (more != null) more.HorizontalAlignment = HorizontalAlignment.Left;
        var top = W.Stack(3, Press(W.Stack(3, name, W.Wrapped(WordsOf(f), 12, Ui.Secondary, 2)), () => Go(Store.SessionOf(f)), "Go to this session"), more);
        top.VerticalAlignment = VerticalAlignment.Top;
        return Shapes.Above(top, Buttons(f));
    }

    private (string Turn, string Written, string Context) Numbers(RunawayAlarmStore.Flag f, DateTime now) => Store.SessionOf(f) is not { } s ? ("–", "–", "–")
        : (s.TurnStarted is { } t ? AgentWords.Elapsed(now - t) : "–", Format.Compact(s.TurnOutput), s.ContextTokens is > 0 and var c ? Format.Percent(Math.Min(1, (double)c / AgentWindow.Size(s))) : "–");

    private Grid Both(RunawayAlarmStore.Flag f, DateTime now)
    {
        var (turn, written, context) = Numbers(f, now);
        var facts = W.Stack(4, Shapes.Fact("On this turn", turn, f.Why == RunawayAlarmStore.Why.Long), Shapes.Fact("Tokens written", written, f.Why == RunawayAlarmStore.Why.Burning), Shapes.Fact("Context full", context), Shapes.Fact("Model", Store.SessionOf(f) is { } s ? ModelOf(s) : "–"));
        facts.VerticalAlignment = VerticalAlignment.Center;
        return W.Columns(24, Card(f, true), facts);
    }

    private StackPanel Large(DateTime now)
    {
        var flags = Store.Flags;
        var others = Store.Working.Where(s => !flags.Any(f => f.Id == s.Id)).ToList();
        StackPanel list;
        double used;
        if (flags.Count <= 2)
        {
            list = W.Stack(14, [.. flags.SelectMany((f, i) => new UIElement?[] { i > 0 ? Shapes.Rule() : null, Full(f, now) })]);
            used = flags.Count * 126 + (flags.Count - 1) * 29;
        }
        else
        {
            var cut = Math.Min(flags.Count, Slims);
            list = W.Stack(16, [.. flags.Take(cut).Select(Slim)]);
            used = cut * 52 - 16;
        }
        var left = Shapes.Tall - used - 29;
        // The rest of the room goes to the others at work, or to what's watched for.
        if (others.Count > (left >= 92 ? 1 : 0) && Shapes.Fit(left - 24, 34, 8) is > 0 and var n) return W.Stack(14, list, Shapes.Rule(), W.Stack(8, Shapes.Section("Nothing wrong here", More(others.Count - n)), W.Stack(8, [.. others.Take(n).Select(s => Session(s, now, false))])));
        return left >= 92 ? W.Stack(14, list, Shapes.Rule(), Rules()) : list;
    }

    private DockPanel Full(RunawayAlarmStore.Flag f, DateTime now)
    {
        var (turn, written, context) = Numbers(f, now);
        var name = W.Row(f.Name, mark: Mark.Colored(Ui.Alert), trailing: Buttons(f));
        var words = Ui.Text(WordsOf(f), 12, Ui.Secondary);
        words.Margin = new Thickness(13, 0, 0, 0);
        var facts = Shapes.Facts((turn, "on this turn", f.Why == RunawayAlarmStore.Why.Long), (written, "tokens written", f.Why == RunawayAlarmStore.Why.Burning), (context, "context full", false));
        facts.Margin = new Thickness(13, 0, 0, 0);
        var doing = W.Quiet(Store.SessionOf(f) is { } s ? $"{Doing(s)} · {ModelOf(s)}" : "");
        doing.Margin = new Thickness(13, 0, 0, 0);
        var all = Shapes.Above(W.Stack(5, name, Press(W.Stack(3, words, doing), () => Go(Store.SessionOf(f)), "Go to this session")), facts);
        all.Height = 126;
        return all;
    }

    private DockPanel Slim(RunawayAlarmStore.Flag f)
    {
        var words = W.Quiet(WordsOf(f));
        words.Margin = new Thickness(13, 0, 0, 0);
        var row = W.Split(Press(W.Stack(0, W.Row(f.Name, mark: Mark.Colored(Ui.Alert)), words), () => Go(Store.SessionOf(f)), "Go to this session"), Buttons(f));
        row.Height = 36;
        return row;
    }

    // ---- All is well

    private FrameworkElement Quiet(Room room)
    {
        var (working, now) = (Store.Working.ToList(), DateTime.UtcNow);
        var (icon, title, detail) = working.Count > 0 ? ("check", "Nothing out of hand", $"{AgentWords.Count(working.Count, "agent", "agents")} working") : ("moon", "All quiet", "No agents working");
        if (room == Room.Small) return Shapes.Nothing(room, icon, title, detail);
        if (room == Room.Medium)
        {
            var rules = Rules();
            rules.VerticalAlignment = VerticalAlignment.Center;
            return W.Columns(16, Shapes.Nothing(Room.Small, icon, title, detail), rules);
        }
        if (working.Count == 0) return Shapes.Above(Shapes.Nothing(room, icon, title, detail), W.Stack(14, Shapes.Rule(), Rules()));
        var head = W.Empty(icon, title, detail);
        ((FrameworkElement)head).Height = 44;
        const double left = Shapes.Tall - 44 - 29 - 24 - 29 - 92;
        var tall = working.Count <= Shapes.Fit(left, 34, 8);
        var fits = tall ? working.Count : Shapes.Fit(left, 20, 3);
        var busy = W.Stack(8, Shapes.Section("Working now", More(working.Count - fits)), W.Stack(tall ? 8 : 3, [.. working.Take(fits).Select(s => Session(s, now, !tall))]));
        return Shapes.Above(W.Stack(14, head, Shapes.Rule(), busy), W.Stack(14, Shapes.Rule(), Rules()));
    }

    /// <summary>When it speaks up, as set in the options. 92 high.</summary>
    private StackPanel Rules()
    {
        var r = Store.Limits;
        static FrameworkElement Line(string name, string value, bool on) { var f = Shapes.Fact(name, on ? value : "off"); f.Opacity = on ? 1 : 0.5; return f; }
        return W.Stack(8, Shapes.Section("Speaks up at"), W.Stack(4, Line("Same step fails", $"{r.Fails} in a row", r.FailsOn), Line("One turn takes", AgentWords.Elapsed(TimeSpan.FromMinutes(r.Minutes)), r.LongOn), Line("Token use", $"{r.Burn}x usual", r.BurnOn)));
    }
}

/// <summary>Today's cost by model, beside the last seven days.</summary>
internal sealed class AISpendView(AISpendStore store) : FeatureView<AISpendStore>(store)
{
    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var note = W.Quiet(Store.Now != null && Store.Problem != AISpendStore.Trouble.None ? "Couldn't read the logs" : "Estimate, not a bill");
        note.ToolTip = "What today's Claude Code and Codex work on this PC would cost at API prices. A subscription doesn't charge this.";
        var header = W.Header("aiSpend", room == Room.Small ? null : note);
        if (Store.Now is not { } s)
            return Shapes.Frame(room, header, Store.Problem switch
            {
                AISpendStore.Trouble.None => Shapes.Nothing(room, "card", "Adding up today's work", "The first time takes a moment."),
                AISpendStore.Trouble.NothingHere => Shapes.Nothing(room, "card", "No agent work on this PC yet", room == Room.Small ? null : "Claude Code and Codex sessions are counted from their own logs."),
                _ => Shapes.Nothing(room, "warning", "Couldn't read the logs", room == Room.Small ? "It tries again by itself." : "Claude Code's and Codex's folders didn't open."),
            });
        if (room == Room.Small) return Shapes.Frame(room, header, Small(s));
        if (room == Room.Large) return Shapes.Frame(room, header, Large(s));
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        body.ColumnDefinitions.Add(new ColumnDefinition());
        var chart = Chart(s);
        Grid.SetColumn(chart, 2);
        body.Children.Add(Left(s));
        body.Children.Add(chart);
        return Shapes.Frame(room, header, body);
    }

    // Work without a known price isn't work that cost nothing.
    private static string None(AISpendStore.Summary s) => s.Gaps == null ? "Nothing yet today" : "No price for today";

    /// <summary>Today's amount above the week's bars.</summary>
    private DockPanel Small(AISpendStore.Summary s)
    {
        var top = s.Today > 0 ? W.Stack(1, Shapes.Shrink(Shapes.Figure(Format.Money(s.Today), 34)), W.Quiet("at API prices")) : W.Stack(3, Ui.Text(None(s), 13, null, FontWeights.SemiBold), W.Quiet(s.Filling ? "Reading earlier days" : $"{Format.Money(s.Week)} in 7 days"));
        var bars = Bars(s, 30, 4);
        bars.ToolTip = $"{Format.Money(s.Week)} in the last 7 days";
        return Shapes.Above(top, bars);
    }

    private static DockPanel Left(AISpendStore.Summary s)
    {
        var top = s.Today > 0 ? W.Stack(1, Shapes.Shrink(Shapes.Figure(Format.Money(s.Today), 34)), W.Quiet("at API prices"))
            : W.Stack(3, Ui.Text(None(s), 14, null, FontWeights.SemiBold), s.Gaps == null ? W.Wrapped("Agent work shows up here as it happens.", 10.5, Ui.Secondary, 2) : null);
        top.VerticalAlignment = VerticalAlignment.Top;
        var room = s.Gaps == null ? 3 : 2;
        var cut = s.Models.Count > room ? room - 1 : s.Models.Count;
        var lines = s.Models.Take(cut).Select(m => Line(m.Name, m.Cost)).ToList<UIElement?>();
        if (s.Models.Count > cut) lines.Add(Line($"{s.Models.Count - cut} more", s.Models.Skip(cut).Sum(m => m.Cost)));
        if (s.Gaps != null) lines.Add(W.Quiet(s.Gaps));
        return Shapes.Above(top, W.Stack(2, [.. lines]));
    }

    private static string Cost(double cost) => cost is > 0 and < 0.01 ? "<$0.01" : Format.Money(cost);
    private static DockPanel Line(string name, double cost) => W.Split(Ui.Text(name, 10.5), W.Number(Cost(cost)));

    /// <summary>Today and the week on top, the days with their amounts, then each model's share of today.</summary>
    private static StackPanel Large(AISpendStore.Summary s)
    {
        var today = s.Today > 0 ? W.Stack(1, Shapes.Shrink(Shapes.Figure(Format.Money(s.Today), 42)), W.Quiet("today, at API prices")) : W.Stack(3, Ui.Text(None(s), 17, null, FontWeights.SemiBold), W.Quiet(s.Gaps == null ? "Agent work shows up as it happens" : "The models used have no known price"));
        today.VerticalAlignment = VerticalAlignment.Center;
        var busy = s.Days.Count(d => d.Cost > 0);
        var week = W.Stack(4, Shapes.Fact("7 days", s.Filling ? "reading" : Format.Money(s.Week)), Shapes.Fact("Average day", s.Filling || busy == 0 ? "–" : Format.Money(s.Week / busy)));
        week.ToolTip = "The average leaves out days without agent work.";
        week.VerticalAlignment = VerticalAlignment.Center;
        var hero = new Grid { Height = 62 };
        hero.ColumnDefinitions.Add(new ColumnDefinition());
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(122) });
        Grid.SetColumn(week, 1);
        hero.Children.Add(today);
        hero.Children.Add(week);

        const int room = 4;
        var cut = s.Models.Count > room ? room - 1 : s.Models.Count;
        var models = s.Models.Take(cut).Select(m => Share(m.Name, m.Cost, s.Today)).ToList<UIElement?>();
        if (s.Models.Count > cut) models.Add(Share($"{s.Models.Count - cut} more", s.Models.Skip(cut).Sum(m => m.Cost), s.Today));
        // What the models leave free goes to the chart.
        var below = s.Models.Count == 0 ? s.Gaps == null ? 0 : 45 : 53 + models.Count * 19 + (models.Count - 1) * 5 + (s.Gaps == null ? 0 : 5);
        var bars = Bars(s, Shapes.Tall - 62 - 16 - 14 - 18 - below, 10, true);
        var gaps = s.Gaps == null ? null : W.Quiet(s.Gaps);
        return W.Stack(16, hero, bars, models.Count == 0 ? gaps : W.Stack(12, Shapes.Rule(), W.Stack(8, Shapes.Section("Today by model", gaps), W.Stack(5, [.. models]))));
    }

    /// <summary>A model with its part of the day as a bar, 19 high.</summary>
    private static Grid Share(string name, double cost, double all)
    {
        var g = new Grid { Height = 19 };
        foreach (var w in new[] { new GridLength(112), new GridLength(1, GridUnitType.Star), new GridLength(64) }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        var words = W.Body(name);
        words.VerticalAlignment = VerticalAlignment.Center;
        var bar = W.MeterBar(cost / Math.Max(all, 1e-9), 4);
        var money = W.Number(Cost(cost), 11.5, Ui.Primary);
        (money.HorizontalAlignment, money.VerticalAlignment) = (HorizontalAlignment.Right, VerticalAlignment.Center);
        Grid.SetColumn(bar, 1);
        Grid.SetColumn(money, 2);
        g.Children.Add(words);
        g.Children.Add(bar);
        g.Children.Add(money);
        return g;
    }

    private static DockPanel Chart(AISpendStore.Summary s)
    {
        var top = W.Split(W.Quiet(s.Filling ? "Reading earlier days" : "7 days"), s.Filling ? null : W.Number(Format.Money(s.Week)));
        DockPanel.SetDock(top, Dock.Top);
        var days = Bars(s, 68, 7);
        days.VerticalAlignment = VerticalAlignment.Bottom;
        return new DockPanel { Children = { top, days } };
    }

    /// <summary>One bar for each day, the tallest `tall` high, with the day's letter under it. `amounts`: and what it cost above it.</summary>
    private static Grid Bars(AISpendStore.Summary s, double tall, double gap, bool amounts = false)
    {
        var peak = Math.Max(s.Days.Max(d => d.Cost), 0.01);
        return W.Columns(gap, [.. s.Days.Select((d, i) =>
        {
            var today = i == s.Days.Count - 1;
            var bar = new Border { Height = d.Cost > 0 ? Math.Max(3, tall * d.Cost / peak) : 2, CornerRadius = new CornerRadius(d.Cost > 0 ? amounts ? 5 : 3 : 1), Background = d.Cost > 0 ? Ui.White(today ? 0.92 : 0.36) : Ui.Track };
            var letter = Ui.Text(d.Letter, amounts ? 10 : 9, today ? Ui.Primary : Ui.Secondary, today ? FontWeights.SemiBold : null);
            var cost = amounts && d.Cost > 0 ? W.Number(d.Cost >= 1 ? Format.Money(Math.Round(d.Cost)).Replace(".00", "") : Cost(d.Cost), 9.5, today ? Ui.Primary : null) : null;
            foreach (var t in new[] { letter, cost }) if (t != null) t.HorizontalAlignment = HorizontalAlignment.Center;
            var day = W.Stack(4, cost, bar, letter);
            day.VerticalAlignment = VerticalAlignment.Bottom;
            // With a background, the space above the bar shows the tip too.
            day.Background = Brushes.Transparent;
            if (!s.Filling || today) day.ToolTip = Format.Money(d.Cost);
            return (UIElement)day;
        })]);
    }
}

/// <summary>Lines added and removed in each project an agent is in.</summary>
internal sealed class LiveDiffView(LiveDiffStore store) : FeatureView<LiveDiffStore>(store)
{
    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var header = W.Header("liveDiff");
        if (Store.NoGit) return Shapes.Frame(room, header, Shapes.Nothing(room, "code", "This needs Git", room == Room.Small ? "A free tool." : "A free tool. Once it's installed, changes show up here by themselves.", "Get Git", () => OpenIn.Url(CommandTool.Git.Website)));
        if (Store.Failed) return Shapes.Frame(room, header, Shapes.Nothing(room, "warning", room == Room.Small ? "Couldn't look" : "Couldn't look for agents", room == Room.Small ? "It tries again by itself." : "Windows didn't say what's running. It tries again by itself."));
        if (Store.Projects is not { } projects) return Shapes.Frame(room, header, Shapes.Nothing(room, "code", "Looking for agents"));
        if (projects.Count == 0) return Shapes.Frame(room, header, Shapes.Nothing(room, "moon", "No agents running", room == Room.Small ? "Their changes show up here." : "When one is, the lines it adds and removes show up here."));
        return room switch { Room.Small => Shapes.Frame(room, header, Small(projects)), Room.Medium => Medium(projects), _ => Shapes.Frame(room, header, Large(projects)) };
    }

    private static string Files(LiveDiffStore.Count c) => c.Files == 1 ? "1 file" : $"{c.Files.ToString("N0", CultureInfo.CurrentCulture)}{(c.Capped ? "+" : "")} files";

    private FrameworkElement Small(IReadOnlyList<LiveDiffStore.Project> projects)
    {
        var total = Store.Total;
        if (total.Files == 0)
        {
            var unread = projects.Count(p => p.Lines == null);
            return unread == projects.Count ? Shapes.Nothing(Room.Small, "code", projects.Any(p => p.Trouble != LiveDiffStore.Trouble.NotGit) ? "Couldn't check" : "Nothing to compare", projects[0].Detail)
                : Shapes.Nothing(Room.Small, "check", "No changes yet", unread > 0 ? $"{unread} not checked" : projects.Count == 1 ? projects[0].Name : $"in {projects.Count} projects");
        }
        var bar = Bar(total, total.Added + total.Removed, 5);
        var all = Shapes.AtBottom(0, Shapes.Shrink(Shapes.Figure(Plus(total), 36)), Shapes.Shrink(Shapes.Figure(Minus(total), 20, color: Ui.Secondary)), W.Quiet(projects.Count == 1 ? $"{Files(total)} in {projects[0].Name}" : $"{Files(total)}, {projects.Count} projects"), bar);
        ((FrameworkElement)all.Children[2]).Margin = new Thickness(0, 3, 0, 0);
        bar.Margin = new Thickness(0, 8, 0, 1);
        return all;
    }

    private DockPanel Medium(IReadOnlyList<LiveDiffStore.Project> projects)
    {
        var total = Store.Total;
        if (projects.Count == 1 && total.Files > 0) return Shapes.Frame(Room.Medium, W.Header("liveDiff"), Press(W.Stack(12, Sum(total, 42, $"{Files(total)} in {projects[0].Name}"), Bar(total, total.Added + total.Removed, 6)), projects[0]));
        var header = W.Header("liveDiff", projects.Count > 1 && total.Files > 0 ? Numbers(total, 10.5) : null);
        var (cut, few) = (projects.Count > 5, projects.Count < 5);
        var most = Most(projects);
        var rows = projects.Take(cut ? 4 : 5).Select(p => Row(p, few, most)).ToList<UIElement?>();
        if (cut) rows.Add(W.Quiet($"+{projects.Count - 4} more"));
        return Shapes.Frame(Room.Medium, header, W.Stack(projects.Count switch { 2 => 20, 3 => 14, 4 => 5, _ => 1 }, [.. rows]));
    }

    private static long Most(IEnumerable<LiveDiffStore.Project> projects) => projects.Max(p => p.Lines is { } c ? c.Added + c.Removed : 0);

    /// <summary>Everything together on top, then each project.</summary>
    private StackPanel Large(IReadOnlyList<LiveDiffStore.Project> projects)
    {
        var total = Store.Total;
        UIElement hero;
        if (total.Files == 0) hero = W.Stack(2, Ui.Text(projects.Any(p => p.Lines != null) ? "No changes yet" : "Nothing to compare", 20, null, FontWeights.SemiBold, Ui.Display), W.Quiet("since the last commit"));
        else hero = W.Stack(10, Sum(total, 42, $"{Files(total)} in {(projects.Count == 1 ? projects[0].Name : $"{projects.Count} projects")} since the last commit"), Bar(total, total.Added + total.Removed, 6));
        if (projects.Count == 1) return W.Stack(14, hero, Shapes.Rule(), Alone(projects[0]));
        var room = Shapes.Tall - (total.Files == 0 ? 42 : 78) - 29;
        var most = Most(projects);
        var (tall, half) = (projects.Count <= Shapes.Fit(room, 41, 8), projects.Count <= Shapes.Fit(room, 23, 8));
        var fits = tall || half ? projects.Count : Shapes.Fit(room, 20, 4);
        var cut = projects.Count > fits ? fits - 1 : fits;
        return W.Stack(14, hero, Shapes.Rule(), W.Stack(tall ? Shapes.Gap(room, 41, projects.Count, 8) : half ? Shapes.Gap(room, 23, projects.Count, 8) : 4, [.. projects.Take(cut).Select(p => tall ? Full(p, most) : Row(p, half, most)), projects.Count > cut ? W.Quiet($"+{projects.Count - cut} more") : null]));
    }

    /// <summary>The two numbers side by side, and what they count.</summary>
    private static StackPanel Sum(LiveDiffStore.Count c, double size, string words)
    {
        var numbers = new StackPanel { Orientation = Orientation.Horizontal };
        var gone = Shapes.Figure(Minus(c), size, color: Ui.Secondary);
        gone.Margin = new Thickness(14, 0, 0, 0);
        numbers.Children.Add(Shapes.Figure(Plus(c), size));
        numbers.Children.Add(gone);
        return W.Stack(2, Shapes.Shrink(numbers), W.Quiet(words));
    }

    /// <summary>More about the only project.</summary>
    private StackPanel Alone(LiveDiffStore.Project p)
    {
        var each = p.Lines is { Files: > 0 } c ? ((double)(c.Added + c.Removed) / c.Files).ToString("N0", CultureInfo.CurrentCulture) + " lines" : null;
        var folder = Shapes.Fact("Folder", AgentWords.Cut(p.Folder, 40));
        folder.ToolTip = p.Folder;
        return W.Stack(16, W.Stack(6, Shapes.Fact("Project", p.Name), Shapes.Fact("Agents", AgentWords.Count(p.Agents, "agent", "agents") + (p.Working ? ", at work" : ", idle")),
            p.Lines == null ? Shapes.Fact("Changes", p.Detail) : Shapes.Fact("Files changed", p.Lines.Files.ToString("N0", CultureInfo.CurrentCulture) + (p.Lines.Capped ? "+" : "")), each == null ? null : Shapes.Fact("In each file", "about " + each), folder),
            W.Chip("Open in your editor", () => Open(p)));
    }

    private Button Press(UIElement content, LiveDiffStore.Project p)
    {
        var b = W.Flat(content, () => Open(p), p.Name);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.ToolTip = Tip(p);
        return b;
    }

    private Button Full(LiveDiffStore.Project p, long most)
    {
        var name = W.Row(p.Name, mark: p.Working ? Mark.Pulsing : Mark.Colored(Ui.Tertiary), trailing: p.Lines is { Files: > 0 } c ? Numbers(c, 12) : null);
        name.Height = 18;
        var words = W.Split(W.Quiet(p.Detail), W.Quiet(AgentWords.Count(p.Agents, "agent", "agents") + (p.Working ? " at work" : " idle")));
        words.Height = 15;
        words.Margin = new Thickness(13, 0, 0, 0);
        FrameworkElement? bar = p.Lines == null ? null : Bar(p.Lines, most);
        if (bar != null) bar.Margin = new Thickness(13, 0, 0, 0);
        return Press(W.Stack(5, W.Stack(0, name, words), bar), p);
    }

    private void Open(LiveDiffStore.Project p) { if (!Store.IsSample) OpenIn.Editor(p.Folder); }

    private static string Tip(LiveDiffStore.Project p) => p.Trouble == LiveDiffStore.Trouble.NotTrusted ? $"{p.Folder}\nThis folder belongs to another Windows user. Git reads it once it's in git's safe.directory setting." : $"{p.Folder}\nClick to open in your editor";

    private FrameworkElement Row(LiveDiffStore.Project p, bool tall, long most)
    {
        var row = W.Row(p.Name, p.Lines != null && p.Name.Length > 16 ? null : p.Detail, p.Working ? Mark.Pulsing : Mark.Colored(Ui.Tertiary), tip: Tip(p), onClick: () => Open(p), trailing: p.Lines is { Files: > 0 } c ? Numbers(c, 12) : null);
        if (!tall || p.Lines == null) return row;
        row.Height = 18;
        return W.Stack(2, row, Bar(p.Lines, most));
    }

    private static string Plus(LiveDiffStore.Count c) => $"+{c.Added.ToString("N0", CultureInfo.CurrentCulture)}{(c.Capped ? "+" : "")}";
    private static string Minus(LiveDiffStore.Count c) => $"−{c.Removed.ToString("N0", CultureInfo.CurrentCulture)}";

    private static StackPanel Numbers(LiveDiffStore.Count c, double size)
    {
        var s = W.Line(6, W.Number(Plus(c), size, Ui.Primary), W.Number(Minus(c), size));
        s.Background = Brushes.Transparent;
        s.ToolTip = c.Capped ? "At least this many. Very big new files aren't counted." : "Lines since the last commit";
        return s;
    }

    /// <summary>Added bright, removed dim, as long as the project's share of the biggest change.</summary>
    private static Grid Bar(LiveDiffStore.Count c, long most, double height = 3)
    {
        var round = new CornerRadius(height / 2);
        var g = new Grid { Height = height, Children = { new Border { CornerRadius = round, Background = Ui.Track } } };
        var parts = new Grid();
        void Part(double size, Brush? color)
        {
            if (size <= 0) return;
            parts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(size, GridUnitType.Star), MinWidth = color == null ? 0 : 3 });
            if (color == null) return;
            var b = new Border { CornerRadius = round, Background = color, Margin = new Thickness(parts.Children.Count > 0 ? 1.5 : 0, 0, 0, 0) };
            Grid.SetColumn(b, parts.ColumnDefinitions.Count - 1);
            parts.Children.Add(b);
        }
        Part(c.Added, Ui.White(0.88));
        Part(c.Removed, Ui.White(0.38));
        Part(most - c.Added - c.Removed, null);
        g.Children.Add(parts);
        return g;
    }
}
