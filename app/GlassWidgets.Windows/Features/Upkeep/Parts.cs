using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using GlassWidgets.Features.Upkeep;

namespace GlassWidgets.Windows.Features.Upkeep;

/// <summary>Small pieces these widgets and their options share.</summary>
internal static class Parts
{
    // ---- The three shapes

    /// <summary>What's left under the header of a large widget.</summary>
    public const double LargeBody = 302;

    /// <summary>A small widget: its name on top, and what matters at the bottom left.</summary>
    public static FrameworkElement Small(UIElement header, params UIElement?[] words)
    {
        var s = W.Stack(3, words);
        s.VerticalAlignment = VerticalAlignment.Bottom;
        return W.Frame(header, s, 4);
    }

    /// <summary>The key number, with a small unit on the same line.</summary>
    public static TextBlock Big(string value, string? unit = null, double size = 44, Brush? color = null)
    {
        var t = Ui.Text("", size, color, FontWeights.SemiBold, Ui.Display);
        t.Inlines.Add(new Run(value));
        if (unit != null) t.Inlines.Add(new Run(unit) { FontSize = Math.Max(13, size * 0.42), Foreground = Ui.Secondary });
        (t.LineHeight, t.LineStackingStrategy, t.TextTrimming) = (Math.Ceiling(size * 1.1), LineStackingStrategy.BlockLineHeight, TextTrimming.None);
        // Big digits start a little to the right of small letters.
        t.Margin = new Thickness(-size / 22, 0, 0, 0);
        return t;
    }

    /// <summary>A few words as the main thing.</summary>
    public static TextBlock Headline(string text, double size = 16, int lines = 2, Brush? color = null)
    {
        var t = W.Wrapped(text, size, color, lines);
        (t.FontWeight, t.FontFamily, t.LineHeight) = (FontWeights.SemiBold, Ui.Display, Math.Ceiling(size * 1.25));
        t.MaxHeight = t.LineHeight * lines;
        return t;
    }

    /// <summary>Nothing to show, or something to do first, in each of the shapes.</summary>
    public static UIElement Nothing(Room room, string icon, string title, string? detail = null, string? button = null, Action? onClick = null, bool alert = false)
    {
        var chip = button == null ? null : W.Chip(button, onClick ?? (() => { }), prominent: true);
        var color = alert ? Ui.Alert : Ui.Secondary;
        if (room == Room.Small)
        {
            var i = Icons.Make(icon, 24, color);
            i.HorizontalAlignment = HorizontalAlignment.Left;
            var s = W.Stack(4, i, new Border { Height = 2 }, Headline(title, 14), chip == null && detail != null ? W.Wrapped(detail, 10.5, Ui.Secondary, 2) : null, chip == null ? null : new Border { Child = chip, Padding = new Thickness(0, 4, 0, 0) });
            s.VerticalAlignment = VerticalAlignment.Bottom;
            return s;
        }
        if (room == Room.Medium)
        {
            var text = W.Stack(3, Headline(title, 14), detail != null ? W.Wrapped(detail, 11, Ui.Secondary, 3) : null, chip == null ? null : new Border { Child = chip, Padding = new Thickness(0, 5, 0, 0) });
            text.VerticalAlignment = VerticalAlignment.Center;
            var i = Icons.Make(icon, 28, color);
            i.Margin = new Thickness(0, 0, 18, 0);
            var d = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            d.Children.Add(i);
            d.Children.Add(text);
            return d;
        }
        var (head, more) = (Headline(title, 17), detail != null ? W.Wrapped(detail, 12, Ui.Secondary, 5) : null);
        head.TextAlignment = TextAlignment.Center;
        if (more != null) more.TextAlignment = TextAlignment.Center;
        var all = W.Stack(6, Icons.Make(icon, 40, color), new Border { Height = 4 }, head, more, chip == null ? null : new Border { Child = chip, Padding = new Thickness(0, 8, 0, 0) });
        all.MaxWidth = 270;
        if (more != null) more.MaxWidth = 230;
        foreach (FrameworkElement e in all.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        (all.HorizontalAlignment, all.VerticalAlignment, all.Margin) = (HorizontalAlignment.Center, VerticalAlignment.Center, new Thickness(0, 0, 0, 16));
        return all;
    }

    /// <summary>The name of a part of a large widget, 16 high.</summary>
    public static FrameworkElement Section(string title, params UIElement?[] trailing) => Tall(W.Split(Ui.Text(title, 11, Ui.Secondary, FontWeights.SemiBold), trailing), 16);

    /// <summary>Two or more words in a capsule, one of them chosen.</summary>
    public static FrameworkElement Choice<T>(IEnumerable<(T Value, string Title, string Help)> all, T chosen, Action<T> pick, double height = 20)
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (value, title, help) in all)
        {
            var on = Equals(value, chosen);
            var b = W.Flat(Ui.Text(title, 10.5, on ? Ui.Ink : Ui.Secondary, FontWeights.SemiBold), () => pick(value), help);
            (b.Height, b.Padding, b.ToolTip, b.Background) = (height, new Thickness(9, 0, 9, 1), help, on ? Ui.White(0.9) : Brushes.Transparent);
            s.Children.Add(b);
        }
        return new Border { Child = s, Background = Ui.Chip, CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    }

    /// <summary>A hairline between two parts.</summary>
    public static FrameworkElement Rule() => new Border { Height = 1, Background = Ui.White(0.1) };

    /// <summary>`body` in the room that `foot` leaves above itself.</summary>
    public static UIElement Over(UIElement body, UIElement? foot)
    {
        if (foot == null) return body;
        var d = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(foot, Dock.Bottom);
        d.Children.Add(foot);
        d.Children.Add(body);
        return d;
    }

    /// <summary>Two lines and what's on the right, 32 high. `wide`: a dot takes as much room as an icon, for lists with both.</summary>
    public static FrameworkElement Two(string title, string? detail, Mark? mark = null, Action? onClick = null, string? tip = null, bool alert = false, bool wide = false, params UIElement?[] trailing)
    {
        var text = W.Stack(0, W.Strong(title), string.IsNullOrEmpty(detail) ? null : Ui.Text(detail, 10.5, alert ? Ui.Alert : Ui.Secondary));
        text.VerticalAlignment = VerticalAlignment.Center;
        var left = new DockPanel();
        if (mark != null)
        {
            FrameworkElement m = mark.Icon != null ? Icons.Make(mark.Icon, 13, mark.Dot ?? Ui.Secondary) : mark.Pulse ? W.PulsingDot() : W.Dot(mark.Dot ?? Ui.Primary);
            left.Children.Add(new Border { Child = m, Width = wide || mark.Icon != null ? 22 : 13 });
            (m.HorizontalAlignment, m.VerticalAlignment) = (HorizontalAlignment.Left, VerticalAlignment.Center);
        }
        left.Children.Add(text);
        UIElement lead = left;
        if (onClick != null) { var b = W.Flat(left, onClick, tip ?? title); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; lead = b; }
        var row = W.Split(lead, trailing);
        if (tip != null) row.ToolTip = tip;
        return Tall(row, 32);
    }

    /// <summary>
    /// As many rows as fit in `room`, each under the name of its part when it has one, and "+3 more" for the rest.
    /// Every row needs its Height set.
    /// </summary>
    public static StackPanel Fill(double room, double gap, IReadOnlyList<(string Section, FrameworkElement Row)> rows, Func<int, FrameworkElement>? more = null)
    {
        const double label = 16, before = 10, last = 16;
        double Cost(int i) => rows[i].Row.Height + (i == 0 ? 0 : gap) + (New(i) ? label + gap + (i == 0 ? 0 : before - gap) : 0);
        bool New(int i) => rows[i].Section.Length > 0 && (i == 0 || rows[i - 1].Section != rows[i].Section);
        var all = Enumerable.Range(0, rows.Count).Sum(Cost) <= room;
        var s = new StackPanel();
        void Add(FrameworkElement e, double space) { e.Margin = new Thickness(0, s.Children.Count == 0 ? 0 : space, 0, 0); s.Children.Add(e); }
        var used = 0.0;
        for (var i = 0; i < rows.Count; i++)
        {
            if (!all && used + Cost(i) + gap + last > room) { Add((more ?? (n => More($"+{n} more")))(rows.Count - i), gap); break; }
            used += Cost(i);
            var first = New(i);
            if (first) Add(Section(rows[i].Section), before);
            Add(rows[i].Row, gap);
        }
        return s;
    }

    // ---- Asking twice

    private static string? _armed;
    private static long _since;

    /// <summary>
    /// Like FeatureView.Confirm, for lists whose lines come and go and for options. What's being asked is remembered by
    /// `key`, which has to name the exact thing (its process id and start time, say), so a second click can never land on
    /// something that moved up. Only one question is open at a time.
    /// </summary>
    public static Button Sure(string key, string title, Action action, string sure = "Sure?", string? tip = null)
    {
        var chip = W.Chip(title, () => { }, tip: tip);
        bool Armed() => _armed == key && Environment.TickCount64 - _since < 3500;
        void Show()
        {
            var lit = Armed();
            chip.Background = lit ? Ui.White(0.9) : Ui.Chip;
            var label = (TextBlock)chip.Content;
            label.Text = lit ? sure : title;
            label.Foreground = lit ? Ui.Ink : Ui.Primary;
            AutomationProperties.SetName(chip, lit ? sure : tip ?? title);
            if (lit) W.Later((3550 - (Environment.TickCount64 - _since)) / 1000.0, Show);
        }
        chip.Click += (_, _) =>
        {
            if (!Armed()) { (_armed, _since) = (key, Environment.TickCount64); Show(); return; }
            // The second half of a double-click isn't an answer.
            if (Environment.TickCount64 - _since < 700) return;
            _armed = null;
            Show();
            action();
        };
        if (Armed()) Show();
        return chip;
    }

    // ---- Menus

    /// <summary>Words with a small arrow that open a menu. A null item is a line between the others.</summary>
    public static Button Menu(string title, string? icon, string tip, double maxWidth, params (string Title, Action Do)?[] items)
    {
        var label = Ui.Text(title, 11, null, FontWeights.SemiBold);
        label.MaxWidth = maxWidth - (icon == null ? 14 : 30);
        Button? b = null;
        b = W.Flat(W.Line(4, icon == null ? null : Icons.Make(icon, 10, Ui.Secondary), label, Icons.Make("chevronDown", 7, Ui.Tertiary)), () =>
        {
            var menu = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            foreach (var item in items)
            {
                if (item is not { } i) { menu.Items.Add(new Separator()); continue; }
                // As a TextBlock, or an underscore in a folder's name would be taken for a shortcut key.
                var m = new MenuItem { Header = new TextBlock { Text = i.Title } };
                m.Click += (_, _) => i.Do();
                menu.Items.Add(m);
            }
            menu.IsOpen = true;
        }, tip);
        b.ToolTip = tip;
        b.VerticalAlignment = VerticalAlignment.Center;
        b.Height = 20;
        return b;
    }

    /// <summary>Recent project folders, plus any other.</summary>
    public static Button FolderMenu(string? folder, IReadOnlyList<string> recents, Action<string> choose, double maxWidth = 170, string? title = null)
    {
        List<(string, Action)?> items = [];
        foreach (var r in recents) items.Add((Folders.Name(r), () => choose(r)));
        if (recents.Count > 0) items.Add(null);
        items.Add(("Other folder…", () =>
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose a folder" };
            if (folder != null && System.IO.Directory.Exists(folder)) dialog.InitialDirectory = folder;
            if (dialog.ShowDialog() == true) choose(dialog.FolderName);
        }));
        return Menu(title ?? (folder == null ? "Choose a folder" : Folders.Name(folder)), "folder", folder ?? "Where the agent works", maxWidth, [.. items]);
    }

    // ---- Rows

    /// <summary>Shows `extra` only while the pointer is on the row.</summary>
    public static FrameworkElement OnHover(FrameworkElement row, params UIElement?[] extra)
    {
        if (row is System.Windows.Controls.Panel p) p.Background = Brushes.Transparent;
        void Show(bool on) { foreach (var e in extra) if (e != null) e.Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
        Show(false);
        row.MouseEnter += (_, _) => Show(true);
        row.MouseLeave += (_, _) => Show(false);
        return row;
    }

    public static FrameworkElement Tall(FrameworkElement e, double height) { e.Height = height; return e; }

    /// <summary>"+3 more", as a line or a button.</summary>
    public static FrameworkElement More(string text, Action? onClick = null)
    {
        var t = Ui.Text(text, 10.5, Ui.Tertiary);
        t.VerticalAlignment = VerticalAlignment.Center;
        if (onClick == null) return Tall(t, 16);
        var b = W.Flat(t, onClick, text);
        b.HorizontalAlignment = HorizontalAlignment.Left;
        return Tall(b, 16);
    }

    public static void ShowOptions(string kind) { if (FeatureRegistry.Find(kind) is { } f) OptionsWindow.Show(f); }

    /// <summary>Text over the middle of what's left of a widget.</summary>
    public static TextBlock Centered(string text, int lines = 4)
    {
        var t = W.Wrapped(text, 12, Ui.Secondary, lines);
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    // ---- Options

    /// <summary>A list in options that scrolls when it's long.</summary>
    public static UIElement List(double most, IEnumerable<UIElement> rows)
    {
        var s = new StackPanel();
        foreach (var r in rows) s.Children.Add(r);
        return new ScrollViewer { Content = s, MaxHeight = most, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }

    /// <summary>Two lines of text with buttons on the right, 36 high.</summary>
    public static FrameworkElement Entry(string title, string detail, bool alert, string tip, params UIElement?[] buttons)
    {
        var text = W.Stack(1, W.Strong(title), Ui.Text(detail, 11, alert ? Ui.Alert : Ui.Secondary));
        text.VerticalAlignment = VerticalAlignment.Center;
        var row = W.Split(text, buttons);
        row.ToolTip = tip;
        return Tall(row, 36);
    }

    public static UIElement Divider() => new Border { Height = 1, Background = O.Line };

    public static TextBlock Mono(string text, double size) { var t = Ui.Text(text, size, null, null, MonoFont); t.TextTrimming = TextTrimming.None; return t; }
    private static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas");
}
