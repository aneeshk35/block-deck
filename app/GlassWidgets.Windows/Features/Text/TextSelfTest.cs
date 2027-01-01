using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>The text widgets: their words, the pixel font, the counters, and both letterings in all three sizes on a dark and a bright wallpaper.</summary>
internal sealed class TextSelfTest : SelfTest
{
    public override Task Run() => Models.ShapeSheet.OnUi(() =>
    {
        Equal(new[] { 0L, 14_131, 1_048_570, 1_258_291, 16_642_998_272L }.Select(b => TextWords.Bytes(b)).ToList(), ["0.0 B", "13.8 kB", "1.0 MB", "1.2 MB", "15.5 GB"], "sizes");
        Equal(TextWords.Bytes(771.4 * 1073741824, 0), "771 GB", "free space"); Equal(TextWords.Bytes(1.5 * 1099511627776, 0), "1.5 TB", "a big drive");
        Equal(TextWords.Uptime(new TimeSpan(12, 7, 5, 59)), "12d 7h 5m", "uptime");
        Equal(PcCounters.Busiest([("pid_1_luid_0x0_eng_0_engtype_3D", 20), ("pid_2_luid_0x0_eng_0_engtype_3D", 15), ("pid_1_luid_0x0_eng_1_engtype_Copy", 30)]), 0.35, "programs on one engine add up, and the busiest one counts");
        Equal(PcCounters.Busiest([]), 0.0, "nothing uses the graphics card");
        Equal(TextStyle.Hex("125, 255,196"), "#7DFFC4", "a look's accent");
        Check(TextStyle.Hex("1,2") == null && TextStyle.Hex("") == null && TextStyle.Hex("300,1,1") == null && TextStyle.Hex(null) == null, "not an accent");
        Equal(((SolidColorBrush)new TextStyle(Accent: TextStyle.Match).Brush(null)).Color.ToString(), "#FFFFD45C", "gold without a look");
        Equal(((SolidColorBrush)new TextStyle(Accent: "from a newer version").Brush("1,2,3")).Color.ToString(), "#FFFFD45C", "gold for a colour it doesn't know");
        Equal(Letters.Plain("SÁBADO 7\u202FPM"), "SABADO 7 PM", "accents and narrow spaces");
        // Thai for Friday, whose marks Plain would drop.
        Check(Letters.Shape("\u0E28\u0E38\u0E01\u0E23\u0E4C", Face.Pixel, 32, 0).Shape.Bounds.Height > Letters.Shape("\u0E28\u0E01\u0E23", Face.Pixel, 32, 0).Shape.Bounds.Height, "other scripts keep their marks");

        using (var counters = new PcCounters())
        {
            System.Threading.Thread.Sleep(300);
            var (gpu, ghz) = counters.Read();
            Check(gpu is null or (>= 0 and <= 1), $"graphics load {gpu}");
            Check(ghz is null or (> 0.1 and < 12), $"processor speed {ghz}");
            Console.WriteLine($"  this PC: graphics {gpu?.ToString("0.00") ?? "unknown"}, processor {ghz?.ToString("0.00") ?? "unknown"} GHz");
        }

        var night = new DateTime(2026, 12, 30, 12, 24, 0, DateTimeKind.Utc);       // a Wednesday, the longest day
        var up = new TimeSpan(12, 17, 42, 0);
        var stats = new TextStatsStore(true);
        foreach (var (_, line) in TextWords.Lines(stats, night, up)) Check(Letters.Covers(line), $"the font can write \"{line}\"");

        // The evening the first BlockDeck was photographed: the three as they were, to lay over those pictures.
        var then = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 12, 22, 23, 10, 0));
        foreach (var (kind, make) in new (string, Func<FeatureView>)[] {
            ("textClock", () => { var s = new TextClockStore(true); s.SetStyle(new TextStyle(Accent: "mint")); return new TextClockView(s) { Now = then }; }),
            ("textStats", () => new TextStatsView(new TextStatsStore(true)) { Now = then, Up = new TimeSpan(5, 7, 31, 0) }),
            ("textCalendar", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(new TextStyle(Accent: "mint")); return new TextCalendarView(s) { Now = then }; }) })
            Models.ShapeSheet.Draw("then-" + kind, make, p => Check(false, p), () => Check(true, kind), Brushes.Black, bare: true, sizes: [WidgetSizes.For(WidgetCatalog.Find(kind)!)[2]]);

        // And its clean lettering, on a wallpaper of that evening.
        foreach (var (kind, make) in new (string, Func<FeatureView>)[] {
            ("textClock", () => { var s = new TextClockStore(true); s.SetStyle(new TextStyle("clean", "white")); return new TextClockView(s) { Now = then.AddMinutes(40) }; }),
            ("textStats", () => { var s = new TextStatsStore(true); s.SetStyle(new TextStyle("clean", "white")); return new TextStatsView(s) { Now = then }; }),
            ("textCalendar", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(new TextStyle("clean", "white")); return new TextCalendarView(s) { Now = then.AddDays(9) }; }) })
            Models.ShapeSheet.Draw("then-clean-" + kind, make, p => Check(false, p), () => Check(true, kind), Brushes.Black, bare: true, sizes: [WidgetSizes.For(WidgetCatalog.Find(kind)!)[2]]);

        var sky = new LinearGradientBrush(Color.FromRgb(214, 232, 250), Color.FromRgb(255, 250, 236), 90);
        foreach (var lettering in new[] { "pixel", "clean" })
            foreach (var (name, wallpaper) in new (string, Brush?)[] { ("dark", null), ("bright", sky) })
            {
                void Draw(string what, Func<FeatureView> make) => Models.ShapeSheet.Draw($"text-{what}-{lettering}-{name}", make, p => Check(false, p), () => Check(true, what), wallpaper, bare: true, sizes: WidgetSizes.For(WidgetCatalog.Find(what.StartsWith("clock", StringComparison.Ordinal) ? "textClock" : what.StartsWith("calendar", StringComparison.Ordinal) ? "textCalendar" : "textStats")!));
                var style = new TextStyle(lettering);
                Draw("clock", () => { var s = new TextClockStore(true); s.SetStyle(style); return new TextClockView(s) { Now = night }; });
                Draw("calendar", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(style); return new TextCalendarView(s) { Now = night }; });
                Draw("calendar6", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(style); return new TextCalendarView(s) { Now = new DateTime(2026, 8, 30, 18, 0, 0, DateTimeKind.Utc) }; });
                Draw("stats", () => { var s = new TextStatsStore(true); s.SetStyle(style); return new TextStatsView(s) { Now = night, Up = up }; });
                if (name == "dark") Draw("waiting", () => { var s = new TextStatsStore(false); s.SetStyle(style); return new TextStatsView(s) { Now = night, Up = up }; });
            }
    });
}
