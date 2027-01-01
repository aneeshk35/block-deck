using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GlassWidgets;

/// <summary>The three shapes a widget comes in, as on an iPhone's home screen.</summary>
public enum Room { Small, Medium, Large }

/// <summary>A size a widget can have: its letter and how much of the grid it takes.</summary>
public sealed record WidgetSize(string Name, Room Room, Span Span);

/// <summary>
/// Every widget has the same three sizes: Small is a square, Medium is two squares side by side, and Large is a square of
/// four. A bigger one shows more instead of the same thing drawn bigger.
/// </summary>
public static class WidgetSizes
{
    public static readonly IReadOnlyList<WidgetSize> All = [new("S", Room.Small, new(2, 2)), new("M", Room.Medium, new(4, 2)), new("L", Room.Large, new(4, 4))];

    /// <summary>Only for widgets that ask for it: the day across the top of a screen, as in BlockDeck's first look.</summary>
    public static readonly WidgetSize Giant = new("XL", Room.Large, new(8, 3));
    /// <summary>The sizes a widget can have, from small to big.</summary>
    public static IReadOnlyList<WidgetSize> For(WidgetSpec spec) => spec.Giant ? [.. All, Giant] : All;

    public static string Title(string name) => name switch { "S" => "Small", "M" => "Medium", "XL" => "Extra large", _ => "Large" };

    public static Span Of(Room room) => All[(int)room].Span;
    public static Room RoomOf(Span span) => span.Height > 2 ? Room.Large : span.Width > 2 ? Room.Medium : Room.Small;

    public static Span Usual(WidgetSpec spec, bool simple) => simple || !spec.Wide ? Of(Room.Small) : Of(Room.Medium);

    /// <summary>A saved size. Versions before 1.1 had other ones, which become the closest of the three.</summary>
    public static Span Read(WidgetSpec spec, bool simple, int[]? saved)
    {
        if (saved is not { Length: 2 } || saved[0] is < 1 or > 8 || saved[1] is < 1 or > 8) return Usual(spec, simple);
        if (spec.Giant && new Span(saved[0], saved[1]) == Giant.Span) return Giant.Span;
        if (saved[0] * saved[1] >= 12) return Of(Room.Large);
        return Of(saved[0] > saved[1] ? Room.Medium : Room.Small);
    }

    /// <summary>The size closest to what someone dragged it to.</summary>
    public static Span Closest(WidgetSpec spec, double width, double height) => For(spec).MinBy(s => Math.Abs(s.Span.X - width) + Math.Abs(s.Span.Y - height))!.Span;

    /// <summary>The next size up or down, or null at the end.</summary>
    public static Span? Next(WidgetSpec spec, Span now, bool bigger)
    {
        var all = For(spec);
        var to = (now == Giant.Span ? 3 : (int)RoomOf(now)) + (bigger ? 1 : -1);
        return to >= 0 && to < all.Count ? all[to].Span : null;
    }

    /// <summary>The simple look is one big value, so that one is drawn bigger.</summary>
    public static double Scale(bool simple, Span span) => simple && RoomOf(span) == Room.Large ? 2 : 1;
}

internal sealed class WidgetSizesSelfTest : SelfTest
{
    public override Task Run()
    {
        Equal(WidgetSizes.All.Select(s => s.Name).ToList(), ["S", "M", "L"], "three sizes");
        Span small = WidgetSizes.Of(Room.Small), medium = WidgetSizes.Of(Room.Medium), large = WidgetSizes.Of(Room.Large);
        Check(small.X == small.Y && large.X == large.Y, "small and large are squares");
        Check(medium.Y == small.Y && medium.X == large.X, "medium is as tall as small and as wide as large");
        WidgetSpec usualOne = WidgetCatalog.Find("vitals")!, giant = WidgetCatalog.Find("textClock")!;
        foreach (var s in WidgetSizes.All)
        {
            Equal(WidgetSizes.RoomOf(s.Span), s.Room, s.Name + " is itself");
            Equal(WidgetSizes.Closest(usualOne, s.Span.X + 9, s.Span.Y - 9), s.Span, "snaps to " + s.Name);
        }
        foreach (var spec in WidgetCatalog.All)
            foreach (var simple in new[] { false, true })
            {
                var usual = WidgetSizes.Usual(spec, simple);
                foreach (var s in WidgetSizes.All) Equal(WidgetSizes.Read(spec, simple, [s.Span.Width, s.Span.Height]), s.Span, $"{spec.Id} remembers {s.Name}");
                Equal(WidgetSizes.Read(spec, simple, [99, 1]), usual, "an unknown size becomes the usual one");
                Equal(WidgetSizes.Read(spec, simple, [2]), usual, "so does half a size");
                Equal(WidgetSizes.Read(spec, simple, null), usual, "no size is the usual one");
                // The sizes before 1.1.
                foreach (var (w, h, room) in new[] { (3, 3, Room.Small), (5, 5, Room.Large), (6, 6, Room.Large), (3, 2, Room.Medium), (5, 3, Room.Large), (6, 3, Room.Large), (8, 4, Room.Large) })
                    Equal(WidgetSizes.RoomOf(WidgetSizes.Read(spec, simple, [w, h])), room, $"{w}x{h} from before");
            }
        Equal(WidgetSizes.Next(usualOne, small, true), medium, "bigger"); Equal(WidgetSizes.Next(usualOne, medium, true), large, "and bigger"); Equal(WidgetSizes.Next(usualOne, large, true), (Span?)null, "the end");
        Equal(WidgetSizes.Next(usualOne, large, false), medium, "smaller"); Equal(WidgetSizes.Next(usualOne, small, false), (Span?)null, "the other end");
        Equal(WidgetSizes.Next(giant, large, true), WidgetSizes.Giant.Span, "one of them goes on"); Equal(WidgetSizes.Next(giant, WidgetSizes.Giant.Span, true), (Span?)null, "to its own end");
        Equal(WidgetSizes.Next(giant, WidgetSizes.Giant.Span, false), large, "and back");
        Equal(WidgetSizes.Read(giant, false, [8, 3]), WidgetSizes.Giant.Span, "remembers XL"); Equal(WidgetSizes.Read(usualOne, false, [8, 3]), large, "nobody else has it");
        Equal(WidgetSizes.Closest(giant, WidgetSizes.Giant.Span.X - 20, WidgetSizes.Giant.Span.Y + 20), WidgetSizes.Giant.Span, "dragged to XL"); Equal(WidgetSizes.Closest(usualOne, 2000, 300), large, "others stop at Large");
        return Task.CompletedTask;
    }
}
