using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class ModelBoardView : FeatureView<ModelBoardStore>
{
    public ModelBoardView(ModelBoardStore store) : base(store)
    {
        DateTime? arrived = null;
        MouseEnter += (_, _) => arrived = DateTime.UtcNow;
        MouseLeave += (_, _) =>
        {
            // A pointer that only passes over doesn't count as looking.
            if (DateTime.UtcNow - arrived > TimeSpan.FromSeconds(1)) Store.MarkSeen();
            arrived = null;
        };
    }

    protected override TimeSpan? Tick => TimeSpan.FromMinutes(10);

    protected override UIElement Build() => Build(Room)!;

    /// <summary>On something clear, so the pointer counts as resting here between the rows too.</summary>
    protected override UIElement? Build(Room room) => new Grid { Background = Brushes.Transparent, Children = { room == Room.Small ? Newest(DateTime.UtcNow) : List(room, DateTime.UtcNow) } };

    /// <summary>The newest model and its price.</summary>
    private UIElement Newest(DateTime now)
    {
        var fresh = Store.NewCount;
        var header = W.Header("modelBoard", fresh > 0 ? M.Tip(W.Number($"{fresh} new", 10.5, Ui.Primary), "New since your pointer last rested here") : null);
        if (Store.Shown.FirstOrDefault() is not { } m) return NothingYet(Room.Small, header);
        var name = W.Wrapped(m.Name, 17, null, 2);
        (name.FontWeight, name.FontFamily) = (FontWeights.SemiBold, Ui.Display);
        var end = W.Stack(0, W.Number(m.PriceText, 14, Ui.Primary), W.Quiet($"{ModelsPrice.Context(m.Context)} context"));
        return M.Tip(M.Whole(W.Frame(header, M.Ends(W.Stack(2, name, W.Quiet($"{m.Maker}, {ModelsWords.Ago(m.Created, now)}")), end), 9), () => OpenIn.Url(m.Page), $"{m.Name}, {m.PriceText}"), About(m));
    }

    private UIElement NothingYet(Room room, FrameworkElement header) =>
        Store.Models.Count > 0 ? M.Ask(room, header, "star", "No models here", "Nothing from the makers you picked. Change them in this widget's options.")
        : Store.Failed ? M.Ask(room, header, "star", "No reply", "Couldn't reach OpenRouter's public list of models.", "Try again", Store.RefreshNow) : M.Ask(room, header, "star", "Getting the list", "Every model on OpenRouter, newest first");

    private UIElement List(Room room, DateTime now)
    {
        var large = room == Room.Large;
        var header = W.Header("modelBoard", W.Tabs([(BoardTab.New, "New"), (BoardTab.Retiring, "Retiring")], Store.Tab, Store.SetTab));
        if (Store.Shown.Count == 0) return NothingYet(room, header);
        var retiring = Store.Tab == BoardTab.Retiring;
        var models = retiring ? ModelBoardStore.Retiring(Store.Shown, now) : Store.Shown;
        if (models.Count == 0) return M.Ask(room, header, "check", "No shutdowns announced", "Models with a date to go show up here, soonest first.");
        var most = large ? 10 : 4;
        var rows = models.Take(most).Select(m => (UIElement)(retiring ? RetiringRow(m, now) : NewRow(m, now))).ToList();
        var more = models.Count > most ? $"+{models.Count - most} more" : null;
        var note = !retiring ? large ? $"{models.Count} models, prices per million tokens" : "Dollars per million tokens, in / out" : more != null ? more + ". Dates can still move." : "Dates can still move.";
        var age = Store.UpdatedAt is { } at && now - at > ModelsCatalog.Stale ? W.Quiet($"list is {DateText.Short(at, now)} old") : null;
        if (!large) return W.Frame(header, M.Ends(W.Stack(1, [.. rows]), W.Split(W.Quiet(note), age)), 6);
        var names = W.Split(W.Quiet(retiring ? "Model" : "Model and maker"), retiring ? W.Line(0, W.Quiet("last day"), M.Cell("left", 40)) : W.Line(0, M.Cell("in / out", 72), M.Cell("context", 41), M.Cell("age", 29)));
        foreach (var t in ((StackPanel)((StackPanel)names.Children[0]).Children[0]).Children.OfType<TextBlock>()) (t.FontWeight, t.FontFamily) = (FontWeights.Normal, Ui.Font);
        DockPanel.SetDock(names, Dock.Top);
        var body = new DockPanel { Children = { names, M.Share(25.5, rows) } };
        return W.Frame(header, M.Ends(body, W.Split(W.Quiet(note), age)), 12);
    }

    private FrameworkElement NewRow(ModelsEntry m, DateTime now)
    {
        // Without a dot of its own a row still leaves room for one, so the names line up.
        var mark = Store.IsNew(m) ? Mark.Colored(Ui.Primary) : Store.NewCount > 0 ? Mark.Colored(Brushes.Transparent) : null;
        return W.Row(m.Name, m.Maker, mark, onClick: () => OpenIn.Url(m.Page), tip: About(m),
            trailing: W.Line(0, M.Cell(m.PriceText, 72, Ui.Primary, atLeast: true), M.Cell(ModelsPrice.Context(m.Context), Room == Room.Large ? 41 : 35), M.Cell(DateText.Short(m.Created, now), 29)));
    }

    private static string About(ModelsEntry m) => $"{m.Maker} {m.Name}: {m.PriceText} per million tokens in and out, {ModelsPrice.Context(m.Context)} context" + (m.Tiers.Count > 0 ? ", more for long prompts" : "") + (m.Varies ? ", changes by time of day" : "");

    private static FrameworkElement RetiringRow(ModelsEntry m, DateTime now)
    {
        var days = m.DaysLeft(now) ?? 0;
        var date = ModelsCalendar.Date(m.Expires)?.ToString("MMM d", CultureInfo.CurrentCulture) ?? "";
        return W.Row(m.Name, m.Maker, onClick: () => OpenIn.Url(m.Page), tip: $"OpenRouter may remove {m.Name} on this day.",
            trailing: W.Line(0, W.Number(date), M.Cell(days == 0 ? "today" : $"{days}d", 40, Ui.Primary)));
    }

    /// <summary>Where the list of makers was scrolled to: the options are made anew after every change.</summary>
    private static double _scrolled;

    public static UIElement Options(ModelBoardStore store)
    {
        var all = O.Button("Show all", () => store.SetMakers([]), enabled: store.Makers.Count > 0);
        var words = store.Makers.Count == 0 ? "Showing every maker" : $"Showing {store.Makers.Count} {(store.Makers.Count == 1 ? "maker" : "makers")}";
        return O.Stack(O.Setting(words, null, all),
            store.Models.Count == 0 ? O.Text("Turn the widget on once to load the list of makers.") : Makers(store),
            O.Note("Prices and dates come from OpenRouter's public list, checked every 6 hours. The dot means it's new since your pointer last rested here."));
    }

    private static ScrollViewer Makers(ModelBoardStore store)
    {
        var rows = W.Stack(9, [.. store.AllMakers.Select(m => W.Split(Ui.Text(m.Name, 13), O.Switch(store.Makers.Contains(m.Name), on => store.SetMaker(m.Name, on), m.Name)))]);
        rows.Margin = new Thickness(0, 2, 12, 2);
        var scroll = new ScrollViewer { Content = rows, Height = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        var back = _scrolled;
        scroll.Loaded += (_, _) => scroll.ScrollToVerticalOffset(back);
        scroll.ScrollChanged += (_, _) => { if (scroll.IsLoaded) _scrolled = scroll.VerticalOffset; };
        return scroll;
    }
}
