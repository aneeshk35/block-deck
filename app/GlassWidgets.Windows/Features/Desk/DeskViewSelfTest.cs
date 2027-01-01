using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.Desk;

namespace GlassWidgets.Windows.Features.Desk;

/// <summary>
/// The desk and system widgets in states the samples don't show (nothing there, one thing, far too much), in all three
/// shapes: nothing may fail or be cut off. With a folder in GLASSWIDGETS_PICTURES, the drawings are saved there.
/// </summary>
internal sealed class DeskViewSelfTest : SelfTest
{
    private const string Long = "An incredibly long name that somebody typed without ever stopping to think about it";

    public override Task Run()
    {
        var done = new TaskCompletionSource();
        var t = new Thread(() =>
        {
            try { Draw(); done.SetResult(); } catch (Exception e) { done.SetException(e); }
            finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return done.Task;
    }

    private void Draw()
    {
        var now = DateTime.UtcNow;
        // ---- Batteries
        DeviceBattery[] many = [new("Headphones", 0.08, "headphones"), new(Long, 1, "keyboard"), new("Mouse", 0.91, "mouse"), new("Phone", 0.5, "phone"), new("Speaker", 0.3, "speaker"), new("Pen", 0.2, "bluetooth")];
        void Battery(string name, PcBattery? pc, DeviceBattery[] devices, bool loaded = true, bool unread = false) =>
            All("batteries-" + name, new BatteriesStore(true), s => Set(s, ("Pc", pc), ("Devices", devices), ("Loaded", loaded), ("Unread", unread), ("Past", pc == null ? new List<BatteryMoment>() : s.Past)), s => new BatteriesView(s));
        Battery("loading", null, [], loaded: false);
        Battery("none", null, []);
        Battery("unread", null, [], unread: true);
        Battery("pc", new(1, true, true), []);
        Battery("pc-low", new(0.07, false, false, TimeSpan.FromMinutes(14)), []);
        Battery("pc-one", new(0.64, true, false), many[..1]);
        Battery("pc-two", new(0.64, true, false), many[..2]);
        Battery("one", null, many[1..2]);
        Battery("two", null, many[..2]);
        Battery("many", new(0.64, true, true), many);

        // ---- Music
        var song = new NowPlayingStore(true).Track!;
        foreach (var (name, track, loaded, unavailable) in new (string, MediaTrack?, bool, bool)[]
            { ("none", null, true, false), ("loading", null, false, false), ("unavailable", null, true, true), ("long", song with { Title = Long, Artist = Long, AppId = "" }, true, false), ("radio", song with { Artist = "", Album = "", Duration = 0, Playing = false, CanNext = false }, true, false) })
        {
            void Music(NowPlayingStore s) => Set(s, ("Track", track), ("Loaded", loaded), ("Unavailable", unavailable), ("Artwork", null));
            All("nowPlaying-" + name, new NowPlayingStore(true), Music, s => new NowPlayingView(s));
            All("vinyl-" + name, new NowPlayingStore(true), Music, s => new VinylView(s), bare: true);
        }

        // ---- Sound
        AudioSide Side(int devices, double? volume, bool? muted) => new([.. Enumerable.Range(1, devices).Select(i => new AudioDevice($"{i}", i == 2 ? Long : $"Device {i}", $"Device {i}", i % 2 == 0 ? "headphones" : "speaker"))], devices > 0 ? $"{devices}" : null, volume, muted);
        foreach (var (name, speaker, mic, loaded, failed, problem) in new (string, AudioSide, AudioSide, bool, bool, string?)[]
        {
            ("failed", AudioSide.None, AudioSide.None, true, true, null), ("loading", AudioSide.None, AudioSide.None, false, false, null), ("none", AudioSide.None, AudioSide.None, true, false, null),
            ("many", Side(9, 1, false), Side(7, null, null), true, false, null), ("muted", Side(1, 0.4, true), Side(2, null, true), true, false, "Couldn't switch to Device 1"),
        })
            All("audioSwitcher-" + name, new AudioSwitcherStore(true), s => Set(s, ("Speaker", speaker), ("Mic", mic), ("Loaded", loaded), ("Failed", failed), ("Problem", problem)), s => new AudioSwitcherView(s));

        // ---- Copies
        void Clip(string name, int keep, params (string, object?)[] state) => All("clipHistory-" + name, new ClipHistoryStore(true), s =>
        {
            var list = (ClipList)typeof(ClipHistoryStore).GetField("_list", Private)!.GetValue(s)!;
            foreach (var i in list.Items.Skip(keep).ToList()) list.Remove(i.Id);
            if (name == "long") list.Add(new(ClipKind.Text, string.Join(" ", Enumerable.Repeat(Long, 4)), now));
            Set(s, state);
        }, s => { var v = new ClipHistoryView(s); if (name.StartsWith("search", StringComparison.Ordinal)) typeof(ClipHistoryView).GetField("_searching", Private)!.SetValue(v, true); return v; });
        Clip("off", 99, ("Started", false));
        Clip("deaf", 99, ("Deaf", true));
        Clip("empty", 0);
        Clip("paused", 0, ("Paused", true));
        Clip("one", 1);
        Clip("few", 4, ("Problem", "Couldn't copy it. Try again."));
        Clip("long", 5);
        Clip("search", 99);

        // ---- Screenshots
        void Shots(string name, ShotsState state, int count, string? problem = null) => All("screenshots-" + name, new ScreenshotsStore(true), s => Set(s, ("State", state), ("Shots", s.Shots.Take(count).ToList()), ("Problem", problem)), s => new ScreenshotsView(s));
        foreach (var state in new[] { ShotsState.Off, ShotsState.Loading, ShotsState.Missing, ShotsState.Denied }) Shots(state.ToString().ToLowerInvariant(), state, 0);
        Shots("none", ShotsState.Ready, 0);
        Shots("one", ShotsState.Ready, 1);
        Shots("three", ShotsState.Ready, 3, "That file changed, so it was left alone");

        // ---- On air
        foreach (var (name, mic, camera, loaded, unknown) in new (string, SensorUse?, SensorUse?, bool, bool)[]
            { ("off", null, null, true, false), ("loading", null, null, false, false), ("unknown", null, null, true, true), ("mic", new(Long, now.AddHours(-30)), null, true, false) })
            All("onAir-" + name, new OnAirStore(true), s => Set(s, ("Mic", mic), ("Camera", camera), ("Loaded", loaded), ("Unknown", unknown), ("Past", name == "mic" ? s.Past : [])), s => new OnAirView(s));

        // ---- The PC
        All("vitals-waiting", new SystemStore(true, "vitals"), s => { Set(s, ("MemoryTotal", 0.0), ("Disks", new List<DiskSpace>()), ("Apps", new List<HeavyApp>()), ("Cpu", 0.0)); s.CpuPast.Clear(); s.MemoryPast.Clear(); }, s => new VitalsView(s));
        All("vitals-full", new SystemStore(true, "vitals"), s => Set(s, ("Cpu", 1.0), ("MemoryUsed", s.MemoryTotal), ("Disks", new List<DiskSpace> { new("C:", 1e9, 9e11) }), ("Apps", new List<HeavyApp> { new(Long, 2e10), new("B", 5e6) })), s => new VitalsView(s));
        All("network-waiting", new SystemStore(true, "network"), s => { Set(s, ("MemoryTotal", 0.0), ("Link", null), ("Down", 0.0), ("Up", 0.0)); s.History.Clear(); s.UpPast.Clear(); }, s => new NetworkView(s));
        All("network-fast", new SystemStore(true, "network"), s => Set(s, ("Down", 2.9e8), ("Up", 1.24e8), ("Link", new NetLink(Long, false, 1e10, 9.9e14, 9.9e14))), s => new NetworkView(s));
    }

    private const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;

    /// <summary>Only the store itself may change what it holds, so this goes around it.</summary>
    private static void Set(WidgetStore store, params (string Name, object? Value)[] state)
    {
        foreach (var (name, value) in state) store.GetType().GetProperty(name)!.GetSetMethod(true)!.Invoke(store, [value]);
    }

    private void All<TStore>(string name, TStore store, Action<TStore> state, Func<TStore, FeatureView> make, bool bare = false) where TStore : WidgetStore
    {
        state(store);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Background = Offscreen.Backdrop };
        var views = new List<(FeatureView View, Room Room)>();
        foreach (var size in WidgetSizes.All)
        {
            var glass = new GlassPanel(size.Span.X, size.Span.Y, false, AppSettings.DefaultTint, bare: bare);
            var view = make(store);
            view.Room = size.Room;
            glass.Show(view);
            view.Rebuild();
            row.Children.Add(glass);
            views.Add((view, size.Room));
        }
        // Twice, for content that's made once it knows its size.
        for (var i = 0; i < 2; i++) { row.Measure(new Size(2000, 2000)); row.Arrange(new Rect(row.DesiredSize)); row.UpdateLayout(); }
        foreach (var (view, room) in views)
        {
            Check(view.Broken == null, $"{name}, {room}: {view.Broken?.Message}");
            var glass = new Rect(0, 0, view.ActualWidth, view.ActualHeight);
            glass.Inflate(3, 3);
            foreach (var t in Texts(view))
            {
                var at = t.TransformToAncestor(view).TransformBounds(new Rect(t.RenderSize));
                Check(glass.Contains(at), $"{name}, {room}: \"{t.Text}\" is outside ({at})");
                // Parents cut off what they have no room for, and that doesn't show in where the words are.
                for (var (e, inside) = (VisualTreeHelper.GetParent(t) as FrameworkElement, t as FrameworkElement); e != null && e != view; e = VisualTreeHelper.GetParent(e) as FrameworkElement)
                    if (VisualTreeHelper.GetClip(e) is { } clip && inside != null) Check(Covers(clip.Bounds, t.TransformToAncestor(e).TransformBounds(new Rect(t.RenderSize))), $"{name}, {room}: \"{t.Text}\" is cut off");
            }
        }
        if (Environment.GetEnvironmentVariable("GLASSWIDGETS_PICTURES") is { Length: > 0 } dir) Offscreen.Save(row, Path.Combine(Directory.CreateDirectory(dir).FullName, name + ".png"), 1);

        static bool Covers(Rect clip, Rect words) { clip.Inflate(2, 3); return clip.Contains(words); }
    }

    private static IEnumerable<TextBlock> Texts(DependencyObject d)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        {
            var c = VisualTreeHelper.GetChild(d, i);
            if (c is TextBlock { ActualHeight: > 0, Text.Length: > 0 } t) yield return t;
            foreach (var x in Texts(c)) yield return x;
        }
    }
}
