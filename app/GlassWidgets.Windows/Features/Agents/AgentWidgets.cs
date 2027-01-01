using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GlassWidgets.Features.Agents;

namespace GlassWidgets.Windows.Features.Agents;

/// <summary>Claude Code and Codex at work: nine widgets that all read the same sessions.</summary>
internal sealed class AgentsGroup : IFeatureGroup
{
    public AgentsGroup()
    {
        AgentSessions.Processes = new WindowsAgentProcesses();
        DoneNeedsReviewStore.Notifier = App.Notify;
    }

    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("aiMonitor", s => new AIMonitorStore(s), s => new AIMonitorView(s), AgentOptions.Monitor),
        Feature.Of("tasks", s => new TasksStore(s, Native.DownloadsFolder), s => new TasksView(s)),
        Feature.Of("doneNeedsReview", s => new DoneNeedsReviewStore(s), s => new DoneNeedsReviewView(s), AgentOptions.Done),
        Feature.Of("agentPlan", s => new AgentPlanStore(s), s => new AgentPlanView(s)),
        Feature.Of("contextGauge", s => new ContextGaugeStore(s), s => new ContextGaugeView(s), AgentOptions.Context),
        Feature.Of("cacheCountdown", s => new CacheCountdownStore(s), s => new CacheCountdownView(s)),
        Feature.Of("aiSpend", s => new AISpendStore(s), s => new AISpendView(s)),
        Feature.Of("runawayAlarm", s => new RunawayAlarmStore(s), s => new RunawayAlarmView(s), AgentOptions.Alarm),
        Feature.Of("liveDiff", s => new LiveDiffStore(s), s => new LiveDiffView(s)),
    ];
}

/// <summary>What the widgets that list sessions share.</summary>
internal abstract class AgentView<TStore>(TStore store) : FeatureView<TStore>(store) where TStore : AgentFeedStore
{
    /// <summary>Shown until it's known what's running, so "none" is only said when it's true. Null once it is.</summary>
    protected UIElement? NotYet(Room room, string icon) =>
        Store.Failed ? Shapes.Nothing(room, "warning", room == Room.Small ? "Couldn't look" : "Couldn't look for agents", room == Room.Small ? "It tries again by itself." : "Windows didn't say what's running. It tries again by itself.") : Store.Loaded ? null : Shapes.Nothing(room, icon, "Looking for agents");

    protected void Go(AgentSession? s) { if (!Store.IsSample && s != null) AgentOpen.Focus(s); }

    /// <summary>Makes a whole block clickable, as wide as it can be.</summary>
    protected static Button Press(UIElement content, Action onClick, string tip)
    {
        var b = W.Flat(content, onClick, tip);
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.ToolTip = tip;
        return b;
    }

    protected static TextBlock? More(int n) => n > 0 ? W.Quiet($"+{n} more") : null;

    protected static Mark Light(AgentSession s) => s.State switch { AgentState.Working => Mark.Pulsing, AgentState.Waiting => Mark.Colored(Ui.Alert), _ => Mark.Colored(Ui.Tertiary) };

    /// <summary>"9m" at work, "needs you", or "idle 25m".</summary>
    protected static string Standing(AgentSession s, DateTime now) => s.State switch
    {
        AgentState.Working => s.TurnStarted is { } t ? AgentWords.Elapsed(now - t) : "working",
        AgentState.Waiting => "needs you",
        _ => s.LastActivity > DateTime.MinValue.AddDays(1) ? $"idle {DateText.Short(s.LastActivity, now)}" : "idle",
    };

    /// <summary>What it's doing now, or what it said last.</summary>
    protected static string Doing(AgentSession s) => s.State switch
    {
        AgentState.Working => (s.Action ?? "Thinking") + (s.Helpers > 0 ? $" · {AgentWords.Count(s.Helpers, "helper", "helpers")}" : ""),
        AgentState.Waiting => "Waiting for your answer",
        _ => s.LastMessage ?? "Nothing going on",
    };

    /// <summary>"Opus 5.6", or the tool when the log doesn't name a model.</summary>
    protected static string ModelOf(AgentSession s) => s.Model is { Length: > 0 } m ? SpendUse.TitleOf(m) : AgentSession.TitleOf(s.Tool);

    /// <summary>A session in two lines, or in one when there are many.</summary>
    protected Button Session(AgentSession s, DateTime now, bool slim)
    {
        var alert = s.State == AgentState.Waiting;
        return Press(slim ? W.Row(s.Name, Doing(s), Light(s), Standing(s, now), alert) : Shapes.Pair(s.Name, Doing(s), Light(s), Standing(s, now), ModelOf(s), alert), () => Go(s), $"Go to {s.Name}");
    }

    /// <summary>
    /// A session with all there is to say, for when there are only one or two: 86 high, and when there's more room than
    /// that also how full it is and its steps.
    /// </summary>
    protected Button Spotlight(AgentSession s, DateTime now, double height)
    {
        var alert = s.State == AgentState.Waiting;
        var name = Ui.Text(s.Name, 15, null, FontWeights.SemiBold);
        var head = W.Split(name, W.Number(s.State == AgentState.Working ? "working" : Standing(s, now), 12, alert ? Ui.Alert : Ui.Primary));
        head.Height = 21;
        var turn = s.TurnStarted is { } t ? AgentWords.Elapsed((s.State == AgentState.Idle && s.LastActivity > t ? s.LastActivity : now) - t) : "–";
        var facts = Shapes.Facts((turn, s.State == AgentState.Idle ? "last turn" : "on this turn", false), (Format.Compact(s.TurnOutput), "tokens written", false), (ModelOf(s), "model", false));
        var all = W.Stack(12, W.Stack(1, head, Ui.Text(Doing(s), 11, Ui.Secondary)), facts);
        height -= 86;
        if (height >= 36 && s.ContextTokens is > 0 and var used)
        {
            all = W.Stack(14, all, Context(s, used));
            height -= 38;
        }
        if (height >= 54 && s.Steps.Count > 0) all = W.Stack(14, all, Steps(s, (int)((height - 14) / 20)));
        return Press(all, () => Go(s), $"Go to {s.Name}");
    }

    /// <summary>How full its context is, 24 high.</summary>
    protected static StackPanel Context(AgentSession s, long used)
    {
        var size = AgentWindow.Size(s);
        var full = (double)used / size;
        return W.Stack(5, W.Split(W.Quiet("Context"), W.Quiet($"{Format.Compact(used)} of {(size >= 1_000_000 ? $"{size / 1_000_000}M" : $"{size / 1000}k")}")), W.MeterBar(full, 4, full > AgentWindow.Alert ? Ui.Alert : null));
    }

    /// <summary>The step before the one it's on, that one, and what comes next: as many as fit.</summary>
    protected static StackPanel Steps(AgentSession s, int lines, double height = 20)
    {
        lines = Math.Min(lines, s.Steps.Count);
        var at = Math.Min(s.Steps.Count(x => x.State == AgentStepState.Done), s.Steps.Count - 1);
        return W.Stack(0, [.. s.Steps.Skip(Math.Clamp(at - (lines > 2 ? 1 : 0), 0, s.Steps.Count - lines)).Take(lines).Select(x => Step(x, height))]);
    }

    private static DockPanel Step(AgentStep s, double height)
    {
        var mark = new Grid { Width = 12, Margin = new Thickness(0, 0, 7, 0) };
        static Ellipse Circle(Brush b, double line) => new() { Width = 9, Height = 9, Stroke = b, StrokeThickness = line, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        mark.Children.Add(s.State switch { AgentStepState.Done => Icons.Make("check", 10, Ui.Secondary), AgentStepState.Doing => Circle(Ui.Primary, 2.5), _ => Circle(Ui.Tertiary, 1) });
        var doing = s.State == AgentStepState.Doing;
        var words = Ui.Text(s.Title, 11.5, doing ? Ui.Primary : Ui.Secondary, doing ? FontWeights.SemiBold : null);
        words.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Height = height, Children = { mark, words } };
    }
}

/// <summary>What can be set for these widgets.</summary>
internal static class AgentOptions
{
    public static UIElement Monitor(AIMonitorStore s) => O.Stack(
        [.. Enum.GetValues<AgentTool>().Select(t => O.Toggle(AgentSession.TitleOf(t), s.Shows(t), on => s.SetShows(t, on))),
         O.Note("Counts the prompts Claude Code and Codex are working on, in a terminal, an editor or their own apps. Chats in a browser and in other apps aren't counted, and neither are sessions inside WSL.")]);

    public static UIElement Done(DoneNeedsReviewStore s) => O.Stack(
        O.Toggle("Notify me when an agent finishes", s.Notify, s.SetNotify),
        O.Note("The notification names the session, not what it said. If none show up, check that Windows allows them for BlockDeck."),
        O.Link("Open notification settings", () => OpenIn.Settings("notifications")));

    public static UIElement Context(ContextGaugeStore s) => O.Toggle("Measure up to auto-compact", s.ToCompact, s.SetToCompact,
        "Claude Code normally compacts sessions with a 1M window near 400k tokens. Turn this on to see how close they are to that, instead of to the full window.");

    public static UIElement Alarm(RunawayAlarmStore s)
    {
        var r = s.Limits;
        return O.Stack(
            O.Text("Flag an agent when", 12, Ui.Secondary),
            Rule($"the same step fails {r.Fails} times in a row", r.FailsOn, on => s.SetRules(s.Limits with { FailsOn = on }), by => s.SetRules(s.Limits with { Fails = Math.Clamp(s.Limits.Fails + by, 3, 12) })),
            Rule($"one turn takes {r.Minutes} minutes", r.LongOn, on => s.SetRules(s.Limits with { LongOn = on }), by => s.SetRules(s.Limits with { Minutes = Math.Clamp(s.Limits.Minutes + 10 * by, 10, 480) })),
            Rule($"it uses tokens {r.Burn}x faster than usual", r.BurnOn, on => s.SetRules(s.Limits with { BurnOn = on }), by => s.SetRules(s.Limits with { Burn = Math.Clamp(s.Limits.Burn + by, 2, 20) })),
            O.Note("Usual is learned from about an hour of your agents' own work on this PC. The alarm never stops anything by itself."));
    }

    private static UIElement Rule(string words, bool on, Action<bool> set, Action<int> step)
    {
        var less = W.IconButton("minus", "Less", () => step(-1));
        var more = W.IconButton("plus", "More", () => step(1));
        less.IsEnabled = more.IsEnabled = on;
        return O.Setting(words, null, W.Line(8, less, more, O.Switch(on, set, words)));
    }
}
