using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GlassWidgets.Windows.Features.Agents;

/// <summary>
/// What the agent and account widgets build their three shapes from. Small is one big figure at the bottom left, Medium
/// two parts side by side, and Large a part on top with lists under it, 298 high below the header.
/// </summary>
internal static class Shapes
{
    /// <summary>What a large widget has under its header.</summary>
    public const double Tall = 298;

    /// <summary>The header, then the body. The large one has a little more air between them.</summary>
    public static DockPanel Frame(Room room, UIElement header, UIElement body) => W.Frame(header, body, room == Room.Large ? 12 : 8);

    /// <summary>How many rows fit under each other.</summary>
    public static int Fit(double height, double row, double gap) => Math.Max(0, (int)((height + gap + 0.5) / (row + gap)));

    /// <summary>The gap that spreads rows over the room they have, within reason.</summary>
    public static double Gap(double height, double row, int rows, double least, double most = 16) => rows < 2 ? 0 : Math.Clamp((height - rows * row) / (rows - 1), least, most);

    // ---- Figures

    /// <summary>The number that matters, with its unit smaller beside it.</summary>
    public static TextBlock Figure(string value, double size, string? unit = null, Brush? color = null)
    {
        var t = W.Number(value, size, color ?? Ui.Primary);
        if (unit != null) t.Inlines.Add(new Run(unit) { FontSize = Math.Max(11, Math.Round(size * 0.5)), Foreground = color ?? Ui.Secondary });
        // Without the space the font keeps above and below, so it lines up with what's next to it.
        t.LineHeight = Math.Round(size * 1.08);
        t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        return t;
    }

    /// <summary>Gets smaller instead of being cut when there isn't room.</summary>
    public static Viewbox Shrink(UIElement e) => new() { Child = e, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>A small widget's body: everything sits at the bottom left.</summary>
    public static StackPanel AtBottom(double gap, params UIElement?[] parts)
    {
        var s = W.Stack(gap, parts);
        s.VerticalAlignment = VerticalAlignment.Bottom;
        return s;
    }

    /// <summary>A ring with a figure or an icon in it.</summary>
    public static Grid Ring(double value, double size, double line, UIElement inside, bool alert = false)
    {
        var f = (FrameworkElement)inside;
        (f.HorizontalAlignment, f.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        return new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Children = { W.Ring(value, size, line, alert ? Ui.Alert : null), inside } };
    }

    /// <summary>A figure with a quiet line right under it, in the middle.</summary>
    public static StackPanel Inside(TextBlock figure, string? under)
    {
        var s = W.Stack(1, figure, under == null ? null : W.Quiet(under));
        foreach (FrameworkElement c in s.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
        return s;
    }

    /// <summary>A few short facts side by side, each a value above its name.</summary>
    public static Grid Facts(params (string Value, string Name, bool Alert)[] facts) =>
        W.Columns(12, [.. facts.Select(f => (UIElement)W.Stack(1, Ui.Text(f.Value, 15, f.Alert ? Ui.Alert : Ui.Primary, FontWeights.SemiBold, Ui.Display), W.Quiet(f.Name)))]);

    /// <summary>The same under something that's in the middle.</summary>
    public static Grid FactsInMiddle(params (string Value, string Name, bool Alert)[] facts)
    {
        var g = Facts(facts);
        foreach (StackPanel s in g.Children) foreach (FrameworkElement t in s.Children) t.HorizontalAlignment = HorizontalAlignment.Center;
        return g;
    }

    /// <summary>A fact on a line of its own, 20 high: its name, then its value at the end.</summary>
    public static FrameworkElement Fact(string name, string value, bool alert = false)
    {
        var words = Ui.Text(name, 11, Ui.Secondary);
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(words, W.Number(value, 11.5, alert ? Ui.Alert : Ui.Primary));
        row.Height = 20;
        return row;
    }

    // ---- Lists

    public static Border Rule() => new() { Height = 1, Background = Ui.White(0.1), SnapsToDevicePixels = true };

    /// <summary>The name of a part of a large widget, 16 high.</summary>
    public static FrameworkElement Section(string title, params UIElement?[] trailing)
    {
        var t = Ui.Label(title);
        t.VerticalAlignment = VerticalAlignment.Center;
        var s = W.Split(t, trailing);
        s.Height = 16;
        return s;
    }

    /// <summary>A row of two lines, 34 high: a name with its value, and under it what it's up to.</summary>
    public static StackPanel Pair(string title, string? detail, Mark mark, string? value, string? under = null, bool alert = false)
    {
        var name = W.Row(title, mark: mark, value: value, alert: alert);
        name.Height = 18;
        var words = W.Split(W.Quiet(detail ?? ""), under == null ? null : W.Quiet(under));
        words.Margin = new Thickness(mark.Icon != null ? 22 : 13, 0, 0, 0);
        words.Height = 16;
        return W.Stack(0, name, words);
    }

    /// <summary>A block that stays at the bottom with the rest above it.</summary>
    public static DockPanel Above(UIElement top, UIElement bottom)
    {
        var d = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(bottom, Dock.Bottom);
        d.Children.Add(bottom);
        d.Children.Add(top);
        return d;
    }

    // ---- Nothing to show

    /// <summary>Says why there's nothing, in the middle of a small or large widget and on one line in a medium one.</summary>
    public static FrameworkElement Nothing(Room room, string icon, string title, string? detail = null, string? button = null, Action? onClick = null)
    {
        var chip = button == null ? null : W.Chip(button, onClick ?? (() => { }), prominent: true);
        if (room == Room.Medium)
        {
            if (chip != null) chip.Margin = new Thickness(36, 0, 0, 0);
            var line = W.Stack(10, W.Empty(icon, title, detail), chip);
            line.VerticalAlignment = VerticalAlignment.Center;
            return line;
        }
        var large = room == Room.Large;
        var name = W.Wrapped(title, large ? 15 : 12, null, 2);
        name.FontWeight = FontWeights.SemiBold;
        var words = detail == null ? null : W.Wrapped(detail, large ? 12 : 10.5, Ui.Secondary, chip != null && !large ? 2 : 3);
        foreach (var t in new[] { name, words }) if (t != null) (t.TextAlignment, t.MaxWidth) = (TextAlignment.Center, large ? 240 : 132);
        var all = W.Stack(large ? 8 : 5, chip != null && !large ? null : Icons.Make(icon, large ? 40 : 22, large ? Ui.Secondary : null), name, words, chip);
        if (large && name.Margin.Top > 0) name.Margin = new Thickness(0, 14, 0, 0);
        if (chip != null) chip.Margin = new Thickness(0, large ? 14 : 8, 0, 0);
        foreach (FrameworkElement c in all.Children) c.HorizontalAlignment = HorizontalAlignment.Center;
        all.VerticalAlignment = VerticalAlignment.Center;
        return all;
    }
}
