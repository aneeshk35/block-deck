using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>
/// Draws with the numbers the first BlockDeck had in its Rainmeter files: the same places, sizes and colours. Everything is
/// in pixels of that layout, and a smaller widget is the same picture smaller.
/// </summary>
internal sealed class Sheet : FrameworkElement
{
    private readonly List<Action<DrawingContext>> _marks = [];
    private readonly double _scale;
    private readonly Size _size;

    public Sheet(Size size, double scale)
    {
        (_size, _scale) = (size, scale);
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Left, VerticalAlignment.Top);
    }

    /// <summary>A line with its top at y, the way Windows lays text out: x is its left edge, its middle or its right edge.</summary>
    /// <param name="spread">Extra space after each letter, in pixels.</param>
    public Sheet Text(string text, Face face, double size, double x, double y, Brush brush, TextAlignment align = TextAlignment.Left, double spread = 0)
    {
        if (text.Length == 0) return this;
        var (shape, wide) = Letters.Shape(text, face, size, spread / size);
        var left = align == TextAlignment.Center ? x - wide / 2 : align == TextAlignment.Right ? x - wide : x;
        return Mark(dc =>
        {
            dc.PushTransform(new TranslateTransform(face == Face.Pixel ? Math.Round(left) : left, y + size * (face == Face.Pixel ? 0.875 : 1.079)));
            dc.DrawGeometry(brush, null, shape);
            dc.Pop();
        });
    }

    public Sheet Box(double x, double y, double w, double h, Brush brush) => Mark(dc => dc.DrawRectangle(brush, null, new Rect(x, y, Math.Max(0, w), h)));
    public Sheet Mark(Action<DrawingContext> draw) { _marks.Add(draw); return this; }

    /// <summary>The soft shadow of the clean lettering: 2 down, 6 wide, 150 of 255 black.</summary>
    public Sheet Soft() { Effect = new DropShadowEffect { BlurRadius = 8 * _scale, ShadowDepth = 2 * _scale, Direction = 270, Opacity = 150 / 255.0, RenderingBias = RenderingBias.Quality }; return this; }

    protected override Size MeasureOverride(Size available) => new(_size.Width * _scale, _size.Height * _scale);

    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(_scale, _scale));
        foreach (var m in _marks) m(dc);
        dc.Pop();
    }
}

/// <summary>What the three originals share.</summary>
internal abstract class OriginalView<TStore>(TStore store) : FeatureView<TStore>(store) where TStore : WidgetStore
{
    protected static readonly Brush Hard = Ui.Hex("#96000000"), White = Ui.Hex("#FFFFFF");

    /// <summary>A made-up time, for drawings.</summary>
    public DateTime? Now { get; init; }
    protected DateTime Utc => Now ?? DateTime.UtcNow;

    protected abstract TextStyle Style { get; }
    protected abstract string Widget { get; }
    /// <summary>Draws into `back`, and into `front`, which has the soft shadow in the clean lettering. Gives what a screen reader says.</summary>
    protected abstract string Draw(Sheet back, Sheet front, bool pixel);

    protected override UIElement Build()
    {
        var full = WidgetCatalog.Find(Widget)!.Full!.Value;
        var span = Shape ?? full;
        var size = new Size(full.X, full.Y);
        var scale = Math.Min(1, Math.Min(span.X / full.X, span.Y / full.Y));
        Sheet back = new(size, scale), front = new(size, scale);
        var pixel = Style.Pixel;
        var words = Draw(back, front, pixel);
        if (!pixel) front.Soft();
        var all = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, UseLayoutRounding = true, Children = { back, front } };
        System.Windows.Automation.AutomationProperties.SetName(all, words);
        return all;
    }
    protected override UIElement? Build(Room room) => Build();
}

/// <summary>The day in huge letters, the date in the colour of the wallpaper, and the time.</summary>
internal sealed class TextClockView(TextClockStore store) : OriginalView<TextClockStore>(store)
{
    protected override TimeSpan? Tick => DayClock.ToNextMinute(DateTime.UtcNow);
    protected override TextStyle Style => Store.Style;
    protected override string Widget => "textClock";

    protected override string Draw(Sheet back, Sheet front, bool pixel)
    {
        var culture = DayClock.Gregorian();
        var local = DayClock.Local(Utc);
        string day = DayClock.Date(Utc, "dddd").ToUpper(culture), month = DayClock.Date(Utc, "MMMM"), time = DayClock.Full(Utc);
        var date = $"{local.Day} {month}{(pixel ? "," : "")} {local.Year.ToString(CultureInfo.InvariantCulture)}";
        var accent = Store.Style.Brush(Store.Look);
        var middle = WidgetCatalog.Find(Widget)!.Full!.Value.X / 2;
        // Some languages have longer days than any English one.
        double Fit(Face face, double size, double spread) => Math.Min(1, middle * 2 / Letters.Shape(day, face, size, spread / size).Width);
        if (pixel)
        {
            // The window this was in began 4 above the letters.
            const double up = -4;
            var f = Fit(Face.Pixel, 128, 16);
            var drop = 112 * (1 - f);
            front.Text(day, Face.Pixel, 128 * f, middle + 16 * f, 20 * f + up + drop, Hard, TextAlignment.Center, 16 * f);
            front.Text(day, Face.Pixel, 128 * f, middle, 4 + up + drop, White, TextAlignment.Center, 16 * f);
            front.Text(date, Face.Pixel, 40, middle + 5, 163 + up, Hard, TextAlignment.Center).Text(date, Face.Pixel, 40, middle, 158 + up, accent, TextAlignment.Center);
            front.Text($"- {time} -", Face.Pixel, 48, middle + 6, 224 + up, Hard, TextAlignment.Center).Text($"- {time} -", Face.Pixel, 48, middle, 218 + up, White, TextAlignment.Center);
        }
        else
        {
            const double down = 7;
            const double pt = 4.0 / 3;
            var f = Fit(Face.Light, 76 * pt, 22 * pt);
            front.Text(day, Face.Light, 76 * pt * f, middle, down, White, TextAlignment.Center, 22 * pt * f);
            front.Text(date.ToUpper(culture), Face.Semilight, 20 * pt, middle, 142 + down, accent, TextAlignment.Center, 7 * pt);
            front.Text(time, Face.Light, 28 * pt, middle, 186 + down, Ui.Hex("#EBFFFFFF"), TextAlignment.Center, 3 * pt);
        }
        return $"{day}, {date}, {time}";
    }
}

/// <summary>The month: a grey panel with a square for each day, or a dark rounded one.</summary>
internal sealed class TextCalendarView(TextClockStore store) : OriginalView<TextClockStore>(store)
{
    private static readonly Lazy<BitmapSource> Panel = new(() =>
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        var b = BitmapFrame.Create(new Uri("pack://application:,,,/BlockDeck;component/Features/Text/calendar.png"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        b.Freeze();
        return b;
    });

    protected override TimeSpan? Tick => DayClock.ToNextMinute(DateTime.UtcNow);
    protected override TextStyle Style => Store.Style;
    protected override string Widget => "textCalendar";

    protected override string Draw(Sheet back, Sheet front, bool pixel)
    {
        var month = ClockText.MonthOf(DayClock.Local(Utc));
        var title = DayClock.Date(Utc, "MMMM yyyy");
        var accent = Store.Style.Brush(Store.Look);
        var full = WidgetCatalog.Find(Widget)!.Full!.Value;
        IEnumerable<(int Day, int Column, int Row)> days = month.Weeks.SelectMany((w, r) => w.Select((d, c) => (d ?? 0, c, r))).Where(d => d.Item1 > 0);
        if (pixel)
        {
            double x = Math.Round((full.X - 700) / 2), y = Math.Round((full.Y - 740) / 2);
            back.Mark(dc => dc.DrawImage(Panel.Value, new Rect(x, y, 700, 740)));
            front.Text(title, Face.Pixel, 40, x + 36, y + 36, Ui.Hex("#3A3E47"));
            for (var i = 0; i < 7; i++) front.Text(month.Letters[i], Face.Pixel, 32, x + 80 + i * 90, y + 118, Ui.Hex("#5A5F6A"), TextAlignment.Center);
            var tile = accent.Clone();
            tile.Opacity = 170 / 255.0;
            tile.Freeze();
            foreach (var (day, c, r) in days)
            {
                if (day == month.Today) back.Box(x + 40 + c * 90, y + 170 + r * 90, 80, 80, tile);
                var n = day.ToString(CultureInfo.InvariantCulture);
                front.Text(n, Face.Pixel, 32, x + 82 + c * 90, y + 197 + r * 90, Ui.Hex("#AA000000"), TextAlignment.Center);
                front.Text(n, Face.Pixel, 32, x + 78 + c * 90, y + 193 + r * 90, White, TextAlignment.Center);
            }
        }
        else
        {
            const double pt = 4.0 / 3;
            double x = Math.Round((full.X - 500) / 2), y = full.Y - 450 - 13;
            var edge = new Pen(Ui.Hex("#20FFFFFF"), 1);
            edge.Freeze();
            back.Mark(dc => dc.DrawRoundedRectangle(Ui.Hex("#AF0E1117"), edge, new Rect(x + 1, y + 1, 498, 448), 22, 22));
            front.Text(title, Face.Light, 22 * pt, x + 40, y + 22, White);
            for (var i = 0; i < 7; i++) front.Text(month.Letters[i], Face.Semibold, 10 * pt, x + 58 + i * 64, y + 88, Ui.Hex("#96FFFFFF"), TextAlignment.Center);
            foreach (var (day, c, r) in days)
            {
                var today = day == month.Today;
                double cx = x + 58 + c * 64, cy = y + 124 + r * 52;
                if (today) back.Mark(dc => dc.DrawEllipse(accent, null, new Point(cx, cy + 12), 19, 19));
                (today ? back : front).Text(day.ToString(CultureInfo.InvariantCulture), Face.Regular, 13 * pt, cx, cy, today ? Ui.Hex("#0C0E14") : White, TextAlignment.Center);
            }
        }
        return $"{title}, {month.Today}";
    }
}

/// <summary>What the lines of numbers say.</summary>
internal static class TextWords
{
    private static string F(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);

    public static string App => "BlockDeck " + (typeof(TextWords).Assembly.GetName().Version?.ToString(2) ?? "1.1");
    public static string Share(double? v) => v is { } x ? F(Math.Clamp(x, 0, 1) * 100, "0") + "%" : "-";

    /// <summary>"15.5 GB", "13.8 kB": one unit is 1024 of the one before.</summary>
    public static string Bytes(double v, int decimals = 1)
    {
        v = double.IsFinite(v) ? Math.Max(0, v) : 0;
        var unit = 0;
        while (v >= 1023.95 && unit < 4) { v /= 1024; unit++; }
        return F(v, decimals == 0 && unit < 4 ? "0" : "0.0") + " " + new[] { "B", "kB", "MB", "GB", "TB" }[unit];
    }

    /// <summary>"5d 7h 32m"</summary>
    public static string Uptime(TimeSpan t) => $"{(int)t.TotalDays}d {t.Hours}h {t.Minutes}m";

    /// <summary>Every line and how far down it is.</summary>
    public static List<(double Y, string Text)> Lines(TextStatsStore s, DateTime now, TimeSpan up)
    {
        var wait = s.Waiting;
        string Net(int decimals) => $"Net: \u2193 {Bytes(s.Down, decimals)}/s  \u2191 {Bytes(s.Up, decimals)}/s";
        return
        [
            (0, $"{App} (Windows {(Environment.OSVersion.Version.Build >= 22000 ? 11 : 10)})"),
            (44, "CPU: " + (wait ? "-" : Share(s.Cpu))),
            (88, "GPU: " + Share(s.Gpu)),
            (132, "Mem: " + (wait ? "-" : $"{Bytes(s.MemoryUsed)} / {Bytes(s.MemoryTotal)}")),
            (200, s.Drives.Count > 0 ? $"Disk {s.Drives[0].Name}: {Bytes(s.Drives[0].Free, 0)} free" : "Disk C: -"),
            (244, Net(1) is { Length: <= 30 } net ? net : Net(0)),
            (312, "Day " + DayClock.Local(now).DayOfYear.ToString(CultureInfo.InvariantCulture)),
            (356, "Uptime: " + Uptime(up)),
        ];
    }
}

/// <summary>The corner of numbers: lines on tight dark strips, or four labels with thin bars.</summary>
internal sealed class TextStatsView(TextStatsStore store) : OriginalView<TextStatsStore>(store)
{
    private static readonly Brush Strip = Ui.Hex("#6E000000");
    public TimeSpan? Up { get; init; }
    protected override TextStyle Style => Store.Style;
    protected override string Widget => "textStats";

    protected override string Draw(Sheet back, Sheet front, bool pixel)
    {
        if (pixel)
        {
            var lines = TextWords.Lines(Store, Utc, Up ?? TimeSpan.FromMilliseconds(Environment.TickCount64));
            foreach (var (y, text) in lines)
            {
                back.Box(0, y, Math.Round(Letters.Shape(text, Face.Pixel, 32, 0).Width) + 16, 40, Strip);
                front.Text(text, Face.Pixel, 32, 8, y + 6, White);
            }
            return string.Join(", ", lines.Select(l => l.Text));
        }
        var accent = Store.Style.Brush(Store.Look);
        var wait = Store.Waiting;
        var disk = Store.Drives.Count > 0 && Store.Drives[0].Total > 0 ? 1 - Store.Drives[0].Free / Store.Drives[0].Total : (double?)null;
        (string Name, double? Part)[] rows = [("CPU", wait ? null : Store.Cpu), ("GPU", Store.Gpu), ("MEMORY", wait ? null : Store.MemoryUsed / Store.MemoryTotal), ("DISK " + (Store.Drives.Count > 0 ? Store.Drives[0].Name : "C"), disk)];
        // 16 further in than the lines of numbers.
        const double at = 16, size = 10 * 4.0 / 3;
        for (var i = 0; i < rows.Length; i++)
        {
            var y = at + i * 48;
            front.Text(rows[i].Name, Face.Semibold, size, at + 4, y, Ui.Hex("#D2FFFFFF"), TextAlignment.Left, 2 * 4.0 / 3);
            front.Text(TextWords.Share(rows[i].Part), Face.Semibold, size, at + 372, y, White, TextAlignment.Right);
            back.Box(at + 4, y + 25, 368, 4, Ui.Hex("#3CFFFFFF"));
            back.Box(at + 4, y + 25, Math.Round(368 * (rows[i].Part is { } p && double.IsFinite(p) ? Math.Clamp(p, 0, 1) : 0)), 4, accent);
        }
        return string.Join(", ", rows.Select(r => $"{r.Name} {TextWords.Share(r.Part)}"));
    }
}
