using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>What the lines say.</summary>
internal static class TextWords
{
    private static string F(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);

    public static string App => "BlockDeck " + (typeof(TextWords).Assembly.GetName().Version?.ToString(3) ?? "");
    public static string Share(double? v) => v is { } x ? Format.Percent(x) : "-";
    /// <summary>"13.1/31.8 GB"</summary>
    public static string Memory(SystemStore s) => $"{F(s.MemoryUsed / 1073741824, "0.0")}/{F(s.MemoryTotal / 1073741824, "0.0")} GB";
    public static string? Speed(double? ghz) => ghz is { } v ? F(v, "0.0") + " GHz" : null;

    /// <summary>"1.2 MB/s", "80 kB/s": bytes, as browsers show a download.</summary>
    public static string Rate(double bytes) => bytes >= 99.5e6 ? F(bytes / 1e6, "0") + " MB/s" : bytes >= 999.5e3 ? F(bytes / 1e6, "0.0") + " MB/s" : F(Math.Max(0, bytes) / 1e3, "0") + " kB/s";

    /// <summary>"0d 7h 12m"</summary>
    public static string Uptime(TimeSpan t) => $"{(int)t.TotalDays}d {t.Hours}h {t.Minutes}m";

    /// <summary>The lines of the pixel look for a shape. Null is a gap.</summary>
    public static List<string?> Lines(TextStatsStore s, Room room, DateTime now, TimeSpan up)
    {
        var wait = s.Waiting;
        string cpu = "CPU: " + (wait ? "-" : Share(s.Cpu)), mem = "Mem: " + (wait ? "-" : Share(s.MemoryUsed / s.MemoryTotal)), gpu = "GPU: " + Share(s.Gpu);
        string down = "\u2193 " + Rate(s.Down), rise = "\u2191 " + Rate(s.Up), day = "Day: " + DayClock.Local(now).DayOfYear, alive = "Uptime: " + Uptime(up);
        if (room == Room.Small) return [cpu, mem, gpu, null, s.Drives.Count > 0 ? $"{s.Drives[0].Name}: {Format.Size(s.Drives[0].Free)}" : "C: -"];
        if (Speed(s.Ghz) is { } ghz) cpu += "  " + ghz;
        if (!wait) mem += "  " + Memory(s);
        string Drive(TextDrive d) => $"Disk {d.Name}: {Format.Size(d.Free)} free";
        if (room == Room.Medium) return [App, cpu, mem, gpu, null, s.Drives.Count > 0 ? Drive(s.Drives[0]) : "Disk C: -", $"Net: {down}  {rise}", null, $"{day}  {alive}"];
        return
        [
            App, cpu, mem, gpu, null,
            .. s.Drives.Count > 0 ? s.Drives.Take(2).Select(Drive) : ["Disk C: -"], $"Net: {down}", $"Net: {rise}", null,
            day, alive,
        ];
    }
}

/// <summary>The corner of numbers: lines on tight dark strips, or small labels with thin bars.</summary>
internal sealed class TextStatsView(TextStatsStore store) : FeatureView<TextStatsStore>(store)
{
    protected override UIElement Build() => Build(Room)!;

    /// <summary>Made-up ones, for drawings.</summary>
    public (DateTime Now, TimeSpan Up)? Made { get; init; }

    protected override UIElement? Build(Room room)
    {
        var (now, up) = Made ?? (DateTime.UtcNow, TimeSpan.FromMilliseconds(Environment.TickCount64));
        var size = WidgetSizes.Of(room);
        return Store.Style.Pixel ? Pixel(TextWords.Lines(Store, room, now, up), size.X, size.Y) : TextStyle.Shade(Clean(room, now, up));
    }

    private UIElement Pixel(List<string?> lines, double width, double height)
    {
        // In squares of the font: a line takes 10 and a gap 5, and a strip is 4 wider than its text.
        const double line = 10, gap = 5;
        var tall = lines.Sum(l => l == null ? gap : line);
        var wide = lines.OfType<string>().Max(l => 8 / Letters.Fit(l, Face.Pixel, 1, double.MaxValue)) + 3;
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var size = Letters.Whole(8 * Math.Min(width / wide, height / tall), dpi);
        var unit = size / 8;
        var all = new StackPanel { VerticalAlignment = VerticalAlignment.Center, UseLayoutRounding = true };
        var above = 0.0;
        foreach (var l in lines)
        {
            if (l == null) { above += gap * unit; continue; }
            all.Children.Add(new Letters(l, Face.Pixel, size, Ui.Primary, strip: true) { Margin = new Thickness(0, above, 0, 0) });
            above = unit;
        }
        return all;
    }

    private FrameworkElement Clean(Room room, DateTime now, TimeSpan up)
    {
        var accent = Store.Style.Brush(Store.Look);
        var wait = Store.Waiting;
        var large = room == Room.Large;
        var memory = wait ? 0 : Store.MemoryUsed / Store.MemoryTotal;
        FrameworkElement Share(string name, double? part, string? more = null) => Row(name, more != null && large ? $"{more}   {(wait ? "-" : TextWords.Share(part))}" : wait ? "-" : TextWords.Share(part), part ?? 0, accent);
        FrameworkElement Drive(TextDrive d) => Row("Disk " + d.Name, Format.Size(d.Free) + " free", d.Total > 0 ? 1 - d.Free / d.Total : 0, accent);
        var cpu = Share("CPU", Store.Cpu, TextWords.Speed(Store.Ghz));
        var mem = Share("Memory", memory, wait ? null : TextWords.Memory(Store));
        var gpu = Share("GPU", Store.Gpu);
        var disk = Store.Drives.Count > 0 ? Drive(Store.Drives[0]) : Row("Disk C", "-", 0, accent);
        var all = new Grid { Margin = new Thickness(4), UseLayoutRounding = true };
        void Put(FrameworkElement e, int row, int column = 0) { while (all.RowDefinitions.Count <= row) all.RowDefinitions.Add(new RowDefinition()); Grid.SetRow(e, row); Grid.SetColumn(e, column); e.VerticalAlignment = VerticalAlignment.Center; all.Children.Add(e); }
        if (room == Room.Small) { Put(cpu, 0); Put(mem, 1); Put(gpu, 2); Put(Store.Drives.Count > 0 ? Row("Disk", Format.Size(Store.Drives[0].Free), 1 - Store.Drives[0].Free / Math.Max(1, Store.Drives[0].Total), accent) : disk, 3); return all; }
        if (room == Room.Medium)
        {
            foreach (var w in new[] { new GridLength(1, GridUnitType.Star), new GridLength(26), new GridLength(1, GridUnitType.Star) }) all.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            Put(cpu, 0); Put(mem, 0, 2); Put(gpu, 1); Put(disk, 1, 2);
            Put(Row("Down", TextWords.Rate(Store.Down)), 2); Put(Row("Uptime", TextWords.Uptime(up)), 2, 2);
            return all;
        }
        FrameworkElement[] rows = [Row(TextWords.App, "", null, accent, title: true), cpu, mem, gpu, disk, .. Store.Drives.Skip(1).Take(1).Select(Drive),
            Row("Down", TextWords.Rate(Store.Down)), Row("Up", TextWords.Rate(Store.Up)), Row("Day of the year", DayClock.Local(now).DayOfYear.ToString(CultureInfo.InvariantCulture)), Row("Uptime", TextWords.Uptime(up))];
        foreach (var r in rows) Put(r, all.RowDefinitions.Count);
        return all;
    }

    /// <summary>A label and its value, over a thin bar when it's a share of something.</summary>
    private static StackPanel Row(string name, string value, double? part = null, Brush? accent = null, bool title = false)
    {
        var words = new Grid();
        words.Children.Add(new Letters(name.ToUpper(CultureInfo.InvariantCulture), Face.Semibold, 11.5, title ? accent ?? Ui.Primary : Ui.White(0.88), 0.12));
        if (value.Length > 0) words.Children.Add(new Letters(value, Face.Semibold, 12.5, Ui.Primary, 0.03) { HorizontalAlignment = HorizontalAlignment.Right });
        var all = new StackPanel { Children = { words } };
        if (part is not { } p) return all;
        var bar = new Grid { Height = 3, Margin = new Thickness(0, 4, 0, 0) };
        bar.Children.Add(new Border { Background = Ui.White(0.3), CornerRadius = new CornerRadius(1.5) });
        p = double.IsFinite(p) ? Math.Clamp(p, 0, 1) : 0;
        var split = new Grid();
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) });
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - p, GridUnitType.Star) });
        split.Children.Add(new Border { Background = accent, CornerRadius = new CornerRadius(1.5) });
        bar.Children.Add(split);
        all.Children.Add(bar);
        return all;
    }
}
