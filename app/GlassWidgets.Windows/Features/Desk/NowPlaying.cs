using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Desk;
using Media = global::Windows.Media.Control;
using Session = global::Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Sessions = global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Streams = global::Windows.Storage.Streams;

namespace GlassWidgets.Windows.Features.Desk;

/// <summary>
/// What's playing in any app that shows up in Windows' own media controls (Spotify, browsers, Media Player). Windows
/// calls back on changes, so it isn't asked again and again.
/// </summary>
internal sealed class NowPlayingStore : WidgetStore
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private const int MaxArtwork = 12 << 20;

    public MediaTrack? Track { get; private set; }
    public ImageSource? Artwork { get; private set; }
    public bool Loaded { get; private set; }
    /// <summary>Windows' media controls can't be reached (some editions of Windows leave them out).</summary>
    public bool Unavailable { get; private set; }

    private readonly Lock _gate = new();
    // Under the lock: what's being listened to. Empty while the widget isn't in view.
    private Sessions? _manager;
    private readonly List<Session> _heard = [];
    private bool _listening;
    /// <summary>Players came or went since the list was read.</summary>
    private volatile bool _listChanged = true;
    /// <summary>What each player last said about its song. Every answer holds a picture open in Windows, so it's only asked for again when the song changes.</summary>
    private readonly Dictionary<Session, About> _about = [];
    private sealed record About(Media.GlobalSystemMediaTransportControlsSessionMediaProperties? Song, DateTime At);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Session, bool> _newSong = new();
    private int _soon;
    private DateTime _listed;
    private bool _failed;
    // Only touched by Refresh, which never overlaps itself, except _artChanged.
    private string _artKey = "";
    private volatile bool _artChanged;
    /// <summary>The player that's shown, for the buttons. UI thread.</summary>
    private Session? _shown;
    /// <summary>The song Artwork belongs to. UI thread.</summary>
    private string _artKeyShown = "";

    public NowPlayingStore(bool sample) : base(sample, "nowPlaying", "lanternRoom")
    {
        if (!sample) return;
        Track = new MediaTrack("Spotify.exe", "Paper Lanterns", "The Night Ferries", "Harbour Lights", 214, 86, true, 1, DateTime.UtcNow);
        Artwork = SampleArt();
        Loaded = true;
    }

    /// <summary>Only in case a player forgets to tell; changes arrive by themselves.</summary>
    public override TimeSpan Interval => TimeSpan.FromSeconds(30);

    protected override void ActiveChanged(bool active)
    {
        lock (_gate)
        {
            _listening = active;
            if (!active) StopListening();
        }
        // Nobody listened while it was covered, and this look is also what starts listening again.
        if (active) RefreshNow();
    }

    public override async Task Refresh()
    {
        try { await Look(); }
        // At any step: a song that can't be asked about any more must not go on playing here.
        catch (Exception e) { Log.Error("NowPlaying", e); Publish(() => (Track, Artwork, _artKeyShown, _shown, Loaded, Unavailable) = (null, null, "", null, true, true)); _artKey = ""; lock (_gate) StopListening(); if (!_failed) { _failed = true; _ = Task.Delay(2000).ContinueWith(_ => RefreshNow(), TaskScheduler.Default); } }
    }

    private async Task Look()
    {
        Sessions? manager;
        List<Session> sessions;
        lock (_gate) (manager, sessions) = (_manager, [.. _heard]);
        // Windows hands out new objects for the same players each time it's asked, and listening to new ones makes them
        // report at once. Asking on every report never ends, so the list is only read again when it changed, and now and
        // then in case Windows forgot to say so.
        if (manager == null || _listChanged || DateTime.UtcNow - _listed > TimeSpan.FromMinutes(2))
        {
            manager ??= await Sessions.RequestAsync().AsTask().WaitAsync(Patience);
            // Listening first, so a player that opens while the list is read isn't missed.
            lock (_gate) if (_listening) Follow(manager);
            _listChanged = false;
            _listed = DateTime.UtcNow;
            sessions = manager.GetSessions().Take(12).ToList();
            lock (_gate) if (_listening) Listen(sessions);
            _about.Clear();
            _newSong.Clear();
        }
        // Cleared before reading, so a change that arrives while reading isn't lost.
        var newArt = _artChanged;
        _artChanged = false;
        var now = DateTime.UtcNow;
        var tracks = new List<MediaTrack?>();
        var thumbnails = new List<Streams.IRandomAccessStreamReference?>();
        foreach (var s in sessions)
        {
            var (track, art) = await Read(s, now);
            tracks.Add(track);
            thumbnails.Add(art);
        }
        var current = -1;
        // A player that just closed can't say who it is.
        try { var id = manager.GetCurrentSession()?.SourceAppUserModelId; current = sessions.FindIndex(s => s.SourceAppUserModelId == id); }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidOperationException) { _listChanged = true; }
        var best = MediaTrack.Best(tracks, current);
        var chosen = best < 0 ? null : tracks[best];
        var key = chosen?.Key ?? "";
        // Some players send the picture a moment after the title, so also whenever the song's details were asked for again.
        var rereadArt = newArt || key != _artKey || best >= 0 && _about.GetValueOrDefault(sessions[best])?.At == now;
        var artwork = rereadArt && best >= 0 ? await ReadArtwork(thumbnails[best]) : null;
        Publish(() =>
        {
            (Track, _shown, Loaded, Unavailable) = (chosen, best < 0 ? null : sessions[best], true, false);
            // A new song without a picture must not keep the last one's.
            if (rereadArt && (artwork != null || key != _artKeyShown)) (Artwork, _artKeyShown) = (artwork, key);
        });
        _artKey = key;
        _failed = false;
    }

    private async Task<(MediaTrack?, Streams.IRandomAccessStreamReference?)> Read(Session s, DateTime now)
    {
        // A player that's closing, or hangs, is skipped.
        try
        {
            // Now and then anyway, for a player that forgets to tell.
            if (_newSong.TryRemove(s, out _) || !_about.TryGetValue(s, out var known) || known.Song == null || now - known.At > TimeSpan.FromMinutes(3))
                _about[s] = known = new(await s.TryGetMediaPropertiesAsync().AsTask().WaitAsync(Patience), now);
            var about = known.Song;
            var play = s.GetPlaybackInfo();
            var time = s.GetTimelineProperties();
            if (about == null) return (null, null);
            var can = play?.Controls;
            var playing = play?.PlaybackStatus == Media.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            if (play?.PlaybackStatus is Media.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed or Media.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped) return (null, null);
            return (MediaTrack.From(s.SourceAppUserModelId, about.Title, about.Artist, about.AlbumArtist, about.AlbumTitle, time?.StartTime ?? TimeSpan.Zero, time?.EndTime ?? TimeSpan.Zero, time?.Position ?? TimeSpan.Zero,
                time?.LastUpdatedTime.UtcDateTime ?? DateTime.MinValue, playing, play?.PlaybackRate, now, can?.IsPreviousEnabled ?? false, can?.IsPlayPauseToggleEnabled == true || can?.IsPauseEnabled == true || can?.IsPlayEnabled == true, can?.IsNextEnabled ?? false), about.Thumbnail);
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or TimeoutException or InvalidOperationException or UnauthorizedAccessException) { return (null, null); }
    }

    private static async Task<BitmapSource?> ReadArtwork(Streams.IRandomAccessStreamReference? thumbnail)
    {
        if (thumbnail == null) return null;
        try
        {
            using var source = await thumbnail.OpenReadAsync().AsTask().WaitAsync(Patience);
            if (source.Size is 0 or > MaxArtwork) return null;
            using var stream = source.AsStreamForRead();
            using var copy = new MemoryStream();
            using var stop = new CancellationTokenSource(Patience);
            await stream.CopyToAsync(copy, stop.Token);
            copy.Position = 0;
            // Twice the 198 points of the big cover, for sharp screens.
            return DeskImages.Read(copy, 400);
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or TimeoutException or IOException or OperationCanceledException or InvalidOperationException or UnauthorizedAccessException) { return null; }
    }

    // ---- Listening. Under the lock.

    private void Follow(Sessions manager)
    {
        if (_manager != null) return;
        _manager = manager;
        manager.SessionsChanged += OnSessions;
        manager.CurrentSessionChanged += OnCurrent;
    }

    private void Listen(List<Session> sessions)
    {
        Forget();
        foreach (var s in sessions)
        {
            s.MediaPropertiesChanged += OnMedia;
            s.PlaybackInfoChanged += OnPlayback;
            s.TimelinePropertiesChanged += OnTimeline;
            _heard.Add(s);
        }
    }

    private void Forget()
    {
        var old = _heard.ToList();
        _heard.Clear();
        foreach (var s in old) Quietly(() =>
        {
            s.MediaPropertiesChanged -= OnMedia;
            s.PlaybackInfoChanged -= OnPlayback;
            s.TimelinePropertiesChanged -= OnTimeline;
        });
    }

    /// <summary>A player or service that's gone can't be told goodbye, and that mustn't stop the rest.</summary>
    private static void Quietly(Action goodbye) { try { goodbye(); } catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidOperationException) { } }

    private void StopListening()
    {
        Forget();
        if (_manager is not { } old) return;
        _manager = null;
        _listChanged = true;
        Quietly(() => { old.SessionsChanged -= OnSessions; old.CurrentSessionChanged -= OnCurrent; });
    }

    private void OnSessions(Sessions s, Media.SessionsChangedEventArgs e) { _listChanged = true; Soon(); }
    private void OnCurrent(Sessions s, Media.CurrentSessionChangedEventArgs e) => Soon();
    private void OnMedia(Session s, Media.MediaPropertiesChangedEventArgs e)
    {
        _artChanged = true;
        // The object in the event can be another one for the same player.
        lock (_gate) foreach (var h in _heard) _newSong[h] = true;
        Soon();
    }
    private void OnPlayback(Session s, Media.PlaybackInfoChangedEventArgs e) => Soon();
    private void OnTimeline(Session s, Media.TimelinePropertiesChangedEventArgs e) => Soon();

    /// <summary>Players report several things at once, some many times a second. One look answers them all.</summary>
    private void Soon()
    {
        if (Interlocked.Exchange(ref _soon, 1) == 1) return;
        _ = Task.Delay(200).ContinueWith(_ => { _soon = 0; RefreshNow(); }, TaskScheduler.Default);
    }

    /// <summary>For tests: a song that nobody plays. The store must not be started.</summary>
    internal void Pretend(MediaTrack? track, ImageSource? art) => Publish(() => (Track, Artwork, Loaded) = (track, art, true));

    // ---- Buttons. UI thread.

    public void PlayPause()
    {
        if (Track is not { } t || IsSample) return;
        Send(s => s.TryTogglePlayPauseAsync().AsTask());
        // Shown right away; what the player really did follows.
        var now = DateTime.UtcNow;
        Publish(() => Track = t with { Position = t.LivePosition(now), SampledAt = now, Playing = !t.Playing });
    }

    public void Next() => Send(s => s.TrySkipNextAsync().AsTask());
    public void Previous() => Send(s => s.TrySkipPreviousAsync().AsTask());

    private void Send(Func<Session, Task<bool>> command)
    {
        if (_shown is not { } s || IsSample) return;
        _ = Task.Run(async () =>
        {
            try { await command(s).WaitAsync(Patience); }
            catch (Exception e) { Log.Error("NowPlaying", e); }
            await Task.Delay(300);
            RefreshNow();
        });
    }

    // ---- Simple look

    public override Glance Glance(DateTime now)
    {
        if (!Loaded) return new("", "one moment", Art: new Art.Icon("music"));
        if (Track is not { } t) return new("", Unavailable ? "not available" : "nothing playing", Art: new Art.Icon("music"));
        return new("", t.Title, Art: Artwork != null ? new Art.Picture(Artwork) : new Art.Icon(t.Playing ? "music" : "pause"));
    }

    /// <summary>A made-up cover: a moon over the sea.</summary>
    private static DrawingImage SampleArt()
    {
        var d = new DrawingGroup();
        using (var dc = d.Open())
        {
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(52, 60, 78), Color.FromRgb(140, 128, 132), 90), null, new Rect(0, 0, 100, 100));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(238, 230, 216)), null, new Point(64, 38), 15, 15);
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(38, 44, 58)), null, new Rect(0, 66, 100, 34));
            for (var i = 0; i < 4; i++) dc.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(150 - i * 32), 238, 230, 216)), null, new Rect(54 - i * 3, 70 + i * 7, 20 + i * 6, 1.6));
        }
        d.Freeze();
        var image = new DrawingImage(d);
        image.Freeze();
        return image;
    }
}

internal sealed class NowPlayingView(NowPlayingStore store) : FeatureView<NowPlayingStore>(store)
{
    protected override TimeSpan? Tick => Room != Room.Small && Store.Track?.Playing == true && !Store.IsSample ? TimeSpan.FromSeconds(1) : null;

    protected override UIElement Build() => Build(Room.Medium);

    protected override UIElement Build(Room room)
    {
        if (Store.Track is not { } t)
            return !Store.Loaded ? DeskPieces.Note(room, "nowPlaying", "music", "One moment…")
                : Store.Unavailable ? DeskPieces.Note(room, "nowPlaying", "music", "Not available", "Windows' media controls didn't answer on this PC.")
                : DeskPieces.Note(room, "nowPlaying", "music", "Nothing playing", "Play something in Spotify, your browser or another player.");
        return room switch { Room.Small => Small(t), Room.Medium => Medium(t), _ => Large(t) };
    }

    private static string By(MediaTrack t) => t.Artist.Length > 0 ? t.Artist : t.Album;

    /// <summary>The cover is the widget. One button, because that's what a glance leads to.</summary>
    private Grid Small(MediaTrack t)
    {
        var art = DeskImages.Tile(Store.Artwork, 25, "music", 44);
        var title = Ui.Text(t.Title, 14, null, FontWeights.SemiBold, Ui.Display);
        title.ToolTip = t.Title;
        var words = W.Stack(0, title, By(t) is { Length: > 0 } by ? Ui.Text(by, 11, Ui.White(0.78)) : null);
        (words.VerticalAlignment, words.Margin) = (VerticalAlignment.Bottom, new Thickness(14, 0, 14, 14));
        var play = W.Flat(Icons.Make(t.Playing ? "pause" : "play", 13), Store.PlayPause, t.Playing ? "Pause" : "Play");
        (play.Width, play.Height, play.IsEnabled, play.ToolTip) = (32, 32, t.CanToggle, t.Playing ? "Pause" : "Play");
        var spot = new Border { Child = play, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(105, 0, 0, 0)), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 12, 12, 0) };
        return DeskPieces.Bleed(art, DeskPieces.Shade(), words, spot);
    }

    private Grid Medium(MediaTrack t)
    {
        var art = Cover(132, 14, 26);
        art.Margin = new Thickness(0, 0, 16, 0);
        var header = W.HeaderNamed(MediaTrack.AppName(t.AppId) ?? "Now playing", "music");
        var words = new DockPanel();
        var bottom = W.Stack(3, Progress(t), Controls(t, 1));
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        words.Children.Add(header);
        words.Children.Add(bottom);
        var title = Ui.Text(t.Title, 15, null, FontWeights.SemiBold, Ui.Display);
        title.ToolTip = t.Title;
        var middle = W.Stack(1, title, By(t) is { Length: > 0 } by ? Ui.Text(by, 12, Ui.Secondary) : null);
        middle.VerticalAlignment = VerticalAlignment.Center;
        words.Children.Add(middle);
        var all = new DockPanel();
        all.Children.Add(art);
        all.Children.Add(words);
        return new Grid { Children = { Glow(), all } };
    }

    /// <summary>Like a player on a phone: the cover, the song, where it is, and big buttons.</summary>
    private Grid Large(MediaTrack t)
    {
        var art = Cover(198, 16, 42);
        art.HorizontalAlignment = HorizontalAlignment.Center;
        var title = Ui.Text(t.Title, 19, null, FontWeights.SemiBold, Ui.Display);
        title.ToolTip = t.Title;
        // The album too, unless it only repeats the song's name.
        var by = string.Join(" · ", new[] { t.Artist, t.Album }.Where(x => x.Length > 0 && x != t.Title).Distinct());
        var artist = by.Length > 0 ? Ui.Text(by, 12.5, Ui.Secondary) : null;
        if (artist != null) artist.ToolTip = by;
        var player = MediaTrack.AppName(t.AppId) is { } app ? W.Quiet(app) : null;
        if (player != null) (player.VerticalAlignment, player.Margin) = (VerticalAlignment.Top, new Thickness(0, 8, 0, 0));
        var names = W.Split(W.Stack(1, title, artist), player);
        if (player != null) ((FrameworkElement)names.Children[0]).VerticalAlignment = VerticalAlignment.Top;
        var bottom = W.Stack(0, names, Progress(t), Controls(t, 1.5));
        ((FrameworkElement)bottom.Children[1]).Margin = new Thickness(0, 10, 0, 0);
        ((FrameworkElement)bottom.Children[2]).Margin = new Thickness(0, 2, 0, 0);
        bottom.VerticalAlignment = VerticalAlignment.Bottom;
        art.VerticalAlignment = VerticalAlignment.Top;
        return new Grid { Children = { Glow(), art, bottom } };
    }

    private Border Cover(double side, double radius, double icon)
    {
        var art = DeskImages.Tile(Store.Artwork, radius, "music", icon);
        (art.Width, art.Height, art.BorderBrush, art.BorderThickness) = (side, side, Ui.White(0.14), new Thickness(0.5));
        return art;
    }

    private (ImageSource Of, ImageSource Soft)? _glow;

    /// <summary>The cover's colors, very soft, shining through the glass. Made once for each cover.</summary>
    private Border Glow()
    {
        var glow = new Border { Margin = new Thickness(-16), CornerRadius = new CornerRadius(25), IsHitTestVisible = false };
        if (Store.Artwork is not { } art) return glow;
        if (_glow?.Of != art) _glow = (art, Softened(art));
        glow.Background = new ImageBrush(_glow.Value.Soft) { Stretch = Stretch.UniformToFill, Opacity = 0.34 };
        return glow;
    }

    private static RenderTargetBitmap Softened(ImageSource art)
    {
        // Bigger than what's kept, so the blur doesn't fade towards the edges.
        var picture = new System.Windows.Shapes.Rectangle { Width = 96, Height = 96, Fill = new ImageBrush(art) { Stretch = Stretch.UniformToFill }, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 26, RenderingBias = System.Windows.Media.Effects.RenderingBias.Quality } };
        var frame = new Canvas { Width = 48, Height = 48, ClipToBounds = true, Children = { picture } };
        Canvas.SetLeft(picture, -24);
        Canvas.SetTop(picture, -24);
        frame.Measure(new Size(48, 48));
        frame.Arrange(new Rect(0, 0, 48, 48));
        var soft = new RenderTargetBitmap(48, 48, 96, 96, PixelFormats.Pbgra32);
        soft.Render(frame);
        soft.Freeze();
        return soft;
    }

    private static StackPanel Progress(MediaTrack t)
    {
        var position = t.LivePosition(DateTime.UtcNow);
        var known = t.Duration > 0;
        static TextBlock Time(string s) => W.Number(s, 9.5, Ui.White(0.45));
        // Without a length there's nothing to be a part of: only the time so far.
        return W.Stack(3, W.MeterBar(known ? position / t.Duration : 0, 4), W.Split(Time(Format.Clock(position)), known ? Time("-" + Format.Clock(Math.Max(0, t.Duration - position))) : null));
    }

    private StackPanel Controls(MediaTrack t, double k)
    {
        var all = W.Line(22 * k, Key("previous", "Previous", 13 * k, Store.Previous, t.CanPrevious), Key(t.Playing ? "pause" : "play", t.Playing ? "Pause" : "Play", 18 * k, Store.PlayPause, t.CanToggle), Key("next", "Next", 13 * k, Store.Next, t.CanNext));
        all.HorizontalAlignment = HorizontalAlignment.Center;
        return all;
    }

    private static Button Key(string icon, string tip, double size, Action onClick, bool enabled)
    {
        var b = W.Flat(Icons.Make(icon, size), onClick, tip);
        (b.Width, b.Height, b.ToolTip, b.IsEnabled) = (Math.Max(28, size * 1.8), Math.Max(24, size * 1.35), tip, enabled);
        AutomationProperties.SetName(b, tip);
        return b;
    }
}
