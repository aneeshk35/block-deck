using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

/// <summary>Filled is working, amber is trouble, hollow is "couldn't check".</summary>
internal static class StatusDots
{
    public static Ellipse Dot(AiLevel level, double size = 7) => new()
    {
        Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, StrokeThickness = 1, Stroke = level == AiLevel.Unknown ? Ui.Secondary : null,
        Fill = level switch { AiLevel.Unknown => null, AiLevel.Fine => Ui.White(0.9), AiLevel.Maintenance => Ui.Tertiary, _ => Ui.Alert },
    };

    /// <summary>One dot per service in a circle, for the simple look (84 x 84).</summary>
    public static object Ring(IReadOnlyList<AiLevel> levels, bool waiting)
    {
        const double middle = 42;
        var all = new Canvas { Width = middle * 2, Height = middle * 2 };
        var radius = levels.Count > 1 ? 31 : 0;
        for (var i = 0; i < levels.Count; i++)
        {
            var angle = i * 2 * Math.PI / levels.Count - Math.PI / 2;
            var dot = Dot(levels[i], AiStatusStore.Bad(levels[i]) ? 17 : 12);
            Canvas.SetLeft(dot, middle + Math.Cos(angle) * radius - dot.Width / 2);
            Canvas.SetTop(dot, middle + Math.Sin(angle) * radius - dot.Height / 2);
            all.Children.Add(dot);
        }
        if (levels.Count < 2) return all;
        var bad = levels.Any(AiStatusStore.Bad);
        var icon = Icons.Make(waiting ? "more" : bad ? "warning" : levels.Contains(AiLevel.Unknown) ? "question" : "check", 17, bad ? Ui.Alert : Ui.Secondary);
        all.Children.Add(new Grid { Width = middle * 2, Height = middle * 2, Children = { icon } });
        return all;
    }
}

internal sealed class AiStatusView(AiStatusStore store) : FeatureView<AiStatusStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromMinutes(1);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        var (title, detail, alert) = Store.Headline(now);
        var color = alert ? Ui.Alert : Ui.Primary;
        if (room == Room.Small)
        {
            var dots = W.Columns(0, [.. Store.Services.Select(s => M.Tip(StatusDots.Dot(Store.LevelOf(s), 10), $"{AiStatusStore.Title(s)}: {Word(s)}"))]);
            foreach (FrameworkElement d in dots.Children) d.HorizontalAlignment = HorizontalAlignment.Left;
            var words = W.Stack(2, M.Shrink(W.Number(title, 23, color), 132, 32), W.Wrapped(detail, 11, Ui.Secondary, 2));
            var all = M.Whole(W.Frame(W.HeaderNamed("AI Status", Icons.Of("aiStatus")), M.Ends(words, dots), 10), OpenWorst, $"{title}. {detail}");
            return M.Tip(all, $"Open {AiStatusStore.Title(First)}'s status page");
        }
        var checkedAt = Store.CheckedAt is { } at && Store.Health.Count > 0 ? W.Quiet($"checked {ModelsWords.Ago(at, now)}") : null;
        if (room == Room.Medium)
        {
            var left = W.Stack(3, M.Shrink(W.Number(title, 23, color), 132, 32), W.Wrapped(detail, 11, Ui.Secondary, 3));
            return W.Frame(W.Header("aiStatus"), M.Sides(132, 20, M.Ends(left, checkedAt), M.Share(21.6, Store.Services.Select(Row))), 8);
        }
        var header = W.Header("aiStatus", checkedAt, W.IconButton("refresh", "Check again", Store.RefreshNow));
        var top = W.Stack(1, M.Shrink(W.Number(title, 30, color), 326, 40), W.Wrapped(detail, 12, Ui.Secondary, 2), M.Rule(12, 4));
        DockPanel.SetDock(top, Dock.Top);
        return W.Frame(header, new DockPanel { Children = { top, M.Share(44, Store.Services.Select(Block)) } }, 10);
    }

    /// <summary>The one a click on the small shape is about.</summary>
    private AiService First => Store.Worst?.Service ?? Store.Services[0];
    private void OpenWorst() => OpenIn.Url(AiStatusStore.Page(First));

    /// <summary>A service's state in a word or two. Nothing until it was checked for the first time.</summary>
    private string Word(AiService s) => !Store.Health.TryGetValue(s, out var h) ? "checking" : h.Level == AiLevel.Fine ? "working" : AiStatusStore.Word(h.Level);

    private Button Row(AiService service)
    {
        var level = Store.LevelOf(service);
        var name = Ui.Text(AiStatusStore.Title(service), 12, Store.Health.Count > 0 && level == AiLevel.Unknown ? Ui.Secondary : Ui.Primary, FontWeights.SemiBold);
        return Link(service, W.Split(W.Line(8, StatusDots.Dot(level), name), Ui.Text(Word(service), 10.5, AiStatusStore.Bad(level) ? Ui.Alert : Ui.Secondary)));
    }

    /// <summary>Two lines for a service: its name, and what its own page says.</summary>
    private Button Block(AiService service)
    {
        var level = Store.LevelOf(service);
        var health = Store.Health.GetValueOrDefault(service);
        var said = health == null ? "Reading its status page" : health.Title ?? (level switch { AiLevel.Fine => "No problems reported", AiLevel.Unknown => "Its status page didn't reply", AiLevel.Maintenance => "Planned upkeep", _ => "Reports trouble" });
        var words = W.Stack(1, Ui.Text(AiStatusStore.Title(service), 13, null, FontWeights.SemiBold), Ui.Text(said, 11, Ui.Secondary));
        var line = W.Split(W.Split(words), Ui.Text(Word(service), 11, AiStatusStore.Bad(level) ? Ui.Alert : Ui.Secondary), Icons.Make("chevronRight", 8, Ui.Tertiary));
        var dot = StatusDots.Dot(level, 9);
        dot.Margin = new Thickness(0, 0, 11, 0);
        return Link(service, new DockPanel { Children = { dot, line } });
    }

    private Button Link(AiService service, FrameworkElement content)
    {
        var b = M.Middle(W.Flat(content, () => OpenIn.Url(AiStatusStore.Page(service)), $"{AiStatusStore.Title(service)}, {Word(service)}"));
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        return M.Tip(b, Store.Health.GetValueOrDefault(service)?.Title ?? $"Open {AiStatusStore.Title(service)}'s status page");
    }

    public static UIElement Options(AiStatusStore store)
    {
        var rows = AiStatusStore.Everything.Select(s =>
        {
            var on = O.Switch(!store.Hidden.Contains(s), v => store.SetShown(s, v), AiStatusStore.Title(s));
            // At least one always stays on.
            on.IsEnabled = store.Services.Count > 1 || store.Hidden.Contains(s);
            return O.Setting(AiStatusStore.Title(s), null, on);
        });
        return O.Stack([.. rows, O.Note("Checked every 3 minutes while you can see the widget. A hollow dot means the page didn't reply.")]);
    }
}
