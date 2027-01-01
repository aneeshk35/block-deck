namespace GlassWidgets;

/// <summary>
/// Where the first BlockDeck had its three widgets, to the pixel: the day across the top of the main screen, the numbers in
/// the corner of the other one and the month at its bottom. Where that's taken or too small, the closest free spot, and a
/// smaller size when there's none.
/// </summary>
public static class OriginalPlaces
{
    public static readonly string[] Kinds = ["textClock", "textStats", "textCalendar"];

    /// <param name="screens">Without their taskbars, the main one first.</param>
    /// <param name="tall">The main screen's height with its taskbar.</param>
    public static Dictionary<string, (Box Frame, Span Span)> Of(IReadOnlyList<Box> screens, double tall)
    {
        var sizes = Kinds.Select(k => WidgetSizes.For(WidgetCatalog.Find(k)!).Select(s => s.Span).ToList()).ToList();
        // The biggest three that fit together.
        var sets = (from a in sizes[0] from b in sizes[1] from c in sizes[2] orderby a.Area + b.Area + c.Area descending select new[] { a, b, c }).ToList();
        var best = new Dictionary<string, (Box Frame, Span Span)>();
        foreach (var exact in new[] { true, false })
            foreach (var set in sets)
            {
                var got = Try(screens, tall, set, exact);
                if (got.Count > best.Count) best = got;
                if (best.Count == Kinds.Length) return best;
            }
        return best;
    }

    private static Dictionary<string, (Box Frame, Span Span)> Try(IReadOnlyList<Box> screens, double tall, Span[] set, bool exact)
    {
        var found = new Dictionary<string, (Box Frame, Span Span)>();
        Box main = screens[0], side = screens.Count > 1 ? screens[1] : screens[0];
        double corner = screens.Count > 1 ? 40 : 24;
        foreach (var (kind, s) in Kinds.Zip(set))
        {
            var home = kind == "textClock" ? main : side;
            // The windows these were in were bigger than what was in them: 4 above the day, and the month's was 740 tall.
            Box then = kind switch
            {
                "textClock" => new(Math.Round(main.X + (main.Width - s.X) / 2), Math.Round(main.Y + (int)(tall * 0.075) + 4), s.X, s.Y),
                "textStats" => new(Math.Round(side.X + corner), Math.Round(side.Y + corner), s.X, s.Y),
                _ => new(Math.Round(side.X + (side.Width - s.X) / 2), Math.Round(side.Bottom - 47 - s.Y), s.X, s.Y),
            };
            var taken = found.Values.Select(f => f.Frame).ToList();
            if (exact && Inside(then, home) && !taken.Any(then.Meets)) { found[kind] = (then, s); continue; }
            foreach (var screen in screens.OrderBy(x => x == home ? 0 : 1))
            {
                var grid = new DesktopGrid(screen);
                if (grid.Nearest(then, s, grid.TakenBy(taken)) is not { } cell) continue;
                found[kind] = (grid.Frame(cell, s), s);
                break;
            }
        }
        return found;
    }

    internal static bool Inside(Box f, Box screen) => f.X >= screen.X && f.Y >= screen.Y && f.Right <= screen.Right && f.Bottom <= screen.Bottom;
}

internal sealed class OriginalPlacesSelfTest : SelfTest
{
    public override Task Run()
    {
        Box desk = new(0, 0, 1920, 1032), upright = new(1920, -685, 1080, 1872);
        var then = OriginalPlaces.Of([desk, upright], 1080);
        Equal(then["textClock"].Frame, new Box(393, 85, 1134, 261), "the day, as it was");
        Equal((then["textStats"].Frame.X, then["textStats"].Frame.Y), (1960.0, -645.0), "the numbers, as they were");
        Equal((then["textCalendar"].Frame.X + 23, then["textCalendar"].Frame.Y + 3), (2110.0, 397.0), "the month, as it was");
        // 1080p, 1440p and 4K, at the scales Windows offers, alone and with a second screen of any kind.
        var screens = new[] { (1920, 1080), (2560, 1440), (3840, 2160), (1366, 768), (1080, 1920), (1280, 800) }.SelectMany(s => new[] { 1, 1.25, 1.5, 1.75, 2 }.Select(z => (W: s.Item1 / z, H: s.Item2 / z))).Where(s => s.W >= 900 && s.H >= 600).ToList();
        foreach (var a in screens)
            foreach (var b in screens.Select(s => ((double W, double H)?)s).Append(null))
            {
                List<Box> all = [new(0, 0, a.W, a.H - 48)];
                if (b is { } two) all.Add(new(a.W, -100, two.W, two.H - 48));
                var got = OriginalPlaces.Of(all, a.H);
                var name = $"{a.W:0}x{a.H:0} and {(b is { } t ? $"{t.W:0}x{t.H:0}" : "nothing")}";
                // Alone on less than 1280 x 720 there is no room for three, however small.
                if (b != null || (a.W >= 1280 && a.H >= 720)) Equal(got.Count, 3, $"all three fit on {name}"); else Check(got.Count > 0, $"something fits on {name}");
                foreach (var (kind, (f, span)) in got)
                {
                    Check(all.Any(s => OriginalPlaces.Inside(f, s)), $"{kind} is on the screen with {name}");
                    Check((f.Width, f.Height) == (span.X, span.Y), $"{kind} has its own size with {name}");
                    Check(!got.Any(o => o.Key != kind && o.Value.Frame.Meets(f)), $"{kind} covers nothing with {name}");
                }
            }
        return Task.CompletedTask;
    }
}
