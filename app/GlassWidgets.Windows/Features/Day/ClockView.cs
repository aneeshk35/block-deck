using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Day;

internal enum ClockStyle { Digital, Analog, Words }

/// <summary>What the clock looks like. It's here and not with the other data because its simple look is a drawing.</summary>
internal sealed class ClockStore : WidgetStore
{
    public ClockStyle Style { get; private set; }
    public bool Seconds { get; private set; }
    /// <summary>Goes up when the clock itself changed: a new time zone, 12 or 24 hours, waking up.</summary>
    public int Epoch { get; private set; }

    public ClockStore(bool sample) : base(sample, "clock")
    {
        if (sample) return;
        Style = Load("style", ClockStyle.Digital);
        Seconds = Load("seconds", false);
    }

    public override TimeSpan Interval => Never;
    public override TimeSpan GlanceInterval => Seconds && Style == ClockStyle.Analog ? DayClock.ToNextSecond(DateTime.UtcNow) : DayClock.ToNextMinute(DateTime.UtcNow);

    protected override void ActiveChanged(bool active)
    {
        DaySystem.ClockChanged -= Restart;
        if (!active) return;
        DaySystem.Watch();
        DaySystem.ClockChanged += Restart;
        Restart();
    }

    private void Restart() => Publish(() => Epoch++);

    public void SetStyle(ClockStyle s) { Save("style", s); Publish(() => Style = s); }
    public void SetSeconds(bool on) { Save("seconds", on); Publish(() => Seconds = on); }

    public override Glance Glance(DateTime now)
    {
        var date = $"{DayClock.Date(now, "dddd")}, {DayClock.DayMonth(now)}";
        var suffix = DayClock.Suffix(now);
        // The hands and words show the time themselves; the value is then only for screen readers.
        return Style switch
        {
            ClockStyle.Analog => new(DayClock.Full(now), date, Art: new Art.Drawing(() => new ClockFace { Seconds = Seconds, Now = now, Width = 100, Height = 100, Margin = new Thickness(-8) })),
            ClockStyle.Words => new(DayClock.Full(now), date, Art: new Art.Drawing(() => Words(now))),
            _ => new(DayClock.Time(now), date, suffix.Length > 0 ? suffix : null),
        };
    }

    private static Viewbox Words(DateTime now)
    {
        var (lead, hour) = ClockText.Words(DayClock.Local(now));
        var all = W.Stack(-6, lead.Length > 0 ? SimpleFont.Hero(lead, 21, Ui.Secondary) : null, SimpleFont.Hero(hour, 33));
        foreach (FrameworkElement line in all.Children) line.HorizontalAlignment = HorizontalAlignment.Center;
        var fit = DayUi.Shrink(all, HorizontalAlignment.Center);
        // Wider than the square a drawing gets.
        fit.Margin = new Thickness(-26, 0, -26, 0);
        return fit;
    }
}

/// <summary>A plain dial: twelve marks and two hands, and a thin third one when seconds are on.</summary>
internal sealed class ClockFace : FrameworkElement
{
    public bool Seconds { get; init; }
    public DateTime Now { get; init; }

    protected override void OnRender(DrawingContext dc)
    {
        var r = Math.Min(ActualWidth, ActualHeight) / 2;
        if (r <= 0) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var small = r < 30;
        var t = DayClock.Local(Now);
        Point At(double turn, double distance) { var a = turn * 2 * Math.PI - Math.PI / 2; return new(center.X + Math.Cos(a) * distance, center.Y + Math.Sin(a) * distance); }
        void Hand(double turn, double from, double to, double width, double opacity) =>
            dc.DrawLine(new Pen(Ui.White(opacity), width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, At(turn, from), At(turn, to));

        dc.DrawEllipse(Ui.White(0.05), null, center, r, r);
        if (!small) for (var i = 0; i < 60; i++) if (i % 5 != 0) Hand(i / 60.0, r * 0.93, r * 0.95, 0.8, 0.22);
        for (var i = 0; i < 12; i++)
        {
            var quarter = i % 3 == 0;
            Hand(i / 12.0, r * (quarter ? 0.82 : 0.87), r * 0.94, small ? 1 : quarter ? 1.8 : 1.2, quarter ? 0.85 : 0.4);
        }
        Hand((t.Hour % 12 + t.Minute / 60.0) / 12, 0, r * 0.5, small ? 2.4 : 4, 0.95);
        Hand(t.Minute / 60.0, 0, r * 0.76, small ? 1.6 : 2.6, 0.95);
        if (Seconds) Hand(t.Second / 60.0, -r * 0.14, r * 0.84, small ? 0.6 : 0.9, 0.6);
        var hub = small ? 1.8 : 3.4;
        dc.DrawEllipse(Ui.Primary, null, center, hub, hub);
        if (!small) dc.DrawEllipse(Ui.Ink, null, center, 1.2, 1.2);
    }
}

internal sealed class ClockView(ClockStore store) : FeatureView<ClockStore>(store)
{
    private readonly Border _time = new();
    private UIElement? _root;
    private (DateTime, int, ClockStyle, Room, int)? _made;
    /// <summary>The month on show in the large shape, counted from this one.</summary>
    private int _ahead;

    protected override TimeSpan? Tick => Store.Seconds && Store.Style != ClockStyle.Words ? DayClock.ToNextSecond(DateTime.UtcNow) : DayClock.ToNextMinute(DateTime.UtcNow);

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        var today = DayClock.Local(now).Date;
        // The date and the month stay as they are all day.
        if (_root == null || _made != (today, Store.Epoch, Store.Style, room, _ahead))
        {
            if (_made is { } old && old.Item1 != today) _ahead = 0;
            _made = (today, Store.Epoch, Store.Style, room, _ahead);
            if (_time.Parent is Panel panel) panel.Children.Remove(_time);
            _root = room switch { Room.Small => Square(now), Room.Medium => Wide(now, today), _ => Calendar(now, today) };
        }
        var dial = room == Room.Large ? 68 : 132;
        _time.Child = Store.Style switch
        {
            ClockStyle.Analog => new ClockFace { Seconds = Store.Seconds, Now = now, Width = dial, Height = dial, HorizontalAlignment = HorizontalAlignment.Left },
            ClockStyle.Words => Words(DayClock.Local(now), room == Room.Large ? 1.1 : 1),
            _ => Digits(now, room == Room.Large ? 62 : 47),
        };
        return _root;
    }

    /// <summary>The day on top and the time at the bottom, or only the dial.</summary>
    private UIElement Square(DateTime now)
    {
        if (Store.Style == ClockStyle.Analog) return new Grid { Children = { _time } };
        _time.VerticalAlignment = VerticalAlignment.Bottom;
        return DayUi.Dock(W.Stack(1, Ui.Text(DayClock.Date(now, "dddd"), 14, null, FontWeights.SemiBold), Ui.Text(DayClock.DayMonth(now, full: true), 12.5, Ui.Secondary)), null, _time);
    }

    private UIElement Wide(DateTime now, DateTime today)
    {
        var month = Month(today, today, 9.5, 16, false);
        var title = Ui.Text(DayClock.Date(now, "MMMM"), 11, Ui.Secondary, FontWeights.SemiBold);
        title.Margin = new Thickness(6, 0, 0, 5);
        var all = new Grid { ColumnDefinitions = { new() { Width = new GridLength(132) }, new() { Width = new GridLength(28) }, new() } };
        all.Children.Add(Square(now));
        // Beside the dial nothing else says which month it is.
        var right = DayUi.Dock(Store.Style == ClockStyle.Analog ? title : null, null, month);
        Grid.SetColumn(right, 2);
        all.Children.Add(right);
        return all;
    }

    private UIElement Calendar(DateTime now, DateTime today)
    {
        var culture = DayClock.Gregorian();
        var week = culture.Calendar.GetWeekOfYear(today, culture.DateTimeFormat.CalendarWeekRule, culture.DateTimeFormat.FirstDayOfWeek);
        var date = W.Stack(1, Ui.Text(DayClock.Date(now, "dddd"), 14, null, FontWeights.SemiBold), Ui.Text(DayClock.DayMonth(now, full: true), 12.5, Ui.Secondary), Ui.Text($"Week {week}", 12.5, Ui.Tertiary));
        foreach (FrameworkElement line in date.Children) line.HorizontalAlignment = HorizontalAlignment.Right;
        _time.VerticalAlignment = VerticalAlignment.Center;
        var top = W.Split(_time, date);
        top.Height = 68;

        var shown = new DateTime(today.Year, today.Month, 1).AddMonths(_ahead);
        void Go(int to) { _ahead = Math.Clamp(to, -1200, 1200); Queue(); }
        var head = W.Split(Ui.Text(shown.ToString("Y", culture), 14, null, FontWeights.SemiBold), _ahead != 0 ? W.Chip("Today", () => Go(0), tip: "Back to this month") : null,
            W.IconButton("chevronLeft", "The month before", () => Go(_ahead - 1), 10), W.IconButton("chevronRight", "The month after", () => Go(_ahead + 1), 10));
        head.Height = 20;
        return DayUi.Dock(W.Stack(0, top, DayUi.Hair(), head), null, new Border { Child = Month(shown, today, 13, 28, true), Margin = new Thickness(0, 8, 0, 0) });
    }

    private FrameworkElement Digits(DateTime now, double size)
    {
        var suffix = DayClock.Suffix(now);
        TextBlock Small(string t) => Ui.Text(t, size / 4, Ui.Secondary, FontWeights.Medium);
        var beside = W.Stack(0, suffix.Length > 0 ? Small(suffix) : null, Store.Seconds ? Small(DayClock.Date(now, "ss")) : null);
        // Digits have empty room at their left, which would put them out of line with the words above.
        var time = DayUi.Big(DayClock.Time(now), size);
        time.Margin = new Thickness(-size / 40, 0, 0, 0);
        return DayUi.Shrink(W.Line(4, time, beside));
    }

    private static FrameworkElement Words(DateTime local, double by)
    {
        var (lead, hour) = ClockText.Words(local);
        return DayUi.Shrink(W.Stack(-2, lead.Length > 0 ? Ui.Text(lead, 19 * by, Ui.Secondary, FontWeights.Light, Ui.Display) : null, Ui.Text(hour, 29 * by, null, FontWeights.Light, Ui.Display)));
    }

    /// <summary>The month `shown` is in, filling the room there is. `around` also shows the days next to it, faintly.</summary>
    private static Grid Month(DateTime shown, DateTime today, double size, double dot, bool around)
    {
        var month = ClockText.MonthOf(shown);
        var g = new Grid();
        for (var i = 0; i < 7; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
        void Put(UIElement e, int row, int column) { Grid.SetRow(e, row); Grid.SetColumn(e, column); g.Children.Add(e); }
        TextBlock Centered(TextBlock t) { (t.HorizontalAlignment, t.VerticalAlignment, t.TextTrimming) = (HorizontalAlignment.Center, VerticalAlignment.Center, TextTrimming.None); return t; }
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(size * 1.5) });
        for (var i = 0; i < 7; i++) Put(Centered(Ui.Text(month.Letters[i], Math.Max(size * 0.8, 8.5), Ui.Tertiary, FontWeights.SemiBold)), 0, i);
        var first = new DateTime(shown.Year, shown.Month, 1).AddDays(-month.Weeks[0].Count(d => d == null));
        for (var i = 0; i < month.Weeks.Count * 7; i++)
        {
            if (i % 7 == 0) g.RowDefinitions.Add(new RowDefinition());
            var (day, mine) = (first.AddDays(i), month.Weeks[i / 7][i % 7] != null);
            if (!mine && !around) continue;
            var now = mine && day == today;
            if (now) { var back = W.Dot(Ui.White(0.92), dot); back.HorizontalAlignment = HorizontalAlignment.Center; Put(back, i / 7 + 1, i % 7); }
            var color = now ? Ui.Ink : Ui.White(!mine ? 0.2 : day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.5 : 0.9);
            Put(Centered(Ui.Text($"{day.Day}", size, color, now ? FontWeights.Bold : FontWeights.Normal, size > 12 ? Ui.Display : null)), i / 7 + 1, i % 7);
        }
        return g;
    }
}

internal static class ClockOptions
{
    public static UIElement Make(ClockStore store)
    {
        var seconds = O.Toggle("Show seconds", store.Seconds, store.SetSeconds, "On the analog dial and the detailed clock");
        seconds.IsEnabled = store.Style != ClockStyle.Words;
        return O.Stack(
            O.Pick("Style", [(ClockStyle.Digital, "Digital"), (ClockStyle.Analog, "Analog"), (ClockStyle.Words, "Words")], store.Style, store.SetStyle),
            seconds,
            O.Note("12 or 24 hour time follows Windows Settings, under Time & language."));
    }
}
