using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class LlmPulseView(LlmPulseStore store) : FeatureView<LlmPulseStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(1);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var age = Store.Age(DateTime.UtcNow) is { } words
            ? M.Tip(Ui.Text(words, 10.5, Store.Problem?.NeedsYou() == true ? Ui.Alert : Ui.Secondary), Store.Problem?.Sentence("Langfuse") ?? "When these numbers were read") : null;
        // The name alone takes the whole width of the small shape.
        var header = room == Room.Small ? W.HeaderNamed("LLM Pulse", Icons.Of("llmPulse")) : W.Header("llmPulse", age);
        if (Store.Hour is not { } hour || Store.HasKey == false) return Missing(room, header);
        if (hour.Requests == 0) return M.Ask(room, header, "pulse", "Quiet", "No model calls in the hour before the last check.");
        return room switch { Room.Small => W.Frame(header, Short(hour)), Room.Large => W.Frame(header, Long(hour), 10), _ => W.Frame(header, Full(hour)) };
    }

    private UIElement Missing(Room room, FrameworkElement header)
    {
        if (Store.HasKey == false) return M.Ask(room, header, "pulse", "Connect Langfuse", "See your live app's last hour: requests, errors, speed and cost.", "Add keys", M.OpenAccounts);
        return Store.Problem switch
        {
            null => M.Ask(room, header, "pulse", "Reading", "Asking Langfuse about the last hour"),
            ModelsProblem.Rejected => M.Ask(room, header, "pulse", "Keys refused", "Langfuse refused the keys. Each region has its own, so check the server too.", "Open Accounts", M.OpenAccounts),
            { } p when p.NeedsYou() => M.Ask(room, header, "pulse", "Needs a look", p.Sentence("Langfuse"), "Open Accounts", M.OpenAccounts),
            { } p => M.Ask(room, header, "pulse", p == ModelsProblem.Limited ? "Busy" : "No answer", p.Sentence("Langfuse"), p == ModelsProblem.Limited ? null : "Try again", Store.RefreshNow),
        };
    }

    /// <summary>Requests, or the errors when there are too many of them.</summary>
    private UIElement Short(PulseHour hour)
    {
        var line = W.SparkLine(hour.Line);
        line.Height = 30;
        var high = Store.ErrorsHigh;
        return M.Ends(M.Big(high ? LlmPulseStore.Rate(hour.ErrorRate) : LlmPulseStore.Count(hour.Requests), high ? "of requests failing" : "requests an hour", 32, 132, high ? Ui.Alert : null),
            W.Stack(4, line, W.Quiet(high ? $"{LlmPulseStore.Count(hour.Requests)} requests" : $"{LlmPulseStore.Rate(hour.ErrorRate)} errors, {Format.Money(hour.Cost)}")));
    }

    private UIElement Long(PulseHour hour)
    {
        var peak = hour.Line.Count > 0 ? hour.Line.Max() : 0;
        var most = W.Stack(1, W.Quiet("busiest 5 minutes"), W.Number(LlmPulseStore.Count((long)peak), 15, Ui.Primary));
        foreach (TextBlock t in most.Children) t.TextAlignment = TextAlignment.Right;
        most.VerticalAlignment = VerticalAlignment.Bottom;
        var line = W.SparkLine(hour.Line, 2);
        line.Margin = new Thickness(0, 12, 0, 4);
        var top = W.Split(M.Big(LlmPulseStore.Count(hour.Requests), "requests in an hour", 38, 200), most);
        UIElement Cell(string name, string value, string under, string tip, bool alert = false) => M.Tip(W.Stack(1, W.Quiet(name), W.Number(value, 18, alert ? Ui.Alert : Ui.Primary), W.Quiet(under)), tip);
        var each = hour.Cost / hour.Requests;
        var facts = W.Stack(12,
            W.Columns(10, Cell("errors", LlmPulseStore.Rate(hour.ErrorRate), $"{LlmPulseStore.Count(hour.Errors)} failed", $"Lights up from {Format.Percent(Store.Choice.ErrorAlert)}", Store.ErrorsHigh),
                Cell("typical reply", LlmPulseStore.Seconds(hour.P50), "half are faster", "Half of the replies took less than this (p50)"),
                Cell("slowest 5%", LlmPulseStore.Seconds(hour.P95), "take longer", "One reply in twenty took longer than this (p95)")),
            W.Columns(10, Cell("cost", Format.Money(hour.Cost), "this hour", "What Langfuse worked out for this hour"),
                Cell("per request", ModelsPrice.Cost(each), "on average", "The cost divided by the requests"),
                Cell("pace", Format.Money(hour.Cost * 24), "a day like this", "If every hour of the day were like this one")));
        facts.Margin = new Thickness(0, 12, 0, 0);
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(facts, Dock.Bottom);
        var axis = W.Split(W.Quiet("an hour ago"), W.Quiet("now"));
        DockPanel.SetDock(axis, Dock.Bottom);
        return new DockPanel { Children = { top, facts, axis, line } };
    }

    private UIElement Full(PulseHour hour)
    {
        var line = W.SparkLine(hour.Line);
        line.Height = 40;
        line.VerticalAlignment = VerticalAlignment.Bottom;
        line.Margin = new Thickness(16, 0, 0, 0);
        var count = W.Stack(0, M.Shrink(W.Number(LlmPulseStore.Count(hour.Requests), 30, Ui.Primary), 140, 40), W.Quiet("requests in an hour"));
        var top = new DockPanel { VerticalAlignment = VerticalAlignment.Top };
        top.Children.Add(count);
        top.Children.Add(line);
        return M.Ends(top, W.Columns(4,
            Stat("errors", LlmPulseStore.Rate(hour.ErrorRate), $"{LlmPulseStore.Count(hour.Errors)} of {LlmPulseStore.Count(hour.Requests)} failed", Store.ErrorsHigh),
            Stat("typical", LlmPulseStore.Seconds(hour.P50), "Half of the replies took less than this (p50)"),
            Stat("slowest 5%", LlmPulseStore.Seconds(hour.P95), "One reply in twenty took longer than this (p95)"),
            Stat("cost", Format.Money(hour.Cost), "What Langfuse worked out for this hour")));
    }

    private static UIElement Stat(string name, string value, string tip, bool alert = false) => M.Tip(W.Stack(0, W.Number(value, 14, alert ? Ui.Alert : Ui.Primary), W.Quiet(name)), tip);

    public static UIElement Options(LlmPulseStore store) => O.Stack(
        O.Pick("Check every", LlmPulseStore.Every.Select(m => (m, m == 60 ? "hour" : $"{m} minutes")), store.Choice.Minutes, m => store.SetChoice(store.Choice with { Minutes = m })),
        O.Pick("Light up when errors reach", LlmPulseStore.Alerts.Select(a => (a, Format.Percent(a))), store.Choice.ErrorAlert, a => store.SetChoice(store.Choice with { ErrorAlert = a })),
        O.Note("Each check asks Langfuse twice. Its free plan allows 100 questions a day, so 5 minutes only suits the paid plans."));
}
