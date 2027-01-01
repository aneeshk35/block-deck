using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class ProviderBillsView(ProviderBillsStore store) : FeatureView<ProviderBillsStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(5);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        // The month the numbers are about, which for a few minutes can be the one that just ended.
        var month = ModelsCalendar.Date(Store.State.Month + "-01") ?? now;
        var name = W.Quiet(month.ToString(room == Room.Large ? "MMMM yyyy" : "MMMM", CultureInfo.CurrentCulture));
        var header = room == Room.Small ? W.Header("providerBills") : W.Header("providerBills", name);
        if (Store.Rows.Count == 0)
            return Store.Loaded ? M.Ask(room, header, "card", "See this month's bill", "What your API keys have cost so far, at Anthropic, OpenAI, OpenRouter and xAI.", "Add a key", M.OpenAccounts)
                : M.Ask(room, header, "card", "Adding up", "Asking each provider about this month");
        if (room == Room.Small) return W.Frame(header, Short(now), 10);
        if (room == Room.Large) return W.Frame(header, Full(now), 10);
        return W.Frame(header, M.Sides(116, 18, Summary(now), M.Share(25, Store.Rows.Select(r => Row(r, now)))));
    }

    private string Nothing => Store.Rows.Any(r => r.Problem != null) ? "Couldn't check" : "Nothing yet";
    private Brush? Color => Store.OverBudget ? Ui.Alert : null;
    private string? OfBudget => Store.BudgetUsed is { } used && Store.Budget.Amount is { } amount ? (used >= 1 ? "over your " : "of your ") + ProviderBillsStore.Money(amount) + " budget" : null;

    /// <summary>The total, and how much of the budget it is.</summary>
    private UIElement Short(DateTime now)
    {
        if (Store.Total is not { } total) return M.Ends(M.Shrink(W.Number(Nothing, 20, Ui.Primary), 132, 30), W.Wrapped(Store.Caption(now), 11, Ui.Secondary, 4));
        var top = M.Big(Format.Money(total), null, 34, 132, Color);
        if (Store.BudgetUsed is not { } used)
        {
            var spark = Bars(now, 26);
            return M.Ends(top, W.Stack(6, spark, W.Quiet(Store.Caption(now))));
        }
        return M.Ends(top, W.Stack(6, Ui.Text(OfBudget!, 11, Color ?? Ui.Secondary), W.MeterBar(used, 5, Color), Store.Gap(now) is { } gap ? W.Quiet(gap) : null));
    }

    private FrameworkElement? Bars(DateTime now, double height) => ProviderBillsStore.Daily(Store.State.History, now) is { Count: > 0 } bars
        ? M.Tip(new DayBars(bars) { Height = height }, "Spending per day, as this PC saw it") : null;

    private DockPanel Full(DateTime now)
    {
        var top = new StackPanel();
        var sum = Store.Total is { } total ? M.Big(Format.Money(total), OfBudget ?? Store.Caption(now), 38, 180, Color) : M.Big(Nothing, null, 26, 200);
        var facts = new List<(string Name, string Value)>();
        if (Store.Pace(now) is { } pace) facts.Add(("on pace for", ProviderBillsStore.Money(Math.Round(pace))));
        if (Store.Total is { } spent && Store.Budget.Amount is { } budget) facts.Add(spent > budget ? ("over by", ProviderBillsStore.Money(Math.Round(spent - budget))) : ("left", ProviderBillsStore.Money(Math.Round(budget - spent))));
        var side = W.Line(18, [.. facts.Select(f => M.Fact(f.Name, f.Value))]);
        side.VerticalAlignment = VerticalAlignment.Bottom;
        foreach (StackPanel f in side.Children) foreach (TextBlock t in f.Children) t.TextAlignment = TextAlignment.Right;
        top.Children.Add(W.Split(sum, facts.Count > 0 ? side : null));
        if (Store.Total == null) top.Children.Add(W.Wrapped(Store.Caption(now), 12, Ui.Secondary, 3));
        else if (Store.BudgetUsed is { } used)
        {
            var bar = W.MeterBar(used, 5, Color);
            bar.Margin = new Thickness(0, 8, 0, 0);
            top.Children.Add(bar);
            if (Store.Gap(now) is { } gap) { var words = W.Quiet(gap); words.Margin = new Thickness(0, 4, 0, 0); top.Children.Add(words); }
        }
        var days = ProviderBillsStore.Daily(Store.State.History, now);
        if (Bars(now, 58 + Math.Max(0, 4 - Store.Rows.Count) * 26) is { } chart)
        {
            chart.Margin = new Thickness(0, 16, 0, 5);
            top.Children.Add(chart);
            top.Children.Add(W.Split(W.Quiet($"last {days.Count} days"), W.Quiet($"{Format.Money(days.Average())} a day, {Format.Money(days[^1])} today")));
        }
        top.Children.Add(M.Rule(12, 4));
        DockPanel.SetDock(top, Dock.Top);
        return new DockPanel { Children = { top, M.Share(days.Count > 0 ? 36 : 48, Store.Rows.Select(r => Part(r, now))) } };
    }

    /// <summary>A provider with its share of the total as a bar.</summary>
    private Button Part(BillRow r, DateTime now)
    {
        var title = ProviderBillsStore.Title(r.Provider);
        var words = W.Line(7, Ui.Text(title, 12.5, null, FontWeights.SemiBold), ProviderBillsStore.Detail(r, now) is { } note ? W.Quiet(note) : null);
        var share = Store.Total is > 0 and var total && r.Cost is { } cost ? cost / total : 0;
        var bar = W.MeterBar(share, 3);
        var line = W.Split(words, bar, W.Number(ProviderBillsStore.Value(r), 12.5, r.Cost == null ? r.Problem?.NeedsYou() == true ? Ui.Alert : Ui.Secondary : Ui.Primary));
        bar.Width = 92;
        var value = (TextBlock)((StackPanel)line.Children[0]).Children[1];
        (value.MinWidth, value.TextAlignment) = (58, TextAlignment.Right);
        if (r.Cost == null) bar.Visibility = Visibility.Hidden;
        return M.Tip(M.Whole(M.Middle(line), () => Open(r), $"{title}, {ProviderBillsStore.Value(r)}"), ProviderBillsStore.Help(r));
    }

    private static void Open(BillRow r) { if (r.Problem?.NeedsYou() == true) M.OpenAccounts(); else OpenIn.Url(ProviderBillsStore.Page(r.Provider)); }

    private UIElement Summary(DateTime now)
    {
        var top = new StackPanel();
        if (Store.Total is { } total) top.Children.Add(M.Shrink(W.Number(Format.Money(total), 28, Store.OverBudget ? Ui.Alert : Ui.Primary), 116, 38));
        else
        {
            var none = W.Strong(Store.Rows.Any(r => r.Problem != null) ? "Couldn't check" : "Nothing yet");
            none.Margin = new Thickness(0, 6, 0, 6);
            top.Children.Add(none);
        }
        if (Store.BudgetUsed is { } used && Store.Budget.Amount is { } amount)
        {
            top.Children.Add(Ui.Text((used >= 1 ? "over your " : "of your ") + ProviderBillsStore.Money(amount) + " budget", 10.5, Store.OverBudget ? Ui.Alert : Ui.Secondary));
            var bar = W.MeterBar(used, 3.5, Store.OverBudget ? Ui.Alert : null);
            bar.Margin = new Thickness(0, 5, 0, 5);
            top.Children.Add(bar);
            if (Store.Gap(now) is { } gap) top.Children.Add(W.Quiet(gap));
        }
        else if (Store.Total == null) top.Children.Add(W.Wrapped(Store.Caption(now), 10.5, Ui.Secondary, 5));
        else top.Children.Add(W.Quiet(Store.Caption(now)));
        if (Store.Total == null) return top;

        var bottom = new StackPanel();
        if (ProviderBillsStore.Daily(Store.State.History, now) is { Count: > 0 } bars)
        {
            var spark = W.SparkBars(bars);
            spark.Height = Store.BudgetUsed == null ? 24 : 16;
            bottom.Children.Add(M.Tip(spark, "Spending per day, as this PC saw it"));
        }
        if (Store.Pace(now) is { } pace)
        {
            var words = W.Quiet($"on pace for {ProviderBillsStore.Money(Math.Round(pace))}");
            words.Margin = new Thickness(0, 4, 0, 0);
            bottom.Children.Add(words);
        }
        return M.Ends(top, bottom);
    }

    private static FrameworkElement Row(BillRow r, DateTime now)
    {
        return W.Row(ProviderBillsStore.Title(r.Provider), ProviderBillsStore.Detail(r, now), value: ProviderBillsStore.Value(r), alert: r.Cost == null && r.Problem?.NeedsYou() == true,
            onClick: () => Open(r), tip: ProviderBillsStore.Help(r));
    }

    public static UIElement Options(ProviderBillsStore store)
    {
        var warn = O.Pick("Light up at", new[] { 0.5, 0.8, 0.9, 1 }.Select(v => (v, Format.Percent(v))), store.Budget.WarnAt, v => store.SetBudget(store.Budget with { WarnAt = v }));
        void Follow() { warn.IsEnabled = store.Budget.Amount != null; warn.Opacity = warn.IsEnabled ? 1 : 0.4; }
        Follow();
        var amount = O.Field("None", store.Budget.Amount is { } a ? a.ToString(a == Math.Round(a) ? "F0" : "F2", CultureInfo.InvariantCulture) : "", text =>
        {
            store.SetBudget(store.Budget with { Amount = ProviderBillsStore.ParseBudget(text) });
            // The window doesn't redraw while someone types in it.
            Follow();
        });
        amount.Width = 90;
        return O.Stack(O.Setting("Monthly budget", null, W.Line(6, O.Text("$", 13), amount)), warn,
            O.Note("Months follow UTC, as the providers' bills do. The daily history stays on this PC."));
    }
}
