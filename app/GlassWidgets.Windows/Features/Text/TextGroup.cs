using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>BlockDeck's first look: the day and the PC's numbers as plain text on the wallpaper, without any glass.</summary>
internal sealed class TextGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("textClock", s => new TextClockStore(s), s => new TextClockView(s), s => TextStyle.Options(s.Style, s.SetStyle)),
        Feature.Of("textCalendar", s => new TextClockStore(s, "textCalendar"), s => new TextCalendarView(s), s => TextStyle.Options(s.Style, s.SetStyle)),
        Feature.Of("textStats", s => new TextStatsStore(s), s => new TextStatsView(s), s => TextStyle.Options(s.Style, s.SetStyle)),
    ];
}

/// <summary>The lettering and the one colour. Saved by name, so a newer version can add some.</summary>
internal sealed record TextStyle(string Lettering = "pixel", string Accent = "gold")
{
    public const string Match = "match";
    public static readonly (string Id, string Title, string Hex)[] Accents =
        [("gold", "Gold", "#FFD45C"), ("mint", "Mint", "#7DFFC4"), ("sky", "Sky blue", "#8FD3FF"), ("rose", "Rose", "#FFA3BE"), ("white", "White", "#FFFFFF"), (Match, "Match the wallpaper", "")];

    public bool Pixel => Lettering != "clean";

    /// <summary>`look` is the accent of the look that's on, as "255,200,90". Gold when there's none.</summary>
    public Brush Brush(string? look)
    {
        if (Accent == Match && Hex(look) is { } own) return Ui.Hex(own);
        return Ui.Hex(Accents.FirstOrDefault(a => a.Id == Accent && a.Hex.Length > 0) is { Hex: { } hex } ? hex : Accents[0].Hex);
    }

    /// <summary>"255,200,90" as "#FFC85A".</summary>
    internal static string? Hex(string? rgb)
    {
        var parts = (rgb ?? "").Split(',');
        var values = parts.Select(p => byte.TryParse(p.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : (byte?)null).ToList();
        return values.Count == 3 && values.All(v => v != null) ? $"#{values[0]:X2}{values[1]:X2}{values[2]:X2}" : null;
    }

    public static UIElement Options(TextStyle now, Action<TextStyle> set) => O.Stack(
        O.Pick("Lettering", [("pixel", "Pixel"), ("clean", "Clean")], now.Pixel ? "pixel" : "clean", v => set(now with { Lettering = v })),
        O.Pick("Color", Accents.Select(a => (a.Id, a.Title)), Accents.Any(a => a.Id == now.Accent) ? now.Accent : "gold", v => set(now with { Accent = v })),
        O.Note("Text straight on your wallpaper, without glass. Times follow the 12 or 24 hour setting of Windows."));

    /// <summary>A soft shadow under the clean lettering, so it can be read on a bright sky too.</summary>
    public static FrameworkElement Shade(FrameworkElement e) { e.Effect = new DropShadowEffect { BlurRadius = 7, ShadowDepth = 1.5, Direction = 270, Opacity = 0.6, RenderingBias = RenderingBias.Quality }; return e; }
}

/// <summary>Nothing but the style: the time and the month come from the clock.</summary>
internal sealed class TextClockStore : WidgetStore
{
    public TextClockStore(bool sample, string kind = "textClock") : base(sample, kind) => Style = Load("style", new TextStyle());

    public TextStyle Style { get; private set; }
    /// <summary>The accent of the look that's on, when that's the colour to use.</summary>
    public string? Look { get; private set; }

    public override TimeSpan Interval => Style.Accent == TextStyle.Match ? TimeSpan.FromSeconds(20) : Never;
    public override TimeSpan GlanceInterval => DayClock.ToNextMinute(DateTime.UtcNow);

    protected override void ActiveChanged(bool active)
    {
        DaySystem.ClockChanged -= Redraw;
        if (!active) return;
        DaySystem.Watch();
        DaySystem.ClockChanged += Redraw;
        Redraw();
    }

    private void Redraw() => Publish(() => { });

    public void SetStyle(TextStyle s)
    {
        if (s == Style) return;
        Save("style", s);
        Publish(() => Style = s);
        UpdateActive();
        if (s.Accent == TextStyle.Match) RefreshNow();
    }

    public override Task Refresh()
    {
        var look = Style.Accent == TextStyle.Match ? Looks.Core.AccentNow() : null;
        if (look != Look) Publish(() => Look = look);
        return Task.CompletedTask;
    }

    public override Glance Glance(DateTime now) => new(DayClock.Time(now), $"{DayClock.Date(now, "dddd")}, {DayClock.DayMonth(now)}", DayClock.Suffix(now) is { Length: > 0 } s ? s : null);
}

/// <summary>A drive and how much of it is free.</summary>
internal sealed record TextDrive(string Name, double Free, double Total);

/// <summary>System vitals, and the few things the old corner of numbers had besides.</summary>
internal sealed class TextStatsStore : SystemStore
{
    public TextStatsStore(bool sample) : base(sample, "textStats")
    {
        Style = Load("style", new TextStyle());
        if (!sample) return;
        (Gpu, Ghz) = (0.06, 4.6);
        Drives = [new("C", 412 * 1073741824.0, 953 * 1073741824.0), new("D", 1310 * 1073741824.0, 1863 * 1073741824.0)];
    }

    public TextStyle Style { get; private set; }
    public string? Look { get; private set; }
    /// <summary>0 to 1, or null where Windows doesn't say.</summary>
    public double? Gpu { get; private set; }
    public double? Ghz { get; private set; }
    /// <summary>The one Windows is on comes first.</summary>
    public List<TextDrive> Drives { get; private set; } = [];

    private PcCounters? _counters;
    private int _turn;

    public void SetStyle(TextStyle s)
    {
        if (s == Style) return;
        Save("style", s);
        Publish(() => Style = s);
        _turn = 0;
        RefreshNow();
    }

    /// <summary>The graphics card every other time, drives and the look twice a minute.</summary>
    protected override Action? More()
    {
        var turn = _turn++;
        (double? Gpu, double? Ghz)? pc = null;
        if (_counters == null) _counters = new PcCounters();
        else if (turn % 2 == 1) pc = _counters.Read();
        List<TextDrive>? drives = null;
        string? look = Look;
        if (turn % 15 == 0)
        {
            drives = ReadDrives();
            look = Style.Accent == TextStyle.Match ? Looks.Core.AccentNow() : null;
        }
        return () =>
        {
            if (pc is { } p) (Gpu, Ghz) = p;
            if (drives != null) Drives = drives;
            Look = look;
        };
    }

    private static List<TextDrive> ReadDrives()
    {
        var found = new List<TextDrive>();
        var home = Path.GetPathRoot(Environment.SystemDirectory);
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).OrderBy(d => string.Equals(d.Name, home, StringComparison.OrdinalIgnoreCase) ? 0 : 1))
            try { if (d.IsReady) found.Add(new(d.Name.TrimEnd('\\', ':'), d.AvailableFreeSpace, d.TotalSize)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return found;
    }

    public override Glance Glance(DateTime now) => Waiting ? new("–", "checking") : new($"{Math.Round(Cpu * 100)}", "cpu", "%", new Art.Ring(Cpu), Cpu > 0.9);
}
