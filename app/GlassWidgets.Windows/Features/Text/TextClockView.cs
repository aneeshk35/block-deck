using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>The day in huge letters, the date under it in the accent colour, and the time. The large shape adds the month, and the extra large one goes across half a screen.</summary>
internal sealed class TextClockView(TextClockStore store) : FeatureView<TextClockStore>(store)
{
    protected override TimeSpan? Tick => DayClock.ToNextMinute(DateTime.UtcNow);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = Now ?? DateTime.UtcNow;
        var culture = DayClock.Gregorian();
        var small = room == Room.Small;
        var day = DayClock.Date(now, small ? "ddd" : "dddd").TrimEnd('.').ToUpper(culture);
        var date = small ? DayClock.DayMonth(now) : $"{DayClock.DayMonth(now, full: true)}, {DayClock.Date(now, "yyyy")}";
        var accent = Store.Style.Brush(Store.Look);
        var width = (Giant ? WidgetSizes.Giant.Span : WidgetSizes.Of(room)).X - 4;
        if (Giant) return Across(width, day, date, DayClock.Full(now), accent);
        return Store.Style.Pixel ? Pixel(room, width, day, date, DayClock.Full(now), accent, now) : Clean(room, width, day, date, DayClock.Full(now), accent, now);
    }

    /// <summary>A made-up time, for drawings.</summary>
    public DateTime? Now { get; init; }

    /// <summary>As it was in the first look: the day as wide as it gets.</summary>
    private UIElement Across(double width, string day, string date, string time, Brush accent)
    {
        if (!Store.Style.Pixel)
            return TextStyle.Shade(Centered(W.Stack(8, new Letters(day, Face.Light, Letters.Fit(day, Face.Light, width - 12, 110, 0.2), Ui.Primary, 0.2),
                new Letters(date.ToUpper(DayClock.Gregorian()), Face.Semilight, 25, accent, 0.26), new Letters(time, Face.Light, 38, Ui.White(0.94), 0.08))));
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        return Centered(W.Stack(16, new Letters(day, Face.Pixel, Letters.Whole(Letters.Fit(day, Face.Pixel, width, 120, 0.125), dpi), Ui.Primary, 0.125),
            new Letters(date, Face.Pixel, Letters.Whole(32, dpi), accent), new Letters($"- {time} -", Face.Pixel, Letters.Whole(32, dpi), Ui.Primary)));
    }

    private UIElement Pixel(Room room, double width, string day, string date, string time, Brush accent, DateTime now)
    {
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var small = room == Room.Small;
        Letters Word(string text, double most, Brush color, double spread = 0) => new(text, Face.Pixel, Letters.Whole(Letters.Fit(text, Face.Pixel, width, most, spread), dpi), color, spread);
        var all = W.Stack(small ? 7 : 10, Word(day, small ? 56 : 64, Ui.Primary, 0.125), Word(date, small ? 24 : 24, accent), Word($"- {time} -", small ? 24 : room == Room.Large ? 32 : 24, Ui.Primary));
        if (room == Room.Large) all.Children.Add(Month(now, accent, 0, (text, color) => new Letters(text, Face.Pixel, Letters.Whole(16, dpi), color)));
        return Centered(all);
    }

    private UIElement Clean(Room room, double width, string day, string date, string time, Brush accent, DateTime now)
    {
        var small = room == Room.Small;
        Letters Word(string text, Face face, double most, Brush color, double spread) => new(text, face, Letters.Fit(text, face, width - 8, most, spread), color, spread);
        var all = W.Stack(small ? 2 : 4, Word(day, Face.Light, small ? 58 : 66, Ui.Primary, 0.2), Word(date.ToUpper(DayClock.Gregorian()), Face.Semilight, small ? 15 : 17, accent, 0.26), Word(time, Face.Light, small ? 24 : room == Room.Large ? 34 : 26, Ui.White(0.94), 0.08));
        if (room == Room.Large) all.Children.Add(Month(now, accent, 2, (text, color) => new Letters(text, Face.Semilight, 14, color)));
        return TextStyle.Shade(Centered(all));
    }

    internal static StackPanel Centered(StackPanel all)
    {
        foreach (FrameworkElement e in all.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        all.VerticalAlignment = VerticalAlignment.Center;
        all.UseLayoutRounding = true;
        return all;
    }

    /// <summary>This month without boxes or lines, today in the accent colour.</summary>
    private static Grid Month(DateTime now, Brush accent, double more, Func<string, Brush, Letters> write)
    {
        var month = ClockText.MonthOf(DayClock.Local(now));
        var g = new Grid { Margin = new Thickness(0, 18, 0, 0), Width = 308 };
        for (var i = 0; i < 7; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
        void Add(int row, int column, string text, Brush color)
        {
            var t = write(text, color);
            (t.HorizontalAlignment, t.Margin) = (HorizontalAlignment.Center, new Thickness(0, 0, 0, 5 + more / 2));
            Grid.SetRow(t, row);
            Grid.SetColumn(t, column);
            g.Children.Add(t);
        }
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < 7; i++) Add(0, i, month.Letters[i], Ui.White(0.72));
        foreach (var week in month.Weeks)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var i = 0; i < 7; i++) if (week[i] is { } d) Add(g.RowDefinitions.Count - 1, i, d.ToString(System.Globalization.CultureInfo.InvariantCulture), d == month.Today ? accent : Ui.Primary);
        }
        return g;
    }
}
