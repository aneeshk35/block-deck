using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GlassWidgets.Features.Desk;
using Microsoft.Win32;

namespace GlassWidgets.Windows.Features.Desk;

/// <summary>
/// Whether the microphone or a camera is on, and who uses it: from the record behind the privacy icons in the taskbar.
/// Windows says when it changes, so nothing is polled. Can run a command of the person's own when that changes.
/// </summary>
internal sealed class OnAirStore : WidgetStore
{
    private const string Consent = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";

    public SensorUse? Mic { get; private set; }
    public SensorUse? Camera { get; private set; }
    /// <summary>Who used them before.</summary>
    public IReadOnlyList<SensorPast> Past { get; private set; } = [];
    public bool Loaded { get; private set; }
    /// <summary>Windows keeps no record here, so "off" would be a guess.</summary>
    public bool Unknown { get; private set; }
    public bool Live => Mic != null || Camera != null;

    public string StartCommand { get; private set; } = "";
    public string EndCommand { get; private set; } = "";
    /// <summary>What went wrong with the last command.</summary>
    public string? CommandProblem { get; private set; }

    private RegistryWatch? _watch;
    private readonly AirSwitch _switch;
    private System.Windows.Threading.DispatcherTimer? _settle;

    public OnAirStore(bool sample) : base(sample, "onAir")
    {
        _switch = new AirSwitch(Load("announced", false));
        StartCommand = Load("startCommand", "");
        EndCommand = Load("endCommand", "");
        if (!sample) return;
        var now = DateTime.UtcNow;
        (Mic, Camera, Loaded) = (new("Zoom", now.AddMinutes(-12.4)), new("Zoom", now.AddMinutes(-11.2)), true);
        Past = [new("Teams", true, true, now.AddHours(-3), TimeSpan.FromMinutes(42)), new("Chrome", true, false, now.AddHours(-7), TimeSpan.FromMinutes(6)), new("Discord", true, false, now.AddDays(-1), TimeSpan.FromMinutes(95)), new("Camera app", false, true, now.AddDays(-2), TimeSpan.FromMinutes(2)), new("Sound Recorder", true, false, now.AddDays(-5), TimeSpan.FromMinutes(11))];
    }

    /// <summary>In case a program ends without Windows noting it.</summary>
    public override TimeSpan Interval => TimeSpan.FromSeconds(60);
    /// <summary>A call covers the desktop, and that's when this matters.</summary>
    public override bool RunsWhenCovered => true;

    protected override void ActiveChanged(bool active)
    {
        _watch?.Dispose();
        _watch = active && !AppPaths.IsTemporary ? RegistryWatch.Of(Consent, RefreshNow) : null;
        if (active) { RefreshNow(); return; }
        _settle?.Stop();
        // The widget was removed during a call: nothing would turn the light off later.
        if (!_switch.Stop()) return;
        Save("announced", false);
        Run(EndCommand);
    }

    // ---- Looking

    public override Task Refresh()
    {
        var known = Read("microphone", out var mic, out var mics);
        known &= Read("webcam", out var camera, out var cameras);
        var past = OnAir.Past(mics, cameras, DateTime.UtcNow, 5, r => OnAir.NameOf(r, TitleOf(r)));
        Publish(() =>
        {
            (Mic, Camera, Past, Unknown, Loaded) = (mic, camera, past, !known, true);
            if (known && Active) Announce();
        });
        return Task.CompletedTask;
    }

    private static bool Read(string sensor, out SensorUse? use, out List<SensorRecord> all)
    {
        use = null;
        var records = all = [];
        try
        {
            using var root = Registry.CurrentUser.OpenSubKey($@"{Consent}\{sensor}");
            if (root == null) return false;
            Collect(root, true);
            using var programs = root.OpenSubKey("NonPackaged");
            if (programs != null) Collect(programs, false);
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return false; }
        var now = DateTime.UtcNow;
        use = OnAir.InUse(records, now - TimeSpan.FromMilliseconds(Environment.TickCount64), now, Running, r => OnAir.NameOf(r, TitleOf(r)));
        return true;

        void Collect(RegistryKey key, bool packaged)
        {
            foreach (var name in key.GetSubKeyNames())
            {
                if (packaged && name == "NonPackaged") continue;
                using var app = key.OpenSubKey(name);
                if (app?.GetValue("LastUsedTimeStart") is long start && app.GetValue("LastUsedTimeStop") is long stop) records.Add(new(name, packaged, start, stop));
            }
        }
    }

    /// <summary>Only for programs, whose file name is known. Store apps count as running while their record says so.</summary>
    private static bool Running(SensorRecord r)
    {
        if (r.Packaged) return true;
        var all = Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(OnAir.PathOf(r.App)));
        foreach (var p in all) p.Dispose();
        return all.Length > 0;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string?> Titles = new();

    /// <summary>What a program calls itself. Looked up once each.</summary>
    private static string? TitleOf(SensorRecord r) => Titles.GetOrAdd(r.App, _ =>
    {
        try
        {
            if (!r.Packaged) return FileVersionInfo.GetVersionInfo(OnAir.PathOf(r.App)).FileDescription;
            return new global::Windows.Management.Deployment.PackageManager().FindPackagesForUser("", r.App).FirstOrDefault()?.DisplayName;
        }
        catch (Exception) { return null; }      // the name is only a nicety; the file's own name is used instead
    });

    // ---- Commands. UI thread.

    public void SetCommand(string text, bool start)
    {
        if (start) StartCommand = text; else EndCommand = text;
        Save(start ? "startCommand" : "endCommand", text);
    }

    /// <summary>Runs a command once the mic or camera has settled: apps switch them on and off a few times as a call begins.</summary>
    private void Announce()
    {
        var now = DateTime.UtcNow;
        if (_switch.Step(Live, now) is { } live)
        {
            Save("announced", live);
            Run(live ? StartCommand : EndCommand);
        }
        _settle?.Stop();
        if (_switch.Due(now) is not { } wait) return;
        _settle = W.Later(Math.Max(0.1, wait.TotalSeconds), () => { if (Active) Announce(); });
    }

    public void Try(bool start) => Run(start ? StartCommand : EndCommand);

    /// <summary>The person's own words from the options, nothing else.</summary>
    private async void Run(string command)
    {
        if (IsSample || command.Trim().Length == 0) return;
        try
        {
            var r = await Task.Run(() => Shell.RunUserCommand(command));
            Publish(() => CommandProblem = r == null ? "PowerShell couldn't be started." : r.TimedOut ? "The last command took longer than 30 seconds, so it was stopped." : r.Ok ? null : $"The last command ended with an error ({r.Status}).");
        }
        catch (Exception e) { Log.Error("OnAir", e); }
    }

    // ---- Simple look

    public override Glance Glance(DateTime now)
    {
        if (!Loaded) return new("", "one moment", Art: new Art.Icon("mic"));
        if (Unknown) return new("", "can't tell", Art: new Art.Icon("question"));
        var live = Live;
        return new("", OnAir.Caption(Mic, Camera, now), Art: new Art.Drawing(() => OnAirView.Sign(live, 84)), Alert: live);
    }
}

internal sealed class OnAirView(OnAirStore store) : FeatureView<OnAirStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room)
    {
        if (Store.Loaded && Store.Unknown) return DeskPieces.Note(room, "onAir", "question", "Can't tell", "Windows keeps no record of the mic and camera here.", "Settings", () => OpenIn.Settings("privacy-microphone"));
        return room switch { Room.Small => Small(), Room.Medium => Medium(), _ => Large() };
    }

    private DockPanel Small()
    {
        var now = DateTime.UtcNow;
        var lines = !Store.Loaded ? W.Stack(0, Line("mic", "Checking…", null, false, false))
            : W.Stack(0, Line("mic", Store.Mic == null ? "Mic off" : Store.Mic.Name ?? "Microphone", OnAir.Elapsed(Store.Mic?.Since, now), Store.Mic != null, Store.Mic == null),
                Line("video", Store.Camera == null ? "Camera off" : Store.Camera.Name ?? "Camera", OnAir.Elapsed(Store.Camera?.Since, now), Store.Camera != null, Store.Camera == null));
        var body = new DockPanel();
        DockPanel.SetDock(lines, Dock.Bottom);
        body.Children.Add(lines);
        body.Children.Add(Sign(Store.Live, 122));
        return W.Frame(W.Header("onAir"), body, 4);
    }

    /// <summary>The sign, and beside it the mic and the camera with who uses them.</summary>
    private DockPanel Medium()
    {
        var sensors = W.Stack(14, Sensor("mic", "Microphone", Store.Mic, 34), Sensor("video", "Camera", Store.Camera, 34));
        sensors.VerticalAlignment = VerticalAlignment.Center;
        return W.Frame(W.Header("onAir"), W.Columns(20, Sign(Store.Live, 146), sensors), 6);
    }

    private DockPanel Large()
    {
        var now = DateTime.UtcNow;
        var all = new StackPanel();
        if (Store.Past.Count == 0)
        {
            // No list, so the sign gets its place.
            all.Children.Add(Sign(Store.Live, 236));
            var both = W.Columns(20, Sensor("mic", "Microphone", Store.Mic, 34), Sensor("video", "Camera", Store.Camera, 34));
            both.Margin = new Thickness(0, 32, 0, 24);
            all.Children.Add(both);
            var why = W.Wrapped("Lights up while a program uses your microphone or camera.", 12, Ui.Secondary, 2);
            why.TextAlignment = TextAlignment.Center;
            all.Children.Add(why);
            all.VerticalAlignment = VerticalAlignment.Center;
            return W.Frame(W.Header("onAir"), all);
        }
        var sign = Sign(Store.Live, 184);
        sign.Margin = new Thickness(0, 6, 0, 16);
        all.Children.Add(sign);
        all.Children.Add(W.Columns(20, Sensor("mic", "Microphone", Store.Mic, 34), Sensor("video", "Camera", Store.Camera, 34)));
        var rule = DeskPieces.Rule();
        rule.Margin = new Thickness(0, 14, 0, 11);
        all.Children.Add(rule);
        var label = Ui.Label("Earlier");
        label.Margin = new Thickness(0, 0, 0, 5);
        all.Children.Add(label);
        foreach (var p in Store.Past.Take(5))
        {
            var what = W.Line(5, p.Mic ? Icons.Make("mic", 10.5, Ui.Secondary) : null, p.Camera ? Icons.Make("video", 10.5, Ui.Secondary) : null);
            var ago = DateText.Short(p.Ended, now);
            var time = W.Number(ago == "now" ? "just now" : ago + " ago");
            (time.Width, time.TextAlignment) = (50, TextAlignment.Right);
            var row = W.Row(p.Name, p.Length.TotalMinutes < 1 ? "under a minute" : Format.Duration(Math.Round(p.Length.TotalMinutes) * 60).Replace(" 00s", ""), strong: false, trailing: [what, time]);
            row.Height = 24;
            row.ToolTip = $"{p.Name} used the {(p.Mic && p.Camera ? "microphone and camera" : p.Mic ? "microphone" : "camera")}";
            all.Children.Add(row);
        }
        return W.Frame(W.Header("onAir"), all);
    }

    private FrameworkElement Sensor(string icon, string name, SensorUse? use, double size)
    {
        var spot = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        spot.Children.Add(new System.Windows.Shapes.Ellipse { Fill = use != null ? Ui.Alert : Ui.Chip });
        spot.Children.Add(DeskPieces.Off(icon, size * 0.44, use != null ? Ui.Ink : Ui.Secondary, use == null && Store.Loaded));
        var time = OnAir.Elapsed(use?.Since, DateTime.UtcNow);
        var title = Ui.Text(use == null ? name : use.Name ?? name, 13, use != null ? Ui.Primary : Ui.Secondary, FontWeights.SemiBold);
        title.ToolTip = title.Text;
        var words = W.Stack(0, title, W.Quiet(!Store.Loaded ? "Checking…" : use == null ? "Off" : time ?? "On"));
        words.VerticalAlignment = VerticalAlignment.Center;
        var row = new DockPanel();
        row.Children.Add(spot);
        row.Children.Add(words);
        AutomationProperties.SetName(row, $"{name}, {(use == null ? "off" : $"{use.Name} {time}")}");
        return row;
    }

    private static DockPanel Line(string icon, string text, string? time, bool on, bool off)
    {
        var color = on ? Ui.Primary : Ui.Secondary;
        var words = Ui.Text(text, 12, color, on ? FontWeights.SemiBold : FontWeights.Normal);
        words.VerticalAlignment = VerticalAlignment.Center;
        words.ToolTip = text;
        var mark = DeskPieces.Off(icon, 11, color, off);
        mark.Width = 15;
        mark.Margin = new Thickness(0, 0, 5, 0);
        var left = new DockPanel();
        left.Children.Add(mark);
        left.Children.Add(words);
        var row = W.Split(left, time == null ? null : W.Number(time));
        row.Height = 19;
        return row;
    }

    /// <summary>The sign over a studio door. Lit while someone could hear or see you.</summary>
    public static FrameworkElement Sign(bool live, double width)
    {
        var height = width * 0.4;
        var radius = new CornerRadius(height * 0.24);
        var g = new Grid { Width = width, Height = height, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var glow = ((SolidColorBrush)Ui.Alert).Color;
        g.Children.Add(new Border
        {
            CornerRadius = radius, Background = live ? Ui.Alert : Ui.White(0.05), BorderBrush = live ? null : Ui.White(0.2), BorderThickness = new Thickness(live ? 0 : 1),
            Effect = live ? new DropShadowEffect { Color = glow, BlurRadius = width * 0.2, ShadowDepth = 0, Opacity = 0.6 } : null,
        });
        g.Children.Add(new Border { CornerRadius = new CornerRadius(height * 0.17), Margin = new Thickness(height * 0.09), BorderThickness = new Thickness(1), BorderBrush = live ? new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)) : Ui.White(0.08) });
        var words = Ui.Text("ON AIR", height * 0.44, live ? new SolidColorBrush(Color.FromArgb(210, 0, 0, 0)) : Ui.White(0.2), FontWeights.Bold, Ui.Display);
        words.HorizontalAlignment = HorizontalAlignment.Center;
        words.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(words);
        AutomationProperties.SetName(g, live ? "On air" : "Off air");
        return g;
    }

    public static UIElement Options(OnAirStore store)
    {
        UIElement Command(string title, bool start)
        {
            var field = O.Field("Nothing", start ? store.StartCommand : store.EndCommand, t => store.SetCommand(t, start));
            return W.Stack(6, Ui.Text(title, 13), W.Split(field, O.Button("Try it", () => store.Try(start))));
        }
        return O.Stack(
            Command("When you go live, run", true),
            Command("When you're done, run", false),
            store.CommandProblem is { } p ? O.Text(p, 11.5, Ui.Alert) : null,
            O.Note("These are PowerShell commands of your own, for a desk light or a status. They run a few seconds after your mic or camera turns on or off."),
            O.Note("This widget only sees that a mic or camera is on, never what it picks up."));
    }
}
