using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GlassWidgets.Windows.Features.LocalCode;

namespace GlassWidgets.Windows.Features;

/// <summary>
/// What the small and the large shape of the code and server widgets are made of. Small is a header and one big value with
/// a few words at the bottom. Large is a header, a strip of numbers or a chart, and a long list.
/// </summary>
internal static class CodeRooms
{
    /// <summary>What a header leaves of the height in Small and in Large.</summary>
    public const double SmallBody = 108, LargeBody = 302;
    /// <summary>A strip of numbers with the gap under it.</summary>
    public const double StatsRoom = 56;

    // ---- Small

    /// <summary>A number with its unit on the same line. Shrinks when it's too long.</summary>
    public static FrameworkElement Hero(string value, string? unit = null, double size = 42, Brush? color = null)
    {
        var t = new TextBlock { FontFamily = Ui.Display, FontWeight = FontWeights.SemiBold, FontSize = size, Foreground = color ?? Ui.Primary, LineHeight = Math.Round(size * 1.12), LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        t.Inlines.Add(new Run(value));
        if (!string.IsNullOrEmpty(unit)) t.Inlines.Add(new Run(" " + unit) { FontSize = Math.Max(12, Math.Round(size * 0.4)), Foreground = Ui.Secondary });
        return LocalParts.Fit(t);
    }

    /// <summary>The whole small widget: something to look at under the header, then the value and its words at the bottom.</summary>
    public static FrameworkElement Small(UIElement header, FrameworkElement? picture, FrameworkElement? hero, string caption, string? detail = null, bool alert = false, Action? open = null, string? tip = null, int lines = 1, bool alertDetail = false)
    {
        var words = W.Wrapped(caption, 12.5, alert ? Ui.Alert : Ui.Primary, lines);
        words.FontWeight = FontWeights.SemiBold;
        if (lines == 1) words.TextWrapping = TextWrapping.NoWrap;
        var quiet = string.IsNullOrEmpty(detail) ? null : W.Quiet(detail);
        if (quiet != null && alertDetail) quiet.Foreground = Ui.Alert;
        if (quiet != null && lines > 1) quiet.Margin = new Thickness(0, 3, 0, 0);
        var text = W.Stack(1, hero, words, quiet);
        text.VerticalAlignment = VerticalAlignment.Bottom;
        var body = new Grid { Height = SmallBody, Children = { text } };
        if (picture != null) { picture.VerticalAlignment = VerticalAlignment.Top; body.Children.Add(picture); }
        if (open == null) { if (tip != null) { body.Background = Brushes.Transparent; body.ToolTip = tip; } return W.Frame(header, body); }
        var all = W.Flat(body, open, tip ?? caption);
        all.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        all.ToolTip = tip;
        return W.Frame(header, all);
    }

    /// <summary>A ring with its value inside.</summary>
    public static Grid Ring(double value, double size, string text, string? under = null, bool alert = false)
    {
        var number = W.Number(text, Math.Round(size * 0.25), alert ? Ui.Alert : Ui.Primary);
        var words = W.Stack(-1, number, under == null ? null : W.Quiet(under));
        foreach (FrameworkElement w in words.Children) w.HorizontalAlignment = HorizontalAlignment.Center;
        words.HorizontalAlignment = HorizontalAlignment.Center;
        words.VerticalAlignment = VerticalAlignment.Center;
        return new Grid { Width = size, Height = size, Children = { W.Ring(value, size, Math.Round(size * 0.085), alert ? Ui.Alert : Ui.Primary), words } };
    }

    // ---- Nothing to show

    /// <summary>
    /// Nothing to show, still loading, or a next step, in the way that fits each shape: words at the bottom of Small,
    /// beside the icon in Medium, and in the middle of Large. Small has room for the button or the detail, not both.
    /// </summary>
    public static UIElement State(Room room, string icon, string title, string? detail = null, UIElement? button = null, bool alert = false)
    {
        var color = alert ? Ui.Alert : Ui.Primary;
        if (room == Room.Large)
        {
            var (picture, name) = (Icons.Make(icon, 40, alert ? Ui.Alert : Ui.Secondary), Ui.Text(title, 17, color, FontWeights.SemiBold, Ui.Display));
            name.TextWrapping = TextWrapping.Wrap;
            name.TextAlignment = TextAlignment.Center;
            TextBlock? words = null;
            if (detail != null) { words = W.Wrapped(detail, 12.5, Ui.Secondary, 6); words.TextAlignment = TextAlignment.Center; words.MaxWidth = 250; }
            var all = W.Stack(0, picture, name, words, button);
            foreach (FrameworkElement e in all.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 14, 0, 0);
            if (words != null) words.Margin = new Thickness(0, 5, 0, 0);
            if (button is FrameworkElement b) b.Margin = new Thickness(0, 16, 0, 0);
            all.VerticalAlignment = VerticalAlignment.Center;
            // A little above the middle looks like the middle under a header.
            all.Margin = new Thickness(0, 0, 0, 20);
            return all;
        }
        if (room == Room.Medium)
        {
            var text = W.Stack(2, W.Strong(title), detail == null ? null : W.Wrapped(detail, 11, Ui.Secondary, button == null ? 4 : 3));
            ((TextBlock)text.Children[0]).Foreground = color;
            if (button is FrameworkElement b) { b.Margin = new Thickness(0, 8, 0, 0); text.Children.Add(b); }
            text.VerticalAlignment = VerticalAlignment.Center;
            var i = Icons.Make(icon, 22, alert ? Ui.Alert : Ui.Secondary);
            i.Margin = new Thickness(2, 0, 14, 0);
            i.VerticalAlignment = VerticalAlignment.Center;
            return new DockPanel { VerticalAlignment = VerticalAlignment.Center, Children = { i, text } };
        }
        var top = Icons.Make(icon, 26, alert ? Ui.Alert : Ui.Secondary);
        top.HorizontalAlignment = HorizontalAlignment.Left;
        top.VerticalAlignment = VerticalAlignment.Top;
        top.Margin = new Thickness(0, 4, 0, 0);
        var said = W.Wrapped(title, 13, color, button == null && detail != null ? 2 : 3);
        said.FontWeight = FontWeights.SemiBold;
        if (button is FrameworkElement chip) chip.Margin = new Thickness(0, 7, 0, 0);
        var bottom = W.Stack(0, said, button == null && detail != null ? W.Wrapped(detail, 10.5, Ui.Secondary, 2) : null);
        if (button != null) bottom.Children.Add(button);
        bottom.VerticalAlignment = VerticalAlignment.Bottom;
        return new Grid { Children = { top, bottom } };
    }

    /// <summary>Still looking: a pulsing dot and a word, in the same place as State's words.</summary>
    public static UIElement Waiting(Room room, string word)
    {
        var words = Ui.Text(word, room == Room.Large ? 13 : 12, Ui.Secondary);
        var line = W.Line(8, W.PulsingDot(), words);
        line.VerticalAlignment = room == Room.Small ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        line.HorizontalAlignment = room == Room.Large ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        return line;
    }

    public static Button Next(string title, Action onClick) => W.Chip(title, onClick, prominent: true);

    // ---- Large

    /// <summary>Under each other with the margins they have, where the gaps differ. W.Stack sets even ones.</summary>
    public static StackPanel Pile(params UIElement?[] children)
    {
        var p = new StackPanel();
        foreach (var c in children.OfType<UIElement>()) p.Children.Add(c);
        return p;
    }

    /// <summary>Numbers side by side, each with a word under it. What there's none of is dimmed.</summary>
    public static FrameworkElement Stats(params (string Value, string Word, bool Alert)[] all)
    {
        var g = W.Columns(8, [.. all.Select(s =>
        {
            var none = s.Value is "0" or "–";
            var number = W.Number(s.Value, 24, none ? Ui.Tertiary : s.Alert ? Ui.Alert : Ui.Primary);
            (number.LineHeight, number.LineStackingStrategy) = (28, LineStackingStrategy.BlockLineHeight);
            return (UIElement)W.Stack(0, number, W.Quiet(s.Word));
        })]);
        g.Height = StatsRoom - 12;
        return g;
    }

    /// <summary>A header, something on top, and the rest under it.</summary>
    public static FrameworkElement Page(UIElement header, FrameworkElement top, UIElement rest, double gap = 12)
    {
        var body = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(top, Dock.Top);
        body.Children.Add(top);
        body.Children.Add(new Border { Child = rest, Margin = new Thickness(0, gap, 0, 0) });
        return W.Frame(header, body);
    }

    public static Border Hairline(double above = 0, double below = 0) => new() { Height = 1, Background = Ui.White(0.09), SnapsToDevicePixels = true, Margin = new Thickness(0, above, 0, below) };

    /// <summary>One thing on two lines, 34 high: a mark, a title over a quiet detail, and values or buttons on the right.</summary>
    public static FrameworkElement Tall(FrameworkElement? mark, string title, string? detail, Action? open = null, string? tip = null, bool strong = true, bool alert = false, params UIElement?[] right)
    {
        var name = Ui.Text(title, 13, null, strong ? FontWeights.SemiBold : FontWeights.Normal);
        var quiet = string.IsNullOrEmpty(detail) ? null : Ui.Text(detail, 11, alert ? Ui.Alert : Ui.Secondary);
        var words = W.Stack(0, name, quiet);
        words.VerticalAlignment = VerticalAlignment.Center;
        var left = new DockPanel { LastChildFill = true, Background = Brushes.Transparent };
        if (mark != null) { mark.Margin = new Thickness(0, 0, 9, 0); mark.VerticalAlignment = VerticalAlignment.Center; left.Children.Add(mark); }
        left.Children.Add(words);
        UIElement lead = left;
        if (open != null) { var b = W.Flat(left, open, tip ?? title); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; lead = b; }
        var row = W.Split(lead, right);
        row.Height = 34;
        row.ToolTip = tip;
        return row;
    }

    /// <summary>The icon in front of a tall row.</summary>
    public static FrameworkElement Icon(string name, bool alert = false)
    {
        var i = Icons.Make(name, 14, alert ? Ui.Alert : Ui.Secondary);
        i.Width = 18;
        if (i is TextBlock t) t.TextAlignment = TextAlignment.Center;
        return i;
    }

    public static FrameworkElement Light(UIElement dot) => new Grid { Width = 18, Children = { dot } };

    /// <summary>
    /// A list that fills `height`: on two lines each while they all fit that way, on one line each when there are more,
    /// and in pages when there are more still. `tall` and `row` draw the two kinds.
    /// </summary>
    public static UIElement List<T>(IReadOnlyList<T> items, double height, int page, Action<int> turn, Func<T, UIElement> tall, Func<T, UIElement> row, string? note = null, bool alert = false, Action? noteAction = null)
    {
        const double foot = 20, lowest = 40, highest = 52, line = 26;
        var room = height - (note == null ? 0 : foot);
        if (items.Count * lowest <= room + 6)
        {
            var all = new DockPanel { LastChildFill = true };
            if (note != null)
            {
                var words = Words(note, alert, noteAction);
                DockPanel.SetDock(words, Dock.Bottom);
                all.Children.Add(words);
            }
            // The gap is shared by the two sides of the line between rows.
            var gap = Math.Clamp(((room - items.Count * 34) / Math.Max(1, items.Count - 1) - 1) / 2, 2.5, (highest - 35) / 2);
            var list = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            foreach (var item in items)
            {
                if (list.Children.Count > 0) list.Children.Add(Hairline(gap, gap));
                list.Children.Add(tall(item));
            }
            all.Children.Add(list);
            return all;
        }
        var most = (int)((room + line - 20) / line);
        if (items.Count <= most && note == null) return W.Stack(Math.Min(14, (height - items.Count * 20) / Math.Max(1, items.Count - 1)), [.. items.Select(row)]);
        if (items.Count > most) most = (int)((height - foot + line - 20) / line);
        var shown = Math.Min(most, items.Count);
        return LocalParts.Rows(items, page, turn, row, note, alert, noteAction, most, Math.Min(10, (height - foot - shown * 20) / Math.Max(1, shown - 1)));
    }

    private static FrameworkElement Words(string note, bool alert, Action? action)
    {
        var text = Ui.Text(note, 10.5, alert ? Ui.Alert : Ui.Tertiary);
        text.ToolTip = note;
        FrameworkElement words = action == null ? text : W.Flat(text, action, note);
        words.Height = 14;
        words.HorizontalAlignment = HorizontalAlignment.Left;
        return words;
    }

    /// <summary>A chart with quiet words under both ends.</summary>
    public static FrameworkElement Chart(IReadOnlyList<double> values, double height, string from, string to)
    {
        var line = W.SparkLine(values, 1.8);
        line.Height = height;
        var (left, right) = (Ui.Text(from, 10, Ui.Tertiary), Ui.Text(to, 10, Ui.Tertiary));
        return W.Stack(4, line, W.Split(left, right));
    }

    /// <summary>A quiet name on the left and its value on the right.</summary>
    public static FrameworkElement Fact(string name, string value, bool alert = false)
    {
        var (label, v) = (Ui.Text(name, 12, Ui.Secondary), Ui.Text(value, 12, alert ? Ui.Alert : Ui.Primary, FontWeights.Medium));
        v.MaxWidth = 220;
        label.VerticalAlignment = VerticalAlignment.Center;
        v.ToolTip = value;
        var row = W.Split(label, v);
        row.Height = 20;
        return row;
    }
}
