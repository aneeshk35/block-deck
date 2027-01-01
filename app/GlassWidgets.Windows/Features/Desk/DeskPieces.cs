using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassWidgets.Features.Desk;

namespace GlassWidgets.Windows.Features.Desk;

internal sealed class DeskGroup : IFeatureGroup
{
    /// <summary>The vinyl player and Now playing show the same song, so they listen together.</summary>
    private static NowPlayingStore? _music;
    private static NowPlayingStore Music(bool sample) => sample ? new NowPlayingStore(true) : _music ??= new NowPlayingStore(false);

    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("batteries", s => new BatteriesStore(s), s => new BatteriesView(s)),
        Feature.Of("nowPlaying", Music, s => new NowPlayingView(s)),
        Feature.Of("vinyl", Music, s => new VinylView(s), VinylView.Options),
        Feature.Of("screenshots", s => new ScreenshotsStore(s), s => new ScreenshotsView(s), ScreenshotsView.Options),
        Feature.Of("clipHistory", s => new ClipHistoryStore(s), s => new ClipHistoryView(s), ClipHistoryView.Options),
        Feature.Of("audioSwitcher", s => new AudioSwitcherStore(s), s => new AudioSwitcherView(s)),
        Feature.Of("onAir", s => new OnAirStore(s), s => new OnAirView(s), OnAirView.Options),
    ];
}

/// <summary>Pieces the Desk widgets share.</summary>
internal static class DeskPieces
{
    /// <summary>"‹ 2 of 8 ›", or null when it all fits on one page.</summary>
    public static FrameworkElement? Pager(int page, int pages, Action<int> go)
    {
        if (pages <= 1) return null;
        var back = W.IconButton("chevronLeft", "Newer", () => go(page - 1), 9);
        var on = W.IconButton("chevronRight", "Older", () => go(page + 1), 9);
        back.IsEnabled = page > 0;
        on.IsEnabled = page < pages - 1;
        return W.Line(0, back, W.Number($"{page + 1} of {pages}", 10), on);
    }

    /// <summary>An icon with a line through it. The icon font has no crossed-out microphone or camera.</summary>
    public static Grid Off(string icon, double size, Brush color, bool off = true)
    {
        var g = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(Icons.Make(icon, size, color));
        if (off) g.Children.Add(new System.Windows.Shapes.Line { X1 = 0, Y1 = 0, X2 = size, Y2 = size, Stroke = color, StrokeThickness = Math.Max(1, size / 11), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        return g;
    }

    /// <summary>Goes right up to the edge of the glass, past the 16 every widget keeps free.</summary>
    public static Grid Bleed(params UIElement[] layers)
    {
        var g = new Grid { Margin = new Thickness(-16) };
        foreach (var l in layers) g.Children.Add(l);
        return g;
    }

    /// <summary>Darker towards the bottom, so white words can be read on any picture.</summary>
    public static Border Shade(double from = 0.4, byte dark = 190) => new()
    {
        CornerRadius = new CornerRadius(25), IsHitTestVisible = false,
        Background = new LinearGradientBrush(new GradientStopCollection { new(Color.FromArgb(0, 0, 0, 0), from), new(Color.FromArgb((byte)(dark * 0.62), 0, 0, 0), from + (1 - from) * 0.5), new(Color.FromArgb(dark, 0, 0, 0), 1) }, new Point(0, 0), new Point(0, 1)),
    };

    /// <summary>A big value with its small unit on the same line of writing.</summary>
    public static TextBlock Big(string value, string unit, double size, Brush? color = null)
    {
        var t = W.Number("", size, color ?? Ui.Primary);
        t.Inlines.Add(new System.Windows.Documents.Run(value));
        if (unit.Length > 0) t.Inlines.Add(new System.Windows.Documents.Run((unit == "%" ? "" : "\u2009") + unit) { FontSize = Math.Max(10.5, size * 0.46), Foreground = color ?? Ui.Secondary });
        // Without the empty room fonts keep above big figures, so they line up with what's around them.
        (t.LineHeight, t.LineStackingStrategy) = (Math.Ceiling(size * 1.12), LineStackingStrategy.BlockLineHeight);
        return t;
    }

    /// <summary>A hairline between two parts.</summary>
    public static Border Rule() => new() { Height = 1, Background = Ui.White(0.1), SnapsToDevicePixels = true };

    /// <summary>An icon in a round see-through spot; filled white for the one that's on.</summary>
    public static Grid Spot(string icon, double size, bool on = false)
    {
        var g = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(new System.Windows.Shapes.Ellipse { Fill = on ? Ui.White(0.92) : Ui.Chip });
        g.Children.Add(Icons.Make(icon, size * 0.46, on ? Ui.Ink : Ui.Primary));
        return g;
    }

    /// <summary>Nothing to show: why, and the next step if there's one. Small keeps to the headline, Large puts it in the middle.</summary>
    public static UIElement Note(Room room, string kind, string icon, string title, string? detail = null, string? button = null, Action? onClick = null, UIElement? tool = null)
    {
        var header = W.Header(kind, tool);
        var chip = button == null ? null : W.Chip(button, onClick ?? (() => { }), prominent: true);
        if (room == Room.Small)
        {
            var words = W.Wrapped(title, 14, null, 3);
            words.FontWeight = FontWeights.SemiBold;
            var low = W.Stack(8, W.Stack(3, words, chip == null && detail != null ? W.Wrapped(detail, 10.5, Ui.Secondary, 3) : null), chip);
            low.VerticalAlignment = VerticalAlignment.Bottom;
            return W.Frame(header, low);
        }
        if (room == Room.Medium)
        {
            var text = W.Stack(8, W.Stack(3, Ui.Text(title, 14, null, FontWeights.SemiBold), detail != null ? W.Wrapped(detail, 11, Ui.Secondary, 3) : null), chip);
            text.VerticalAlignment = VerticalAlignment.Center;
            var spot = Spot(icon, 48);
            spot.Margin = new Thickness(0, 0, 16, 0);
            var row = new DockPanel();
            row.Children.Add(spot);
            row.Children.Add(text);
            return W.Frame(header, row, 4);
        }
        var head = Ui.Text(title, 18, null, FontWeights.SemiBold, Ui.Display);
        var more = detail == null ? null : W.Wrapped(detail, 12.5, Ui.Secondary, 4);
        if (more != null) (more.TextAlignment, more.MaxWidth) = (TextAlignment.Center, 250);
        if (chip != null) { (chip.Height, chip.Padding) = (28, new Thickness(14, 0, 14, 1)); ((TextBlock)chip.Content).FontSize = 12; chip.Margin = new Thickness(0, 6, 0, 0); }
        var middle = W.Stack(0, Spot(icon, 72), head, more, chip);
        foreach (FrameworkElement e in middle.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        head.Margin = new Thickness(0, 16, 0, 0);
        if (more != null) more.Margin = new Thickness(0, 5, 0, 0);
        if (chip != null) chip.Margin = new Thickness(0, 16, 0, 0);
        middle.VerticalAlignment = VerticalAlignment.Center;
        middle.Margin = new Thickness(0, 0, 0, 20);
        return W.Frame(header, middle);
    }

    /// <summary>A few words that go away by themselves, over the bottom of a widget.</summary>
    public static Border Toast(string text) => new()
    {
        Child = Ui.Text(text, 10.5, Ui.Alert), Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 2, 10, 3),
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom,
    };
}

/// <summary>Readings over time as slim bars, the newest at the right. Places without a reading yet are faint dots, so it never stretches a few of them over the whole width.</summary>
internal sealed class HistoryBars : FrameworkElement
{
    public IReadOnlyList<double> Values { get; set; } = [];
    /// <summary>What a full bar stands for; null for the highest reading.</summary>
    public double? Full { get; set; }
    public int Places { get; set; } = 40;
    /// <summary>Hanging down instead of standing up.</summary>
    public bool Down { get; set; }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, step = w / Places, bar = Math.Max(1, step * 0.58), round = bar / 2;
        if (w <= 0 || h <= 0) return;
        double Good(double v) => double.IsFinite(v) ? Math.Max(0, v) : 0;
        var full = Full ?? 0;
        if (Full == null) for (var i = Math.Max(0, Values.Count - Places); i < Values.Count; i++) full = Math.Max(full, Good(Values[i]));
        for (var i = 0; i < Places; i++)
        {
            var at = Values.Count - Places + i;
            var tall = at < 0 || full <= 0 ? bar : Math.Max(bar, Math.Min(1, Good(Values[at]) / full) * h);
            var x = i * step + (step - bar) * i / Math.Max(1, Places - 1);
            dc.DrawRoundedRectangle(at < 0 ? Ui.Track : Ui.White(i == Places - 1 ? 1 : 0.35 + 0.4 * i / Places), null, new Rect(x, Down ? 0 : h - tall, bar, tall), round, round);
        }
    }
}

/// <summary>Reads pictures small, away from the UI thread. What it returns is frozen, so any thread can show it.</summary>
internal static class DeskImages
{
    private const int MaxSide = 32768;
    private const long MaxPixels = 160_000_000;

    /// <summary>
    /// WPF gives every thread that touches a picture a hidden window, and leaves its window class behind when the thread
    /// ends. Background work runs on threads that come and go for as long as the app runs, so one thread that stays does it all.
    /// </summary>
    private static readonly Lazy<Dispatcher> Reader = new(() =>
    {
        var ready = new System.Threading.Tasks.TaskCompletionSource<Dispatcher>();
        var t = new System.Threading.Thread(() => { ready.SetResult(Dispatcher.CurrentDispatcher); Dispatcher.Run(); }) { IsBackground = true, Name = "Pictures" };
        t.SetApartmentState(System.Threading.ApartmentState.STA);
        t.Start();
        return ready.Task.Result;
    });

    /// <summary>On that thread, unless this one has its window already (the UI thread).</summary>
    private static T OnReader<T>(Func<T> work) => Dispatcher.FromThread(System.Threading.Thread.CurrentThread) != null ? work() : Reader.Value.Invoke(work);

    /// <summary>Null when it isn't a picture Windows can read, or one that would take a silly amount of memory. `side` is the longest side wanted; 0 for full size.</summary>
    public static BitmapSource? Read(Stream stream, int side) => OnReader(() => Decoded(stream, side));

    private static BitmapSource? Decoded(Stream stream, int side)
    {
        try
        {
            var start = stream.Position;
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
            int w = frame.PixelWidth, h = frame.PixelHeight;
            if (w < 1 || h < 1 || w > MaxSide || h > MaxSide || (long)w * h > MaxPixels) return null;
            stream.Position = start;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (side > 0 && Math.Max(w, h) > side) { if (w >= h) image.DecodePixelWidth = side; else image.DecodePixelHeight = side; }
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        // The picture readers of Windows report trouble in many ways, and every one of them means the same here.
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    public static BitmapSource? Read(byte[] data, int side) { using var s = new MemoryStream(data, false); return Read(s, side); }

    public static BitmapSource? ReadFile(string path, int side)
    {
        try { using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); return Read(s, side); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public static byte[] Png(BitmapSource image) => OnReader(() =>
    {
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(image) } };
        using var s = new MemoryStream();
        png.Save(s);
        return s.ToArray();
    });

    /// <summary>A picture that fills its box, with round corners.</summary>
    public static Border Tile(ImageSource? image, double radius, string icon, double iconSize) => new()
    {
        CornerRadius = new CornerRadius(radius),
        Background = image == null ? Ui.Chip : new ImageBrush(image) { Stretch = Stretch.UniformToFill },
        Child = image == null ? Icons.Make(icon, iconSize, Ui.Tertiary) : null,
    };
}
