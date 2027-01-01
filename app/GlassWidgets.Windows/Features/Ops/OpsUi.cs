using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GlassWidgets.Features.Ops;

namespace GlassWidgets.Windows.Features.Ops;

internal sealed class OpsGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("pullRequests", s => new PullRequestsStore(s), s => new PullRequestsView(s), PullRequestsView.Options),
        Feature.Of("ciRadar", s => new CiRadarStore(s), s => new CiRadarView(s)),
        Feature.Of("nextTicket", s => new NextTicketStore(s), s => new NextTicketView(s)),
        Feature.Of("deployBoard", s => new DeployBoardStore(s, DeployBoardView.Tiles), s => new DeployBoardView(s)),
        Feature.Of("errorPulse", s => new ErrorPulseStore(s), s => new ErrorPulseView(s)),
        Feature.Of("cloudContext", s => new CloudContextStore(s), s => new CloudContextView(s), CloudContextView.Options),
        Feature.Of("remoteBox", s => new RemoteBoxStore(s), s => new RemoteBoxView(s), RemoteBoxView.Options),
    ];
}

/// <summary>What the views of the five web services share: a header that says when data is old, and hints with the next step.</summary>
internal abstract class OpsView<TStore>(TStore store) : FeatureView<TStore>(store) where TStore : OpsStore
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(1);

    /// <summary>The widget's name, and on the right either what matters or why the data is old.</summary>
    protected FrameworkElement Header(string note = "", bool alert = false, string? tip = null)
    {
        TextBlock? right = null;
        if (Store.Problem is { } p && Store.CheckedAt is { } at)
        {
            var age = DateText.Short(at);
            right = Small($"{p.Short}, {(age == "now" ? "just now" : age + " old")}", p.NeedsYou);
            right.ToolTip = p.Text;
        }
        else if (Store.CheckedAt != null && note.Length > 0)
        {
            right = Small(note, alert);
            right.ToolTip = tip;
        }
        return W.Header(Store.Kinds[0], right);
    }

    /// <summary>Fills a widget that has nothing to show: still loading, or a problem with its next step.</summary>
    protected UIElement Hint(OpsProblem? problem)
    {
        if (problem == null) return OpsUi.Waiting("Checking");
        switch (problem.Kind)
        {
            case OpsKind.SignedOut:
                var command = Ui.Text("gh auth login", 11.5, null, FontWeights.Medium, new FontFamily("Cascadia Mono, Consolas"));
                var hint = W.Stack(9, W.Wrapped(problem.Text, 12, Ui.Secondary), W.Line(8, command, Keep("copy.gh", () => W.Copy("Copy", () => "gh auth login"))));
                hint.VerticalAlignment = VerticalAlignment.Center;
                return hint;
            case OpsKind.NoTool: return W.Hint(problem.Text, "Get GitHub CLI", () => OpenIn.Url(CommandTool.Gh.Website));
            case OpsKind.NeedsKey or OpsKind.BadKey: return W.Hint(problem.Text, "Open Accounts", () => App.ShowMain("accounts"));
            // Asking again before the limit ends can't work, so there's no button.
            case OpsKind.Limited: return W.Hint(problem.Text);
            default: return W.Hint(problem.Text, "Try again", Store.RefreshNow);
        }
    }

    /// <summary>Hint for Small and Large: the same next steps, in the words that fit.</summary>
    protected UIElement State(Room room)
    {
        if (Store.Problem is not { } p) return CodeRooms.Waiting(room, "Checking");
        var (icon, alert) = (p.Glance.Art is Art.Icon i ? i.Name : "warning", p.NeedsYou && p.Kind is OpsKind.BadKey or OpsKind.SignedOut);
        UIElement? button = p.Kind switch
        {
            OpsKind.SignedOut => Keep("copy.gh", () => W.Copy("Copy command", () => "gh auth login")), OpsKind.NoTool => CodeRooms.Next("Get GitHub CLI", () => OpenIn.Url(CommandTool.Gh.Website)),
            OpsKind.NeedsKey or OpsKind.BadKey => CodeRooms.Next("Open Accounts", () => App.ShowMain("accounts")), OpsKind.Limited => null, _ => CodeRooms.Next("Try again", Store.RefreshNow),
        };
        var title = p.Kind switch
        {
            OpsKind.SignedOut => "GitHub is signed out", OpsKind.NoTool => "Needs GitHub CLI", OpsKind.NeedsKey => $"Add a {p.Service} key", OpsKind.BadKey => $"{p.Service} refused the key",
            OpsKind.Offline => $"Can't reach {p.Service}", OpsKind.Limited => p.Until is { } u ? $"Back at {OpsText.Time(u)}" : "Too many requests", _ => $"Couldn't read {p.Service}",
        };
        // The title has said the first sentence already.
        var text = p.Text.StartsWith(title + ". ", StringComparison.Ordinal) ? p.Text[(title.Length + 2)..] : p.Text;
        if (room == Room.Small && p.Kind == OpsKind.Limited) text = $"{p.Service} asks for a pause";
        return CodeRooms.State(room, icon, title, text, button, alert);
    }

    /// <summary>A small widget's header. There's no room in it for why the data is old, so that goes under the value.</summary>
    protected FrameworkElement Title(string? title = null) => title == null ? W.Header(Store.Kinds[0]) : W.HeaderNamed(title, Icons.Of(Store.Kinds[0]));

    /// <summary>`detail`, or why what's shown is old.</summary>
    protected string? OrAge(string? detail) => Store.Problem is { } p && Store.CheckedAt is { } at ? DateText.Short(at) is "now" ? p.Short : $"{p.Short}, {DateText.Short(at)} old" : detail;

    protected static TextBlock Small(string text, bool alert = false)
    {
        var t = W.Quiet(text);
        if (alert) t.Foreground = Ui.Alert;
        return t;
    }
}

/// <summary>Pieces for lists with more in a row than W.Row holds.</summary>
internal static class OpsUi
{
    public static UIElement Waiting(string word)
    {
        var words = W.Body(word);
        words.Foreground = Ui.Secondary;
        var line = W.Line(8, W.PulsingDot(), words);
        line.VerticalAlignment = VerticalAlignment.Center;
        return line;
    }

    /// <summary>A small icon at the start of a row, lit when the row needs the person.</summary>
    public static FrameworkElement Mark(string icon, bool alert = false)
    {
        var i = Icons.Make(icon, 10, alert ? Ui.Alert : Ui.Secondary);
        i.Width = 14;
        if (i is TextBlock glyph) glyph.TextAlignment = TextAlignment.Center;
        return i;
    }

    public static FrameworkElement Pulse() => new Grid { Width = 14, Children = { W.PulsingDot() } };

    /// <summary>A number that keeps its room in a row.</summary>
    public static TextBlock Value(string text, bool alert = false, double width = double.NaN)
    {
        var t = W.Number(text, 10.5, alert ? Ui.Alert : Ui.Secondary);
        t.Width = width;
        if (!double.IsNaN(width)) t.TextAlignment = TextAlignment.Right;
        return t;
    }

    /// <summary>
    /// One clickable line, 20 high. `first` takes the room `right` leaves, or only its own when there's a `detail` after
    /// it, which then gives way. `after` has a click of its own.
    /// </summary>
    public static FrameworkElement Row(FrameworkElement? mark, TextBlock first, string? detail, Action open, string tip, UIElement? after, params UIElement?[] right)
    {
        var left = new DockPanel { LastChildFill = true };
        if (mark != null) { mark.Margin = new Thickness(0, 0, 7, 0); left.Children.Add(mark); }
        first.VerticalAlignment = VerticalAlignment.Center;
        left.Children.Add(first);
        if (detail != null)
        {
            var d = W.Quiet(detail);
            d.VerticalAlignment = VerticalAlignment.Center;
            d.Margin = new Thickness(7, 1, 0, 0);
            left.Children.Add(d);
        }
        var button = W.Flat(W.Split(left, right), open, tip);
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.ToolTip = tip;
        if (after == null) { button.Height = 20; return button; }
        var row = W.Split(button, after);
        row.Height = 20;
        return row;
    }

    /// <summary>The first of these that's no wider than `width`, or the last. They have to set their own fonts, as all of W's do.</summary>
    public static FrameworkElement FirstThatFits(double width, params Func<FrameworkElement>[] choices)
    {
        FrameworkElement? made = null;
        foreach (var make in choices)
        {
            made = make();
            made.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (made.DesiredSize.Width <= width) break;
        }
        return made!;
    }
}

internal sealed class PullRequestsView(PullRequestsStore store) : OpsView<PullRequestsStore>(store)
{
    protected override UIElement Build()
    {
        var rows = Store.Top(4);
        var note = Store.Partial ? "Some are hidden" : Store.All > rows.Count ? $"+{Store.All - rows.Count} more" : "";
        if (Store.CheckedAt == null) return W.Frame(Header(), Hint(Store.Problem));
        if (rows.Count == 0 && Store.Notice == null)
            return W.Frame(Header(note), W.Empty("check", "Nothing needs you", Store.Partial ? "But GitHub hid some repositories. An organization may want you to sign in again."
                : "No reviews waiting, no failed checks, nothing to merge."));
        var words = W.Quiet(Store.Notice ?? Store.Summary);
        if (Store.Notice != null) words.Foreground = Ui.Primary;
        words.Height = 14;
        words.Margin = new Thickness(0, 7, 0, 5);
        words.ToolTip = words.Text;
        var now = DateTime.UtcNow;
        return W.Frame(Header(note), W.Stack(0, [words, .. rows.Select(i => Row(i, now))]), 0);
    }

    private int _page;

    /// <summary>Small: how many need the person, and the most pressing kind. Large: how many of each, and all of them.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        if (Store.CheckedAt == null) return W.Frame(Title(room == Room.Small ? "Pull requests" : null), State(room));
        if (Store.Items.Count == 0)
            return W.Frame(room == Room.Small ? Title("Pull requests") : Header(), CodeRooms.State(room, "check", Store.Notice ?? "Nothing needs you", Store.Partial ? "But GitHub hid some repositories. An organization may want you to sign in again."
                : room == Room.Small ? OrAge("All clear") : "No reviews waiting, no failed checks, nothing to merge."));
        var now = DateTime.UtcNow;
        int reviews = Store.Count(PullNeed.Review), failing = Store.Count(PullNeed.Failing), fixes = Store.Count(PullNeed.Changes) + Store.Count(PullNeed.Conflict) + Store.Count(PullNeed.Behind), ready = Store.Count(PullNeed.Ready);
        if (room == Room.Small)
        {
            // What's wrong comes first, then what someone else waits for.
            var top = Store.Items.FirstOrDefault(i => i.Alert) ?? Store.Items[0];
            var kinds = new[] { (failing + fixes, "to fix"), (reviews, "to review"), (ready, "to merge"), (Store.Count(PullNeed.Unreviewed), "not reviewed"), (Store.Count(PullNeed.Checking), "being checked") }.Where(k => k.Item1 > 0).Select(k => $"{k.Item1} {k.Item2}").ToList();
            var total = Store.Total > 0 ? Store.Total : Store.All;
            return CodeRooms.Small(Title("Pull requests"), null, CodeRooms.Hero($"{total}", total == 1 ? "PR" : "PRs"), kinds[0], OrAge(Store.Notice ?? (kinds.Count > 1 ? string.Join(", ", kinds.Skip(1).Take(2)) : top.Title)), failing + fixes > 0,
                () => OpenIn.Url(top.Url), $"Open {top.Repo} #{top.Number}: {top.Title}\n{top.Help}");
        }
        var others = Store.Count(PullNeed.Unreviewed) + Store.Count(PullNeed.Checking);
        var stats = CodeRooms.Stats(($"{reviews}", "to review", false), ($"{failing}", "failing", true), ($"{fixes}", "to fix", true),
            ready == 0 && others > 0 ? ($"{others}", "waiting", false) : ($"{ready}", "ready", false));
        return CodeRooms.Page(Header(Store.Partial ? "Some are hidden" : ""), stats,
            CodeRooms.List(Store.Items, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, p => { _page = p; Rebuild(); }, i => Tall(i, now), i => Row(i, now), Store.Notice));
    }

    private FrameworkElement Tall(PullItem item, DateTime now)
    {
        var (_, after) = MergeOf(item);
        return CodeRooms.Tall(CodeRooms.Icon(item.Icon, item.Alert), item.Title, $"{OpsText.Repo(item.Repo)} #{item.Number} · {item.Reason}", () => OpenIn.Url(item.Url), $"{item.Repo} #{item.Number}: {item.Title}\n{item.Help}", alert: item.Alert,
            right: after ?? W.Number(DateText.Short(item.Updated, now), 12));
    }

    /// <summary>Merging needs a fresh view of the pull request, so it's offered only while GitHub answers.</summary>
    private (bool Merges, UIElement? Button) MergeOf(PullItem item)
    {
        var busy = Store.IsMerging(item);
        var merges = item.Method != null && (Store.Problem == null || busy);
        return (merges, busy ? Small("Merging") : !merges ? null : Confirm($"{item.Id} {item.Head}", "Merge", () => Store.Merge(item),
            item.Method switch { "SQUASH" => "Squash and merge?", "REBASE" => "Rebase and merge?", _ => "Merge now?" }));
    }

    private FrameworkElement Row(PullItem item, DateTime now)
    {
        var (merges, after) = MergeOf(item);
        return OpsUi.Row(OpsUi.Mark(item.Icon, item.Alert), W.Strong(item.Title), null, () => OpenIn.Url(item.Url), $"{item.Repo} #{item.Number}: {item.Title}\n{item.Help}", after,
            Small(OpsText.Clip(OpsText.Repo(item.Repo), 14)), merges ? null : Small(item.Need == PullNeed.Review ? DateText.Short(item.Updated, now) : item.Reason, item.Alert));
    }

    public static UIElement Options(PullRequestsStore store) => O.Toggle("Include reviews asked of your team", store.TeamReviews, store.SetTeamReviews);
}

internal sealed class CiRadarView(CiRadarStore store) : OpsView<CiRadarStore>(store)
{
    // Bars creep forward while something runs. Otherwise only the ages change.
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(Store.Runs.Any(r => r.Phase == BuildPhase.Running) ? 5 : 60);

    protected override UIElement Build()
    {
        var note = Store.Hidden > 0 ? Store.Hidden == 1 ? "1 repo hidden" : $"{Store.Hidden} repos hidden" : Store.Cut ? "Only the latest builds"
            : Store.Runs.Count > 4 ? $"+{Store.Runs.Count - 4} more" : "";
        if (Store.CheckedAt == null) return W.Frame(Header(), Hint(Store.Problem));
        TextBlock? notice = null;
        if (Store.Notice != null) { notice = Small(Store.Notice); notice.Foreground = Ui.Primary; notice.ToolTip = Store.Notice; }
        if (Store.Runs.Count == 0) return W.Frame(Header(note), notice ?? W.Empty("moon", "No builds today", Store.Quiet));
        var now = DateTime.UtcNow;
        return W.Frame(Header(note), W.Stack(5, [.. Store.Runs.Take(notice == null ? 4 : 3).Select(r => Row(r, now)), notice]));
    }

    private int _page;

    /// <summary>Small: the build that matters most. Large: how many of each, and every build with where it is or what broke.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        if (Store.CheckedAt == null) return W.Frame(Title(), State(room));
        if (Store.Runs.Count == 0) return W.Frame(room == Room.Small ? Title() : Header(), CodeRooms.State(room, "moon", Store.Notice ?? "No builds today", room == Room.Small ? OrAge(Store.Hidden > 0 ? "Some are hidden" : "New ones show up here") : Store.Quiet));
        var now = DateTime.UtcNow;
        List<BuildRun> Of(BuildPhase p) => [.. Store.Runs.Where(r => r.Phase == p)];
        List<BuildRun> failed = Of(BuildPhase.Failed), running = Of(BuildPhase.Running), waits = Of(BuildPhase.Approval), queued = Of(BuildPhase.Queued), passed = Of(BuildPhase.Passed);
        if (room == Room.Small)
        {
            var clock = Store.Clock(now);
            var run = failed.FirstOrDefault() ?? waits.FirstOrDefault() ?? running.MaxBy(r => r.Progress(clock) ?? 0) ?? queued.FirstOrDefault() ?? passed[0];
            var name = OpsText.Clip(OpsText.Repo(run.Repo), 16);
            FrameworkElement Picture(string icon, bool alert) { var i = Icons.Make(icon, 34, alert ? Ui.Alert : Ui.Primary); i.HorizontalAlignment = HorizontalAlignment.Left; i.Margin = new Thickness(0, 6, 0, 0); return i; }
            var (picture, caption, detail, alert) = run.Phase switch
            {
                BuildPhase.Failed => (Picture("error", true), failed.Count > 1 ? $"{failed.Count} builds failed" : $"{name} failed", failed.Count > 1 ? string.Join(", ", failed.Select(r => OpsText.Repo(r.Repo)).Distinct()) : run.Detail, true),
                BuildPhase.Approval => (Picture("shield", true), $"{name} waits", "Needs approval", true),
                BuildPhase.Running when run.Progress(clock) is { } p => (Left(CodeRooms.Ring(p, 62, Format.Percent(p))), name, running.Count > 1 ? $"{run.Workflow}, +{running.Count - 1} more" : run.Workflow, false),
                BuildPhase.Running => (Left(CodeRooms.Ring(0, 62, OpsText.Minutes((clock - run.Started).TotalSeconds))), name, running.Count > 1 ? $"{run.Workflow}, +{running.Count - 1} more" : run.Workflow, false),
                BuildPhase.Queued => (Picture("clock", false), $"{name} queued", run.Workflow, false),
                _ => (Picture("check", false), Store.Hidden > 0 ? "Builds passed" : "All builds passed", $"{name}, {DateText.Short(run.Updated, now)} ago", false),
            };
            if (run.Phase == BuildPhase.Passed && DateText.Short(run.Updated, now) == "now") detail = $"{name}, just now";
            return CodeRooms.Small(Title(), picture, null, caption, OrAge(Store.Notice ?? detail), alert, () => OpenIn.Url(run.Url), run.Help);
            static FrameworkElement Left(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Left; e.Margin = new Thickness(0, 2, 0, 0); return e; }
        }
        var note = Store.Hidden > 0 ? Store.Hidden == 1 ? "1 repo hidden" : $"{Store.Hidden} repos hidden" : Store.Cut ? "Only the latest builds" : "";
        var stats = CodeRooms.Stats(($"{failed.Count}", "failed", true), ($"{running.Count}", "running", false), ($"{queued.Count + waits.Count}", "waiting", waits.Count > 0), ($"{passed.Count}", "passed", false));
        return CodeRooms.Page(Header(note), stats, CodeRooms.List(Store.Runs, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, p => { _page = p; Rebuild(); }, r => Tall(r, now), r => Row(r, now), Store.Notice));
    }

    private FrameworkElement Tall(BuildRun run, DateTime now)
    {
        var mark = run.Phase switch
        {
            BuildPhase.Failed => CodeRooms.Icon("x", true), BuildPhase.Approval => CodeRooms.Icon("shield", true), BuildPhase.Running => CodeRooms.Light(W.PulsingDot()), BuildPhase.Queued => CodeRooms.Icon("clock"), _ => CodeRooms.Icon("check"),
        };
        FrameworkElement value = W.Number(DateText.Short(run.Updated, now), 12);
        if (run.Phase == BuildPhase.Queued) value = W.Number("Queued", 12);
        if (run.Phase == BuildPhase.Approval) value = W.Number("Needs approval", 12, Ui.Alert);
        if (run.Phase == BuildPhase.Running)
        {
            var clock = Store.Clock(now);
            var elapsed = (clock - run.Started).TotalSeconds;
            var time = W.Number(run.Typical is not { } typical ? OpsText.Minutes(elapsed) : elapsed > typical ? $"{OpsText.Minutes(elapsed)}, slow" : $"{OpsText.Minutes(elapsed)} of {OpsText.Minutes(typical)}", 12);
            time.TextAlignment = TextAlignment.Right;
            var bar = run.Progress(clock) is { } p ? W.MeterBar(p) : null;
            if (bar != null) bar.Width = 84;
            value = W.Stack(5, time, bar);
        }
        return CodeRooms.Tall(mark, OpsText.Repo(run.Repo), run.Detail, () => OpenIn.Url(run.Url), run.Help, alert: run.Phase == BuildPhase.Failed, right: [value, RerunOf(run)]);
    }

    private UIElement? RerunOf(BuildRun run) => run is not { Phase: BuildPhase.Failed, BrokenFile: false } || Store.Problem != null ? null
        : Store.IsRerunning(run) ? Small("Starting") : Confirm($"{run.Id} {run.Attempt}", "Rerun", () => Store.Rerun(run), "Rerun failed?");

    private FrameworkElement Row(BuildRun run, DateTime now)
    {
        var mark = run.Phase switch
        {
            BuildPhase.Failed => OpsUi.Mark("x", true), BuildPhase.Approval => OpsUi.Mark("shield", true), BuildPhase.Running => OpsUi.Pulse(),
            BuildPhase.Queued => OpsUi.Mark("clock"), _ => OpsUi.Mark("check"),
        };
        UIElement? bar = null, value;
        switch (run.Phase)
        {
            case BuildPhase.Running:
                var clock = Store.Clock(now);
                var elapsed = (clock - run.Started).TotalSeconds;
                if (run.Progress(clock) is { } p && run.Typical is { } typical)
                {
                    bar = W.MeterBar(p);
                    ((FrameworkElement)bar).Width = 54;
                    value = OpsUi.Value(elapsed > typical ? $"{OpsText.Minutes(elapsed)}, slow" : $"{OpsText.Minutes(elapsed)} of {OpsText.Minutes(typical)}");
                }
                else value = OpsUi.Value(OpsText.Minutes(elapsed));
                break;
            case BuildPhase.Queued: value = OpsUi.Value("Queued"); break;
            case BuildPhase.Approval: value = Small("Needs approval", true); break;
            default: value = OpsUi.Value(DateText.Short(run.Updated, now)); break;
        }
        return OpsUi.Row(mark, W.Strong(OpsText.Clip(OpsText.Repo(run.Repo), 16)), run.Detail, () => OpenIn.Url(run.Url), run.Help, RerunOf(run), bar, value);
    }
}

internal sealed class NextTicketView(NextTicketStore store) : OpsView<NextTicketStore>(store)
{
    protected override UIElement Build()
    {
        if (Store.CheckedAt == null) return W.Frame(Header(), Hint(Store.Problem));
        var note = Store.Missing is { } m ? $"{m.Service}: {char.ToLowerInvariant(m.Short[0])}{m.Short[1..]}" : Store.Partial ? "Some are hidden" : Store.Total > 1 ? $"{Store.Total}{(Store.More ? "+" : "")} open" : "";
        var header = Header(note, Store.Missing?.NeedsYou == true, Store.Missing?.Text);
        if (Store.Tickets.Count == 0) return W.Frame(header, Store.Missing != null ? Hint(Store.Missing) : W.Empty("check", "Nothing assigned to you",
            Store.Partial ? "But GitHub hid some repositories. An organization may want you to sign in again." : "New issues show up here when someone assigns them."));
        var now = DateTime.UtcNow;
        var body = new DockPanel { LastChildFill = false };
        var first = First(Store.Tickets[0], now);
        DockPanel.SetDock(first, Dock.Top);
        body.Children.Add(first);
        var rest = W.Stack(0, [.. Store.Tickets.Skip(1).Take(3).Select(t => Row(t, now, NumberWidth(Store.Tickets.Skip(1).Take(3))))]);
        DockPanel.SetDock(rest, Dock.Bottom);
        body.Children.Add(rest);
        return W.Frame(header, body);
    }

    private int _page;

    /// <summary>Small: the one to pick up next. Large: that one in full, and the ones after it.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        if (Store.CheckedAt == null) return W.Frame(Title(), State(room));
        var note = Store.Missing is { } m ? $"{m.Service}: {char.ToLowerInvariant(m.Short[0])}{m.Short[1..]}" : Store.Partial ? "Some are hidden" : Store.Total > 1 ? $"{Store.Total}{(Store.More ? "+" : "")} open" : "";
        var header = room == Room.Small ? Title() : Header(note, Store.Missing?.NeedsYou == true, Store.Missing?.Text);
        if (Store.Tickets.Count == 0)
            return W.Frame(header, CodeRooms.State(room, Store.Missing != null ? "question" : "check", Store.Missing != null ? $"Couldn't check {Store.Missing.Service}" : "Nothing assigned to you",
                Store.Missing?.Text ?? (Store.Partial ? "But GitHub hid some repositories. An organization may want you to sign in again." : room == Room.Small ? OrAge("All clear") : "New issues show up here when someone assigns them.")));
        var now = DateTime.UtcNow;
        var t = Store.Tickets[0];
        var (reasons, pressing) = (NextTicketStore.Reasons(t, now), NextTicketStore.Pressing(t, now));
        var name = $"{t.Place} {t.Number}: {t.Title}";
        if (room == Room.Small)
        {
            // When it's due says more than how important it is.
            var why = reasons.FirstOrDefault(r => r.Contains("due", StringComparison.Ordinal)) ?? reasons.FirstOrDefault() ?? t.Place;
            return CodeRooms.Small(header, null, CodeRooms.Hero(t.Number, size: 24), t.Title, OrAge(OpsText.FirstUpper(why)), open: () => OpenIn.Url(t.Url), tip: name, lines: 3, alertDetail: pressing);
        }
        var place = Ui.Text($"{t.Number} · {t.Place}", 11.5, Ui.Secondary);
        var title = W.Wrapped(t.Title, 18, lines: 2);
        (title.FontWeight, title.FontFamily, title.LineHeight) = (FontWeights.SemiBold, Ui.Display, 23);
        title.MaxHeight = 46;
        var open = W.Flat(W.Stack(2, place, title), () => OpenIn.Url(t.Url), name);
        open.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        open.ToolTip = name;
        var because = Ui.Text(reasons.Count == 0 ? $"Updated {(DateText.Short(t.Updated, now) is "now" ? "just now" : DateText.Short(t.Updated, now) + " ago")}" : OpsText.FirstUpper(string.Join(", ", reasons)), 12, pressing ? Ui.Alert : Ui.Primary, FontWeights.Medium);
        because.VerticalAlignment = VerticalAlignment.Center;
        var rest = Store.Tickets.Skip(1).ToList();
        var line = W.Split(because, CopyBranch(t));
        line.Margin = new Thickness(0, 8, 0, 0);
        var top = CodeRooms.Pile(open, line, rest.Count == 0 ? null : CodeRooms.Hairline(12, 10), rest.Count == 0 ? null : Ui.Text("After that", 11, Ui.Secondary, FontWeights.SemiBold));
        var wide = NumberWidth(rest);
        title.Measure(new Size(326, 60));
        var used = 15 + 2 + title.DesiredSize.Height + 8 + 18 + 23 + 15;
        return CodeRooms.Page(header, top, rest.Count == 0 ? new Border() : CodeRooms.List(rest, CodeRooms.LargeBody - used - 8, _page, p => { _page = p; Rebuild(); }, x => Tall(x, now), x => Row(x, now, wide)), 8);
    }

    private static FrameworkElement Tall(Ticket t, DateTime now) => CodeRooms.Tall(null, t.Title, $"{t.Number} · {t.Place}", () => OpenIn.Url(t.Url), $"{t.Place} {t.Number}: {t.Title}",
        right: W.Number(NextTicketStore.Reasons(t, now).LastOrDefault() ?? DateText.Short(t.Updated, now), 11.5, NextTicketStore.Pressing(t, now) ? Ui.Alert : Ui.Secondary));

    /// <summary>Kept, so it can go on saying "Copied" through a redraw.</summary>
    private Button CopyBranch(Ticket t)
    {
        var copy = Keep("copy.branch", () => { Button? me = null; return me = W.Copy("Copy branch name", () => (string)me!.Tag); });
        copy.Tag = copy.ToolTip = t.Branch;
        copy.IsEnabled = t.Branch.Length > 0;
        return copy;
    }

    private FrameworkElement First(Ticket t, DateTime now)
    {
        var title = Ui.Text(t.Title, 14.5, null, FontWeights.SemiBold);
        var name = $"{t.Place} {t.Number}: {t.Title}";
        var open = W.Flat(title, () => OpenIn.Url(t.Url), name);
        open.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        open.Height = 20;
        open.ToolTip = name;

        var copy = CopyBranch(t);

        var reasons = NextTicketStore.Reasons(t, now);
        FrameworkElement Meta(string place, int count)
        {
            var why = Small(string.Join(", ", reasons.Take(count)), NextTicketStore.Pressing(t, now));
            if (!NextTicketStore.Pressing(t, now)) why.Foreground = Ui.Primary;
            return W.Line(6, W.Quiet(place), why);
        }
        // The place and then the last reason give way when the line gets long.
        var meta = OpsUi.FirstThatFits(200, () => Meta($"{t.Number}  {OpsText.Clip(t.Place, 16)}", 3), () => Meta(t.Number, 3), () => Meta(t.Number, 2), () => Meta(t.Number, 1));
        var line = W.Split(meta, copy);
        line.Height = 18;
        return W.Stack(3, open, line);
    }

    /// <summary>Wide enough for the longest number, so the titles line up.</summary>
    private static double NumberWidth(IEnumerable<Ticket> tickets) => tickets.Select(t => { var n = OpsUi.Value(t.Number); n.Measure(new Size(200, 20)); return Math.Ceiling(n.DesiredSize.Width); }).DefaultIfEmpty(0).Max();

    private static FrameworkElement Row(Ticket t, DateTime now, double wide)
    {
        var number = OpsUi.Value(t.Number);
        number.Width = wide;
        return OpsUi.Row(number, W.Body(t.Title), null, () => OpenIn.Url(t.Url), $"{t.Place} {t.Number}: {t.Title}", null,
            Small(NextTicketStore.Reasons(t, now).FirstOrDefault() ?? DateText.Short(t.Updated, now), NextTicketStore.Pressing(t, now)));
    }
}

internal sealed class DeployBoardView(DeployBoardStore store) : OpsView<DeployBoardStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(Store.Deploys.Any(d => d.Phase == DeployPhase.Building) ? 10 : 60);

    protected override UIElement Build()
    {
        if (Store.CheckedAt == null) return W.Frame(Header(), Hint(Store.Problem));
        var note = Store.ClosedTeams > 0 ? DeployBoardStore.HiddenText(Store.ClosedTeams) : Store.Deploys.Count > 5 ? $"+{Store.Deploys.Count - 5} more" : "";
        if (Store.Deploys.Count == 0)
            return W.Frame(Header(note), W.Empty("package", "No production deploys yet", Store.ClosedTeams > 0 ? "One of your teams wants you to sign in to Vercel again." : "Projects show up here after their first one."));
        var now = DateTime.UtcNow;
        return W.Frame(Header(note), W.Stack(1, [.. Store.Deploys.Take(5).Select(d => Row(d, now))]));
    }

    private int _page;

    /// <summary>Small: a tile for each project and what needs a look. Large: how many of each, and what went out last in every project.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        if (Store.CheckedAt == null) return W.Frame(Title(), State(room));
        var note = Store.ClosedTeams > 0 ? DeployBoardStore.HiddenText(Store.ClosedTeams) : "";
        if (Store.Deploys.Count == 0)
            return W.Frame(room == Room.Small ? Title() : Header(note), CodeRooms.State(room, "package", room == Room.Small ? "No deploys yet" : "No production deploys yet",
                room == Room.Small ? OrAge(note.Length > 0 ? note : "Projects show up here") : Store.ClosedTeams > 0 ? "One of your teams wants you to sign in to Vercel again." : "Projects show up here after their first one."));
        var now = DateTime.UtcNow;
        List<Deploy> building = [.. Store.Deploys.Where(d => d.Phase == DeployPhase.Building)], bad = [.. Store.Deploys.Where(d => d.Alert)];
        var live = Store.Deploys.Count(d => d.Phase == DeployPhase.Live);
        if (room == Room.Small)
        {
            var tiles = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (var d in Store.Deploys.Take(12)) { var tile = Tile(d.Phase, 17); tile.Margin = new Thickness(0, 0, 5, 5); tile.ToolTip = $"{d.Project}, {Store.State(d, now)}"; tiles.Children.Add(tile); }
            var top = bad.FirstOrDefault() ?? building.FirstOrDefault() ?? Store.Deploys[0];
            var name = OpsText.Clip(top.Project, 16);
            var (caption, detail) = bad.Count > 1 ? ($"{bad.Count} need you", string.Join(", ", bad.Select(d => d.Project))) : bad.Count == 1 ? ($"{name} {(top.Phase == DeployPhase.Blocked ? "blocked" : "failed")}", Ago(top))
                : building.Count > 0 ? ($"{name}", building.Count > 1 ? $"Building, +{building.Count - 1} more" : Store.State(top, now)) : (OpsText.FirstUpper(DeployBoardStore.Settled(Store.Deploys, Store.ClosedTeams)), $"{name}, {Ago(top)}");
            return CodeRooms.Small(Title(), tiles, null, caption, OrAge(detail), bad.Count > 0, () => OpenIn.Url(top.Url), TipOf(top));
            string Ago(Deploy d) => DateText.Short(d.Created, now) is var s && s == "now" ? "just now" : $"{s} ago";
        }
        var stats = CodeRooms.Stats(($"{building.Count}", "building", false), ($"{bad.Count}", "failed", true), ($"{live}", "live", false), ($"{Store.Deploys.Count - building.Count - bad.Count - live}", "on hold", false));
        return CodeRooms.Page(Header(note), stats, CodeRooms.List(Store.Deploys, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, p => { _page = p; Rebuild(); }, d => Tall(d, now), d => Row(d, now)));
    }

    private FrameworkElement Tall(Deploy d, DateTime now)
    {
        var mark = d.Phase switch
        {
            DeployPhase.Building => CodeRooms.Light(W.PulsingDot()), DeployPhase.Failed => CodeRooms.Icon("x", true), DeployPhase.Blocked => CodeRooms.Icon("shield", true),
            DeployPhase.Staged => CodeRooms.Icon("pause"), DeployPhase.Live => CodeRooms.Icon("check"), _ => CodeRooms.Icon("minus"),
        };
        var from = string.Join(", ", new[] { d.Branch, d.Who }.OfType<string>());
        var message = d.Message?.Split('\n', '\r')[0];
        return CodeRooms.Tall(mark, d.Project, string.IsNullOrEmpty(message) ? from : from.Length == 0 ? message : $"{message} · {d.Who ?? d.Branch}", () => OpenIn.Url(d.Url), TipOf(d), right: W.Number(Store.State(d, now), 12, d.Alert ? Ui.Alert : Ui.Secondary));
    }

    private static string TipOf(Deploy d)
    {
        var message = d.Message?.Split('\n', '\r')[0];
        return string.Join("\n", new[] { d.Project, string.IsNullOrEmpty(message) ? null : OpsText.Clip(message, 90), $"Deployed {OpsText.Day(DateOnly.FromDateTime(d.Created.ToLocalTime()))}, {OpsText.Time(d.Created)}" }.OfType<string>());
    }

    private FrameworkElement Row(Deploy d, DateTime now)
    {
        var mark = d.Phase switch
        {
            DeployPhase.Building => OpsUi.Pulse(), DeployPhase.Failed => OpsUi.Mark("x", true), DeployPhase.Blocked => OpsUi.Mark("shield", true),
            DeployPhase.Staged => OpsUi.Mark("pause"), DeployPhase.Live => OpsUi.Mark("check"), _ => OpsUi.Mark("minus"),
        };
        return OpsUi.Row(mark, W.Strong(OpsText.Clip(d.Project, 20)), string.Join(", ", new[] { d.Branch, d.Who }.OfType<string>()), () => OpenIn.Url(d.Url), TipOf(d), null, OpsUi.Value(Store.State(d, now), d.Alert));
    }

    /// <summary>One tile per project: solid when it's live, lit when it failed, an outline while it builds.</summary>
    public static object Tiles(IReadOnlyList<DeployPhase> phases)
    {
        var shown = phases.Take(9).ToList();
        var columns = shown.Count <= 1 ? 1 : shown.Count <= 4 ? 2 : 3;
        double size = columns switch { 1 => 44, 2 => 30, _ => 21 };
        var all = W.Stack(7, [.. shown.Chunk(columns).Select(row => W.Line(7, [.. row.Select(p => Tile(p, size))]))]);
        all.HorizontalAlignment = HorizontalAlignment.Center;
        all.VerticalAlignment = VerticalAlignment.Center;
        return all;
    }

    private static Rectangle Tile(DeployPhase phase, double size)
    {
        var r = new Rectangle { Width = size, Height = size, RadiusX = size * 0.27, RadiusY = size * 0.27 };
        if (phase == DeployPhase.Building) { r.Stroke = Ui.White(0.9); r.StrokeThickness = 1.4; r.StrokeDashArray = [2.2, 1.8]; }
        else r.Fill = phase switch { DeployPhase.Failed or DeployPhase.Blocked => Ui.Alert, DeployPhase.Live => Ui.White(0.88), _ => Ui.White(0.3) };
        return r;
    }
}

internal sealed class ErrorPulseView(ErrorPulseStore store) : OpsView<ErrorPulseStore>(store)
{
    private const double EventsWidth = 40, UsersWidth = 36;

    protected override UIElement Build()
    {
        if (Store.CheckedAt == null) return W.Frame(Header(), Hint(Store.Problem));
        var header = Header(Store.Trends, Store.Count(ErrorTrend.Rising) + Store.Count(ErrorTrend.New) > 0);
        if (Store.Issues.Count == 0)
            return W.Frame(header, Store.Blank ? W.Empty("question", "No issues found", "Sentry has none from the last 90 days for this token. If you expected some, check what it can see.")
                : W.Empty("check", "No errors in 24 hours", "Nothing unresolved happened in any project this token can see."));
        static TextBlock Title(string text, double width = double.NaN) =>
            new() { Text = text, FontSize = 10.5, FontFamily = Ui.Font, Foreground = Ui.Tertiary, Width = width, TextAlignment = double.IsNaN(width) ? TextAlignment.Left : TextAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis };
        var titles = W.Split(Title(Store.Range), W.Line(0, Title("Events", EventsWidth), Title("Users", UsersWidth)));
        titles.Height = 14;
        titles.Margin = new Thickness(0, 7, 0, 3);
        var now = DateTime.UtcNow;
        return W.Frame(header, W.Stack(0, [titles, .. Store.Issues.Take(4).Select(i => Row(i, now))]), 0);
    }

    private int _page;

    /// <summary>Small: errors in a day and whether they rise. Large: the whole day as a chart, and each issue with its own.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        if (Store.CheckedAt == null) return W.Frame(Title(), State(room));
        var worse = Store.Count(ErrorTrend.Rising) + Store.Count(ErrorTrend.New) > 0;
        if (Store.Issues.Count == 0)
            return W.Frame(room == Room.Small ? Title() : Header(), Store.Blank ? CodeRooms.State(room, "question", "No issues found", room == Room.Small ? "Check what the token can see" : "Sentry has none from the last 90 days for this token. If you expected some, check what it can see.")
                : CodeRooms.State(room, "check", "No errors in 24 hours", room == Room.Small ? OrAge("All quiet") : "Nothing unresolved happened in any project this token can see."));
        var now = DateTime.UtcNow;
        var events = Format.Compact(Store.Events) + (Store.Capped ? "+" : "");
        var pulse = Store.Pulse();
        if (room == Room.Small)
        {
            var line = W.SparkLine(pulse, 1.6);
            line.Height = 26;
            line.Margin = new Thickness(0, 2, 0, 0);
            var top = Store.Issues[0];
            return CodeRooms.Small(Title(), line, CodeRooms.Hero(events, size: 38), worse ? OpsText.FirstUpper(Store.Trends) : "errors in a day", OrAge(worse ? "errors in a day" : Store.Trends.Length > 0 ? Store.Trends : "None are rising"), worse,
                () => OpenIn.Url(top.Url), top.Help(now));
        }
        var words = W.Stack(0, Ui.Text("events in 24 hours", 11.5, Ui.Secondary), Ui.Text(Store.Trends.Length > 0 ? OpsText.FirstUpper(Store.Trends) : "None are rising", 11.5, worse ? Ui.Alert : Ui.Primary, FontWeights.SemiBold));
        words.Margin = new Thickness(0, 0, 0, 5);
        words.VerticalAlignment = VerticalAlignment.Bottom;
        var people = W.Stack(0, Ui.Text("issues", 11.5, Ui.Secondary), Ui.Text($"{Store.Issues.Count}{(Store.Capped ? "+" : "")}", 11.5, null, FontWeights.SemiBold));
        foreach (TextBlock t in people.Children) t.TextAlignment = TextAlignment.Right;
        people.VerticalAlignment = VerticalAlignment.Bottom;
        people.Margin = new Thickness(0, 0, 0, 5);
        var head = W.Split(W.Line(10, CodeRooms.Hero(events, size: 36), words), people);
        var chart = CodeRooms.Chart(pulse, 46, "24 hours ago", "now");
        return CodeRooms.Page(Header(), W.Stack(6, head, chart), CodeRooms.List(Store.Issues, CodeRooms.LargeBody - 126, _page, p => { _page = p; Rebuild(); }, i => Tall(i, now), i => Row(i, now)), 12);
    }

    private static FrameworkElement Tall(ErrorIssue i, DateTime now)
    {
        var spark = W.SparkLine(i.Hours, 1.3);
        (spark.Width, spark.Height) = (52, 20);
        var word = i.Trend switch { ErrorTrend.Rising => "Rising", ErrorTrend.New => "New", ErrorTrend.Back => "Came back", _ => "Steady" };
        var count = W.Number(Format.Compact(i.Events), 13, Ui.Primary);
        (count.Width, count.TextAlignment) = (38, TextAlignment.Right);
        return CodeRooms.Tall(null, i.Title, string.Join(" · ", new[] { word, i.Project, i.Users == 1 ? "1 user" : $"{Format.Compact(i.Users)} users" }.Where(s => s.Length > 0)), () => OpenIn.Url(i.Url), i.Help(now), i.Trend != ErrorTrend.Steady, i.Trend is ErrorTrend.Rising or ErrorTrend.New, spark, count);
    }

    private static FrameworkElement Row(ErrorIssue i, DateTime now)
    {
        var mark = i.Trend switch { ErrorTrend.Rising => OpsUi.Mark("up", true), ErrorTrend.New => OpsUi.Mark("plus", true), ErrorTrend.Back => OpsUi.Mark("undo"), _ => OpsUi.Mark("minus") };
        var spark = W.SparkLine(i.Hours, 1.2);
        (spark.Width, spark.Height) = (40, 13);
        return OpsUi.Row(mark, i.Trend == ErrorTrend.Steady ? W.Body(i.Title) : W.Strong(i.Title), null, () => OpenIn.Url(i.Url), i.Help(now), null,
            W.Line(0, spark, OpsUi.Value(Format.Compact(i.Events), width: EventsWidth), OpsUi.Value(Format.Compact(i.Users), width: UsersWidth)));
    }
}
