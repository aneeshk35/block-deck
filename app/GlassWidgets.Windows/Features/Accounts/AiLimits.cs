using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using GlassWidgets.Features.Accounts;
using GlassWidgets.Windows.Features.Agents;

namespace GlassWidgets.Windows.Features.Accounts;

internal sealed class AccountsGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } = [Feature.Of("aiLimits", Make, s => new AiLimitsView(s))];

    private static AiLimitsStore Make(bool sample)
    {
        // Tests and drawings know nothing of this PC's Codex.
        if (sample || AppPaths.IsTemporary) return new AiLimitsStore(sample, sample ? null : new AiSignIns());
        var home = Environment.GetEnvironmentVariable("CODEX_HOME");
        return new AiLimitsStore(false, new AiSignIns(), Path.IsPathFullyQualified(home ?? "") ? home : Path.Combine(AppPaths.Home, ".codex"));
    }
}

/// <summary>
/// Signs in to the AI services with the app's own sign-in window. Usage is asked for from inside a page of the service
/// itself, so a sign-in never leaves the web engine and only ever goes to its own site.
/// </summary>
internal sealed class AiSignIns : IAiSignIns
{
    /// <summary>One profile for each service, so signing out of one clears exactly that one.</summary>
    private static string Profile(AiSite s) => "ai-" + s.Id().ToLowerInvariant();

    public bool Available => WebSignIn.Installed;

    public async Task<bool> SignIn(AiSite site, bool again)
    {
        // A sign-in the service no longer accepts would look like a finished one.
        if (again && !await WebSignIn.SignOut(Profile(site))) throw new InvalidOperationException("couldn't clear the old sign-in");
        return await WebSignIn.SignIn(Profile(site), site.SignInPage(), $"Sign in to {(site == AiSite.GrokBot ? "Cursor for Grok Bot" : site.Title())}", all => all.Keys.Any(c => site.IsSessionCookie(c)), site.Origin(),
            "This window closes by itself once you're signed in. BlockDeck only reads your usage. If Google won't sign you in here, use your email instead.");
    }

    public Task Visit(AiSite site) =>
        WebSignIn.SignIn(Profile(site), site.Origin(), site.Title(), _ => false, note: "If the site asks for a check, answer it here. Then close this window.");

    public Task<bool> SignOut(AiSite site) => WebSignIn.SignOut(Profile(site));

    public async Task<CheckOutcome> Check(AiSite site)
    {
        if (!WebSignIn.Installed) return CheckOutcome.Failed;
        try
        {
            return await WebSignIn.Hidden(Profile(site), async page =>
            {
                if (!(await page.Cookies(site.Origin())).Keys.Any(c => site.IsSessionCookie(c))) return CheckOutcome.SignedOut;
                // The smallest page every site has. Requests made from it count as the site's own.
                await page.Open(site.Origin() + "robots.txt");
                return await UsageClient.Check(site, async request => UsageClient.ReadReply(await page.Run(UsageClient.Script(request))));
            });
        }
        catch (OperationCanceledException) { return CheckOutcome.Failed; }
    }
}

internal sealed class AiLimitsView(AiLimitsStore store) : FeatureView<AiLimitsStore>(store)
{
    /// <summary>Keeps reset times and passed windows right between checks.</summary>
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(60);

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        var now = DateTime.UtcNow;
        var again = room == Room.Large && Store.Shown.Any(s => Store.Account(s).State == AiAccountState.SignedIn) ? W.IconButton("refresh", "Check again now", () => Store.CheckNow()) : null;
        var header = W.Header("aiLimits", again);
        if (Store.Shown.Count == 0) return Shapes.Frame(room, header, Shapes.Nothing(room, "gauge", "No services shown", room == Room.Small ? null : "Choose them in Accounts.", "Open Accounts", OpenAccounts));
        // Only there for a few seconds, so it may take the place of the numbers.
        if (Store.Message is { } message) return Shapes.Frame(room, header, Shapes.Nothing(room, "warning", "That didn't work", message));
        return Shapes.Frame(room, header, room switch { Room.Small => Small(now), Room.Medium => Medium(now), _ => Large(now) });
    }

    // ---- Small: the limit that's closest

    private FrameworkElement Small(DateTime now)
    {
        var all = Store.Shown.Select(s => (Site: s, Window: Usage.Tightest(Store.Numbers(s, now).Windows, now))).Where(x => x.Window != null).ToList();
        if (all.Count == 0)
        {
            var site = Store.Shown.FirstOrDefault(s => Store.Line(s, now).SignIn, Store.Shown[0]);
            var line = Store.Line(site, now);
            return line.SignIn ? Shapes.Nothing(Room.Small, "gauge", "See what's left", "Sign in to an AI service.", "Open Accounts", OpenAccounts) : Shapes.Nothing(Room.Small, "gauge", line.Text.TrimEnd('…'), site.Title());
        }
        var (top, w) = all.MaxBy(x => x.Window!.Fraction(now));
        var used = w!.Fraction(now) ?? 0;
        var low = used >= 0.85;
        var bar = W.MeterBar(used, 5, low ? Ui.Alert : null);
        bar.Margin = new Thickness(0, 9, 0, 1);
        var words = Shapes.AtBottom(2, Shapes.Figure($"{Math.Round(used * 100, MidpointRounding.AwayFromZero):0}", 44, "%", low ? Ui.Alert : null), W.Strong($"{top.Title()} {Called(w)}"), Ui.Text(Until(top, w, now), 11, Ui.Secondary));
        words.Children.Add(bar);
        words.Background = System.Windows.Media.Brushes.Transparent;
        words.ToolTip = Tip(top, now);
        return words;
    }

    /// <summary>"session", "Codex weekly": a window's name after the service's.</summary>
    private static string Called(UsageWindow w) => w.Label.StartsWith("Codex", StringComparison.Ordinal) ? w.Label[5..].Trim() : char.ToLowerInvariant(w.Label[0]) + w.Label[1..];

    /// <summary>What matters next: when it's free again, how much is left, or how old the number is.</summary>
    private string Until(AiSite site, UsageWindow w, DateTime now)
    {
        if (w.HasReset(now)) return "just reset";
        if (Store.Numbers(site, now).At is { } at && now - at >= Usage.Old) return $"{DateText.Short(at, now)} ago";
        if (w is { Used: null, Remaining: { } left, Total: { } all }) return $"{left} of {all} left";
        return w.ResetsAt is { } r ? $"resets {Usage.Time(r, now)}" : "used";
    }

    // ---- Medium: a line for each service, or more about one or two

    private FrameworkElement Medium(DateTime now)
    {
        var all = Store.Shown.Select(s => (Site: s, Store.Numbers(s, now).Windows)).ToList();
        if (all.Count <= 2 && all.All(a => a.Windows.Count is > 0 and <= 2)) return all.Count == 1 ? Block(all[0].Site, all[0].Windows, 2, true, now) : W.Columns(24, [.. all.Select(a => (UIElement)Rings(a.Site, a.Windows, 60, now))]);
        return W.Stack(8, [.. Store.Shown.Select(s => Row(s, Store.Line(s, now), now))]);
    }

    // ---- Large: every window of every service

    private FrameworkElement Large(DateTime now)
    {
        var all = Store.Shown.Select(s => (Site: s, Store.Numbers(s, now).Windows)).ToList();
        if (all.Count <= 2 && all.All(a => a.Windows.Count is > 0 and <= 3)) return Rings([.. all.Select(a => (a.Site, a.Windows))], now);
        const double head = 20, tall = 27, slim = 17;
        // As many windows of each as fit, the ones closest to their limit first.
        var room = Shapes.Tall - all.Count * head - (all.Count - 1) * 15;
        var most = Math.Max(1, all.Max(a => a.Windows.Count));
        double Need(int n, double row) => all.Sum(a => a.Windows.Count == 0 ? 16 : Math.Min(n, a.Windows.Count) * row);
        while (most > 1 && Need(most, slim) > room) most--;
        var roomy = Need(most, tall) <= room;
        var blocks = all.Select(a => (UIElement)Block(a.Site, a.Windows, most, roomy, now)).ToList();
        for (var i = 1; i < blocks.Count; i += 2) blocks.Insert(i, Shapes.Rule());
        // Evenly down the whole widget.
        var free = Shapes.Tall - all.Count * head - Need(most, roomy ? tall : slim) - (all.Count - 1);
        return W.Stack(Math.Clamp(free / Math.Max(1, blocks.Count - 1), 7, 16), [.. blocks]);
    }

    private StackPanel Block(AiSite site, IReadOnlyList<UsageWindow> windows, int most, bool roomy, DateTime now)
    {
        var line = Store.Line(site, now);
        var title = Ui.Text(site.Title(), 13, windows.Count > 0 ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold);
        title.VerticalAlignment = VerticalAlignment.Center;
        var head = W.Split(title, windows.Count > 0 ? W.Quiet(About(site, now)) : line.SignIn ? SignIn(site, line.Text) : W.Quiet(line.Text));
        head.Height = 20;
        var shown = windows.Count <= most ? windows : [.. windows.OrderByDescending(w => w.Fraction(now)).Take(most)];
        var rows = shown.Select(FrameworkElement (w) =>
        {
            var used = w.Fraction(now) ?? 0;
            var bar = W.MeterBar(used, 4, used >= 0.85 ? Ui.Alert : null);
            var end = W.Quiet(Usage.Describe(w, now));
            if (used >= 0.85) end.Foreground = Ui.Alert;
            var name = W.Quiet(w.Label);
            if (roomy)
            {
                var words = W.Split(name, end);
                words.Height = 16;
                return new StackPanel { Height = 27, Children = { words, new Border { Height = 7, Child = bar } } };
            }
            var g = new Grid { Height = 17 };
            foreach (var c in new[] { new GridLength(92), new GridLength(1, GridUnitType.Star), new GridLength(134) }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c });
            (name.VerticalAlignment, end.VerticalAlignment, end.HorizontalAlignment) = (VerticalAlignment.Center, VerticalAlignment.Center, HorizontalAlignment.Right);
            Grid.SetColumn(bar, 1);
            Grid.SetColumn(end, 2);
            g.Children.Add(name);
            g.Children.Add(bar);
            g.Children.Add(end);
            return g;
        });
        // What it would show, or where to find out why it doesn't.
        if (windows.Count == 0) rows = [new Border { Height = 16, Child = W.Quiet(Store.Account(site) is { State: AiAccountState.SignedIn, Problem: not null } ? "The Accounts page says what to do." : site.Summary()) }];
        var all = W.Stack(0, [head, .. rows]);
        all.Background = System.Windows.Media.Brushes.Transparent;
        if (Tip(site, now) is { } tip) all.ToolTip = tip;
        AutomationProperties.SetName(all, $"{site.Title()}, {line.Text}");
        return all;
    }

    /// <summary>One or two services have room for a ring for each window.</summary>
    private FrameworkElement Rings(List<(AiSite Site, IReadOnlyList<UsageWindow> Windows)> all, DateTime now)
    {
        if (all.Count == 1) return Rings(all[0].Site, all[0].Windows, all[0].Windows.Count <= 2 ? 136 : 92, now);
        return W.Stack(12, Rings(all[0].Site, all[0].Windows, 70, now), Shapes.Rule(), Rings(all[1].Site, all[1].Windows, 70, now));
    }

    private StackPanel Rings(AiSite site, IReadOnlyList<UsageWindow> windows, double size, DateTime now)
    {
        var (big, little) = (size > 90, size < 70);
        var title = W.Split(Ui.Text(site.Title(), big ? 17 : 13, null, FontWeights.SemiBold), little ? null : W.Quiet(About(site, now)));
        var rings = W.Columns(big ? 12 : 6, [.. windows.Select(w =>
        {
            var used = w.Fraction(now) ?? 0;
            var name = little ? W.Quiet(w.Label) : W.Strong(w.Label);
            var s = W.Stack(1, Shapes.Ring(used, size, size > 100 ? 10 : big ? 7 : little ? 5 : 6, Shapes.Figure(Format.Percent(used), Math.Round(size * 0.25)), used >= 0.85), name, little ? null : W.Quiet(Until(site, w, now)));
            name.Margin = new Thickness(0, big ? 12 : 4, 0, 0);
            foreach (FrameworkElement c in s.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
            return (UIElement)s;
        })]);
        var all = W.Stack(big ? 36 : little ? 5 : 8, title, rings);
        all.Background = System.Windows.Media.Brushes.Transparent;
        all.ToolTip = Tip(site, now);
        return all;
    }

    /// <summary>"Max plan · 2m ago"</summary>
    private string About(AiSite site, DateTime now)
    {
        var (_, at, codex) = Store.Numbers(site, now);
        var age = at is { } t ? DateText.Short(t, now) : "now";
        return $"{(codex ? "From this PC" : Store.Account(site).Plan ?? "Checked")} · {(age == "now" ? "just now" : age + " ago")}";
    }

    private Button SignIn(AiSite site, string text) => W.Chip(text, () => { if (Store.Available) _ = Store.SignIn(site); else OpenAccounts(); }, tip: $"{text} to {site.Title()}");

    internal static void OpenAccounts() => App.ShowMain("accounts");

    private Grid Row(AiSite site, LimitLine line, DateTime now)
    {
        var g = new Grid { Height = 20 };
        foreach (var w in new[] { new GridLength(62), new GridLength(1, GridUnitType.Star), new GridLength(162) }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        var name = Ui.Text(site.Title(), 12, line.Used == null ? Ui.Secondary : Ui.Primary);
        name.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(name);
        if (line.Used is { } used)
        {
            var bar = W.MeterBar(used, 3);
            Grid.SetColumn(bar, 1);
            g.Children.Add(bar);
        }
        FrameworkElement end;
        if (line.SignIn) end = SignIn(site, line.Text);
        else
        {
            var words = Ui.Text(line.Text, 10.5, line.Tone switch { LineTone.Strong => Ui.Primary, LineTone.Normal => Ui.Secondary, _ => Ui.Tertiary }, FontWeights.Medium);
            // A long one ("Codex limit hit · until 11:30 PM") is drawn a little smaller instead of being cut.
            end = new Viewbox { Child = words, StretchDirection = StretchDirection.DownOnly, MaxWidth = 152 };
        }
        end.HorizontalAlignment = HorizontalAlignment.Right;
        end.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(end, 2);
        g.Children.Add(end);
        if (Tip(site, now) is { } tip) g.ToolTip = tip;
        AutomationProperties.SetName(g, $"{site.Title()}, {line.Text}");
        return g;
    }

    /// <summary>Every window in words, or what went wrong.</summary>
    private string? Tip(AiSite site, DateTime now)
    {
        var (windows, at, codex) = Store.Numbers(site, now);
        return windows.Count > 0 ? string.Join("\n", windows.Select(w => $"{w.Label}: {Usage.Describe(w, now)}").Append(Checked(at, codex, now)))
            : AiLimitsStore.LongProblem(site, Store.Account(site).State == AiAccountState.SignedIn ? Store.Account(site).Problem : null);
    }

    /// <summary>"Checked 3m ago", or where else the numbers are from.</summary>
    internal static string Checked(DateTime? at, bool codex, DateTime now)
    {
        var age = at is { } t ? DateText.Short(t, now) : "now";
        age = age == "now" ? "just now" : age + " ago";
        return codex ? $"From Codex on this PC, {age}" : $"Checked {age}";
    }
}

/// <summary>The AI services on the Accounts page: what each one says, signing in and out, and hiding the ones that aren't used.</summary>
internal sealed class AiAccountsCard : IAccountCard
{
    private static AiLimitsStore Store => (AiLimitsStore)FeatureRegistry.Find("aiLimits")!.Shared;
    private DateTime _looked;

    public int Order => 10;
    /// <summary>Whatever changes the numbers changes this card.</summary>
    public event Action? Changed { add => Store.Changed += value; remove => Store.Changed -= value; }

    public UIElement Build()
    {
        var store = Store;
        var now = DateTime.UtcNow;
        var parts = new List<UIElement?> { O.Title("AI services"), O.Text("Sign in once, and your limits show up in the AI widgets. Don't use one of these? Switch it off.") };
        if (!store.Available)
        {
            parts.Add(O.Text(WebSignIn.MissingText, 12.5, Ui.Alert));
            parts.Add(W.Line(8, O.Button("Get WebView2", () => OpenIn.Url(WebSignIn.DownloadPage), primary: true), O.Button("Check again", () => store.CheckNow())));
        }
        if (store.Message is { } message) parts.Add(O.Text(message, 12.5, Ui.Alert));
        foreach (var site in AiSites.All)
        {
            parts.Add(new Border { Height = 1, Background = O.Line });
            parts.Add(Row(store, site, now));
        }
        parts.Add(O.Note("Your sign-ins stay on this PC, apart from your browser. Each one goes only to its own site, claude.ai, chatgpt.com, grok.com or cursor.com, and only to ask for your usage. If you use Codex on this PC, its limits are read from its own files."));
        var card = O.Stack([.. parts]);
        // Fresh numbers when the page is opened, not every time it's drawn again.
        card.Loaded += (_, _) => { if (DateTime.UtcNow - _looked < TimeSpan.FromMinutes(1)) return; _looked = DateTime.UtcNow; store.RefreshNow(); };
        return card;
    }

    private static UIElement Row(AiLimitsStore store, AiSite site, DateTime now)
    {
        var shown = AiSites.Shows(site);
        var a = store.Account(site);
        var (windows, at, codex) = store.Numbers(site, now);
        var controls = new List<UIElement?>();
        if (shown)
        {
            var busy = store.Busy(site);
            controls.Add(a.State switch
            {
                AiAccountState.SignInAgain => O.Pill("Sign in again", false),
                AiAccountState.SignedIn when a.Problem == CheckResult.Blocked => O.Pill("Blocked", false),
                AiAccountState.SignedIn when a.Problem != null => O.Pill("Couldn't check", false),
                AiAccountState.SignedIn when a.Updated == null => O.Pill("Checking"),
                AiAccountState.SignedIn => O.Pill(a.Plan ?? "Signed in", true),
                _ => codex ? O.Pill("From this PC", true) : O.Pill("Signed out"),
            });
            if (a.State != AiAccountState.SignedIn) controls.Add(O.Button("Sign in", () => _ = store.SignIn(site), primary: true, enabled: store.Available && !busy));
            if (a is { State: AiAccountState.SignedIn, Problem: not null }) controls.Add(O.Button("Open", () => _ = store.Visit(site), enabled: store.Available && !busy));
            if (a.State != AiAccountState.SignedOut) controls.Add(O.Button("Sign out", () => _ = store.SignOut(site)));
        }
        var hide = O.Switch(shown, on => AiSites.SetShows(site, on), $"Show {site.Title()}");
        hide.ToolTip = shown ? $"Hide {site.Title()} from the AI widgets" : $"Show {site.Title()} in the AI widgets";
        controls.Add(hide);

        var name = Ui.Text(site.Title(), 13.5, shown ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold);
        var words = W.Stack(2, name, O.Note(shown ? site.Summary() : "Hidden from the AI widgets, and not checked."));
        var top = W.Split(words, W.Line(8, [.. controls]));
        if (!shown) return top;
        var under = new List<UIElement?> { top };
        foreach (var w in windows)
        {
            var bar = W.MeterBar(w.Fraction(now) ?? 0, 4);
            var line = new Grid { Height = 20 };
            foreach (var c in new[] { new GridLength(120), new GridLength(1, GridUnitType.Star), new GridLength(170) }) line.ColumnDefinitions.Add(new ColumnDefinition { Width = c });
            var label = Ui.Text(w.Label, 12, Ui.Secondary);
            var text = Ui.Text(Usage.Describe(w, now), 12, Ui.Secondary);
            (label.VerticalAlignment, text.VerticalAlignment, text.HorizontalAlignment) = (VerticalAlignment.Center, VerticalAlignment.Center, HorizontalAlignment.Right);
            Grid.SetColumn(bar, 1);
            Grid.SetColumn(text, 2);
            line.Children.Add(label);
            line.Children.Add(bar);
            line.Children.Add(text);
            under.Add(line);
        }
        if (windows.Count > 0) under.Add(O.Note(AiLimitsView.Checked(at, codex, now) + "."));
        else if (a is { State: AiAccountState.SignedIn, Problem: null, Updated: not null }) under.Add(O.Note(a.Note ?? (site == AiSite.ChatGpt ? "This account has no Codex meter." : "No usage yet.")));
        if (a.State == AiAccountState.SignedIn && AiLimitsStore.LongProblem(site, a.Problem) is { } why) under.Add(O.Note(why));
        return W.Stack(8, [.. under]);
    }
}
