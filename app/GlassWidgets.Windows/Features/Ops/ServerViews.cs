using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GlassWidgets.Features.Ops;

namespace GlassWidgets.Windows.Features.Ops;

internal sealed class CloudContextView(CloudContextStore store) : FeatureView<CloudContextStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    protected override UIElement Build() => Build(Room.Small)!;

    /// <summary>Small: the account that matters most, and the others in brief. Medium: one part for each tool. Large: each with its full name, sign-in and profiles.</summary>
    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        var header = W.Header("cloudContext");
        if (Store.Unreadable) return W.Frame(header, CodeRooms.State(room, "warning", "Can't read the settings", room == Room.Small ? "It will try again" : "The cloud tools' files couldn't be read. It will try again by itself."));
        if (Store.Info is not { } info) return W.Frame(header, CodeRooms.Waiting(room, "Looking"));
        if (info.Empty) return W.Frame(header, CodeRooms.State(room, "cloud", "No cloud tools yet", room == Room.Small ? "AWS, Google, Azure or Kubernetes" : "Accounts of AWS, Google Cloud, Azure and Kubernetes show up here once you set one up on this PC."));
        var lines = info.Lines(now);
        if (room == Room.Small)
        {
            var top = Main(lines, 19);
            top.VerticalAlignment = VerticalAlignment.Top;
            top.Measure(new Size(132, 108));
            var rest = W.Stack(2, [.. lines.Where(l => l != MainOf(lines)).Take(top.DesiredSize.Height > 50 ? 2 : 3).Select(Brief)]);
            rest.VerticalAlignment = VerticalAlignment.Bottom;
            return W.Frame(header, new Grid { Children = { top, rest } });
        }
        if (room == Room.Medium)
        {
            var first = Main(lines, MainOf(lines).Name.Length > 12 ? 19 : 24);
            first.VerticalAlignment = VerticalAlignment.Bottom;
            var others = W.Stack(4, [.. lines.Where(l => l != MainOf(lines)).Take(3).Select(Full)]);
            others.VerticalAlignment = VerticalAlignment.Bottom;
            return W.Frame(header, others.Children.Count == 0 ? first : W.Columns(20, first, others));
        }
        var blocks = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        // Each takes its share of the height, up to a size that still looks like a list.
        var tall = Math.Min(99, (CodeRooms.LargeBody - 8) / lines.Count - 1);
        foreach (var line in lines)
        {
            if (blocks.Children.Count > 0) blocks.Children.Add(CodeRooms.Hairline());
            blocks.Children.Add(Block(line, info, tall));
        }
        return W.Frame(header, blocks, 4);
    }

    /// <summary>Production first, then a sign-in that ran out.</summary>
    private static CloudLine MainOf(List<CloudLine> lines) => lines.FirstOrDefault(l => l.Production) ?? lines.FirstOrDefault(l => l.DetailAlert) ?? lines.FirstOrDefault(l => l.IsSet) ?? lines[0];

    private static StackPanel Main(List<CloudLine> lines, double size)
    {
        var main = MainOf(lines);
        var name = W.Wrapped(main.Name, size, ColorOf(main), 2);
        (name.FontWeight, name.FontFamily, name.LineHeight) = (FontWeights.SemiBold, Ui.Display, Math.Round(size * 1.2));
        name.MaxHeight = name.LineHeight * 2;
        var detail = Ui.Text(main.Detail, 11.5, main.DetailAlert ? Ui.Alert : Ui.Secondary);
        var all = W.Stack(1, name, detail);
        all.ToolTip = main.Help;
        return all;
    }

    /// <summary>The AWS profiles, to choose which one is shown. Terminals aren't changed by it.</summary>
    private StackPanel Profiles(CloudAws aws)
    {
        var chips = new StackPanel { Orientation = Orientation.Horizontal };
        var room = 326.0;
        foreach (var p in aws.Profiles)
        {
            var chip = W.Chip(OpsText.Clip(p, 18), () => Store.SetAwsProfile(p), tip: $"Show the profile {p}");
            if (p != aws.Profile) { chip.Background = Brushes.Transparent; ((TextBlock)chip.Content).Foreground = Ui.Secondary; }
            chip.Measure(new Size(double.PositiveInfinity, 20));
            if ((room -= chip.DesiredSize.Width) < 0) break;
            chips.Children.Add(chip);
        }
        return chips;
    }

    private static Brush ColorOf(CloudLine line) => line.Production ? Ui.Alert : line.IsSet ? Ui.Primary : Ui.Secondary;

    private static UIElement Brief(CloudLine line)
    {
        var (tool, name) = (Ui.Text(line.Tool, 10.5, Ui.Secondary), Ui.Text(line.Name, 10.5, ColorOf(line), FontWeights.Medium));
        tool.Margin = new Thickness(0, 0, 6, 0);
        return new DockPanel { Background = Brushes.Transparent, ToolTip = line.Help, Children = { tool, name } };
    }

    /// <summary>One tool in the large widget.</summary>
    private FrameworkElement Block(CloudLine line, CloudInfo info, double height)
    {
        var tool = Ui.Text(line.Id switch { "kube" => "Kubernetes", "gcloud" => "Google Cloud", "azure" => "Azure", _ => "AWS" }, 11.5, Ui.Secondary, FontWeights.SemiBold);
        // "AWS, 5h left" is "AWS" and what there is to say about it.
        var comma = line.Detail.IndexOf(", ", StringComparison.Ordinal);
        var more = comma < 0 ? "" : line.Detail[(comma + 2)..];
        var said = line.Production ? "Production" : line.Id == "gcloud" && more.Length > 0 ? "Setup: " + more : more.EndsWith(" left", StringComparison.Ordinal) ? "Signed in, " + more : OpsText.FirstUpper(more);
        var side = Ui.Text(said, 11.5, line.Production || line.DetailAlert ? Ui.Alert : Ui.Secondary, line.Production ? FontWeights.SemiBold : null);
        var name = Ui.Text(line.Name, height < 80 ? 16 : 20, ColorOf(line), FontWeights.SemiBold, Ui.Display);
        FrameworkElement? under = line.Id == "aws" && info.Aws is { Profiles.Count: > 1 } aws ? Profiles(aws) : line.Full is { } full && full != line.Name ? Ui.Text(full, 11, Ui.Secondary) : null;
        var all = W.Stack(2, W.Split(tool, side), name, under);
        if (under != null) under.Margin = new Thickness(0, height < 80 ? 1 : 4, 0, 0);
        all.VerticalAlignment = VerticalAlignment.Center;
        return new Border { Height = height, Child = all, Background = Brushes.Transparent, ToolTip = line.Help };
    }

    private static TextBlock NameOf(CloudLine line)
    {
        var name = Ui.Text(line.Name, 13.5, ColorOf(line), FontWeights.SemiBold, Ui.Display);
        return name;
    }

    private static FrameworkElement Full(CloudLine line)
    {
        var detail = W.Quiet(line.Detail);
        if (line.DetailAlert) detail.Foreground = Ui.Alert;
        var all = W.Stack(0, NameOf(line), detail);
        all.ToolTip = line.Help;
        return all;
    }

    public static UIElement Options(CloudContextStore store)
    {
        UIElement? pick = null;
        if (store.Info?.Aws is { Profiles.Count: > 1 } aws)
        {
            var names = aws.Profiles.Contains(store.AwsProfile) ? aws.Profiles : [store.AwsProfile, .. aws.Profiles];
            pick = O.Pick("AWS profile", names.Select(n => (n, n == "default" && aws.FromVariable is { } v ? $"Same as a terminal ({v})" : n)), store.AwsProfile, store.SetAwsProfile);
        }
        return O.Stack(pick, O.Note("Shows what a new terminal window would use, with AWS_PROFILE, KUBECONFIG and CLOUDSDK_ACTIVE_CONFIG_NAME from Windows' environment variables. " +
            "A window or a PowerShell profile that sets them itself can differ, and widgets can't see that. Names that look like production are highlighted. Keys and tokens are never kept."));
    }
}

internal sealed class RemoteBoxView(RemoteBoxStore store) : FeatureView<RemoteBoxStore>(store)
{
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    protected override UIElement Build()
    {
        if (Store.Hosts.Count == 0)
            return W.Frame(W.Header("remoteBox"), W.Hint("See how busy your servers are: GPU, memory and disk, over your own SSH keys.", "Pick a server", () =>
            {
                if (FeatureRegistry.Find("remoteBox") is { } me) OptionsWindow.Show(me);
            }));
        return Store.Hosts.Count == 1 ? Detail(Store.Hosts[0]) : Store.Open is { } open && Store.Hosts.Contains(open) ? Detail(open) : List();
    }

    /// <summary>Small: how busy the busiest server is. Large: rings and every GPU for one server, or bars for each of several.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        var now = DateTime.UtcNow;
        if (Store.Hosts.Count == 0)
            return W.Frame(W.Header("remoteBox"), CodeRooms.State(room, "server", room == Room.Small ? "Watch a server" : "Pick a server", "See how busy your servers are: GPU, memory and disk, over your own SSH keys.", CodeRooms.Next("Pick a server", () => { if (FeatureRegistry.Find("remoteBox") is { } me) OptionsWindow.Show(me); })));
        if (room == Room.Large)
        {
            if (Store.Hosts.Count == 1) return LargeDetail(Store.Hosts[0], now);
            if (Store.Open is { } open && Store.Hosts.Contains(open)) return LargeDetail(open, now);
            return LargeList(now);
        }
        // Trouble first, then the one that's working hardest.
        var bad = Store.Hosts.FirstOrDefault(h => Store.BoxOf(h).Trouble is { } t && t != RemoteTrouble.AsksFirst);
        var host = bad ?? Store.Hosts.Where(h => Store.BoxOf(h).Reading != null).MaxBy(h => Busiest(Store.BoxOf(h).Reading!).Value ?? 0) ?? Store.Hosts[0];
        var (box, name) = (Store.BoxOf(host), RemoteSsh.ShortName(host));
        var header = W.HeaderNamed(name, Icons.Of("remoteBox"));
        if (box.Trouble is { } trouble && !box.Fresh(now))
            return W.Frame(header, CodeRooms.State(room, trouble == RemoteTrouble.AsksFirst ? "lock" : "warning", OpsText.FirstUpper(trouble.Short()), null, Repairs(host, box, trouble, true), trouble != RemoteTrouble.AsksFirst));
        if (box.Reading is not { } r) return W.Frame(header, CodeRooms.Waiting(room, "Connecting"));
        var (what, value) = Busiest(r);
        var ring = CodeRooms.Ring(value ?? 0, 96, value is { } v ? Format.Percent(v) : "–", what, what == "Disk" && r.Disk >= RemoteReading.FullDisk);
        (ring.HorizontalAlignment, ring.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Bottom);
        ring.ToolTip = string.Join("\n", new[] { r.LoadText, $"Memory {RemoteReading.Amount(r.MemoryUsed, r.MemoryTotal)}", $"Disk {RemoteReading.Amount(r.DiskUsed, r.DiskTotal)}" }.OfType<string>());
        return W.Frame(header, ring);
    }

    /// <summary>A full disk, or else what the server is for: its GPU, or its processor.</summary>
    private static (string What, double? Value) Busiest(RemoteReading r) => r.Disk >= RemoteReading.FullDisk ? ("Disk", r.Disk) : r.GpuLoad != null ? ("GPU", r.GpuLoad) : r.Load != null && r.Cores != null ? ("CPU", Math.Min(1, r.Load.Value / r.Cores.Value)) : ("Memory", r.Memory);

    private UIElement LargeDetail(string host, DateTime now)
    {
        var (box, name) = (Store.BoxOf(host), RemoteSsh.ShortName(host));
        var header = Named(name, Note(box, now));
        if (box.Reading is not { } r)
            return W.Frame(header, box.Trouble is { } t ? CodeRooms.State(Room.Large, t == RemoteTrouble.AsksFirst ? "lock" : "warning", OpsText.FirstUpper(t.Short()), t.Sentence(name), Repairs(host, box, t), t != RemoteTrouble.AsksFirst) : CodeRooms.Waiting(Room.Large, "Connecting"));
        static UIElement Part(string what, double? v, string amount, bool alert = false)
        {
            var ring = CodeRooms.Ring(v ?? 0, 88, v is { } n ? Format.Percent(n) : "–", null, alert);
            var s = W.Stack(0, ring, Ui.Text(what, 12.5, null, FontWeights.SemiBold), Ui.Text(amount, 10.5, Ui.Secondary));
            foreach (FrameworkElement e in s.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
            ((FrameworkElement)s.Children[1]).Margin = new Thickness(0, 7, 0, 0);
            return s;
        }
        var gpus = r.Gpus.Count > 0;
        var rings = W.Columns(8, gpus ? Part(r.Gpus.Count > 1 ? $"{r.Gpus.Count} GPUs" : "GPU", r.GpuLoad, r.GpuMemory is { } m ? $"{RemoteReading.Few(m.Used / 1024)} of {RemoteReading.Few(m.Total / 1024)} GB" : "")
                : Part("Processor", r.Load is { } load ? Math.Min(1, load / (r.Cores ?? 1)) : null, r.LoadText ?? ""),
            Part("Memory", r.Memory, RemoteReading.Amount(r.MemoryUsed, r.MemoryTotal)), Part("Disk", r.Disk, RemoteReading.Amount(r.DiskUsed, r.DiskTotal), r.Disk >= RemoteReading.FullDisk));
        List<UIElement?> rows = [];
        // Up to three get a bar each for load and memory; more get one line.
        foreach (var (g, i) in r.Gpus.Take(5).Select((g, i) => (g, i)))
        {
            if (r.Gpus.Count > 2)
            {
                var line = Gauge($"GPU {i + 1}", [g.Load ?? 0], (g.Load is { } l ? Format.Percent(l) : "–") + (g.Temperature is { } h ? $"  {h}°" : ""));
                line.ToolTip = g.Name;
                rows.Add(line);
                continue;
            }
            var title = W.Split(Ui.Text(g.Name.Replace("NVIDIA ", "").Replace("GeForce ", ""), 12, null, FontWeights.SemiBold), g.Temperature is { } heat ? W.Number($"{heat}°", 12, Ui.Primary) : null);
            rows.Add(W.Stack(4, title, Gauge("Load", [g.Load ?? 0], g.Load is { } gl ? Format.Percent(gl) : "–"), Gauge("VRAM", [g is { Used: { } u, Total: > 0 and { } all } ? u / all : 0], g is { Used: { } used, Total: { } total } ? $"{RemoteReading.Few(used / 1024)} of {RemoteReading.Few(total / 1024)} GB" : "–")));
        }
        if (!gpus)
        {
            if (r.Cores is { } cores) rows.Add(CodeRooms.Fact("Processor cores", $"{cores}"));
            if (r.Load is { } l) rows.Add(CodeRooms.Fact("Load", RemoteReading.Few(l)));
            if (r.MemoryTotal - r.MemoryUsed is { } spare) rows.Add(CodeRooms.Fact("Memory free", Format.Size(spare)));
            if (r.DiskTotal - r.DiskUsed is { } room) rows.Add(CodeRooms.Fact("Disk free", Format.Size(room), r.Disk >= RemoteReading.FullDisk));
            if (box.Trouble == null && box.At is { } at) rows.Add(CodeRooms.Fact("Checked", DateText.Short(at, now) is "now" ? "Just now" : $"{DateText.Short(at, now)} ago"));
        }
        var list = W.Stack(r.Gpus.Count > 2 ? 9 : gpus ? 14 : 6, [.. rows]);
        rings.Opacity = list.Opacity = box.Fresh(now) ? 1 : 0.55;
        var body = new DockPanel { LastChildFill = true };
        if (box.Trouble is { } wrong) { var chips = Repairs(host, box, wrong); DockPanel.SetDock(chips, Dock.Bottom); body.Children.Add(chips); }
        var top = CodeRooms.Pile(rings, CodeRooms.Hairline(14, 12), list);
        top.VerticalAlignment = VerticalAlignment.Top;
        body.Children.Add(top);
        return W.Frame(header, body, 12);
    }

    /// <summary>Two to four servers, each with its bars.</summary>
    private UIElement LargeList(DateTime now)
    {
        var all = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        var tall = Math.Min(96, CodeRooms.LargeBody / Store.Hosts.Count - 1);
        foreach (var host in Store.Hosts)
        {
            var box = Store.BoxOf(host);
            var fresh = box.Fresh(now);
            var waits = box.Busy || (box.Reading == null && box.Trouble == null);
            FrameworkElement dot = waits ? W.PulsingDot() : W.Dot(fresh ? Ui.Primary : box.Trouble == RemoteTrouble.AsksFirst ? Ui.Tertiary : Ui.Alert, 7);
            dot.Margin = new Thickness(0, 1, 8, 0);
            var side = Ui.Text(waits && box.Reading == null ? "Connecting" : fresh ? box.Reading!.LoadText ?? "" : OpsText.FirstUpper(box.Note(now) ?? ""), 11, fresh || waits || box.Trouble == RemoteTrouble.AsksFirst ? Ui.Secondary : Ui.Alert);
            var title = W.Split(new DockPanel { Children = { dot, Ui.Text(RemoteSsh.ShortName(host), 14, null, FontWeights.SemiBold) } }, side, Icons.Make("chevronRight", 9, Ui.Tertiary));
            UIElement? bars = null;
            if (box.Reading is { } r)
            {
                static UIElement Bar(string what, double? v, bool alert = false) => W.Stack(4, W.Split(W.Quiet(what), W.Number(v is { } n ? Format.Percent(n) : "–", 11, alert ? Ui.Alert : Ui.Primary)), W.MeterBar(v ?? 0, 4, alert ? Ui.Alert : null));
                bars = W.Columns(16, r.Gpus.Count > 0 ? Bar("GPU", r.GpuLoad) : Bar("CPU", r.Load is { } l ? Math.Min(1, l / (r.Cores ?? 1)) : null), Bar("Memory", r.Memory), Bar("Disk", r.Disk, r.Disk >= RemoteReading.FullDisk));
                bars.Opacity = fresh ? 1 : 0.55;
            }
            else if (box.Trouble is { } t) bars = W.Wrapped(t.Sentence(RemoteSsh.ShortName(host)), 11, Ui.Secondary, 2);
            var words = W.Stack(8, title, bars);
            var open = W.Flat(words, () => Store.Show(host), host);
            (open.Height, open.HorizontalContentAlignment, open.ToolTip) = (tall, HorizontalAlignment.Stretch, host);
            if (all.Children.Count > 0) all.Children.Add(CodeRooms.Hairline());
            all.Children.Add(open);
        }
        return W.Frame(W.Header("remoteBox", W.Quiet($"{Store.Hosts.Count} servers")), all, 4);
    }

    // ---- One server

    /// <summary>The server's name, with the way back when there are several.</summary>
    private FrameworkElement Named(string name, UIElement? note)
    {
        var header = W.HeaderNamed(name, Icons.Of("remoteBox"), note);
        if (Store.Hosts.Count < 2) return header;
        var back = W.IconButton("chevronLeft", "All servers", () => Store.Show(null), 10);
        back.Height = 16;
        back.Margin = new Thickness(-5, 0, 3, 0);
        return new DockPanel { Children = { back, header } };
    }

    private UIElement Detail(string host)
    {
        var (box, name, now) = (Store.BoxOf(host), RemoteSsh.ShortName(host), DateTime.UtcNow);
        var header = Named(name, Note(box, now));
        if (box.Reading is { } reading)
        {
            var body = new DockPanel();
            if (box.Trouble is { } wrong)
            {
                var chips = Repairs(host, box, wrong);
                DockPanel.SetDock(chips, Dock.Bottom);
                body.Children.Add(chips);
            }
            var meters = Meters(reading, box.Trouble == null ? 11 : 7);
            meters.Opacity = box.Fresh(now) ? 1 : 0.55;
            meters.VerticalAlignment = VerticalAlignment.Center;
            body.Children.Add(meters);
            return W.Frame(header, body, box.Trouble == null ? 0 : 6);
        }
        if (box.Trouble is not { } trouble) return W.Frame(header, OpsUi.Waiting("Connecting"));
        var hint = W.Stack(9, W.Wrapped(trouble.Sentence(name), 12, Ui.Secondary), Repairs(host, box, trouble));
        hint.VerticalAlignment = VerticalAlignment.Center;
        return W.Frame(header, hint);
    }

    /// <param name="one">Only the button that helps most, for the small widget.</param>
    private FrameworkElement Repairs(string host, RemoteBox box, RemoteTrouble trouble, bool one = false)
    {
        if (box.Busy) return W.Line(7, W.PulsingDot(), W.Quiet("Connecting"));
        var never = box.Reading == null;
        var click = trouble == RemoteTrouble.AsksFirst;
        if (one && trouble == RemoteTrouble.NoSsh) return W.Chip("Open Settings", () => OpenIn.Settings("optionalfeatures"), prominent: true);
        if (one && trouble.TerminalHelps()) return W.Chip("Open a terminal", () => OpenTerminal(host), prominent: true);
        return W.Line(6,
            trouble == RemoteTrouble.NoSsh ? W.Chip("Open Settings", () => OpenIn.Settings("optionalfeatures"), prominent: never) : null,
            trouble.TerminalHelps() ? W.Chip("Open in a terminal", () => OpenTerminal(host), prominent: never) : null,
            W.Chip(click ? never ? "Connect" : "Check again" : "Try again", () => Store.Retry(host), prominent: click || (never && trouble is RemoteTrouble.Unreachable or RemoteTrouble.UnknownName)));
    }

    /// <summary>A terminal window signed in to the server, where SSH can ask its questions.</summary>
    private static void OpenTerminal(string host)
    {
        if (RemoteSsh.IsValid(host) && RemoteSsh.Program is { } ssh) OpenIn.Terminal(AppPaths.Home, [ssh, .. RemoteSsh.Address(host)]);
    }

    private static TextBlock? Note(RemoteBox box, DateTime now)
    {
        var alert = box.Trouble is { } t ? t != RemoteTrouble.AsksFirst : box.Reading?.GpuSilent == true;
        var text = box.Trouble != null ? box.Reading == null ? null : OpsText.FirstUpper(box.Note(now)!)
            : box.Reading is not { } r ? null : r.GpuSilent ? "GPU isn't answering" : r.Gpus.Count == 0 ? "No NVIDIA GPU" : r.LoadText;
        if (text == null) return null;
        var note = W.Quiet(text);
        if (alert) note.Foreground = Ui.Alert;
        return note;
    }

    private static StackPanel Meters(RemoteReading r, double gap)
    {
        var rows = new List<UIElement?>();
        if (r.Gpus.Count > 0)
        {
            var many = r.Gpus.Count > 1;
            var heat = r.Gpus.Max(g => g.Temperature);
            var gpu = Gauge(many ? $"{r.Gpus.Count} GPUs" : "GPU", many ? [.. r.Gpus.Take(8).Select(g => g.Load ?? 0)] : [r.GpuLoad ?? 0],
                (r.GpuLoad is { } load ? Format.Percent(load) : "–") + (heat is { } h ? $"  {h}°" : ""));
            gpu.ToolTip = r.Gpus[0].Name;
            rows.Add(gpu);
            rows.Add(Gauge("VRAM", [r.GpuMemory is { } m ? m.Used / m.Total : 0], r.GpuMemory is { } v ? $"{RemoteReading.Few(v.Used / 1024)} of {RemoteReading.Few(v.Total / 1024)} GB" : "–"));
        }
        else rows.Add(Gauge("CPU", [r.Load / (r.Cores ?? 1) ?? 0], r.LoadText ?? "–"));
        rows.Add(Gauge("RAM", [r.Memory ?? 0], RemoteReading.Amount(r.MemoryUsed, r.MemoryTotal)));
        rows.Add(Gauge("Disk", [r.Disk ?? 0], RemoteReading.Amount(r.DiskUsed, r.DiskTotal), r.Disk >= RemoteReading.FullDisk));
        return W.Stack(gap, [.. rows]);
    }

    private static Grid Gauge(string name, double[] values, string text, bool alert = false)
    {
        var g = new Grid { Height = 15, Background = System.Windows.Media.Brushes.Transparent };
        g.ColumnDefinitions.Add(new() { Width = new GridLength(50) });
        g.ColumnDefinitions.Add(new());
        g.ColumnDefinitions.Add(new() { Width = new GridLength(110) });
        var label = W.Quiet(name);
        label.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(label);
        var bars = W.Columns(3, [.. values.Select(v => W.MeterBar(v))]);
        Grid.SetColumn(bars, 1);
        g.Children.Add(bars);
        var value = W.Number(text, 11, alert ? Ui.Alert : Ui.Primary);
        (value.TextAlignment, value.VerticalAlignment) = (TextAlignment.Right, VerticalAlignment.Center);
        Grid.SetColumn(value, 2);
        g.Children.Add(value);
        return g;
    }

    // ---- Several

    private const double Column = 46;

    private UIElement List()
    {
        var now = DateTime.UtcNow;
        static TextBlock Title(string t) { var b = W.Quiet(t); (b.Foreground, b.Width, b.TextAlignment) = (Ui.Tertiary, Column, TextAlignment.Right); return b; }
        static TextBlock Cell(double? v, bool alert = false)
        {
            var b = W.Number(v is { } n ? Format.Percent(n) : "–", 11, alert ? Ui.Alert : v == null ? Ui.Tertiary : Ui.Primary);
            (b.Width, b.TextAlignment) = (Column, TextAlignment.Right);
            return b;
        }
        var rows = Store.Hosts.Select(host =>
        {
            var box = Store.BoxOf(host);
            var fresh = box.Fresh(now);
            var mark = box.Busy || (box.Reading == null && box.Trouble == null) ? Mark.Pulsing
                : Mark.Colored(fresh ? Ui.Primary : box.Trouble == RemoteTrouble.AsksFirst ? Ui.Tertiary : Ui.Alert);
            var cells = fresh && box.Reading is { } r ? W.Line(0, Cell(r.GpuLoad), Cell(r.Memory), Cell(r.Disk, r.Disk >= RemoteReading.FullDisk)) : null;
            return W.Row(RemoteSsh.ShortName(host), fresh ? null : box.Note(now), mark, onClick: () => Store.Show(host), tip: host, trailing: cells);
        });
        return W.Frame(W.Header("remoteBox", W.Line(0, Title("GPU"), Title("RAM"), Title("Disk"))), W.Stack(4, [.. rows]));
    }

    // ---- Options

    public static UIElement Options(RemoteBoxStore store)
    {
        var known = store.Known ?? [];
        List<string> names = [.. known, .. store.Hosts.Where(h => !known.Contains(h))];
        var full = store.Hosts.Count >= RemoteBoxStore.Most;
        UIElement? list = null;
        if (names.Count > 0)
        {
            var switches = W.Stack(10, [.. names.Select(host =>
            {
                var on = store.Hosts.Contains(host);
                var line = O.Toggle(host, on, now => { if (now) store.Add(host); else store.Remove(host); });
                line.IsEnabled = on || !full;
                line.Opacity = on || !full ? 1 : 0.5;
                return line;
            })]);
            list = new ScrollViewer { Content = switches, MaxHeight = 200, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        }
        else if (store.Known != null) list = O.Text("There are no servers in your SSH config, so type one below.");

        TextBox? field = null;
        void Add()
        {
            var host = field!.Text.Trim();
            if (!RemoteSsh.IsValid(host)) return;
            // The list isn't redrawn while someone types in it.
            Keyboard.ClearFocus();
            store.Add(host);
        }
        var button = O.Button("Add", Add, enabled: false);
        field = O.Field("user@server or user@server:2222", onChange: t => button.IsEnabled = !full && RemoteSsh.IsValid(t.Trim()), onEnter: _ => Add());
        field.IsEnabled = !full;
        var all = O.Stack(list, W.Split(field, button), full ? O.Note("That's the most this widget fits.") : null,
            O.Note("Signs in with your own SSH keys. While the widget is visible it runs one check a minute that only reads: GPU, memory, disk and load. " +
                "If signing in may ask you to approve it, with a security key, a key app or a web page, it checks only when you click."));
        // Reads the config again each time this is shown; nothing changes, and nothing is redrawn, when it's the same.
        all.Loaded += (_, _) => store.ReadConfig();
        return all;
    }
}
