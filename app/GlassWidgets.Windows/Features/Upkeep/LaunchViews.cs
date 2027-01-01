using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Upkeep;

namespace GlassWidgets.Windows.Features.Upkeep;

internal sealed class QuickLaunchView(QuickLaunchStore store) : FeatureView<QuickLaunchStore>(store)
{
    private Button? _start;

    protected override UIElement Build()
    {
        if (Store.NothingInstalled) return Missing(Room.Medium);
        var field = Field(1);
        var where = W.Split(Left(Parts.FolderMenu(Store.Folder, Store.Recents, Store.PickFolder)), !Store.Codex && Store.CanBackground
            ? Parts.Menu(Store.InBackground ? "Background" : "Terminal", Store.InBackground ? "moon" : "terminal", "Where it runs", 110, ("In a new terminal window", () => Store.SetBackground(false)), ("In the background", () => Store.SetBackground(true))) : null);

        var bottom = W.Split(State(), Start());
        bottom.Height = 20;

        var grid = new UniformlySpaced(field, where, bottom);
        return W.Frame(W.Header("quickLaunch", Which()), grid, 6);
    }

    protected override UIElement? Build(Room room) => room == Room.Medium ? null : Store.NothingInstalled ? Missing(room) : room == Room.Small ? Small() : Large();

    private static UIElement Missing(Room room) => W.Frame(W.Header("quickLaunch"), Parts.Nothing(room, "send", room == Room.Small ? "Needs an agent" : "Start an agent from here", "Works once Claude Code or Codex is installed.", "Get Claude Code", () => OpenIn.Url(CommandTool.Claude.Website)));

    private UIElement? Which()
    {
        var agent = QuickLaunchStore.TitleOf(Store.Codex);
        return Store.HasClaude == true && Store.HasCodex == true
            ? Parts.Menu(agent, null, "Which agent to start", 110, (QuickLaunchStore.TitleOf(false), () => Store.Pick(false)), (QuickLaunchStore.TitleOf(true), () => Store.Pick(true)))
            : Store.HasClaude != null ? W.Quiet(agent) : null;
    }

    private TextBox Field(int lines)
    {
        var field = Keep("draft", () =>
        {
            var f = W.Field("What should it do?", _ => { if (Store.CanStart) Store.Begin(); }, Store.Draft);
            f.TextChanged += (_, _) => { Store.Draft = f.Text; if (_start != null) _start.IsEnabled = Store.CanStart; };
            return f;
        });
        if (field.Text != Store.Draft) field.Text = Store.Draft;
        // With more room a long prompt goes on below. Enter still starts it.
        (field.TextWrapping, field.Height) = lines > 1 ? (TextWrapping.Wrap, lines * 18 + 9) : (TextWrapping.NoWrap, double.NaN);
        return field;
    }

    private Button Start()
    {
        _start = W.Chip(Store.Starting ? "Starting" : "Start", Store.Begin, Store.Starting ? null : "play", prominent: true);
        _start.IsEnabled = Store.CanStart;
        return _start;
    }

    // ---- Small: type, and go

    private UIElement Small()
    {
        UIElement where = Store.Note is { Failed: true } note ? Ui.Text(note.Text, 10.5, Ui.Alert) : Left(Parts.FolderMenu(Store.Folder, Store.Recents, Store.PickFolder, 132));
        ((FrameworkElement)where).ToolTip = Store.Note is { Failed: true } n ? n.Text : Store.Folder;
        var start = Start();
        (start.HorizontalAlignment, start.Height) = (HorizontalAlignment.Stretch, 24);
        return W.Frame(W.Header("quickLaunch"), new UniformlySpaced(Field(2), where, start), 6);
    }

    // ---- Large: room for a longer prompt, and every recent project one click away

    private UIElement Large()
    {
        var choices = Store.Recents.ToList();
        // The chosen one always shows, even when it isn't a recent one.
        if (Store.Folder is { } chosen && !choices.Take(6).Any(r => Folders.Same(r, chosen))) choices.Insert(0, chosen);
        var projects = W.Stack(2, [.. choices.Take(6).Select(Project)]);
        if (choices.Count == 0) projects.Children.Add(W.Quiet("Projects you've used an agent in show up here."));
        var any = Parts.FolderMenu(Store.Folder, [], Store.PickFolder, title: "Other");

        // How the last start went needs the room for a moment.
        UIElement? place = Store.Note == null && !Store.Codex && Store.CanBackground
            ? Parts.Choice([(false, "Terminal", "In a new terminal window"), (true, "Background", "Without a window")], Store.InBackground, Store.SetBackground) : null;
        var start = Start();
        (start.Height, start.Padding) = (24, new Thickness(14, 0, 14, 1));
        var foot = W.Stack(10, Parts.Rule(), Parts.Tall(W.Split(State(), place, start), 24));
        var body = W.Stack(14, Field(3), W.Stack(6, Parts.Section("Project", any), projects));
        return W.Frame(W.Header("quickLaunch", Which()), Parts.Over(body, foot), 8);
    }

    private FrameworkElement Project(string folder)
    {
        var on = Store.Folder is { } f && Folders.Same(f, folder);
        var row = W.Row(Folders.Name(folder), folder, new Mark(on ? "check" : "folder", on ? Ui.Primary : Ui.Tertiary), strong: on, onClick: () => Store.PickFolder(folder), tip: folder);
        return Parts.Tall(row, 24);
    }

    /// <summary>How the last start went, or what the agent may do.</summary>
    private FrameworkElement State()
    {
        FrameworkElement state;
        if (Store.Note is { } note)
        {
            var words = Ui.Text(note.Text, 10.5, note.Failed ? Ui.Alert : Ui.Primary);
            words.VerticalAlignment = VerticalAlignment.Center;
            words.ToolTip = note.Text;
            state = note.Attach is { } id ? W.Line(6, words, W.Chip("Open", () => Store.Attach(id))) : words;
        }
        else
        {
            // Not a Line, so that long words end in dots.
            var d = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            var i = Icons.Make("shield", 10, Ui.Secondary);
            i.Margin = new Thickness(0, 0, 6, 0);
            d.Children.Add(i);
            d.Children.Add(W.Quiet(Store.Permission));
            d.ToolTip = Store.Permission;
            state = d;
        }
        return state;
    }

    private static Button Left(Button b) { b.HorizontalAlignment = HorizontalAlignment.Left; return b; }

    public static UIElement Options(QuickLaunchStore store) => O.Stack(
        O.Text("Agents start with the permissions you already use in Claude Code or Codex. This widget never lets Claude Code skip permission checks, even if that's your usual setting."),
        O.Text("In the background, Claude Code may work in its own copy of the project. Find it later with \"claude agents\" in a terminal."),
        store.Folder is { } folder ? O.Note($"Folder: {folder}") : null);
}

/// <summary>A few lines spread over the whole height: the first at the top, the last at the bottom.</summary>
internal sealed class UniformlySpaced : Grid
{
    public UniformlySpaced(params UIElement[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            SetRow(lines[i], i * 2);
            Children.Add(lines[i]);
        }
    }
}

internal sealed class PromptQueueView(PromptQueueStore store) : FeatureView<PromptQueueStore>(store)
{
    protected override TimeSpan? Tick => Store.Running != null ? TimeSpan.FromSeconds(30) : null;

    protected override UIElement Build()
    {
        if (Store.Installed == false) return Missing(Room.Medium);
        var body = W.Stack(0, Adding(), new Border { Height = 4 });
        if (Trust() is { } trust) body.Children.Add(trust);
        var all = Store.Listed;
        if (all.Count == 0)
        {
            if (Store.Untrusted == null) body.Children.Add(new Border { Child = W.Wrapped("They run one after another in the folder you choose, once you press Start. Steps that need your OK are skipped.", 12, Ui.Secondary, 4), Margin = new Thickness(0, 6, 0, 0) });
            return W.Frame(W.Header("promptQueue", [.. Controls()]), body, 4);
        }
        var room = Store.Untrusted == null ? 4 : 3;
        var cut = all.Count > room;
        foreach (var item in all.Take(cut ? room - 1 : room)) body.Children.Add(Line(item));
        if (cut) body.Children.Add(Parts.More($"+{all.Count - room + 1} more", () => Parts.ShowOptions("promptQueue")));
        return W.Frame(W.Header("promptQueue", [.. Controls()]), body, 4);
    }

    protected override UIElement? Build(Room room) => room == Room.Medium ? null : Store.Installed == false ? Missing(room) : room == Room.Small ? Small() : Large();

    private static UIElement Missing(Room room) => W.Frame(W.Header("promptQueue"), Parts.Nothing(room, "play", room == Room.Small ? "Needs Claude Code" : "Prompts that run by themselves", "Line them up and Claude Code works through them while you're away.", "Get Claude Code", () => OpenIn.Url(CommandTool.Claude.Website)));

    private FrameworkElement Adding()
    {
        var field = Keep("add", () =>
        {
            TextBox? f = null;
            return f = W.Field("Add a prompt", text => { if (Store.Add(text)) f!.Text = ""; });
        });
        return W.Split(field, Parts.FolderMenu(Store.Folder, Store.Recents, Store.PickFolder, 110));
    }

    private FrameworkElement? Trust() => Store.Untrusted is not { } folder ? null
        : W.Row($"Open {Words.Cut(Folders.Name(folder), 20)} in Claude Code first", mark: new Mark("warning", Ui.Alert), strong: false,
            tip: "Claude Code asks once whether you trust a folder. Answer it there, then press Start here.", trailing: W.Chip("Open", Store.OpenUntrusted));

    // ---- Small: how many are left and what runs

    private UIElement Small()
    {
        int waiting = Store.Waiting.Count, done = Store.Finished.Count(i => i.State == PromptQueueStore.ItemState.Done);
        if (Store.Running is { } now)
        {
            UIElement? act = Store.Stopping || Store.Outside ? null : Store.Going ? W.IconButton("pause", "Pause after this one", Store.Pause) : W.IconButton("play", "Keep going", Store.Resume, lit: true);
            var since = now.Started is { } s ? Words.Elapsed(s, DateTime.UtcNow) : "";
            return Parts.Small(W.Header("promptQueue", act), Parts.Big($"{waiting + 1}", " to go"), W.Strong(now.Line), W.Quiet(Store.Stopping ? "Stopping" : !Store.Going && !Store.Outside ? "Pauses after this one" : $"Running for {since}"));
        }
        var start = waiting > 0 ? W.Chip("Start", Store.Begin, "play", prominent: true) : null;
        if (Store.Untrusted is { } folder && waiting > 0)
            return W.Frame(W.Header("promptQueue"), Parts.Nothing(Room.Small, "warning", $"Open {Words.Cut(Folders.Name(folder), 14)} once first", null, "Open", Store.OpenUntrusted, alert: true));
        if (Store.Finished.FirstOrDefault(i => i.Attention) is { } bad)
            return W.Frame(W.Header("promptQueue"), Parts.Nothing(Room.Small, "warning", bad.State == PromptQueueStore.ItemState.Failed ? "A prompt failed" : "A prompt needs you", bad.Line,
                bad.State == PromptQueueStore.ItemState.Failed ? "Retry" : bad.Session != null ? "Open" : null, () => { if (bad.State == PromptQueueStore.ItemState.Failed) Store.Retry(bad); else Store.Open(bad); }, alert: true));
        if (waiting > 0) return Parts.Small(W.Header("promptQueue"), Parts.Big($"{waiting}", " ready"), W.Strong(Store.Waiting[0].Line), new Border { Height = 2 }, start);
        return W.Frame(W.Header("promptQueue"), done > 0 ? Parts.Nothing(Room.Small, "check", done == 1 ? "1 prompt done" : $"{done} prompts done", Store.Finished[0].Result)
            : Parts.Nothing(Room.Small, "play", "Queue is empty", null, "Add a prompt", () => Parts.ShowOptions("promptQueue")));
    }

    // ---- Large: how far it is, what's next and what came of the rest

    private UIElement Large()
    {
        var all = Store.Listed;
        var top = W.Stack(6, Adding(), Trust());
        var header = W.Header("promptQueue", [.. Controls()]);
        if (all.Count == 0)
            return W.Frame(header, Over(top, Parts.Nothing(Room.Large, "play", "Queue is empty", "Prompts run one after another in the folder you choose, once you press Start. Steps that need your OK are skipped.")), 4);
        var (done, failed) = (all.Count(i => i.State == PromptQueueStore.ItemState.Done), all.Count(i => i.Attention));
        var count = Ui.Text($"{done} of {all.Count} done", 11, Ui.Secondary, FontWeights.SemiBold);
        count.Margin = new Thickness(0, 0, 12, 0);
        var meter = new DockPanel { Height = 16, LastChildFill = true };
        meter.Children.Add(count);
        meter.Children.Add(W.MeterBar((double)done / all.Count));
        // The header, the gap under it, the field, and the meter with the space around it.
        var room = 326 - 20 - 25 - (Store.Untrusted == null ? 0 : 26) - 10 - 16 - 10;
        var rows = all.Select(i => (i.State switch { PromptQueueStore.ItemState.Running => "Running", PromptQueueStore.ItemState.Waiting => "Up next", PromptQueueStore.ItemState.Done => "Done", _ => "Needs you" }, i.State == PromptQueueStore.ItemState.Waiting ? Line(i, wide: true) : Full(i))).ToList();
        return W.Frame(header, W.Stack(10, top, meter, Parts.Fill(room, 2, rows, n => Parts.More($"+{n} more", () => Parts.ShowOptions("promptQueue")))), 4);

        static UIElement Over(UIElement above, UIElement rest)
        {
            var d = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(above, Dock.Top);
            d.Children.Add(above);
            d.Children.Add(rest);
            return d;
        }
    }

    /// <summary>One that runs or has run, with what came of it on a line of its own.</summary>
    private FrameworkElement Full(PromptQueueStore.Item item)
    {
        var running = item.State == PromptQueueStore.ItemState.Running;
        var detail = running ? $"In {Folders.Name(item.Folder)}" : item.State == PromptQueueStore.ItemState.NeedsOk ? Skipped(item.Refused) : (item.Refused > 0 ? $"{Skipped(item.Refused)} · " : "") + (item.Result ?? (item.Attention ? "Failed" : "Done"));
        UIElement? time = running && item.Started is { } s ? W.Number(Words.Elapsed(s, DateTime.UtcNow), 11, Ui.Primary) : item.Ended is { } e ? W.Number(DateText.Short(e, DateTime.UtcNow)) : null;
        var remove = running ? null : W.IconButton("x", "Remove", () => Store.Remove(item), 9);
        var row = Parts.Two(item.Line, detail, running ? Mark.Pulsing : item.Attention ? new Mark("warning", Ui.Alert) : Mark.Of("check"), item.Session != null ? () => Store.Open(item) : null, Tip(item), item.Attention, true, [.. Buttons(Store, item), time, remove]);
        return Parts.OnHover(row, remove);
    }

    private IEnumerable<UIElement> Controls()
    {
        if (Store.Running != null)
        {
            if (Store.Stopping) yield return W.Quiet("Stopping");
            else if (Store.Outside)
            {
                var words = W.Quiet("Still running from before");
                words.ToolTip = "BlockDeck quit unexpectedly while this ran. Nothing new starts until it ends.";
                yield return words;
                yield return Low(Confirm("stop", "Stop", Store.StopNow));
            }
            else if (Store.Going) yield return Low(W.Chip("Pause", Store.Pause, "pause"));
            else
            {
                yield return W.Quiet("Pausing");
                yield return Low(W.Chip("Resume", Store.Resume, "play"));
                yield return Low(Confirm("stop", "Stop now", Store.StopNow));
            }
            yield break;
        }
        if (Store.Problem is { } problem) yield return Ui.Text(problem, 10.5, Ui.Alert);
        else if (Store.Waiting.Count > 0) yield return W.Quiet(Cli.PermissionText(Store.Mode, unattended: true));
        if (Store.Waiting.Count > 0) yield return Low(W.Chip("Start", Store.Begin, "play", prominent: true));
    }

    /// <summary>A header is 16 high.</summary>
    private static Button Low(Button b) { b.Height = 16; return b; }

    private static string Skipped(int n) => Words.Count(n, "step", "steps") + " skipped";

    /// <summary>`wide`: in line with the ones that have an icon.</summary>
    private FrameworkElement Line(PromptQueueStore.Item item, bool wide = false)
    {
        var (detail, news) = item.State switch
        {
            PromptQueueStore.ItemState.Running => (item.Started is { } s ? Words.Elapsed(s, DateTime.UtcNow) : null, null),
            PromptQueueStore.ItemState.Waiting => (Store.Folder is { } f && Folders.Same(f, item.Folder) ? null : Folders.Name(item.Folder), null),
            PromptQueueStore.ItemState.Done => ((item.Refused > 0 ? $"{item.Refused} skipped · " : "") + item.Result, null),
            PromptQueueStore.ItemState.NeedsOk => ((string?)null, Skipped(item.Refused)),
            _ => (null, Words.Cut(item.Result ?? "Failed", 26)),
        };
        UIElement? up = item.State == PromptQueueStore.ItemState.Waiting && Store.Waiting[0].Id != item.Id ? W.IconButton("up", "Move up", () => Store.Move(item, -1), 9) : null;
        UIElement? remove = item.State != PromptQueueStore.ItemState.Running ? W.IconButton("x", "Remove", () => Store.Remove(item), 9) : null;
        var mark = item.State switch
        {
            PromptQueueStore.ItemState.Running => Mark.Pulsing, PromptQueueStore.ItemState.Waiting => wide ? new Mark("circle", Ui.Tertiary) : Mark.Colored(Ui.Tertiary),
            PromptQueueStore.ItemState.Done => Mark.Of("check"), _ => new Mark("warning", Ui.Alert),
        };
        var row = W.Row(item.Finished ? Words.Cut(item.Line, 26) : item.Line, detail, mark, news, alert: true, strong: item.State == PromptQueueStore.ItemState.Running,
            onClick: item.Session != null ? () => Store.Open(item) : null, tip: Tip(item), trailing: [.. Buttons(Store, item), up, remove]);
        return Parts.OnHover(row, up, remove);
    }

    private static string Tip(PromptQueueStore.Item item) => string.Join("\n", new[]
    {
        Words.Start(item.Prompt, 600), item.Folder, item.Result,
        item.Refused > 0 ? $"{Words.Count(item.Refused, "step", "steps")} needed your OK and {(item.Refused == 1 ? "was" : "were")} skipped." : null,
    }.Where(s => !string.IsNullOrEmpty(s)));

    private static IEnumerable<UIElement> Buttons(PromptQueueStore store, PromptQueueStore.Item item)
    {
        if (item.State == PromptQueueStore.ItemState.Failed) yield return W.Chip("Retry", () => store.Retry(item));
        if (item.State == PromptQueueStore.ItemState.NeedsOk && item.Session != null) yield return W.Chip("Open", () => store.Open(item));
    }

    public static UIElement Options(PromptQueueStore store)
    {
        UIElement Entry(PromptQueueStore.Item item)
        {
            List<UIElement> buttons = [];
            if (item.State == PromptQueueStore.ItemState.Waiting) buttons.AddRange([W.IconButton("up", "Move up", () => store.Move(item, -1)), W.IconButton("down", "Move down", () => store.Move(item, 1))]);
            buttons.AddRange(Buttons(store, item));
            if (item.State != PromptQueueStore.ItemState.Running) buttons.Add(W.IconButton("x", "Remove", () => store.Remove(item)));
            return Parts.Entry(item.Line, item.Result ?? $"{(item.State == PromptQueueStore.ItemState.Running ? "Running" : "Waiting")} in {Folders.Name(item.Folder)}", item.Attention, Tip(item), [.. buttons]);
        }
        return O.Stack(
            O.Text("Each prompt is its own Claude Code run and uses your plan or credits. The queue stops if one fails or has to skip a step, and it's paused whenever BlockDeck starts."),
            O.Text("Nobody is there to answer questions, so steps that need your OK are skipped. Your own Claude Code permission rules still apply, and permission checks are never turned off. Prompts only run in folders you've told Claude Code to trust."),
            O.Setting("New prompts run in", null, Parts.FolderMenu(store.Folder, store.Recents, store.PickFolder)),
            store.Items.Count > 0 ? Parts.Divider() : null,
            store.Items.Count > 0 ? Parts.List(220, store.Listed.Select(Entry)) : null,
            store.Finished.Count > 0 ? O.Button("Clear finished", store.ClearFinished) : null);
    }
}

internal sealed class PromptShelfView(PromptShelfStore store) : FeatureView<PromptShelfStore>(store)
{
    private ContentControl? _list;
    private string? _copied;

    protected override UIElement Build()
    {
        var count = Store.Entries.Count;
        return W.Frame(Header(), count == 0 ? None(Room.Medium) : Searching(count), 4);
    }

    protected override UIElement? Build(Room room) => room switch
    {
        Room.Small => Small(),
        Room.Large when Store.Entries.Count == 0 => W.Frame(Header(), None(Room.Large)),
        // The same with longer rows and more of them, which List() sees to.
        Room.Large => W.Frame(Header(), Searching(Store.Entries.Count), 4),
        _ => null,
    };

    private static FrameworkElement Header() => W.Header("promptShelf", W.IconButton("plus", "Add a prompt", () => Parts.ShowOptions("promptShelf")));

    private UIElement None(Room room) => !Store.Looked ? Parts.Nothing(room, "library", "Looking for prompts")
        : Parts.Nothing(room, "library", room == Room.Small ? "No prompts yet" : "Keep the prompts you use a lot", "One click copies them, ready to paste into any agent.", "Add a prompt", () => Parts.ShowOptions("promptShelf"));

    /// <summary>Which prompt the small shape shows. The first is the one that was pinned first.</summary>
    private string? _turned;

    private UIElement Small()
    {
        var all = Store.Entries;
        if (all.Count == 0) return W.Frame(W.Header("promptShelf"), None(Room.Small));
        var at = Math.Max(0, all.FindIndex(e => e.Id == _turned));
        var e = all[at];
        var next = all.Count > 1 ? W.IconButton("chevronRight", "Next prompt", () => { _turned = all[(at + 1) % all.Count].Id; Queue(); }, 9) : null;
        var copied = _copied == e.Id;
        var copy = W.Chip(copied ? "Copied" : "Copy", () => Copy(e), copied ? "check" : "copy", prominent: true, tip: "Copy it, ready to paste");
        var words = W.Stack(2, Parts.Headline(e.Name, 15), e.Detail.Length > 0 ? W.Wrapped(e.Detail, 10.5, Ui.Secondary, 2) : null);
        words.VerticalAlignment = VerticalAlignment.Center;
        return W.Frame(W.Header("promptShelf"), Parts.Over(words, W.Split(copy, next)), 4);
    }

    private UIElement Searching(int count)
    {
        var field = Keep("search", () =>
        {
            TextBox? f = null;
            f = W.Field("", _ => { if (Store.Shown.FirstOrDefault() is { } first && Copy(first)) f!.Text = ""; }, Store.Query);
            // Only the list changes while someone types, never the field itself.
            f.TextChanged += (_, _) => { Store.Query = f.Text; if (_list != null) _list.Content = List(); };
            return f;
        });
        field.Tag = count > 1 ? $"Search {count} prompts and skills" : "Search";
        _list = new ContentControl { Content = List(), Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        return W.Stack(Room == Room.Large ? 8 : 4, field, _list);
    }

    private UIElement List()
    {
        var shown = Store.Shown;
        if (shown.Count == 0) return W.Wrapped("Nothing matches.", 12, Ui.Secondary);
        if (Room == Room.Large)
            return Parts.Fill(326 - 20 - 25 - 8, 2, [.. shown.Take(12).Select(e => (Store.IsPinned(e) ? "Pinned" : e.Kind == PromptShelfStore.Kind.Own ? "Yours" : "Commands and skills", Full(e)))], n => Parts.More($"+{shown.Count - Math.Min(shown.Count, 12) + n} more, search to find them"));
        var cut = shown.Count > 4;
        var list = W.Stack(0, [.. shown.Take(cut ? 3 : 4).Select(Line)]);
        if (cut) list.Children.Add(Parts.More($"+{shown.Count - 3} more, search to find them"));
        return list;
    }

    private FrameworkElement Line(PromptShelfStore.Entry e)
    {
        var (own, pinned) = (e.Kind == PromptShelfStore.Kind.Own, Store.IsPinned(e));
        var copied = _copied == e.Id;
        var source = copied ? Ui.Text("Copied", 10.5) : Ui.Text(e.Source, 10.5, Ui.Tertiary);
        var pin = W.IconButton(pinned ? "unpin" : "pin", pinned ? "Unpin" : "Pin to the top", () => Store.TogglePin(e), 9, lit: pinned);
        var row = W.Row(e.Name, e.Detail, Mark.Of(e.Icon), onClick: () => Copy(e), tip: own ? "Click to copy" : $"{e.Detail}\nClick to copy {e.Name}".TrimStart('\n'), trailing: [source, pin]);
        return Parts.Tall(Parts.OnHover(row, own && !copied ? source : null, pinned ? null : pin), 19);
    }

    private FrameworkElement Full(PromptShelfStore.Entry e)
    {
        var pinned = Store.IsPinned(e);
        var copied = _copied == e.Id ? Ui.Text("Copied", 10.5) : null;
        var pin = W.IconButton(pinned ? "unpin" : "pin", pinned ? "Unpin" : "Pin to the top", () => Store.TogglePin(e), 10, lit: pinned);
        return Parts.OnHover(Parts.Two(e.Name, e.Detail, Mark.Of(e.Icon), () => Copy(e), "Click to copy", trailing: [copied, pin]), pinned ? null : pin);
    }

    private bool Copy(PromptShelfStore.Entry e)
    {
        if (Store.IsSample || !GlassWidgets.Windows.Clip.Copy(e.Text)) return false;
        _copied = e.Id;
        Queue();
        W.Later(1.5, () => { if (_copied == e.Id) { _copied = null; Queue(); } });
        return true;
    }
}

internal static class PromptShelfOptions
{
    /// <summary>What's being typed. Kept here because options are redrawn whenever the widget's data changes.</summary>
    private static string? _editing;
    private static string _name = "", _text = "";

    public static UIElement Build(PromptShelfStore store)
    {
        var holder = new ContentControl { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Fill() => holder.Content = Content(store, Fill);
        Fill();
        return holder;
    }

    private static UIElement Content(PromptShelfStore store, Action redraw)
    {
        void Reset() { (_editing, _name, _text) = (null, "", ""); redraw(); }
        Button keep = O.Button(_editing == null ? "Add prompt" : "Save changes", () => { store.Put(_editing, _name, _text); Reset(); }, primary: true, enabled: _text.Trim().Length > 0);
        var name = O.Field("Name (optional)", _name, t => _name = t);
        var text = W.Field("Prompt", null, _text, lines: true);
        (text.MinHeight, text.MaxHeight, text.BorderThickness, text.VerticalScrollBarVisibility) = (84, 180, new Thickness(0), ScrollBarVisibility.Auto);
        text.TextChanged += (_, _) => { _text = text.Text; keep.IsEnabled = _text.Trim().Length > 0; };

        UIElement Entry(PromptShelfStore.Saved item) => Parts.Tall(W.Row(item.Name.Length > 0 ? item.Name : Words.Start(item.Text, 200), item.Name.Length > 0 ? Words.Start(item.Text, 200) : null, strong: false, trailing:
        [
            W.IconButton("edit", "Edit", () => { (_editing, _name, _text) = (item.Id, item.Name, item.Text); redraw(); }),
            Parts.Sure("options.shelf." + item.Id, "Delete", () => { if (_editing == item.Id) (_editing, _name, _text) = (null, "", ""); store.Delete(item); }),
        ]), 26);

        return O.Stack(name, new Border { Child = text, Background = O.Control, CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 4, 8, 4) },
            W.Line(8, keep, _editing != null ? O.Button("Cancel", Reset) : null),
            store.Own.Count > 0 ? Parts.Divider() : null,
            store.Own.Count > 0 ? Parts.List(182, store.Own.Select(Entry)) : null,
            Parts.Divider(),
            O.Toggle("Show my commands and skills too", store.ShowFound, store.SetShowFound),
            O.Note("Prompts are kept on this PC, so don't save passwords or keys here."));
    }
}

internal sealed class SessionFinderView(SessionFinderStore store) : FeatureView<SessionFinderStore>(store)
{
    private ContentControl? _list;
    private TextBlock? _count;

    protected override TimeSpan? Tick => TimeSpan.FromSeconds(60);

    protected override UIElement Build()
    {
        _count = W.Quiet("");
        var header = W.Header("sessionFinder", _count);
        if (Store.Chats is not { Count: > 0 } all) return W.Frame(header, None(Room == Room.Large ? Room.Large : Room.Medium));
        var field = Keep("search", () =>
        {
            var f = W.Field("", _ => { if (Store.Shown.FirstOrDefault() is { } first) Store.Open(first); }, Store.Query);
            f.TextChanged += (_, _) => { Store.Query = f.Text; Fill(); };
            return f;
        });
        field.Tag = all.Count == 1 ? "Search" : $"Search {all.Count} recent chats";
        _list = new ContentControl { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        Fill();
        return W.Frame(header, W.Stack(Room == Room.Large ? 10 : 4, field, _list), 4);
    }

    // Large is the same with more rows, which Fill() sees to.
    protected override UIElement? Build(Room room) => room == Room.Small ? Small() : null;

    private UIElement None(Room room) => Store.Chats == null ? Parts.Nothing(room, "search", "Looking for your chats")
        : Parts.Nothing(room, "message", "No chats yet", room == Room.Small ? "Start one and it shows up here." : "Your Claude Code and Codex chats show up here once you start one.");

    /// <summary>The newest chat, to go on with.</summary>
    private UIElement Small()
    {
        if (Store.Chats is not { Count: > 0 } all) return W.Frame(W.Header("sessionFinder"), None(Room.Small));
        var c = all[0];
        var words = W.Stack(2, Parts.Headline(c.Title, 15), W.Quiet(Store.Note ?? $"{DateText.Short(c.Updated, DateTime.UtcNow)} · {SessionFinderStore.Place(c)}"));
        words.VerticalAlignment = VerticalAlignment.Center;
        words.ToolTip = c.Title;
        return W.Frame(W.Header("sessionFinder"), Parts.Over(words, W.Chip("Continue", () => Store.Open(c), "play", prominent: true, tip: "Continue in a terminal")), 4);
    }

    /// <summary>"Today", "Yesterday", "This week", "Earlier"</summary>
    private static string Day(DateTime at) => (DateTime.Now.Date - at.ToLocalTime().Date).Days switch { <= 0 => "Today", 1 => "Yesterday", < 7 => "This week", _ => "Earlier" };

    private void Fill()
    {
        var shown = Store.Shown;
        if (_count != null) (_count.Text, _count.Foreground) = Store.Note is { } note ? (note, Ui.Primary) : (Store.Query.Length > 0 ? Words.Count(shown.Count, "chat", "chats") : "", Ui.Secondary);
        if (_list != null) _list.Content = shown.Count == 0 ? W.Wrapped("No chat matches that. Only titles and first lines are searched.", 12, Ui.Secondary)
            : Room == Room.Large ? Parts.Fill(326 - 20 - 25 - 10, 2, [.. shown.Take(14).Select(c => (Day(c.Updated), Line(c)))], n => Parts.More($"+{shown.Count - Math.Min(shown.Count, 14) + n} more, search to find them")) : W.Stack(0, [.. shown.Take(4).Select(Line)]);
    }

    private FrameworkElement Line(PastChat c)
    {
        var age = W.Number(DateText.Short(c.Updated, DateTime.UtcNow));
        (age.Width, age.TextAlignment) = (30, TextAlignment.Right);
        return Parts.Tall(W.Row(c.Title, onClick: () => Store.Open(c), tip: $"{c.Title}\n{(c.Folder.Length > 0 ? c.Folder : "Codex")}\nClick to continue in a terminal", trailing: [W.Quiet(SessionFinderStore.Place(c)), age]), 19);
    }
}
