using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using GlassWidgets.Features.Desk;
using Path = System.IO.Path;

namespace GlassWidgets.Windows.Features.Desk;

/// <summary>
/// The turntable of the Lantern Room, seen from above, in that project's own measurements (src/scene/models.ts). It
/// shows its real state: the record turns at 33 1/3 while music plays, and the arm is where the song is. Units: the
/// deck is 4.6 by 3.3, with the middle at 0,0 and y downward.
/// </summary>
internal sealed class Turntable : Canvas
{
    public const double DeckWidth = 4.6, DeckHeight = 3.3;
    private const double CenterX = -0.55, Platter = 1.49, RecordSize = 1.39, LabelSize = 0.54, PivotX = 1.72, PivotY = -1.08, ArmLength = 2.6, Outer = 1.29, Inner = 0.6, Parked = 78, Speed = 200;

    private readonly Image _deck = new() { Stretch = Stretch.Fill }, _record = new() { Stretch = Stretch.Fill }, _arm = new() { Stretch = Stretch.Fill };
    private readonly RotateTransform _turn = new(), _swing = new(Parked);
    private readonly Ellipse _lamp = new() { Fill = new RadialGradientBrush(Color.FromRgb(255, 214, 170), Color.FromRgb(255, 122, 53)) };
    private readonly Func<bool> _inView;
    private readonly DispatcherTimer _timer, _sharpen;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _last, _speed, _unit, _drawnUnit;
    private MediaTrack? _track;
    private ImageSource? _cover;
    private bool _live;

    public Turntable(Func<bool> inView)
    {
        _inView = inView;
        foreach (var i in new[] { _deck, _record, _arm }) { RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.Linear); i.UseLayoutRounding = false; }
        _record.RenderTransform = _turn;
        _record.RenderTransformOrigin = new Point(0.5, 0.5);
        _arm.RenderTransform = _swing;
        IsHitTestVisible = false;
        foreach (UIElement e in new UIElement[] { _deck, _lamp, _record, _arm }) Children.Add(e);
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };
        _timer.Tick += (_, _) => Step();
        // While it's being resized the old pictures are stretched; sharp ones follow when it stops.
        _sharpen = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _sharpen.Tick += (_, _) => { _sharpen.Stop(); Draw(); };
        Loaded += (_, _) => { _live = true; if (_drawnUnit != _unit) Draw(); Wake(); };
        Unloaded += (_, _) => { _live = false; _timer.Stop(); _sharpen.Stop(); };
    }

    public double Angle => _turn.Angle;
    public double Arm => _swing.Angle;

    /// <summary>Where the arm points when the needle is at `part` (0 to 1) of the record, in degrees.</summary>
    public static double ArmAt(double part)
    {
        var r = Outer + (Inner - Outer) * Math.Clamp(part, 0, 1);
        double dx = CenterX - PivotX, dy = -PivotY, d = Math.Sqrt(dx * dx + dy * dy);
        return (Math.Atan2(dy, dx) - Math.Acos((d * d + ArmLength * ArmLength - r * r) / (2 * d * ArmLength))) * 180 / Math.PI;
    }

    /// <summary>Where the needle is, for the self-test: its distance from the middle of the record.</summary>
    public static double Needle(double degrees)
    {
        var a = degrees * Math.PI / 180;
        double x = PivotX + ArmLength * Math.Cos(a) - CenterX, y = PivotY + ArmLength * Math.Sin(a);
        return Math.Sqrt(x * x + y * y);
    }

    private double Target => _track is { } t ? ArmAt(t.Duration > 0 ? t.LivePosition(DateTime.UtcNow) / t.Duration : 0) : Parked;

    public void Show(MediaTrack? track, ImageSource? cover)
    {
        _track = track;
        if (!ReferenceEquals(cover, _cover)) { _cover = cover; if (_drawnUnit > 0) _record.Source = Disc(_drawnUnit, _cover); }
        _lamp.Opacity = track?.Playing == true ? 1 : 0.16;
        if (Ui.Motion) Wake();
        else _swing.Angle = Target;
    }

    public void Place(double unit)
    {
        if (Math.Abs(unit - _unit) < 0.01) return;
        _unit = unit;
        (Width, Height) = (DeckWidth * unit, DeckHeight * unit);
        void At(FrameworkElement e, double x, double y, double w, double h) { SetLeft(e, (x + DeckWidth / 2) * unit); SetTop(e, (y + DeckHeight / 2) * unit); e.Width = w * unit; e.Height = h * unit; }
        At(_deck, -DeckWidth / 2, -DeckHeight / 2, DeckWidth, DeckHeight);
        At(_record, CenterX - RecordSize, -RecordSize, RecordSize * 2, RecordSize * 2);
        At(_arm, PivotX - 0.6, PivotY - 0.45, 3.6, 0.9);
        (_swing.CenterX, _swing.CenterY) = (0.6 * unit, 0.45 * unit);
        At(_lamp, DeckWidth / 2 - 0.9, DeckHeight / 2 - 0.34, 0.085, 0.085);
        if (_drawnUnit == 0) Draw();
        else { _sharpen.Stop(); _sharpen.Start(); }
    }

    private void Draw()
    {
        if (_unit <= 0) return;
        _drawnUnit = _unit;
        _deck.Source = DeckPicture(_unit);
        _record.Source = Disc(_unit, _cover);
        _arm.Source = ArmPicture(_unit);
    }

    private void Wake()
    {
        if (!_live || !Ui.Motion || _timer.IsEnabled) return;
        _last = _clock.Elapsed.TotalSeconds;
        _timer.Interval = TimeSpan.FromMilliseconds(30);
        _timer.Start();
    }

    private void Step()
    {
        var now = _clock.Elapsed.TotalSeconds;
        var dt = Math.Clamp(now - _last, 0, 0.1);
        _last = now;
        if (!_inView())
        {
            // Nobody sees it: only look now and then whether someone does.
            if (_timer.Interval.TotalMilliseconds < 400) _timer.Interval = TimeSpan.FromMilliseconds(500);
            _swing.Angle = Target;
            return;
        }
        if (_timer.Interval.TotalMilliseconds > 100) _timer.Interval = TimeSpan.FromMilliseconds(30);
        var playing = _track?.Playing == true;
        // 0.6 s up to speed and 0.8 s to a stop, like the real one.
        _speed = playing ? Math.Min(Speed, _speed + Speed / 0.6 * dt) : Math.Max(0, _speed - Speed / 0.8 * dt);
        if (_speed > 0) _turn.Angle = (_turn.Angle + _speed * dt) % 360;
        var off = Target - _swing.Angle;
        // Small steps are saved up, so the arm isn't redrawn for moves nobody can see.
        if (Math.Abs(off) > (playing ? 0.05 : 0.02)) _swing.Angle += Math.Abs(off) < 0.3 ? off : off * (1 - Math.Exp(-dt * 3.2));
        else if (!playing && _speed == 0) _timer.Stop();
    }

    // ---- The pictures

    private static Color Hex(string h) => (Color)ColorConverter.ConvertFromString(h);
    private static Brush Solid(string h, double opacity = 1) { var c = Hex(h); c.A = (byte)(opacity * 255); var b = new SolidColorBrush(c); b.Freeze(); return b; }

    private static BitmapSource Picture(double width, double height, double unit, Action<DrawingContext> draw)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) { dc.PushTransform(new ScaleTransform(unit, unit)); draw(dc); dc.Pop(); }
        var b = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(width * unit)), Math.Max(1, (int)Math.Ceiling(height * unit)), 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        b.Freeze();
        return b;
    }

    private static double Noise(int a, int b) { var n = unchecked((uint)(a * 374761393 + b * 668265263)); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0; }
    private static double Smooth(double from, double to, double x) { var t = Math.Clamp((x - from) / (to - from), 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>The walnut body, the plate, the platter and the black of the record. Light falls from the top left; grooves shine in two bows, like on a real one, and that shine stays put while the record turns.</summary>
    private static BitmapSource DeckPicture(double unit)
    {
        int w = Math.Max(1, (int)Math.Ceiling(DeckWidth * unit)), h = Math.Max(1, (int)Math.Ceiling(DeckHeight * unit));
        var pixels = new byte[w * h * 4];
        var px = 1 / unit;
        Color plate = Hex("#b4977a"), steel = Hex("#a89684"), walnut = Hex("#5b3a26"), well = Hex("#1b120c");
        System.Threading.Tasks.Parallel.For(0, h, row =>
        {
            for (var col = 0; col < w; col++)
            {
                double x = (col + 0.5) * px - DeckWidth / 2, y = (row + 0.5) * px - DeckHeight / 2;
                // Distance to the edge of a rounded rectangle; negative is inside.
                double Edge(double inset, double radius)
                {
                    double qx = Math.Abs(x) - DeckWidth / 2 + inset + radius, qy = Math.Abs(y) - DeckHeight / 2 + inset + radius;
                    return Math.Min(Math.Max(qx, qy), 0) + Math.Sqrt(Math.Pow(Math.Max(qx, 0), 2) + Math.Pow(Math.Max(qy, 0), 2)) - radius;
                }
                var alpha = 1 - Smooth(-px, 0, Edge(0, 0.34));
                if (alpha <= 0) continue;
                var light = 1.1 - 0.13 * (x / DeckWidth + y / DeckHeight) * 2;
                var grain = 0.86 + 0.2 * Noise((int)Math.Floor(y * 46 + Math.Sin(x * 1.7) * 1.6), 7) + 0.1 * Noise((int)Math.Floor(y * 130 + x * 2), 3);
                double r = walnut.R * grain * light, g = walnut.G * grain * light, b = walnut.B * grain * light;
                void Over(double cr, double cg, double cb, double a) { r += (cr - r) * a; g += (cg - g) * a; b += (cb - b) * a; }
                var e = Edge(0.11, 0.25);
                Over(20, 12, 8, 0.5 * (1 - Smooth(0, 0.035, Math.Abs(e))));
                var on = 1 - Smooth(-px, 0, e);
                var brushed = light * (0.97 + 0.05 * Noise((int)(row * 1.0), 11) + 0.02 * Noise(col / 3, row));
                Over(plate.R * brushed, plate.G * brushed, plate.B * brushed, on);
                Over(255, 240, 220, on * 0.35 * (1 - Smooth(0, 0.03, Math.Abs(e + 0.03))) * (x + y < 0 ? 1 : 0.15));
                double dx = x - CenterX, d = Math.Sqrt(dx * dx + y * y), angle = Math.Atan2(y, dx);
                // The shadow of the platter, then the gap around it.
                var s = Math.Sqrt(Math.Pow(dx - 0.05, 2) + Math.Pow(y - 0.08, 2));
                Over(0, 0, 0, 0.42 * (1 - Smooth(Platter - 0.04, Platter + 0.16, s)));
                Over(well.R, well.G, well.B, 1 - Smooth(Platter + 0.025, Platter + 0.025 + px, d));
                var rim = 1 - Smooth(Platter - px, Platter, d);
                var turned = 0.72 + 0.34 * Math.Pow(Math.Abs(Math.Cos(angle + 0.9)), 3) + 0.1 * Math.Cos(angle * 2 + 2);
                Over(steel.R * turned, steel.G * turned, steel.B * turned, rim);
                // Strobe dots along the edge of the platter.
                var dots = Math.Abs(angle * 90 / Math.PI % 1);
                if (unit > 30 && dots < 0.45) Over(40, 32, 26, rim * 0.55 * Smooth(Platter - 0.065, Platter - 0.055, d) * (1 - Smooth(Platter - 0.035, Platter - 0.025, d)));
                var vinyl = 1 - Smooth(RecordSize - px, RecordSize, d);
                if (vinyl > 0)
                {
                    var ring = (int)(d * Math.Min(unit, 70) * 1.4);
                    var groove = Noise(ring, 5);
                    var gap = d is > 1.325 or < LabelSize + 0.07 || Math.Abs(d - 1.14) < 0.011 || Math.Abs(d - 0.97) < 0.011 || Math.Abs(d - 0.83) < 0.011 ? 1 : 0;
                    double bow = Math.Pow(Math.Abs(Math.Cos(angle + 0.95)), 22), faint = Math.Pow(Math.Abs(Math.Cos(angle - 0.55)), 40);
                    var shine = (bow * 0.33 + faint * 0.12) * (gap == 1 ? 0.45 : 0.72 + 0.5 * groove) + 0.018 * groove;
                    Over(15 + 215 * shine, 13 + 190 * shine, 13 + 165 * shine, vinyl);
                    Over(150, 130, 112, 0.35 * (1 - Smooth(0, 0.014, Math.Abs(d - RecordSize + 0.016))) * (0.4 + bow));
                }
                var i = (row * w + col) * 4;
                pixels[i] = (byte)(Math.Clamp(b, 0, 255) * alpha); pixels[i + 1] = (byte)(Math.Clamp(g, 0, 255) * alpha); pixels[i + 2] = (byte)(Math.Clamp(r, 0, 255) * alpha); pixels[i + 3] = (byte)(255 * alpha);
            }
        });
        var bare = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
        return Picture(DeckWidth, DeckHeight, unit, dc =>
        {
            dc.DrawImage(bare, new Rect(0, 0, w * px, h * px));
            dc.PushTransform(new TranslateTransform(DeckWidth / 2, DeckHeight / 2));
            // The arm's base and its rest.
            dc.DrawEllipse(Solid("#000000", 0.3), null, new Point(PivotX + 0.03, PivotY + 0.05), 0.41, 0.41);
            dc.DrawEllipse(Solid("#15110f"), new Pen(Solid("#6e5236"), 0.02), new Point(PivotX, PivotY), 0.37, 0.37);
            dc.DrawEllipse(new RadialGradientBrush(Hex("#3a2e26"), Hex("#15110f")) { GradientOrigin = new Point(0.35, 0.3) }, null, new Point(PivotX, PivotY), 0.31, 0.31);
            // The knob: brass with a walnut cap.
            var knob = new Point(DeckWidth / 2 - 0.42, DeckHeight / 2 - 0.42);
            dc.DrawEllipse(Solid("#000000", 0.32), null, new Point(knob.X + 0.03, knob.Y + 0.05), 0.225, 0.225);
            dc.DrawEllipse(new LinearGradientBrush(Hex("#e0b074"), Hex("#7d5228"), 50), null, knob, 0.2, 0.2);
            dc.DrawEllipse(new LinearGradientBrush(Hex("#7a4e32"), Hex("#3d2618"), 50), null, knob, 0.155, 0.155);
            dc.DrawLine(new Pen(Solid("#f0d4a8"), 0.022) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(knob.X - 0.03, knob.Y - 0.05), new Point(knob.X - 0.075, knob.Y - 0.12));
            dc.DrawEllipse(Solid("#2a1c12"), null, new Point(DeckWidth / 2 - 0.9 + 0.0425, DeckHeight / 2 - 0.34 + 0.0425), 0.06, 0.06);
            dc.Pop();
        });
    }

    /// <summary>What turns: the label with the cover, and a little dust and wear, so the black turns visibly too.</summary>
    private static BitmapSource Disc(double unit, ImageSource? cover) => Picture(RecordSize * 2, RecordSize * 2, unit, dc =>
    {
        var c = new Point(RecordSize, RecordSize);
        for (var i = 0; i < 26; i++)
        {
            double a = Noise(i, 1) * 360, from = LabelSize + 0.1 + Noise(i, 2) * 0.6, span = 5 + Noise(i, 3) * 20;
            Point On(double deg) => new(c.X + from * Math.Cos(deg * Math.PI / 180), c.Y + from * Math.Sin(deg * Math.PI / 180));
            var arc = new PathGeometry([new PathFigure(On(a), [new ArcSegment(On(a + span), new Size(from, from), 0, false, SweepDirection.Clockwise, true)], false)]);
            dc.DrawGeometry(null, new Pen(Solid("#ffe9cf", 0.05 + 0.09 * Noise(i, 4)), 0.012 + 0.02 * Noise(i, 5)), arc);
        }
        dc.DrawEllipse(Solid("#000000", 0.5), null, c, LabelSize + 0.018, LabelSize + 0.018);
        if (cover != null)
        {
            dc.DrawEllipse(new ImageBrush(cover) { Stretch = Stretch.UniformToFill }, null, c, LabelSize, LabelSize);
            dc.DrawEllipse(null, new Pen(Solid("#ffffff", 0.16), 0.012), c, LabelSize - 0.01, LabelSize - 0.01);
        }
        else
        {
            dc.DrawEllipse(Solid("#a8552f"), null, c, LabelSize, LabelSize);
            dc.DrawEllipse(null, new Pen(Solid("#f0d9b8", 0.75), 0.018), c, LabelSize * 0.84, LabelSize * 0.84);
            foreach (var (y, half) in new[] { (-0.24, 0.22), (-0.17, 0.14), (0.2, 0.25), (0.27, 0.17) }) dc.DrawLine(new Pen(Solid("#f0d9b8", 0.8), 0.026), new Point(c.X - half, c.Y + y), new Point(c.X + half, c.Y + y));
        }
        dc.DrawEllipse(Solid("#14100d"), null, c, 0.05, 0.05);
        dc.DrawEllipse(new RadialGradientBrush(Hex("#fff3e2"), Hex("#8d7a68")) { GradientOrigin = new Point(0.3, 0.3) }, null, c, 0.032, 0.032);
    });

    /// <summary>The brass arm pointing right, its pivot at 0.6,0.45.</summary>
    private static BitmapSource ArmPicture(double unit) => Picture(3.6, 0.9, unit, dc =>
    {
        dc.PushTransform(new TranslateTransform(0.6, 0.45));
        static Pen Round(Brush b, double w) => new(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        const double tube = ArmLength - 0.3;
        dc.DrawLine(Round(Solid("#000000", 0.26), 0.1), new Point(0, 0.07), new Point(tube + 0.1, 0.07));
        // The weight at the back.
        dc.DrawRoundedRectangle(new LinearGradientBrush(Hex("#e8bd80"), Hex("#7a4f26"), 90), null, new Rect(-0.5, -0.135, 0.27, 0.27), 0.05, 0.05);
        dc.DrawLine(Round(Solid("#8f6230"), 0.085), new Point(-0.25, 0), new Point(tube, 0));
        dc.DrawLine(Round(Solid("#c98f50"), 0.06), new Point(-0.25, -0.006), new Point(tube, -0.006));
        dc.DrawLine(Round(Solid("#ffe2b4", 0.8), 0.016), new Point(-0.2, -0.02), new Point(tube - 0.02, -0.02));
        dc.DrawEllipse(new RadialGradientBrush(Hex("#f2cb92"), Hex("#80542a")) { GradientOrigin = new Point(0.35, 0.3) }, null, new Point(0, 0), 0.15, 0.15);
        dc.DrawEllipse(Solid("#2a1c12"), null, new Point(0, 0), 0.05, 0.05);
        // The headshell, turned in, with the needle at ArmLength.
        dc.PushTransform(new RotateTransform(21, ArmLength, 0));
        dc.DrawRoundedRectangle(Solid("#000000", 0.25), null, new Rect(ArmLength - 0.34, -0.03, 0.46, 0.2), 0.04, 0.04);
        dc.DrawRoundedRectangle(Solid("#241c18"), new Pen(Solid("#5a4636"), 0.012), new Rect(ArmLength - 0.36, -0.1, 0.46, 0.2), 0.04, 0.04);
        dc.DrawRoundedRectangle(Solid("#8a5a2e"), null, new Rect(ArmLength - 0.14, -0.07, 0.2, 0.14), 0.02, 0.02);
        dc.Pop();
        dc.Pop();
    });
}

/// <summary>The turntable with the song beside or under it, whichever fits the size it has.</summary>
internal sealed class VinylView : FeatureView<NowPlayingStore>
{
    private const double Inset = 6;
    private readonly Canvas _all = new();
    private readonly Turntable _table;

    public VinylView(NowPlayingStore store) : base(store)
    {
        _table = new Turntable(() => InView);
        _all.Children.Add(_table);
        _all.SizeChanged += (_, _) => Words();
    }

    public Turntable Table => _table;

    protected override TimeSpan? Tick => Store.Track?.Playing == true && !Store.IsSample ? TimeSpan.FromSeconds(1) : null;

    protected override UIElement Build()
    {
        _table.Show(Store.Track, Store.Artwork);
        Words();
        return _all;
    }

    private void Words()
    {
        double w = _all.ActualWidth, h = _all.ActualHeight;
        if (w < 40 || h < 40) return;
        var beside = w / h > 1.6;
        var unit = beside ? (h - Inset * 2) / Turntable.DeckHeight : (w - Inset * 2) / Turntable.DeckWidth;
        _table.Place(unit);
        Canvas.SetLeft(_table, Inset);
        Canvas.SetTop(_table, Inset);
        double deckRight = Inset + Turntable.DeckWidth * unit, deckBottom = Inset + Turntable.DeckHeight * unit;
        var area = beside ? new Rect(deckRight + 12, 12, Math.Max(20, w - deckRight - 24), h - 24) : new Rect(14, deckBottom + 4, w - 28, Math.Max(20, h - deckBottom - 12));
        var k = beside ? Math.Clamp(h / 164, 0.9, 2.1) : Math.Clamp(Math.Min(w / 250, (area.Height - 24) / 64), 0.92, 2.1);

        while (_all.Children.Count > 1) _all.Children.RemoveAt(1);
        var words = Song(area, k, beside);
        (words.Width, words.Height) = (area.Width, area.Height);
        Canvas.SetLeft(words, area.X);
        Canvas.SetTop(words, area.Y);
        _all.Children.Add(words);
    }

    private FrameworkElement Song(Rect area, double k, bool beside)
    {
        var t = Store.Track;
        var (first, second) = t != null ? (t.Title, t.Artist.Length > 0 ? t.Artist : t.Album) : !Store.Loaded ? ("One moment…", "") : Store.Unavailable ? ("Not available", "Windows' media controls didn't answer") : ("Nothing playing", "Play a song anywhere");
        var title = Ui.Text(first, 12.5 * k, null, FontWeights.SemiBold);
        title.ToolTip = first;
        var artist = Ui.Text(second, 10.5 * k, Ui.Secondary);
        var names = W.Stack(1, title, artist);
        var play = Key(t?.Playing == true ? "pause" : "play", t?.Playing == true ? "Pause" : "Play", 15 * k, Store.PlayPause, t?.CanToggle == true);
        if (area.Height < 52)
        {
            names.VerticalAlignment = VerticalAlignment.Center;
            play.VerticalAlignment = VerticalAlignment.Center;
            var line = new DockPanel();
            DockPanel.SetDock(play, Dock.Right);
            line.Children.Add(play);
            line.Children.Add(names);
            return line;
        }
        var keys = W.Line(8 * k, Key("previous", "Previous", 11 * k, Store.Previous, t?.CanPrevious == true), play, Key("next", "Next", 11 * k, Store.Next, t?.CanNext == true));
        keys.HorizontalAlignment = HorizontalAlignment.Center;
        var bottom = W.Stack(3 * k);
        if (t != null && (beside || area.Height > 24 + 62 * k))
        {
            var position = t.LivePosition(DateTime.UtcNow);
            bottom.Children.Add(W.MeterBar(t.Duration > 0 ? position / t.Duration : 0, 3));
            var times = W.Split(W.Number(Format.Clock(position), 9.5 * Math.Min(k, 1.4), Ui.Tertiary), t.Duration > 0 ? W.Number("-" + Format.Clock(Math.Max(0, t.Duration - position)), 9.5 * Math.Min(k, 1.4), Ui.Tertiary) : null);
            times.Margin = new Thickness(0, 3, 0, 0);
            bottom.Children.Add(times);
        }
        bottom.Children.Add(keys);
        var all = new DockPanel();
        DockPanel.SetDock(bottom, Dock.Bottom);
        all.Children.Add(bottom);
        names.VerticalAlignment = VerticalAlignment.Center;
        if (beside && area.Height > 120) { title.TextWrapping = TextWrapping.Wrap; title.MaxHeight = 36 * k; title.TextTrimming = TextTrimming.CharacterEllipsis; }
        all.Children.Add(names);
        return all;
    }

    private static Button Key(string icon, string tip, double size, Action onClick, bool enabled)
    {
        var b = W.Flat(Icons.Make(icon, size), onClick, tip);
        (b.Width, b.Height, b.ToolTip, b.IsEnabled) = (size * 1.9, size * 1.6, tip, enabled);
        AutomationProperties.SetName(b, tip);
        return b;
    }

    // ---- The project itself

    private static string Saved => Prefs.Get("vinyl.room", "");

    /// <summary>Lantern Room, a 3D room with this turntable in it: where it was last chosen, or in its project's folder on the desktop. Null on most PCs.</summary>
    public static string? Lantern
    {
        get
        {
            if (Saved.Length > 0 && File.Exists(Saved)) return Saved;
            var built = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "vinyl player", "release", "win-unpacked", "Lantern Room.exe");
            return File.Exists(built) ? built : null;
        }
    }

    public static UIElement Options(NowPlayingStore store)
    {
        var panel = new StackPanel();
        void Fill()
        {
            panel.Children.Clear();
            panel.Children.Add(O.Stack(
                O.Text("A turntable that plays along with Spotify or any other player on this PC: the record turns, and the arm moves along with the song."),
                Lantern != null ? O.Setting("The full 3D room", "Opens the Lantern Room app", O.Button("Open Lantern Room", Open)) : null,
                Saved.Length > 0 ? O.Link("Choose another Lantern Room.exe…", () =>
                {
                    var d = new Microsoft.Win32.OpenFileDialog { Filter = "Programs|*.exe", Title = "Lantern Room.exe" };
                    if (d.ShowDialog() != true) return;
                    Prefs.Set("vinyl.room", d.FileName);
                    Fill();
                }) : null));
        }
        Fill();
        return panel;
    }

    public static void Open()
    {
        if (Lantern is not { } room) return;
        try { Process.Start(new ProcessStartInfo(room) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(room)! })?.Dispose(); }
        catch (Exception e) { Log.Error("Vinyl", e); }
    }
}

internal sealed class VinylSelfTest : SelfTest
{
    public override System.Threading.Tasks.Task Run()
    {
        // The needle is on the outermost groove at the start, on the innermost at the end, and always moves inward.
        Check(Math.Abs(Turntable.Needle(Turntable.ArmAt(0)) - 1.29) < 0.001, "starts at the edge");
        Check(Math.Abs(Turntable.Needle(Turntable.ArmAt(1)) - 0.6) < 0.001, "ends at the label");
        var last = 9.0;
        for (var i = 0; i <= 50; i++) { var r = Turntable.Needle(Turntable.ArmAt(i / 50.0)); Check(r < last, "moves inward"); last = r; }
        Equal(Turntable.ArmAt(-3), Turntable.ArmAt(0), "before the start");
        Equal(Turntable.ArmAt(7), Turntable.ArmAt(1), "past the end");
        Check(Turntable.Needle(78) > 1.49, "the parked arm is beside the platter");
        return System.Threading.Tasks.Task.CompletedTask;
    }
}
