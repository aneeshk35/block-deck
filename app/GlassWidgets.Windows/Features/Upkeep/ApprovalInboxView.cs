using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Upkeep;

namespace GlassWidgets.Windows.Features.Upkeep;

internal sealed class ApprovalInboxView(ApprovalInboxStore store) : FeatureView<ApprovalInboxStore>(store)
{
    private const double BoxWidth = 308, TextWidth = BoxWidth - 18, LineHeight = 14;

    /// <summary>The question on show and since when. A new one can slide in under the pointer, so its buttons wait a moment.</summary>
    private string? _asked;
    private long _since;

    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    protected override UIElement Build()
    {
        if (Store.Current is { } ask) return W.Frame(Header(), Question(ask, 3), 7);
        return W.Frame(Header(), Store.Waiting.Count > 0 ? List() : Quiet(Room.Medium));
    }

    protected override UIElement? Build(Room room) => room switch { Room.Small => Small(), Room.Large => Large(), _ => null };

    // ---- Small: who asks for what. Answering takes more room than this, so its button opens the whole request.

    private UIElement Small()
    {
        if (Store.Current is { } ask)
        {
            var next = Store.Asks.Count > 1 ? W.Flat(W.Line(2, W.Number($"{Store.Asks.IndexOf(ask) + 1}/{Store.Asks.Count}"), Icons.Make("chevronRight", 7, Ui.Secondary)), Store.ShowNext, "Next question") : null;
            var icon = Icons.Make("shield", 24, Ui.Alert);
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            return Parts.Small(next == null ? W.Header("approvalInbox") : W.HeaderNamed("Approvals", "shield", next), icon, new Border { Height = 1 }, Parts.Headline(Store.NameOf(ask), 16, 1), Ui.Text(ask.Title, 11.5, Ui.Alert), new Border { Height = 3 },
                W.Chip("Review", () => { if (!Store.IsSample) ApprovalReview.Show(ask, Store); }, prominent: true, tip: "See the whole request and answer it"));
        }
        var waiting = Store.Waiting;
        if (waiting.Count == 0) return W.Frame(W.Header("approvalInbox"), Quiet(Room.Small));
        var first = waiting[0];
        var words = Parts.Small(W.Header("approvalInbox"), Parts.Big($"{waiting.Count}", color: Ui.Alert), W.Strong(waiting.Count == 1 ? $"{first.Name} needs you" : "agents need you"), W.Quiet(waiting.Count == 1 ? ApprovalInboxStore.Wants(first) : first.Name + " first"));
        var all = W.Flat(words, () => Store.Focus(first), $"Go to {first.Name}");
        (all.HorizontalContentAlignment, all.ToolTip) = (HorizontalAlignment.Stretch, "Go to this session");
        words.Height = 132;
        return all;
    }

    // ---- Large: the request with more of it in sight, then every agent that's open.

    private UIElement Large()
    {
        List<(string, FrameworkElement)> rows = [];
        var ask = Store.Current;
        foreach (var other in Store.Asks.Where(a => a != ask))
            rows.Add(("Also asking", Parts.Two(Store.NameOf(other), other.Title, Mark.Colored(Ui.Alert), () => Store.Show(other), "Show this question", alert: true)));
        var now = DateTime.UtcNow;
        foreach (var s in Store.Waiting) rows.Add(("Waiting for you", Agent(s, now)));
        foreach (var s in Store.Sessions.Where(s => s.State == AgentState.Working)) rows.Add(("Working", Agent(s, now)));
        foreach (var s in Store.Sessions.Where(s => s.State == AgentState.Idle)) rows.Add(("Done for now", Agent(s, now)));
        if (ask == null && rows.Count == 0) return W.Frame(Header(), Quiet(Room.Large));

        UIElement? setup = Store.Installed || ask != null ? null : W.Split(W.Quiet("Want to answer from here?"), W.Chip("Set up", () => Parts.ShowOptions("approvalInbox")));
        var room = Parts.LargeBody - (setup == null ? 0 : 26);
        if (ask != null)
        {
            var lines = Math.Clamp(Lines(ask), 3, rows.Count == 0 ? 14 : 9);
            // Name, box, buttons and the gaps between.
            var question = Question(ask, lines);
            room -= 16 + LineHeight * lines + 10 + 18 + 14 + 29;
            return W.Frame(Header(), Parts.Over(rows.Count == 0 ? question : W.Stack(14, question, Parts.Rule(), Parts.Fill(room, 2, rows)), setup));
        }
        var status = Store.Waiting.Count == 0 ? W.Line(10, Icons.Make("check", 18), Parts.Headline("Nothing needs you", 17, 1)) : W.Line(8, Parts.Big($"{Store.Waiting.Count}", size: 30, color: Ui.Alert), Parts.Headline(Store.Waiting.Count == 1 ? "agent needs you" : "agents need you", 17, 1));
        status.Height = 34;
        return W.Frame(Header(), Parts.Over(W.Stack(12, status, Parts.Fill(room - 46, 2, rows)), setup));
    }

    private FrameworkElement Agent(LiveSession s, DateTime now)
    {
        var (waiting, working) = (s.State == AgentState.Waiting, s.State == AgentState.Working);
        var what = waiting ? ApprovalInboxStore.Wants(s) : working ? s.Action ?? "Working" : "Finished its turn";
        var where = s.Title != null && s.Project.Length > 0 ? s.Project : s.Codex ? "Codex" : null;
        return Parts.Two(s.Name, where == null ? what : $"{what} · {where}", waiting ? Mark.Colored(Ui.Alert) : working ? Mark.Pulsing : Mark.Colored(Ui.Tertiary), () => Store.Focus(s), "Go to this session", waiting, false,
            s.Updated == DateTime.MinValue ? null : W.Number(Words.Elapsed(s.Updated, now)));
    }

    private FrameworkElement Header()
    {
        UIElement? extra = null;
        if (Store.Asks.Count > 1 && Store.Current is { } c)
        {
            var next = W.Flat(W.Line(3, W.Number($"{Store.Asks.IndexOf(c) + 1} of {Store.Asks.Count}"), Icons.Make("chevronRight", 7, Ui.Secondary)), Store.ShowNext, "Next question");
            next.ToolTip = "Next question";
            extra = next;
        }
        else if (Store.Current != null && Store.Waiting.Count > 0) extra = W.Quiet($"+{Store.Waiting.Count} more waiting");
        return W.Header("approvalInbox", extra);
    }

    // ---- The question itself. Allow is only offered next to the complete request.

    private static TextBlock Request(string text)
    {
        var t = Parts.Mono(text, 10.5);
        t.TextWrapping = TextWrapping.Wrap;
        t.LineHeight = LineHeight;
        t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        t.VerticalAlignment = VerticalAlignment.Top;
        return t;
    }

    /// <summary>How many lines the whole request takes. Measured a little narrower than it's drawn.</summary>
    private static int Lines(AgentAsk ask)
    {
        // Long text can't fit, and measuring it on every redraw would be slow.
        if (ask.Brief.Length >= 1000) return int.MaxValue;
        var t = Request(ask.Brief);
        t.Measure(new Size(TextWidth - 8, double.PositiveInfinity));
        return (int)Math.Ceiling((t.DesiredSize.Height - 1) / LineHeight);
    }

    /// <summary>Whether every character shows in the box.</summary>
    private static bool Fits(AgentAsk ask, int lines) => ask.Title.Length <= 32 && Lines(ask) <= lines;

    private UIElement Question(AgentAsk ask, int lines)
    {
        if (_asked != ask.Id)
        {
            (_asked, _since) = (ask.Id, Environment.TickCount64);
            if (!Store.IsSample) W.Later(0.75, Queue);
        }
        var ready = Store.IsSample || Environment.TickCount64 - _since >= 700;
        void Act(ApprovalBox.Reply reply) { if (ready) Store.Answer(ask.Id, reply); }
        void There() { var session = Store.SessionOf(ask); Store.Answer(ask.Id, ApprovalBox.Reply.None); Store.Focus(session); }

        var fits = Fits(ask, lines);
        var name = W.Row(Words.Cut(Store.NameOf(ask), Math.Clamp(46 - ask.Title.Length, 12, 28)), ask.Title, onClick: There, tip: "Go to this session and answer there");
        name.Height = 16;
        var text = Request(fits ? ask.Brief : Words.Start(ask.Brief, 1000));
        text.MaxHeight = LineHeight * lines;
        text.TextTrimming = TextTrimming.CharacterEllipsis;
        var box = new Border { Child = text, Background = Ui.Chip, CornerRadius = new CornerRadius(8), Padding = new Thickness(9, 5, 9, 5), Height = LineHeight * lines + 10, ToolTip = fits ? Words.Start(ask.Full, 1000) : "Use Read it all to see the rest" };
        var buttons = W.Split(W.Line(6,
            fits ? W.Chip("Allow once", () => Act(ApprovalBox.Reply.Allow), prominent: true) : W.Chip("Read it all", () => { if (ready && !Store.IsSample) ApprovalReview.Show(ask, Store); }, "zoom", prominent: true),
            W.Chip("Deny", () => Act(ApprovalBox.Reply.Deny))), W.Chip("Answer there", () => { if (ready) There(); }));
        buttons.Opacity = ready ? 1 : 0.5;
        return W.Stack(7, name, box, buttons);
    }

    // ---- Agents that wait, and nothing

    private UIElement List()
    {
        var rows = Store.Waiting;
        var room = Store.Installed ? 5 : 4;
        var cut = rows.Count > room ? room - 1 : rows.Count;
        var now = DateTime.UtcNow;
        var list = W.Stack(1, [.. rows.Take(cut).Select(s => W.Row(Words.Cut(s.Name, 24), ApprovalInboxStore.Wants(s), Mark.Colored(Ui.Alert), s.Updated == DateTime.MinValue ? null : Words.Elapsed(s.Updated, now), onClick: () => Store.Focus(s), tip: "Go to this session"))]);
        if (rows.Count > cut) list.Children.Add(Parts.More($"+{rows.Count - cut} more"));
        if (Store.Installed) return list;
        var setup = W.Split(W.Quiet("Want to answer from here?"), W.Chip("Set up", () => Parts.ShowOptions("approvalInbox")));
        var all = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(setup, Dock.Bottom);
        all.Children.Add(setup);
        all.Children.Add(list);
        return all;
    }

    private UIElement Quiet(Room room)
    {
        if (!Store.Loaded) return Parts.Nothing(room, "shield", "Looking for agents");
        var n = Store.Working;
        return Parts.Nothing(room, "check", "Nothing needs you", n > 0 ? $"{Words.Count(n, "agent is", "agents are")} working." : room == Room.Small ? null : "Questions from your agents show up here.");
    }
}

/// <summary>A window with the complete request, for ones too long for the widget.</summary>
internal static class ApprovalReview
{
    private const int Most = 200_000;
    private static Window? _open;

    public static void Show(AgentAsk ask, ApprovalInboxStore store)
    {
        _open?.Close();
        var w = _open = OptionsWindow.Make("Permission question", new Border());
        // Allow is only offered once the end of the request has been on screen, and never for one that isn't shown whole.
        var (opened, readAll, whole) = (Environment.TickCount64, false, ask.Full.Length <= Most);

        var title = Ui.Text($"{store.NameOf(ask)}: {char.ToLowerInvariant(ask.Title[0])}{ask.Title[1..]}", 14, null, FontWeights.SemiBold);
        title.TextWrapping = TextWrapping.Wrap;
        title.TextTrimming = TextTrimming.None;
        var lines = Words.Count(ask.Full.Count(c => c == '\n') + 1, "line", "lines");
        var text = Parts.Mono(Words.Start(ask.Full, Most), 12);
        text.TextWrapping = TextWrapping.Wrap;
        var scroll = new ScrollViewer { Content = text, Padding = new Thickness(12), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var footer = new ContentControl { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };

        void Foot()
        {
            void Act(ApprovalBox.Reply reply) { store.Answer(ask.Id, reply); w.Close(); }
            if (!store.Asks.Any(a => a.Id == ask.Id)) { footer.Content = W.Split(O.Note("This question is closed. If it still needs an answer, Claude Code asks for it."), O.Button("Close", w.Close)); return; }
            var ready = Environment.TickCount64 - opened >= 700;
            footer.Content = W.Split(O.Note(!whole ? "This is too long to show here in full. Close this and choose Answer there." : readAll ? "Allow covers this one request only." : "Scroll to the end to allow this."),
                O.Button("Deny", () => Act(ApprovalBox.Reply.Deny), enabled: ready), O.Button("Allow once", () => Act(ApprovalBox.Reply.Allow), enabled: ready && readAll && whole));
        }

        scroll.ScrollChanged += (_, _) =>
        {
            if (readAll || scroll.ViewportHeight <= 0 || text.ActualHeight <= 0 || scroll.VerticalOffset + scroll.ViewportHeight < scroll.ExtentHeight - 1) return;
            readAll = true;
            Foot();
        };
        var head = W.Split(W.Stack(3, title, O.Note(ask.Folder.Length > 0 ? $"In {ask.Folder}, {lines}" : lines)), W.Copy("Copy", () => ask.Full));
        var page = new DockPanel { Margin = new Thickness(18), LastChildFill = true };
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        footer.Margin = new Thickness(0, 12, 0, 0);
        page.Children.Add(head);
        page.Children.Add(footer);
        page.Children.Add(new Border { Child = scroll, Background = O.Card, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 12, 0, 0) });
        w.Content = page;
        (w.Width, w.Height, w.MinWidth, w.MinHeight) = (560, 440, 440, 300);
        w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        w.Topmost = true;
        store.Changed += Foot;
        w.Closed += (_, _) => { store.Changed -= Foot; if (_open == w) _open = null; };
        Foot();
        W.Later(0.75, Foot);
        w.Show();
        w.Activate();
    }
}

internal static class ApprovalInboxOptions
{
    /// <summary>The preview is open. Kept here because options are redrawn whenever the widget's data changes.</summary>
    private static bool _confirming;

    public static UIElement Build(ApprovalInboxStore store)
    {
        var holder = new ContentControl { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Fill() => holder.Content = Content(store, Fill);
        // Opened anew, it starts from the beginning.
        System.Threading.Tasks.Task.Run(store.CheckHook);
        holder.Loaded += (_, _) => { if (Window.GetWindow(holder) is { } w) w.Closed += (_, _) => _confirming = false; };
        Fill();
        return holder;
    }

    private static UIElement Content(ApprovalInboxStore store, Action redraw)
    {
        var s = O.Stack(O.Setting("Answer from the widget", null, O.Pill(store.Installed ? "On" : "Off", store.Installed ? true : null)));
        void Add(params UIElement[] more) { foreach (var e in more) { ((FrameworkElement)e).Margin = new Thickness(0, 12, 0, 0); s.Children.Add(e); } }
        if (store.Installed)
            Add(O.Text("When Claude Code asks for permission, the widget shows the exact request with Allow and Deny. Codex can't be answered from here."),
                O.Pick("Wait for you here", ApprovalInboxStore.Patiences, store.Patience, store.SetPatience),
                O.Note("After that Claude Code asks in its own window. Runs that can't ask anyone, like claude -p in a script, aren't held up and don't show here."),
                O.Button("Remove the hook", store.Uninstall, enabled: !store.Changing));
        else if (_confirming && AgentHook.Command is { } command)
        {
            var preview = Parts.Mono(HookEdit.Preview(command), 10.5);
            Add(O.Text($"This goes into {AgentHook.Settings}. A dated copy of the file is saved next to it first, and nothing else in it changes."),
                new Border { Child = new ScrollViewer { Content = preview, Padding = new Thickness(10), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, Background = O.Card, CornerRadius = new CornerRadius(8), Height = 190 },
                W.Line(8, O.Button("Add it", () => { _confirming = false; store.Install(); }, primary: true, enabled: !store.Changing), O.Button("Cancel", () => { _confirming = false; redraw(); })));
        }
        else
        {
            Add(O.Text("Without this the widget lists the agents that wait for you. A small hook in Claude Code's settings adds Allow and Deny. Nothing is ever allowed without your click."));
            Add(AgentHook.Command == null ? O.Note(AgentHook.Words(AgentHook.Failure.BadPath)) : O.Button("Set up…", () => { _confirming = true; redraw(); }, enabled: !store.Changing));
        }
        if (store.Problem is { } problem) Add(O.Text(problem, 11.5, Ui.Alert));
        else if (store.Backup is { } backup) Add(O.Note($"Done. Your earlier settings are saved as {backup}."));
        return s;
    }
}
