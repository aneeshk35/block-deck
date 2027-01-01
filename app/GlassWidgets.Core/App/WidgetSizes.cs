namespace GlassWidgets;

/// <summary>One size a widget can have. Only the named ones are in menus; dragging the corner also stops at those in between.</summary>
public sealed record WidgetSize(string? Name, Span Span);

/// <summary>The sizes of a widget, like on a phone: it grows as a whole, so everything in it gets bigger too.</summary>
public static class WidgetSizes
{
    private static readonly WidgetSize[] Square = [new("S", new(2, 2)), new("M", new(3, 3)), new("L", new(4, 4)), new(null, new(5, 5)), new("XL", new(6, 6))];
    private static readonly WidgetSize[] Wide = [new("S", new(3, 2)), new("M", new(4, 2)), new(null, new(5, 3)), new("L", new(6, 3)), new(null, new(7, 4)), new("XL", new(8, 4))];
    private static readonly WidgetSize[] Player = [new("S", new(2, 2)), new(null, new(3, 3)), new("M", new(4, 2)), new("L", new(4, 4)), new(null, new(5, 5)), new(null, new(6, 3)), new("XL", new(6, 6)), new(null, new(8, 4)), new(null, new(8, 8))];

    public static string Title(string name) => name switch { "S" => "Small", "M" => "Medium", "L" => "Large", _ => "Extra large" };

    /// <summary>From small to big.</summary>
    public static IReadOnlyList<WidgetSize> For(WidgetSpec spec, bool simple) => simple ? Square : spec.Fluid ? Player : spec.Wide ? Wide : Square;

    public static Span Usual(WidgetSpec spec, bool simple) => simple ? new(2, 2) : new(spec.Columns * 2, 2);

    /// <summary>A saved size, if it's still one of this widget's.</summary>
    public static Span Read(WidgetSpec spec, bool simple, int[]? saved) =>
        saved is { Length: 2 } && For(spec, simple).Any(s => s.Span == new Span(saved[0], saved[1])) ? new(saved[0], saved[1]) : Usual(spec, simple);

    /// <summary>The size closest to what someone dragged it to.</summary>
    public static Span Closest(WidgetSpec spec, bool simple, double width, double height) =>
        For(spec, simple).MinBy(s => spec.Fluid && !simple ? Math.Abs(s.Span.X - width) + Math.Abs(s.Span.Y - height) : Math.Abs(s.Span.X - width))!.Span;

    /// <summary>The next named size up or down, or null at the end.</summary>
    public static Span? Next(WidgetSpec spec, bool simple, Span now, bool bigger)
    {
        var named = For(spec, simple).Where(s => s.Name != null).Select(s => s.Span);
        var found = bigger ? named.Where(s => s.Area > now.Area).OrderBy(s => s.Area).Cast<Span?>().FirstOrDefault() : named.Where(s => s.Area < now.Area).OrderByDescending(s => s.Area).Cast<Span?>().FirstOrDefault();
        return found;
    }

    /// <summary>How much bigger everything in the widget is drawn.</summary>
    public static double Scale(WidgetSpec spec, bool simple, double width, double height)
    {
        if (spec.Fluid && !simple) return 1;
        var usual = Usual(spec, simple);
        return Math.Min(width / usual.X, height / usual.Y);
    }
}

internal sealed class WidgetSizesSelfTest : SelfTest
{
    public override Task Run()
    {
        foreach (var spec in WidgetCatalog.All)
            foreach (var simple in new[] { false, true })
            {
                var all = WidgetSizes.For(spec, simple);
                var usual = WidgetSizes.Usual(spec, simple);
                Check(all.Any(s => s.Span == usual), $"{spec.Id} has its usual size");
                Equal(WidgetSizes.Scale(spec, simple, usual.X, usual.Y), 1.0, $"{spec.Id} is drawn as it was at its usual size");
                Equal(all.Where(s => s.Name != null).Select(s => s.Name).ToList(), ["S", "M", "L", "XL"], $"{spec.Id} has four named sizes");
                foreach (var s in all)
                {
                    Equal(WidgetSizes.Closest(spec, simple, s.Span.X + 9, s.Span.Y - 9), s.Span, $"{spec.Id} snaps to {s.Span}");
                    Equal(WidgetSizes.Read(spec, simple, [s.Span.Width, s.Span.Height]), s.Span, $"{spec.Id} remembers {s.Span}");
                }
                Equal(WidgetSizes.Read(spec, simple, [99, 1]), usual, "an unknown size becomes the usual one");
                Equal(WidgetSizes.Read(spec, simple, null), usual, "no size is the usual one");
                // Bigger, all the way up, then smaller all the way down, ends.
                var at = usual; var steps = 0;
                while (WidgetSizes.Next(spec, simple, at, true) is { } up) { Check(up.Area > at.Area && ++steps < 9, "bigger is bigger"); at = up; }
                while (WidgetSizes.Next(spec, simple, at, false) is { } down) { Check(down.Area < at.Area && ++steps < 18, "smaller is smaller"); at = down; }
                Equal(at, all.Where(s => s.Name != null).MinBy(s => s.Span.Area)!.Span, "down to the smallest");
            }
        return Task.CompletedTask;
    }
}
