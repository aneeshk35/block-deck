using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassWidgets.Features.Desk;
using GlassWidgets.Features.Lantern;
using GlassWidgets.Windows.Features.Accounts;
using GlassWidgets.Windows.Features.Desk;

namespace GlassWidgets.Windows.Features.Lantern;

internal sealed class LanternGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } = [Feature.Of("lanternRoom", DeskGroup.Music, s => new LanternView(s), LanternView.Options)];
}

/// <summary>
/// The Lantern Room, playing along with whatever plays on this PC. The room is only really there while music plays and
/// someone can see it. The rest of the time this shows a picture of how it looked last, which costs nothing.
/// </summary>
internal sealed class LanternView : FeatureView<NowPlayingStore>
{
    /// <summary>Paused this long, the picture takes over from the room.</summary>
    public static TimeSpan PausedFor { get; set; } = TimeSpan.FromSeconds(45);
    /// <summary>Covered this long, the room is put away.</summary>
    public static TimeSpan CoveredFor { get; set; } = TimeSpan.FromMinutes(2);
    /// <summary>Tests try the real room in a temporary folder.</summary>
    public static bool InTests { get; set; }

    private static bool Words { get => Prefs.Get("lantern.words", true); set => Prefs.Set("lantern.words", value); }
    private static bool Dim { get => Prefs.Get("lantern.dim", false); set => Prefs.Set("lantern.dim", value); }

    /// <summary>How the room looked last, for each shape.</summary>
    private static readonly Dictionary<Room, (string Of, BitmapSource Picture)> Last = [];

    private readonly Grid _all = new() { Background = Ui.White(0.004) };
    private readonly Border _still = new() { CornerRadius = new CornerRadius(GlassPanel.Corner) };
    private readonly Border _pill = new() { CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(150, 24, 12, 6)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 10, 11), Opacity = 0, IsHitTestVisible = false };
    private readonly DispatcherTimer _look = new() { Interval = TimeSpan.FromSeconds(1) };

    private LanternStage? _stage;
    private DateTime? _resting, _covered, _tryAgain;
    private int _failures;
    private bool _here, _shown, _busy, _following;
    private MediaTrack? _sent;
    private ImageSource? _art;
    private string _cover = "", _lookSent = "", _wordsFor = "";
    private string? _words;

    public LanternStage? StageForTest => _stage;

    public LanternView(NowPlayingStore store) : base(store)
    {
        RenderOptions.SetBitmapScalingMode(_still, BitmapScalingMode.HighQuality);
        _all.Children.Add(_still);
        // The rim of the glass, catching the light from the upper left.
        _all.Children.Add(new Border { CornerRadius = new CornerRadius(GlassPanel.Corner), BorderThickness = new Thickness(1), BorderBrush = Rim, IsHitTestVisible = false });
        _all.Children.Add(_pill);
        _all.MouseEnter += (_, _) => Hover(true);
        _all.MouseLeave += (_, _) => Hover(false);
        // In the peek there's no dragging that could be meant instead.
        _all.MouseLeftButtonUp += (_, e) => { if (!e.Handled && Window.GetWindow(this) is not GlassWindow) Clicked(); };
        _look.Tick += (_, _) => Follow();
        Loaded += (_, _) => { _here = true; Follow(); };
        Unloaded += (_, _) => { _here = false; _look.Stop(); PutAway(); };
    }

    private static readonly Brush Rim = Frozen(new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1), GradientStops = { new(Color.FromArgb(96, 255, 226, 196), 0), new(Color.FromArgb(26, 255, 226, 196), 0.4), new(Color.FromArgb(20, 255, 226, 196), 0.65), new(Color.FromArgb(64, 255, 226, 196), 1) } });
    private static Brush Frozen(Brush b) { b.Freeze(); return b; }

    /// <summary>A click anywhere on it plays or pauses.</summary>
    public override void Clicked() { if (Store.Track?.CanToggle == true) Store.PlayPause(); }

    protected override UIElement Build()
    {
        var t = Store.Track;
        _all.ToolTip = t == null ? null : t.Artist.Length > 0 ? $"{t.Title}\n{t.Artist}" : t.Title;
        AutomationProperties.SetName(_all, t == null ? "Lantern Room. Nothing playing" : $"Lantern Room. {(t.Playing ? "Playing" : "Paused")}: {t.Title}, {t.Artist}");
        _pill.Child = Controls(t);
        if (_stage is not { Drawn: true, Asleep: false }) ShowStill();
        if (!_following) { _following = true; Dispatcher.BeginInvoke(() => { _following = false; Follow(); }); }
        return _all;
    }

    private FrameworkElement Controls(MediaTrack? t)
    {
        if (CanBeLive && !WebSignIn.Installed)
        {
            var get = W.Flat(Words_("Get WebView2 to see the room"), () => OpenIn.Url(WebSignIn.DownloadPage), "The room is drawn by Microsoft Edge WebView2, which isn't on this PC. It's free and comes from Microsoft.");
            get.Margin = new Thickness(11, 6, 11, 7);
            return get;
        }
        if (t == null)
        {
            var nothing = Words_(!Store.Loaded ? "One moment…" : Store.Unavailable ? "Not available" : "Nothing playing");
            nothing.Margin = new Thickness(12, 6, 12, 7);
            return nothing;
        }
        var keys = W.Line(4, Key("previous", "Previous", 12, Store.Previous, t.CanPrevious), Key(t.Playing ? "pause" : "play", t.Playing ? "Pause" : "Play", 15, Store.PlayPause, t.CanToggle), Key("next", "Next", 12, Store.Next, t.CanNext));
        keys.Margin = new Thickness(6, 2, 6, 2);
        return keys;

        static TextBlock Words_(string s) => Ui.Text(s, 11.5, Cream, FontWeights.SemiBold);
    }

    private static readonly Brush Cream = Frozen(new SolidColorBrush(Color.FromRgb(255, 236, 214)));

    private static Button Key(string icon, string tip, double size, Action onClick, bool enabled)
    {
        var b = W.Flat(Icons.Make(icon, size, Cream), onClick, tip);
        (b.Width, b.Height, b.ToolTip, b.IsEnabled) = (34, 28, tip, enabled);
        return b;
    }

    public void Hover(bool on)
    {
        _pill.IsHitTestVisible = on;
        _pill.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromSeconds(0.16)));
    }

    // ---- The picture

    private string Setting => $"{Words}|{Dim}";
    private string Of(MediaTrack t) => $"{LanternPage.KeyOf(t)}|{Setting}";
    private bool PictureFits => Store.Track is { } t && Last.TryGetValue(Room, out var p) && p.Of == Of(t);

    private void ShowStill()
    {
        // In the gallery there's a song of the room's own; otherwise never a song that isn't the one playing.
        var picture = Store.IsSample ? LanternPage.Still(Room, true) : PictureFits ? Last[Room].Picture : LanternPage.Still(Room, false);
        if (_still.Background is not ImageBrush b || b.ImageSource != picture) _still.Background = picture == null ? Brushes.SaddleBrown : new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
        _still.BeginAnimation(OpacityProperty, null);
        _still.Opacity = 1;
        _shown = false;
    }

    private void ShowRoom()
    {
        if (_shown || _stage is not { Drawn: true, Asleep: false }) return;
        _shown = true;
        Hollow(true);
        _still.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.35)));
    }

    /// <summary>Clears the widget's own glass away, so the room under it can be seen.</summary>
    private void Hollow(bool on)
    {
        for (DependencyObject? d = this; d != null; d = VisualTreeHelper.GetParent(d)) if (d is GlassPanel g) { g.Hollow = on; return; }
    }

    // ---- The room

    private bool CanBeLive => !Store.IsSample && (!AppPaths.IsTemporary || InTests) && Window.GetWindow(this) is { AllowsTransparency: true };

    /// <summary>Looks what there should be now. At every change, and each second while there's a room or music.</summary>
    private void Follow()
    {
        if (!_here || !CanBeLive) return;
        var (t, now, seen) = (Store.Track, DateTime.UtcNow, InView);
        _resting = t is { Playing: true } ? null : _resting != null && t?.Key == _sent?.Key ? _resting : now;
        _covered = seen ? null : _covered ?? now;
        if (_stage == null)
        {
            if (t != null && seen && (t.Playing || !PictureFits) && !(now < _tryAgain) && WebSignIn.Installed) Start();
        }
        else if (now - _covered > CoveredFor || (t == null && now - _resting > TimeSpan.FromSeconds(6))) PutAway();
        else if (!seen) Rest();
        else if (_stage.Asleep) { _stage.Wake(); Tell(); W.Later(0.2, ShowRoom); }
        else
        {
            _stage.Place();
            Tell();
            if (_stage.Drawn && t != null && now - _resting > PausedFor) Freeze();
        }
        if (_stage != null || t is { Playing: true }) _look.Start(); else _look.Stop();
    }

    private async void Start()
    {
        if (Window.GetWindow(this) is not { } window || PresentationSource.FromVisual(window) == null) return;
        var stage = _stage = LanternStage.Open(window);
        (_sent, _art, _cover, _lookSent) = (null, null, "", "");
        stage.Said += word =>
        {
            if (_stage != stage) return;
            if (word == LanternPage.Word.Ready) Tell();
            else if (word == LanternPage.Word.Drawn) { _failures = 0; ShowRoom(); }
            else if (word == LanternPage.Word.Broken) Gone();
        };
        stage.Failed += () => { if (_stage == stage) Gone(); };
        try { await stage.Start(); }
        catch (Exception e) { Log.Error("Lantern Room", e); if (_stage == stage) Gone(); }
    }

    /// <summary>It stopped: the picture for a while, then another try. Each one is later than the last.</summary>
    private void Gone()
    {
        _tryAgain = DateTime.UtcNow.AddSeconds(Math.Min(3600, 20 * Math.Pow(3, _failures++)));
        PutAway();
    }

    private void PutAway()
    {
        if (_stage is not { } old) return;
        _stage = null;
        ShowStill();
        // Once the picture is on the screen.
        W.Later(0.12, () => { old.Close(); if (_stage == null) Hollow(false); });
    }

    /// <summary>Keeps a picture of the room and puts the room away.</summary>
    private async void Freeze() { if (await Keep()) PutAway(); }

    private async void Rest()
    {
        if (_stage is not { Asleep: false } stage) return;
        if (!stage.Drawn) { PutAway(); return; }
        if (!await Keep() && _stage != stage || _stage != stage || InView) return;
        ShowStill();
        W.Later(0.12, () => { if (_stage == stage && !InView) stage.Sleep(); else ShowRoom(); });
    }

    /// <summary>False when there's no picture, or it's out of date already.</summary>
    private async Task<bool> Keep()
    {
        if (_busy || _stage is not { } stage || Store.Track is not { } t) return false;
        _busy = true;
        try
        {
            var (of, room) = (Of(t), Room);
            var picture = await stage.Picture();
            if (picture == null || _stage != stage || Room != room || Store.Track is not { } after || Of(after) != of) return false;
            Last[room] = (of, picture);
            return true;
        }
        finally { _busy = false; }
    }

    // ---- What the page needs to know

    private void Tell()
    {
        if (_stage is not { Ready: true } stage) return;
        var look = LanternPage.Look(Room, Words, Dim);
        if (look != _lookSent) stage.Send(_lookSent = look);
        var t = Store.Track;
        if (t != _sent || Store.Artwork != _art || !stage.Drawn && t == null)
        {
            if (Store.Artwork != _art || _cover.Length == 0) { _art = Store.Artwork; _cover = LanternPage.Cover(_art); }
            var another = t?.Key != _sent?.Key;
            _sent = t;
            stage.Send(LanternPage.Song(t, _cover, DateTime.UtcNow));
            if (another && t != null && _wordsFor == t.Key) stage.Send(LanternPage.Words(t, _words));
        }
        if (t != null && Words && _wordsFor != t.Key) FindWords(t);
    }

    private async void FindWords(MediaTrack t)
    {
        (_wordsFor, _words) = (t.Key, null);
        // Skipping through songs asks for none of them.
        await Task.Delay(1000);
        if (_wordsFor != t.Key) return;
        try { _words = await Task.Run(() => SongWords.Find(t.Title, t.Artist, t.Album, t.Duration)); }
        catch (Exception e) { Log.Error("Song words", e); }
        if (_wordsFor == t.Key && _words != null) _stage?.Send(LanternPage.Words(t, _words));
    }

    // ---- Options

    /// <summary>The Lantern Room app, where it's installed or was built. Null on most PCs.</summary>
    private static string? Program
    {
        get
        {
            string[] places = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "lantern-room"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "vinyl player", "release", "win-unpacked")];
            foreach (var p in places) if (Path.Combine(p, "Lantern Room.exe") is var exe && File.Exists(exe)) return exe;
            return null;
        }
    }

    public static UIElement Options(NowPlayingStore store)
    {
        void Changed() => store.Publish(() => { });
        return O.Stack(
            O.Text("A small 3D room that plays along with Spotify, your browser or any other player on this PC. Click it to play or pause; point at it for previous and next."),
            O.Toggle("Words on the wall", Words, on => { Words = on; Changed(); }, "The words of the song come from LRCLIB, which gets its title, artist, album and length. Without them, the wall shows the title."),
            O.Toggle("Dim the lamp", Dim, on => { Dim = on; Changed(); }),
            Program != null ? O.Setting("The whole room", "Opens the Lantern Room app", O.Button("Open Lantern Room", Open)) : null);
    }

    private static void Open()
    {
        if (Program is not { } exe) return;
        try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe)! })?.Dispose(); }
        catch (Exception e) { Log.Error("Lantern Room", e); }
    }
}
