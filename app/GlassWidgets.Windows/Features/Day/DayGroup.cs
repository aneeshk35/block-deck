using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Day;
using Microsoft.Win32;

namespace GlassWidgets.Windows.Features.Day;

internal sealed class DayGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("nextMeeting", s => new NextMeetingStore(s), s => new NextMeetingView(s), NextMeetingOptions.Make),
        Feature.Of("focusSession", s => new FocusSessionStore(s), s => new FocusSessionView(s), FocusSessionOptions.Make),
        Feature.Of("multiTimer", s => new MultiTimerStore(s), s => new MultiTimerView(s), MultiTimerOptions.Make),
        Feature.Of("timeZones", s => new TimeZonesStore(s), s => new TimeZonesView(s), TimeZonesOptions.Make),
        Feature.Of("clock", s => new ClockStore(s), s => new ClockView(s), ClockOptions.Make),
        Feature.Of("weather", s => new WeatherStore(s), s => new WeatherView(s), WeatherOptions.Make),
        Feature.Of("quickCapture", s => new QuickCaptureStore(s), s => new QuickCaptureView(s), QuickCaptureOptions.Make),
        Feature.Of("colorPicker", s => new ColorPickerStore(s), s => new ColorPickerView(s), ColorPickerOptions.Make),
    ];

    public DayGroup()
    {
        DaySystem.Watch = DayWindows.Watch;
        DaySystem.Notify = App.Notify;
        DaySystem.Ring = DayWindows.Ring;
        DaySystem.Copy = Clip.Copy;
        DaySystem.PickColor = ColorOverlay.Pick;
    }
}

/// <summary>What the everyday widgets hear from Windows and say through it.</summary>
internal static class DayWindows
{
    private static bool _watching;

    /// <summary>Once started it listens until the app quits; it costs nothing while nothing happens.</summary>
    public static void Watch()
    {
        if (_watching || AppPaths.IsTemporary) return;
        _watching = true;
        SystemEvents.PowerModeChanged += (_, e) =>
        {
            if (e.Mode == PowerModes.Suspend) AppHost.Post(DaySystem.Slept);
            else if (e.Mode == PowerModes.Resume) AppHost.Post(() => { Forget(); DaySystem.Woke(); });
        };
        // Windows only says Resume to someone at the PC itself. Whoever wakes it over the network and signs in from afar is
        // heard here, or no timer would ring for them.
        SystemEvents.SessionSwitch += (_, e) =>
        {
            if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect) AppHost.Post(() => { if (DaySystem.Asleep) { Forget(); DaySystem.Woke(); } });
        };
        SystemEvents.TimeChanged += (_, _) => AppHost.Post(() => { Forget(); DaySystem.RaiseClockChanged(); });
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.Locale) AppHost.Post(() => { Forget(); DaySystem.RaiseClockChanged(); });
        };
    }

    /// <summary>.NET reads the time zone and the 12 or 24 hour choice once and keeps them.</summary>
    private static void Forget()
    {
        TimeZoneInfo.ClearCachedData();
        // Twice: .NET reads the person's culture again before it throws the old details away, so the first time brings the
        // old ones back, unless the region itself changed.
        CultureInfo.CurrentCulture.ClearCachedData();
        CultureInfo.CurrentCulture.ClearCachedData();
        // WPF keeps handing the UI thread the culture it had, so it needs the new one put in its place. A thread that
        // takes nothing along from this one has it.
        CultureInfo? fresh = null;
        var thread = new Thread(() => fresh = CultureInfo.CurrentCulture) { IsBackground = true };
        thread.UnsafeStart();
        thread.Join();
        CultureInfo.CurrentCulture = fresh!;
    }

    /// <summary>A sound of its own beside the notification's, because Do not disturb silences that one, and a timer is
    /// often set while it's on.</summary>
    public static void Ring() => Task.Run(() =>
    {
        try
        {
            var media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
            if (new[] { "Alarm01.wav", "chimes.wav", "notify.wav" }.Select(n => Path.Combine(media, n)).FirstOrDefault(File.Exists) is not { } path) { SystemSounds.Exclamation.Play(); return; }
            using var player = new SoundPlayer(path);
            player.PlaySync();
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or TimeoutException) { }
    });
}

/// <summary>Pieces the everyday widgets share.</summary>
internal static class DayUi
{
    public static void OpenOptions(WidgetStore store)
    {
        if (!store.IsSample && FeatureRegistry.Find(store.Kinds[0]) is { } f) OptionsWindow.Show(f);
    }

    /// <summary>Quiet words that do something, for a header.</summary>
    public static Button Link(string text, Action onClick, string? tip = null)
    {
        var b = W.Flat(W.Quiet(text), onClick, tip ?? text);
        if (tip != null) b.ToolTip = tip;
        return b;
    }

    /// <summary>A button for a header, which is 16 high: buttons are 18, and would be cut without this.</summary>
    public static Button InHeader(Button b) { b.Margin = new Thickness(0, -1, 0, -1); return b; }

    /// <summary>Fills what's left between things that keep to the edges.</summary>
    public static DockPanel Dock(UIElement? top, UIElement? bottom, UIElement middle)
    {
        var d = new DockPanel { LastChildFill = true };
        if (top != null) { DockPanel.SetDock(top, System.Windows.Controls.Dock.Top); d.Children.Add(top); }
        if (bottom != null) { DockPanel.SetDock(bottom, System.Windows.Controls.Dock.Bottom); d.Children.Add(bottom); }
        d.Children.Add(middle);
        return d;
    }

    /// <summary>Makes content smaller when it's too wide, instead of cutting it.</summary>
    public static Viewbox Shrink(UIElement e, HorizontalAlignment side = HorizontalAlignment.Left) =>
        new() { Child = e, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Center };

    // ---- The three shapes

    /// <summary>The big value of a shape. Its line is only as tall as the digits need, so it sits close to what's around it.</summary>
    public static TextBlock Big(string text, double size, Brush? color = null, FontWeight? weight = null)
    {
        var t = Ui.Text(text, size, color, weight ?? FontWeights.Light, Ui.Display);
        t.LineHeight = Math.Ceiling(size * 1.14);
        t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        return t;
    }

    /// <summary>A hairline between the parts of a large widget, with the same room above and below it.</summary>
    public static Border Hair(double around = 12) => new() { Height = 1 + around * 2, Child = new Border { Height = 1, Background = Ui.White(0.1), VerticalAlignment = VerticalAlignment.Center, SnapsToDevicePixels = true } };

    /// <summary>The name of a part of a large widget, with something short at its right.</summary>
    public static FrameworkElement Section(string title, params UIElement?[] right)
    {
        var s = W.Split(Ui.Text(title, 11, Ui.Secondary, FontWeights.SemiBold), right);
        s.Height = 16;
        return s;
    }

    /// <summary>A small name with its value under it.</summary>
    public static StackPanel Fact(string name, string value) => W.Stack(1, W.Quiet(name), Ui.Text(value, 13, null, FontWeights.SemiBold, Ui.Display));

    /// <summary>A round button with an icon, for the one thing a widget does.</summary>
    public static Button Round(string icon, string tip, Action onClick, double size = 34, bool prominent = false)
    {
        var circle = new Grid { Width = size, Height = size, Children = { W.Dot(prominent ? Ui.White(0.9) : Ui.Chip, size), Icons.Make(icon, size * 0.38, prominent ? Ui.Ink : Ui.Primary) } };
        var b = W.Flat(circle, onClick, tip);
        b.ToolTip = tip;
        (b.HorizontalAlignment, b.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        return b;
    }

    /// <summary>What a widget says when it has nothing to show, in any shape: small only has room for `title` and the button.</summary>
    public static FrameworkElement Ask(Room room, string icon, string title, string? detail = null, string? button = null, Action? onClick = null)
    {
        var chip = button == null ? null : W.Chip(button, onClick ?? (() => { }), prominent: true);
        TextBlock Words(string text, double size, Brush color, int lines, bool strong = false)
        {
            var t = W.Wrapped(text, size, color, lines);
            if (strong) t.FontWeight = FontWeights.SemiBold;
            if (room == Room.Large) t.TextAlignment = TextAlignment.Center;
            return t;
        }
        if (room == Room.Small)
        {
            var few = W.Stack(10, Words(title, 13, Ui.Primary, 4, true), chip);
            few.VerticalAlignment = VerticalAlignment.Bottom;
            return few;
        }
        if (room == Room.Medium)
        {
            var mark = Icons.Make(icon, 30, Ui.Secondary);
            (mark.Width, mark.VerticalAlignment, mark.Margin) = (34, VerticalAlignment.Center, new Thickness(4, 0, 18, 0));
            var text = W.Stack(3, Words(title, 13.5, Ui.Primary, 2, true), detail == null ? null : Words(detail, 11.5, Ui.Secondary, 3), chip);
            if (chip != null) chip.Margin = new Thickness(0, 9, 0, 0);
            text.VerticalAlignment = VerticalAlignment.Center;
            return new DockPanel { Children = { mark, text } };
        }
        if (chip != null)
        {
            (chip.Height, chip.Padding, chip.HorizontalAlignment) = (28, new Thickness(16, 0, 16, 1), HorizontalAlignment.Center);
            ((TextBlock)chip.Content).FontSize = 12.5;
        }
        var all = W.Stack(7, Icons.Make(icon, 40, Ui.Secondary), Words(title, 17, Ui.Primary, 2, true), detail == null ? null : Words(detail, 12.5, Ui.Secondary, 5), chip);
        ((FrameworkElement)all.Children[1]).Margin = new Thickness(0, 16, 0, 0);
        if (chip != null) chip.Margin = new Thickness(0, 16, 0, 0);
        (all.VerticalAlignment, all.MaxWidth, all.Margin) = (VerticalAlignment.Center, 250, new Thickness(0, 0, 0, 16));
        return all;
    }

    /// <summary>As many of `rows` as fit in `height` at this width, from the first on.</summary>
    public static List<FrameworkElement> Fitting(IEnumerable<FrameworkElement> rows, double width, double height, double gap)
    {
        var all = new List<FrameworkElement>();
        foreach (var row in rows)
        {
            row.Measure(new Size(width, double.PositiveInfinity));
            height -= row.DesiredSize.Height + (all.Count > 0 ? gap : 0);
            if (height < 0) break;
            all.Add(row);
        }
        return all;
    }

    /// <summary>A long list in an options window, which scrolls past `most` high.</summary>
    public static UIElement Scroll(UIElement list, double most) => new ScrollViewer { Content = list, MaxHeight = most, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

    public static UIElement Divider() => new Border { Height = 1, Background = O.Line };
}

/// <summary>A part of an options window that redraws with its store by itself. The window as a whole doesn't while someone
/// is typing in it.</summary>
internal sealed class LivePart(WidgetStore store, Func<UIElement> build) : FeatureView(store)
{
    protected override UIElement Build() => build();
}

/// <summary>One line of text that says as much as there's room for: the first of its versions that fits.</summary>
internal sealed class FitText : Decorator
{
    private readonly string[] _versions;
    private readonly TextBlock _text;

    public FitText(TextBlock text, params string[] versions) { (_versions, _text) = (versions, text); Child = text; }

    protected override Size MeasureOverride(Size room)
    {
        foreach (var v in _versions)
        {
            _text.Text = v;
            _text.Measure(new Size(double.PositiveInfinity, room.Height));
            if (_text.DesiredSize.Width <= room.Width) break;
        }
        return base.MeasureOverride(room);
    }
}
