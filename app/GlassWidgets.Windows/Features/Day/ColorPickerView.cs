using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GlassWidgets.Features.Day;

namespace GlassWidgets.Windows.Features.Day;

internal sealed class ColorPickerView(ColorPickerStore store) : FeatureView<ColorPickerStore>(store)
{
    private void Pick() => _ = Store.Pick();

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var icon = Icons.Of("colorPicker");
        if (Store.Current is not { } now)
            return W.Frame(W.HeaderNamed("Colors", icon), DayUi.Ask(room, icon, Store.Message ?? "Pick any color on your screen", "It's copied for you, and kept here with the last ones you picked.", "Pick a color", Pick));
        var header = W.HeaderNamed("Colors", icon, DayUi.InHeader(W.Chip("Pick", Pick, prominent: true, tip: "Pick a color on your screen")));
        if (room == Room.Small) return W.Frame(header, Big(now), 12);
        if (room == Room.Medium)
        {
            var side = DayUi.Dock(header, W.Stack(9, Dots(0, 5, 24), Dots(5, 5, 24)), Contrast(now));
            var all = new Grid { ColumnDefinitions = { new() { Width = new GridLength(132) }, new() { Width = new GridLength(20) }, new() }, Children = { Big(now), side } };
            Grid.SetColumn(side, 2);
            return all;
        }
        var forms = W.Stack(0, [.. ColorMath.Forms.Select(f => Form(now, f.Form, f.Title))]);
        forms.VerticalAlignment = VerticalAlignment.Center;
        var top = new Grid { Height = 112, ColumnDefinitions = { new() { Width = new GridLength(112) }, new() { Width = new GridLength(16) }, new() }, Children = { Big(now), forms } };
        Grid.SetColumn(forms, 2);
        return W.Frame(header, DayUi.Dock(top, W.Stack(8, Dots(0, 8, 25), Dots(8, 8, 25)), DayUi.Dock(W.Stack(0, Gap(14), Shades(now), Gap(12), Contrast(now)), W.Stack(0, DayUi.Section("Recent"), Gap(6)), new Grid())), 12);
    }

    private static Border Gap(double height) => new() { Height = height };

    /// <summary>The color itself, with its name on it. Click it to copy.</summary>
    private Button Big(Swatch s)
    {
        var (white, black) = ColorMath.Contrast(s);
        var ink = white >= 3 || white > black ? Brushes.White : Ui.Ink;
        var name = DayUi.Shrink(Ui.Text(Store.Message ?? ColorMath.Text(s, Room == Room.Large ? ColorForm.Hex : Store.Form), 15, ink, FontWeights.SemiBold, Ui.Display));
        (name.VerticalAlignment, name.Margin) = (VerticalAlignment.Bottom, new Thickness(12, 0, 12, 10));
        var b = W.Flat(new Border { Background = Paint(s), CornerRadius = new CornerRadius(16), BorderBrush = Ui.White(0.18), BorderThickness = new Thickness(0.5), Child = name }, () => Store.Copy(Math.Max(0, Store.Swatches.IndexOf(s))), "Copy " + ColorMath.Text(s, Store.Form));
        (b.HorizontalContentAlignment, b.VerticalAlignment) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        b.ToolTip = "Click to copy";
        // A flat button centers what's in it, so this one is told how tall to be.
        ((Border)b.Content).Height = Room switch { Room.Small => 104, Room.Medium => 132, _ => 112 };
        return b;
    }

    /// <summary>The color written one way, ready to copy.</summary>
    private FrameworkElement Form(Swatch s, ColorForm form, string title)
    {
        var name = Ui.Text(title, 10.5, Ui.Secondary);
        (name.Width, name.VerticalAlignment) = (46, VerticalAlignment.Center);
        var value = DayUi.Shrink(Ui.Text(ColorMath.Text(s, form), 12, null, FontWeights.Medium));
        var b = W.Flat(new DockPanel { Children = { name, value } }, () => Store.Copy(s, form), $"Copy as {title}");
        (b.HorizontalContentAlignment, b.Height, b.ToolTip) = (HorizontalAlignment.Stretch, 22, $"Copy as {title}");
        return b;
    }

    /// <summary>The same color lighter and darker, as one strip.</summary>
    private Grid Shades(Swatch s)
    {
        var shades = ColorMath.Shades(s, 9);
        return W.Columns(0, [.. shades.Select((c, i) =>
        {
            var left = i == 0 ? 9 : 0; var right = i == shades.Count - 1 ? 9 : 0;
            var b = W.Flat(new Border { Height = 30, Background = Paint(c), CornerRadius = new CornerRadius(left, right, right, left) }, () => Store.Copy(c, Store.Form), "Copy " + ColorMath.Text(c, Store.Form));
            (b.HorizontalContentAlignment, b.ToolTip) = (HorizontalAlignment.Stretch, $"Copy {ColorMath.Text(c, Store.Form)}");
            return (UIElement)b;
        })]);
    }

    /// <summary>Some of the picked colors in a row, with even space between them and none at the edges.</summary>
    private Grid Dots(int from, int count, double size)
    {
        var g = new Grid();
        for (var i = 0; i < count; i++)
        {
            if (i > 0) g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var e = from + i < Store.Swatches.Count ? Dot(from + i, size) : new Ellipse { Width = size, Height = size, Stroke = Ui.Track, StrokeThickness = 1 };
            Grid.SetColumn(e, i * 2);
            g.Children.Add(e);
        }
        return g;
    }

    private FrameworkElement Dot(int index, double size)
    {
        var s = Store.Swatches[index];
        var circle = new Grid { Width = size, Height = size, Children = { new Ellipse { Fill = Paint(s), Stroke = Ui.White(0.25), StrokeThickness = 0.5 } } };
        if (index == Store.Selected) circle.Children.Add(new Ellipse { Margin = new Thickness(-3), Stroke = Ui.White(0.9), StrokeThickness = 1.5 });
        var b = W.Flat(circle, () => Store.Copy(index), ColorMath.Text(s, ColorForm.Hex));
        b.ToolTip = $"Copy {ColorMath.Text(s, Store.Form)}";
        return b;
    }

    /// <summary>How well text in white and in black reads on it.</summary>
    private UIElement Contrast(Swatch s)
    {
        var (white, black) = ColorMath.Contrast(s);
        var all = W.Columns(12, Ratio(s, white, Brushes.White, "White"), Ratio(s, black, Ui.Ink, "Black"));
        all.VerticalAlignment = VerticalAlignment.Center;
        return all;
    }

    /// <summary>4.5 is what small text needs to be readable (WCAG AA).</summary>
    private DockPanel Ratio(Swatch s, double v, Brush on, string name)
    {
        var words = Ui.Text("Aa", 12.5, on, FontWeights.SemiBold);
        (words.HorizontalAlignment, words.VerticalAlignment, words.Margin) = (HorizontalAlignment.Center, VerticalAlignment.Center, new Thickness(0, 0, 0, 1));
        var large = Room == Room.Large;
        var sample = new Border { Width = large ? 40 : 30, Height = large ? 32 : 26, CornerRadius = new CornerRadius(8), Background = Paint(s), Child = words, Margin = new Thickness(0, 0, large ? 10 : 7, 0) };
        var number = Ui.Text(ColorMath.Ratio(v), large ? 13 : 12.5, v >= 4.5 ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold, Ui.Display);
        number.VerticalAlignment = VerticalAlignment.Center;
        UIElement side = large ? W.Stack(0, number, W.Quiet(v >= 4.5 ? "Any text" : v >= 3 ? "Only large text" : "Not for text")) : number;
        return new DockPanel { Children = { sample, side }, Background = Brushes.Transparent, ToolTip = $"{name} text on this color: {ColorMath.Ratio(v)} to 1. {ColorMath.Advice(v)}" };
    }

    private static SolidColorBrush Paint(Swatch s) => new(Color.FromRgb(s.R, s.G, s.B));
}

internal static class ColorPickerOptions
{
    public static UIElement Make(ColorPickerStore store) => O.Stack(
        O.Pick("Copy as", ColorMath.Forms, store.Form, store.SetForm),
        store.Current is { } s ? Ui.Text(ColorMath.Text(s, store.Form), 11.5, Ui.Secondary, null, new FontFamily("Cascadia Mono, Consolas")) : null,
        O.Note("While picking, the arrow keys move by one pixel, Enter picks and Esc cancels."),
        O.Note("The numbers under a color are its contrast with white and with black. Small text needs 4.5 or more."),
        O.Button("Clear colors", store.Clear, enabled: store.Swatches.Count > 0));
}
