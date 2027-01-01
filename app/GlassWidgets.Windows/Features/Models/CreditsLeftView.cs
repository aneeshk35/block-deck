using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class CreditsLeftView(CreditsLeftStore store) : FeatureView<CreditsLeftStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(5);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        var rows = Store.Rows;
        var header = W.Header("creditsLeft");
        if (rows.Count == 0)
            return Store.Loaded ? M.Ask(room, header, "bank", "See what's left", "Your prepaid balance at OpenRouter, xAI, Runpod and Hugging Face, and how long it lasts.", "Add a key", M.OpenAccounts)
                : M.Ask(room, header, "bank", "Checking", "Asking each provider for your balance");
        if (rows.Count == 1 && rows[0] is { Dollars: null, Problem: { } problem } && problem.NeedsYou())
            return M.Ask(room, header, "bank", problem == ModelsProblem.Rejected ? "Key refused" : "Needs a look", problem.Sentence(CreditsLeftStore.Title(rows[0].Provider)), "Open Accounts", M.OpenAccounts);
        var first = Store.Tightest ?? rows[0];
        if (room == Room.Small) return W.Frame(header, Single(first, now), 10);
        if (room == Room.Medium) return W.Frame(header, rows.Count == 1 ? Alone(first, now) : M.Sides(132, 20, Single(first, now), M.Share(26, rows.Select(r => Row(r, now)))), 10);
        var top = W.Stack(0, Summary(first, now), M.Rule(12, 4));
        DockPanel.SetDock(top, Dock.Top);
        return W.Frame(header, new DockPanel { Children = { top, M.Share(rows.Count == 1 ? 260 : 100, rows.Select(r => Block(r, now, rows.Count < 3))) } }, 10);
    }

    private static string Value(CreditRow r) => r.Dollars is { } d ? CreditsLeftStore.Money(d) : r.Problem?.Short() ?? "";
    private bool Lit(CreditRow r) => r.Low(Store.Limit) || (r.Dollars == null && r.Problem?.NeedsYou() == true);

    /// <summary>The balance that runs out first.</summary>
    private Button Single(CreditRow r, DateTime now)
    {
        var top = M.Big(r.Dollars is { } d ? CreditsLeftStore.Money(d) : "No reply", null, 32, 132, r.Low(Store.Limit) ? Ui.Alert : null);
        var words = W.Stack(1, W.Strong(CreditsLeftStore.Title(r.Provider)), W.Wrapped(CreditsLeftStore.Line(r, now), 11, Ui.Secondary, 2));
        return Link(r, M.Ends(top, words));
    }

    /// <summary>The only provider, with room for its history beside the number.</summary>
    private UIElement Alone(CreditRow r, DateTime now)
    {
        var line = W.SparkLine(Store.History(r.Provider));
        line.Margin = new Thickness(0, 6, 0, 18);
        return M.Sides(132, 20, Single(r, now), line.Values.Count == 0 ? M.Middle(NoLine()) : new Grid { Children = { line, Bottom(W.Quiet(CreditsLeftStore.Speed(r) ?? "the last two weeks")) } });
    }

    private static TextBlock NoLine() => W.Wrapped("How your balance goes down shows up here in a day or so.", 11, Ui.Secondary, 3);

    private static T Bottom<T>(T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Bottom; return e; }

    private UIElement Summary(CreditRow first, DateTime now)
    {
        var many = Store.Rows.Count(r => r is { Dollars: not null, Invoiced: false });
        var sum = M.Big(Store.Total is { } total ? CreditsLeftStore.Money(total) : "No reply", many > 1 ? $"left at {many} providers" : "left", 38, 180, many == 1 && first.Low(Store.Limit) ? Ui.Alert : null);
        var next = W.Stack(1, W.Quiet(many > 1 ? "runs out first" : "at this pace"), W.Strong(many > 1 ? CreditsLeftStore.Title(first.Provider) : CreditsLeftStore.Speed(first) ?? "still learning"), many <= 1 && CreditsLeftStore.Speed(first) == null ? null : W.Quiet(CreditsLeftStore.Outlook(first)));
        foreach (TextBlock t in next.Children) t.TextAlignment = TextAlignment.Right;
        next.VerticalAlignment = VerticalAlignment.Bottom;
        return W.Split(sum, next);
    }

    private Button Row(CreditRow r, DateTime now)
    {
        var days = r.Problem != null && r.At is { } at ? ModelsWords.Old(at, now) : r.DaysLeft is { } d && d <= 365 ? d < 1 ? "<1d" : $"{(int)d}d" : "";
        return Link(r, W.Split(M.Middle(W.Strong(CreditsLeftStore.Title(r.Provider))), W.Quiet(days), M.Cell(Value(r), 48, Lit(r) ? Ui.Alert : Ui.Primary, atLeast: true)));
    }

    /// <summary>A provider with its last two weeks: under the words when there's room, beside them when there are many.</summary>
    private Button Block(CreditRow r, DateTime now, bool tall)
    {
        var about = r.Problem != null ? CreditsLeftStore.Line(r, now) : CreditsLeftStore.Speed(r) is { } speed ? $"{speed}, {CreditsLeftStore.Outlook(r)}" : CreditsLeftStore.Outlook(r);
        var value = W.Number(Value(r), 15, Lit(r) ? Ui.Alert : Ui.Primary);
        var line = W.SparkLine(Store.History(r.Provider));
        var words = W.Stack(1, Ui.Text(CreditsLeftStore.Title(r.Provider), 13, null, FontWeights.SemiBold), M.Tip(W.Quiet(about), about));
        if (!tall)
        {
            (line.Width, line.Height, line.Margin) = (64, 24, new Thickness(0, 0, 8, 0));
            return Link(r, M.Middle(W.Split(words, r.Dollars == null ? null : line, Right(value, 62))));
        }
        // The only one's number is already at the top.
        var only = Store.Rows.Count == 1;
        if (only && r.Problem == null) words.Children.RemoveAt(1);
        var head = W.Split(words, !only ? value : line.Values.Count > 0 ? W.Quiet("the last two weeks") : null);
        DockPanel.SetDock(head, Dock.Top);
        line.Margin = new Thickness(0, 8, 0, 8);
        return Link(r, new DockPanel { Margin = new Thickness(0, 8, 0, 0), Children = { head, line.Values.Count > 0 ? line : only ? M.Middle(NoLine()) : M.Down(14, NoLine()) } });
    }

    private static TextBlock Right(TextBlock t, double width) { (t.MinWidth, t.TextAlignment) = (width, TextAlignment.Right); return t; }

    private static Button Link(CreditRow r, FrameworkElement content)
    {
        var name = CreditsLeftStore.Title(r.Provider);
        return M.Tip(M.Whole(content, () => Open(r), $"{name}, {Value(r)}"), r.Problem?.Sentence(name) ?? $"{name}: {CreditsLeftStore.Outlook(r)}. Click to open its billing page.");
    }

    private static void Open(CreditRow r)
    {
        if (r.Problem?.NeedsYou() == true) M.OpenAccounts(); else OpenIn.Url(CreditsLeftStore.Page(r.Provider));
    }

    public static UIElement Options(CreditsLeftStore store) => O.Stack(
        O.Pick("Light up under", CreditsLeftStore.Limits.Select(v => (v, "$" + v.ToString("F0", CultureInfo.InvariantCulture))), store.Limit, store.SetLimit),
        O.Note("It also lights up when less than 3 days are left. Your pace is learned on this PC from how the balance moves, and needs about half a day of readings."));
}
