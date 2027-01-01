using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>The month as plain text, today in the accent colour. Small is the month and today's number, Medium this week and the two after it.</summary>
internal sealed class TextCalendarView(TextClockStore store) : FeatureView<TextClockStore>(store)
{
    protected override TimeSpan? Tick => DayClock.ToNextMinute(DateTime.UtcNow);

    /// <summary>A made-up time, for drawings.</summary>
    public DateTime? Now { get; init; }

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = Now ?? DateTime.UtcNow;
        var culture = DayClock.Gregorian();
        var pixel = Store.Style.Pixel;
        var accent = Store.Style.Brush(Store.Look);
        var width = WidgetSizes.Of(room).X - 4;
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        Letters Write(string text, double size, Brush color, bool strong = false) => pixel
            ? new Letters(text, Face.Pixel, Letters.Whole(Letters.Fit(text, Face.Pixel, width, size), dpi), color)
            : new Letters(text, strong ? Face.Semibold : Face.Semilight, Letters.Fit(text, Face.Semilight, width - 8, size * 0.8), color);
        var month = ClockText.MonthOf(DayClock.Local(now));
        var today = month.Today.ToString(CultureInfo.InvariantCulture);
        FrameworkElement all;
        if (room == Room.Small)
        {
            all = TextClockView.Centered(W.Stack(6, Write(DayClock.Date(now, "MMMM").ToUpper(culture), 24, accent), Write(today, 96, Ui.Primary)));
        }
        else
        {
            var large = room == Room.Large;
            // The week today is in, and as many after it as there's room for, or the last ones of the month.
            var from = large ? 0 : Math.Max(0, Math.Min(month.Weeks.FindIndex(w => w.Contains(month.Today)), month.Weeks.Count - 3));
            var weeks = large ? month.Weeks : month.Weeks.Skip(from).Take(3).ToList();
            var title = Write($"{DayClock.Date(now, "MMMM")} {DayClock.Date(now, "yyyy")}", large ? 32 : 24, accent);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            var g = new Grid { Width = width };
            for (var i = 0; i < 7; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
            void Row(IEnumerable<(string Text, Brush Color, bool Strong)> cells, double size)
            {
                g.RowDefinitions.Add(new RowDefinition());
                var column = 0;
                foreach (var c in cells)
                {
                    var t = Write(c.Text, size, c.Color, c.Strong);
                    (t.HorizontalAlignment, t.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
                    Grid.SetRow(t, g.RowDefinitions.Count - 1);
                    Grid.SetColumn(t, column++);
                    g.Children.Add(t);
                }
            }
            var size = large ? 24 : 16;
            Row(month.Letters.Select(l => (l, Ui.White(0.72), false)), large ? 24 : 16);
            foreach (var week in weeks) Row(week.Select(d => d is { } n ? (n.ToString(CultureInfo.InvariantCulture), n == month.Today ? accent : Ui.Primary, n == month.Today) : ("", Ui.Primary, false)), size);
            var dock = new DockPanel { UseLayoutRounding = true, Margin = new Thickness(0, 2, 0, 2) };
            DockPanel.SetDock(title, Dock.Top);
            title.Margin = new Thickness(0, 0, 0, large ? 10 : 6);
            dock.Children.Add(title);
            dock.Children.Add(g);
            all = dock;
        }
        return pixel ? all : TextStyle.Shade(all);
    }
}
