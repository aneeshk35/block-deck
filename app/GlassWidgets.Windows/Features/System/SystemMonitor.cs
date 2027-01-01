using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using GlassLink;
using GlassWidgets.Features.LocalCode;
using GlassWidgets.Features.Upkeep;
using GlassWidgets.Windows.Features.Desk;

namespace GlassWidgets.Windows;

internal sealed class SystemGroup : IFeatureGroup
{
    public IEnumerable<Feature> Features { get; } =
    [
        Feature.Of("vitals", s => new SystemStore(s, "vitals"), s => new VitalsView(s)),
        Feature.Of("network", s => new SystemStore(s, "network"), s => new NetworkView(s)),
    ];
}

/// <summary>A disk in this PC. Name is "C:".</summary>
internal sealed record DiskSpace(string Name, double Free, double Total) { public double Used => Total > 0 ? 1 - Free / Total : 0; }

/// <summary>A program and the memory all its processes use together, in bytes.</summary>
internal sealed record HeavyApp(string Name, double Memory);

/// <summary>What the PC is connected with. Received and Sent are bytes since it was switched on.</summary>
internal sealed record NetLink(string Name, bool Wireless, double Speed, double Received, double Sent);

/// <summary>CPU, memory, disk and network speed, read every 2 seconds. The last two minutes are kept, only in memory.</summary>
internal class SystemStore : WidgetStore
{
    /// <summary>How many readings are kept.</summary>
    public const int Kept = 60;
    private const double Gb = 1073741824;

    private readonly WindowsStatus _reader = new();
    public double Cpu { get; private set; }
    public double MemoryUsed { get; private set; }
    public double MemoryTotal { get; private set; }
    public double Memory => MemoryTotal > 0 ? MemoryUsed / MemoryTotal : 0;
    public double Down { get; private set; }
    public double Up { get; private set; }
    /// <summary>The one Windows is on comes first.</summary>
    public IReadOnlyList<DiskSpace> Disks { get; private set; } = [];
    public IReadOnlyList<HeavyApp> Apps { get; private set; } = [];
    public NetLink? Link { get; private set; }
    /// <summary>Since Windows started.</summary>
    public TimeSpan Uptime { get; private set; }

    public List<double> CpuPast { get; } = [];
    public List<double> MemoryPast { get; } = [];
    public List<double> History { get; } = [];
    public List<double> UpPast { get; } = [];

    public SystemStore(bool sample, string kind) : base(sample, kind)
    {
        if (!sample) return;
        (Cpu, MemoryUsed, MemoryTotal, Down, Up, Uptime) = (0.34, 11.2 * Gb, 16 * Gb, 5.9e6, 4.1e5, new TimeSpan(2, 7, 41, 0));
        Disks = [new("C:", 198 * Gb, 476 * Gb), new("D:", 1240 * Gb, 1863 * Gb)];
        Apps = [new("Chrome", 2.4 * Gb), new("Visual Studio Code", 1.3 * Gb), new("Spotify", 0.42 * Gb), new("Slack", 0.38 * Gb)];
        Link = new("Wi-Fi", true, 866e6, 18.4 * Gb, 2.1 * Gb);
        for (var i = 0; i < Kept; i++)
        {
            double Wave(double slow, double quick) => Math.Sin(i * slow) * 0.5 + Math.Sin(i * quick + 1) * 0.3 + Math.Sin(i * 2.9) * 0.2;
            CpuPast.Add(0.33 + 0.2 * Wave(0.19, 0.83));
            MemoryPast.Add(0.66 + 0.04 * i / Kept + 0.03 * Wave(0.1, 0.4));
            History.Add((4.6 + 3.4 * Wave(0.23, 0.71)) * 1e6);
            UpPast.Add((3.6 + 2.6 * Wave(0.31, 0.57)) * 1e5);
        }
        (CpuPast[^1], MemoryPast[^1], History[^1], UpPast[^1]) = (Cpu, Memory, Down, Up);
    }

    public override TimeSpan Interval => TimeSpan.FromSeconds(2);
    public override TimeSpan GlanceInterval => TimeSpan.FromSeconds(60);

    private DateTime _read = DateTime.MinValue, _looked = DateTime.MinValue;
    /// <summary>Nothing has been read yet.</summary>
    public bool Waiting => MemoryTotal <= 0;

    /// <summary>For a store that shows more than this. Reads it off the UI thread and returns what puts it in place.</summary>
    protected virtual Action? More() => null;

    public override async Task Refresh()
    {
        // Speeds are measured between two readings. With none, or one from before the widget was covered, take one now.
        var fresh = DateTime.UtcNow - _read > Interval * 3;
        if (fresh) { _reader.Sample(); await Task.Delay(500); }
        var s = _reader.Sample();
        _read = DateTime.UtcNow;
        var more = More();
        Publish(() =>
        {
            more?.Invoke();
            // Bars stand side by side, so readings from before a pause would look like they just happened.
            if (fresh) foreach (var past in new[] { CpuPast, MemoryPast, History, UpPast }) past.Clear();
            (Cpu, MemoryUsed, MemoryTotal, Down, Up, Uptime) = (s.Cpu, s.MemUsed, s.MemTotal, s.Down, s.Up, TimeSpan.FromMilliseconds(Environment.TickCount64));
            Keep(CpuPast, Cpu); Keep(MemoryPast, Memory); Keep(History, Down); Keep(UpPast, Up);
        });
        // These change slowly and take longer to ask for.
        if (_read - _looked < TimeSpan.FromSeconds(12) && _read >= _looked) return;
        _looked = _read;
        if (Kinds[0] == "vitals") { var (disks, apps) = (ReadDisks(), ReadApps()); Publish(() => (Disks, Apps) = (disks, apps)); }
        else { var link = ReadLink(); Publish(() => Link = link); }
    }

    private static void Keep(List<double> past, double value)
    {
        past.Add(value);
        if (past.Count > Kept) past.RemoveAt(0);
    }

    private static List<DiskSpace> ReadDisks()
    {
        var disks = new List<DiskSpace>();
        var windows = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
        foreach (var d in DriveInfo.GetDrives())
        {
            // Only disks inside the PC: a network drive that's gone can take a minute to say so.
            try { if (d.DriveType == DriveType.Fixed && d.IsReady && d.TotalSize > 0) disks.Add(new(d.Name.TrimEnd('\\'), d.AvailableFreeSpace, d.TotalSize)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return [.. disks.OrderByDescending(d => windows.StartsWith(d.Name, StringComparison.OrdinalIgnoreCase)).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The person's own programs, each with all its processes together.</summary>
    private static List<HeavyApp> ReadApps() =>
    [
        .. Pc.Now.Processes().Where(p => p.Mine && p.Path.Length > 0).GroupBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Path: g.Key, g.First().Name, Memory: g.Sum(p => (double)p.Memory))).OrderByDescending(a => a.Memory).Take(4)
            .Select(a => new HeavyApp(Pc.Now.AppName(a.Path) ?? a.Name, a.Memory)),
    ];

    private static NetLink? ReadLink()
    {
        try
        {
            // The one that leads out of the house; what goes through a VPN also goes through it.
            var card = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) && !ConnectionProbe.IsTunnel((int)n.NetworkInterfaceType, n.Description + " " + n.Name))
                .FirstOrDefault(n => n.GetIPProperties().GatewayAddresses.Count > 0);
            if (card == null) return null;
            var wireless = card.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
            var all = card.GetIPStatistics();
            return new(wireless ? "Wi-Fi" : card.NetworkInterfaceType.ToString().Contains("Ethernet", StringComparison.Ordinal) ? "Ethernet" : card.Name, wireless, card.Speed, all.BytesReceived, all.BytesSent);
        }
        catch (Exception e) when (e is NetworkInformationException or PlatformNotSupportedException) { return null; }
    }

    public override Glance Glance(DateTime now)
    {
        if (Waiting) return new("–", "checking");
        if (Kinds[0] == "vitals") return new($"{Math.Round(Cpu * 100)}", "cpu", "%", new Art.Ring(Cpu), Cpu > 0.9);
        var (value, unit) = Format.Bits(Down);
        return new(value, $"{unit} down", Art: new Art.Line([.. History]));
    }
}

internal sealed class VitalsView(SystemStore store) : FeatureView<SystemStore>(store)
{
    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room) => room switch { Room.Small => Small(), Room.Medium => Medium(), _ => Large() };

    private string Percent(double v) => Store.Waiting ? "–" : Format.Percent(v)[..^1];
    private string Sign => Store.Waiting ? "" : "%";
    private static string Gigabytes(double bytes) => Format.Size(bytes);

    /// <summary>How busy the processor is; the other two as a line of small print.</summary>
    private DockPanel Small()
    {
        var body = new DockPanel();
        var number = DeskPieces.Big(Percent(Store.Cpu), Sign, 42, Store.Cpu > 0.9 ? Ui.Alert : null);
        number.Margin = new Thickness(-1, 0, 0, 0);
        DockPanel.SetDock(number, Dock.Top);
        body.Children.Add(number);
        var rest = W.Split(Pair("RAM", Store.Memory, Store.Memory > 0.92), Pair("Disk", Store.Disks.Count > 0 ? Store.Disks[0].Used : null, Store.Disks.Count > 0 && Store.Disks[0].Used > 0.95));
        DockPanel.SetDock(rest, Dock.Bottom);
        body.Children.Add(rest);
        body.Children.Add(new HistoryBars { Values = Store.CpuPast, Full = 1, Places = 24, Margin = new Thickness(0, 6, 0, 8) });
        return W.Frame(W.HeaderNamed("CPU", "chip"), body, 6);
    }

    private StackPanel Pair(string name, double? value, bool alert) =>
        W.Line(4, W.Quiet(name), W.Number(value is { } v && !Store.Waiting ? Format.Percent(v) : "–", 10.5, alert ? Ui.Alert : Ui.Primary));

    private DockPanel Medium()
    {
        var disk = Store.Disks.FirstOrDefault();
        Grid Part(string name, double value, string detail, bool alert)
        {
            var inside = DeskPieces.Big(value < 0 ? "–" : Percent(value), value < 0 ? "" : Sign, 20, alert ? Ui.Alert : null);
            (inside.HorizontalAlignment, inside.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
            var ring = new Grid { Width = 68, Height = 68, Children = { W.Ring(Math.Max(0, value), 68, 6, alert ? Ui.Alert : null), inside } };
            var all = W.Stack(0, ring, W.Strong(name), W.Quiet(detail));
            ((FrameworkElement)all.Children[1]).Margin = new Thickness(0, 5, 0, 0);
            foreach (FrameworkElement e in all.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
            AutomationProperties.SetName(all, $"{name}, {(value < 0 ? "" : Format.Percent(value))}, {detail}");
            return new Grid { Children = { all } };
        }
        var header = W.HeaderNamed("System vitals", "chip", W.Quiet(Store.Waiting ? "" : "Up " + Since(Store.Uptime)));
        return W.Frame(header, W.Columns(10,
            Part("CPU", Store.Cpu, Store.CpuPast.Count > 2 ? $"Peak {Format.Percent(Store.CpuPast.Max())}" : "Now", Store.Cpu > 0.9),
            Part("Memory", Store.Memory, Store.Waiting ? "–" : $"{Gigabytes(Store.MemoryUsed)} used", Store.Memory > 0.92),
            Part("Disk", disk?.Used ?? -1, disk == null ? "–" : $"{Gigabytes(disk.Free)} free", disk?.Used > 0.95)), 10);
    }

    private DockPanel Large()
    {
        DockPanel Part(string name, double value, string detail, List<double> past, bool alert)
        {
            var top = W.Split(Ui.Label(name), W.Quiet(past.Count > 2 ? "peak " + Format.Percent(past.Max()) : ""));
            var number = DeskPieces.Big(Percent(value), Sign, 34, alert ? Ui.Alert : null);
            number.Margin = new Thickness(-1, 0, 0, 0);
            return W.Frame(W.Stack(3, top, number, W.Quiet(detail)), new HistoryBars { Values = past, Full = 1, Places = 30 });
        }
        var header = W.HeaderNamed("System vitals", "chip", W.Quiet(Store.Waiting ? "" : "Up " + Since(Store.Uptime)));
        // The charts take what the rest leaves: PCs have one disk or more.
        var rest = new StackPanel();
        void Add(FrameworkElement e, double gap) { e.Margin = new Thickness(0, gap, 0, 0); rest.Children.Add(e); }
        var charts = W.Columns(20, Part("CPU", Store.Cpu, $"{Environment.ProcessorCount} threads", Store.CpuPast, Store.Cpu > 0.9),
            Part("Memory", Store.Memory, Store.Waiting ? "–" : $"{Gigabytes(Store.MemoryUsed)} of {Gigabytes(Store.MemoryTotal)}", Store.MemoryPast, Store.Memory > 0.92));
        var disks = Store.Disks.Take(2).ToList();
        if (disks.Count > 0) Add(W.Columns(20, [.. disks.Select(Disk)]), 16);
        if (Store.Apps.Count > 0)
        {
            Add(Ui.Label("Using the most memory"), 16);
            foreach (var a in Store.Apps.Take(3))
            {
                var bar = W.MeterBar(a.Memory / Math.Max(1, Store.Apps[0].Memory), 4);
                bar.Width = 84;
                var size = W.Number(Gigabytes(a.Memory), 11, Ui.Primary);
                (size.Width, size.TextAlignment) = (52, TextAlignment.Right);
                var name = W.Body(a.Name);
                name.VerticalAlignment = VerticalAlignment.Center;
                var row = W.Split(name, bar, size);
                row.Height = 21;
                Add(row, a == Store.Apps[0] ? 5 : 0);
            }
        }
        var body = new DockPanel();
        DockPanel.SetDock(rest, Dock.Bottom);
        body.Children.Add(rest);
        body.Children.Add(charts);
        return W.Frame(header, body, 14);

        static FrameworkElement Disk(DiskSpace d)
        {
            var full = d.Used > 0.95;
            return W.Stack(6, W.Split(Ui.Label("Disk " + d.Name), W.Quiet(Gigabytes(d.Free) + " free")), W.MeterBar(d.Used, 5, full ? Ui.Alert : null));
        }
    }

    /// <summary>"2d 7h", "7h 41m", "12m".</summary>
    private static string Since(TimeSpan t) => t.TotalDays >= 1 ? $"{(int)t.TotalDays}d {t.Hours}h" : t.TotalHours >= 1 ? $"{t.Hours}h {t.Minutes}m" : $"{t.Minutes}m";
}

internal sealed class NetworkView(SystemStore store) : FeatureView<SystemStore>(store)
{
    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room) => room switch { Room.Small => Small(), Room.Medium => Medium(), _ => Large() };

    private StackPanel Speed(string icon, double bytes, double size)
    {
        var (value, unit) = Store.Waiting ? ("–", "") : Format.Bits(bytes);
        var number = W.Line(size > 16 ? 6 : 5, Icons.Make(icon, Math.Max(10, size * 0.4), Ui.Secondary), DeskPieces.Big(value, unit, size));
        AutomationProperties.SetName(number, $"{(icon == "down" ? "Download" : "Upload")} {value} {unit}");
        return number;
    }

    private FrameworkElement Header(bool link)
    {
        if (!link || Store.Link is not { } l) return W.Header("network");
        var name = W.Quiet(l.Name);
        name.MaxWidth = 150;
        return W.Header("network", W.Line(5, Icons.Make(l.Wireless ? "wifi" : "ethernet", 10, Ui.Secondary), name));
    }

    private DockPanel Small()
    {
        var body = new DockPanel();
        var words = W.Stack(1, Speed("down", Store.Down, 26), Speed("up", Store.Up, 13));
        DockPanel.SetDock(words, Dock.Top);
        body.Children.Add(words);
        body.Children.Add(new HistoryBars { Values = Store.History, Places = 24, Margin = new Thickness(0, 10, 0, 0) });
        return W.Frame(Header(false), body);
    }

    private DockPanel Medium()
    {
        var left = W.Stack(0, Ui.Label("Download"), Speed("down", Store.Down, 25), Ui.Label("Upload"), Speed("up", Store.Up, 17));
        ((FrameworkElement)left.Children[2]).Margin = new Thickness(0, 10, 0, 0);
        left.VerticalAlignment = VerticalAlignment.Center;
        var body = W.Columns(16, left, Mirror(40));
        return W.Frame(Header(true), body, 10);
    }

    /// <summary>Downloads stand up, uploads hang down, each against its own highest reading.</summary>
    private Grid Mirror(int places)
    {
        var g = new Grid();
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3) });
        g.RowDefinitions.Add(new RowDefinition());
        var down = new HistoryBars { Values = Store.History, Places = places };
        var up = new HistoryBars { Values = Store.UpPast, Places = places, Down = true, Opacity = 0.6 };
        Grid.SetRow(up, 2);
        g.Children.Add(down);
        g.Children.Add(up);
        return g;
    }

    private DockPanel Large()
    {
        var speeds = W.Columns(20, W.Stack(1, Ui.Label("Download"), Speed("down", Store.Down, 32)), W.Stack(1, Ui.Label("Upload"), Speed("up", Store.Up, 32)));
        static UIElement Fact(string name, string value) => W.Stack(1, W.Quiet(name), Ui.Text(value, 14, null, FontWeights.SemiBold, Ui.Display));
        static string Rate(double bytes) { var (value, unit) = Format.Bits(bytes); return $"{value} {unit}"; }
        static string Peak(List<double> past) => past.Count > 0 ? Rate(past.Max()) : "–";
        var facts = W.Stack(12, W.Columns(20, Fact("Fastest, last 2 min", Peak(Store.History)), Fact("Fastest, last 2 min", Peak(Store.UpPast))));
        if (Store.Link is { } l)
            facts.Children.Add(new Border { Margin = new Thickness(0, 12, 0, 0), Child = W.Columns(20, Fact("Received since start", Format.Size(l.Received)), Fact("Sent since start", Format.Size(l.Sent))) });
        var body = new DockPanel();
        DockPanel.SetDock(speeds, Dock.Top);
        DockPanel.SetDock(facts, Dock.Bottom);
        body.Children.Add(speeds);
        body.Children.Add(facts);
        var chart = Mirror(SystemStore.Kept);
        chart.Margin = new Thickness(0, 14, 0, 16);
        body.Children.Add(chart);
        return W.Frame(Header(true), body, 14);
    }
}
