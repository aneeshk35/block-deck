using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>The text widgets: their words, the pixel font, the counters, and both letterings in all three shapes on a dark and a bright wallpaper.</summary>
internal sealed class TextSelfTest : SelfTest
{
    public override Task Run() => Models.ShapeSheet.OnUi(() =>
    {
        Equal(new[] { 0, 80_400, 999_400, 1_200_000, 112_000_000 }.Select(b => TextWords.Rate(b)).ToList(), ["0 kB/s", "80 kB/s", "999 kB/s", "1.2 MB/s", "112 MB/s"], "speeds");
        Equal(TextWords.Uptime(new TimeSpan(12, 7, 5, 59)), "12d 7h 5m", "uptime");
        Equal(PcCounters.Busiest([("pid_1_luid_0x0_eng_0_engtype_3D", 20), ("pid_2_luid_0x0_eng_0_engtype_3D", 15), ("pid_1_luid_0x0_eng_1_engtype_Copy", 30)]), 0.35, "programs on one engine add up, and the busiest one counts");
        Equal(PcCounters.Busiest([]), 0.0, "nothing uses the graphics card");
        Equal(TextStyle.Hex("125, 255,196"), "#7DFFC4", "a look's accent");
        Check(TextStyle.Hex("1,2") == null && TextStyle.Hex("") == null && TextStyle.Hex("300,1,1") == null && TextStyle.Hex(null) == null, "not an accent");
        Equal(((SolidColorBrush)new TextStyle(Accent: TextStyle.Match).Brush(null)).Color.ToString(), "#FFFFD45C", "gold without a look");
        Equal(((SolidColorBrush)new TextStyle(Accent: "from a newer version").Brush("1,2,3")).Color.ToString(), "#FFFFD45C", "gold for a colour it doesn't know");
        Equal(Letters.Plain("SÁBADO 7\u202FPM"), "SABADO 7 PM", "accents and narrow spaces");
        Equal(Letters.Whole(8 * 2.9, 1), 16.0, "whole squares");
        Equal(Letters.Whole(8 * 2.9, 1.5), 8 * 4 / 1.5, "whole squares on a 150% screen");
        Equal(Letters.Whole(1, 1), 8.0, "never nothing");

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
        foreach (var room in Enum.GetValues<Room>()) foreach (var line in TextWords.Lines(stats, room, night, up).OfType<string>()) Check(Letters.Covers(line), $"the font can write \"{line}\"");

        var sky = new LinearGradientBrush(Color.FromRgb(214, 232, 250), Color.FromRgb(255, 250, 236), 90);
        foreach (var lettering in new[] { "pixel", "clean" })
            foreach (var (name, wallpaper) in new (string, Brush?)[] { ("dark", null), ("bright", sky) })
            {
                void Draw(string what, Func<FeatureView> make) => Models.ShapeSheet.Draw($"text-{what}-{lettering}-{name}", make, p => Check(false, p), () => Check(true, what), wallpaper, bare: true);
                var style = new TextStyle(lettering);
                Draw("clock", () => { var s = new TextClockStore(true); s.SetStyle(style); return new TextClockView(s) { Now = night }; });
                Draw("calendar", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(style); return new TextCalendarView(s) { Now = night }; });
                Draw("calendar6", () => { var s = new TextClockStore(true, "textCalendar"); s.SetStyle(style); return new TextCalendarView(s) { Now = new DateTime(2026, 8, 30, 18, 0, 0, DateTimeKind.Utc) }; });
                Draw("stats", () => { var s = new TextStatsStore(true); s.SetStyle(style); return new TextStatsView(s) { Made = (night, up) }; });
                if (name == "dark") Draw("waiting", () => { var s = new TextStatsStore(false); s.SetStyle(style); return new TextStatsView(s) { Made = (night, up) }; });
            }
    });
}
