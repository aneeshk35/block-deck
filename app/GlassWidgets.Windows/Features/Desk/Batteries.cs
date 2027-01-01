using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GlassWidgets.Features.Desk;
using Bluetooth = global::Windows.Devices.Bluetooth;
using DeviceInfo = global::Windows.Devices.Enumeration.DeviceInformation;

namespace GlassWidgets.Windows.Features.Desk;

/// <summary>How full this PC's battery and those of connected Bluetooth devices are.</summary>
internal sealed class BatteriesStore : WidgetStore
{
    public PcBattery? Pc { get; private set; }
    public IReadOnlyList<DeviceBattery> Devices { get; private set; } = [];
    /// <summary>This PC's level over the last hours. Only in memory.</summary>
    public IReadOnlyList<BatteryMoment> Past { get; private set; } = [];
    public bool Loaded { get; private set; }
    /// <summary>Windows wouldn't list the Bluetooth devices.</summary>
    public bool Unread { get; private set; }

    public BatteriesStore(bool sample) : base(sample, "batteries")
    {
        if (!sample) return;
        var now = DateTime.UtcNow;
        Pc = new PcBattery(0.82, false, false, TimeSpan.FromMinutes(325));
        Past = [.. Enumerable.Range(0, Batteries.Moments).Select(i => new BatteryMoment(now.AddMinutes((i + 1 - Batteries.Moments) * Batteries.MomentEvery), i < 12 ? 0.55 + i * 0.038 : 1 - (i - 11) * 0.0075))];
        Devices = [new("Headphones", 0.64, "headphones"), new("Keyboard", 0.37, "keyboard"), new("Mouse", 0.91, "mouse")];
        Loaded = true;
    }

    public override TimeSpan Interval => TimeSpan.FromSeconds(60);

    public override async Task Refresh()
    {
        var pc = DeskNative.PcBattery();
        // The PC's own level is quick; Bluetooth can take a second.
        Publish(() => (Pc, Past) = (pc, pc == null ? [] : Batteries.Remember(Past, pc.Level, DateTime.UtcNow)));
        List<DeviceBattery>? devices = null;
        try { devices = Batteries.Match(await Connected(), DeskNative.BatteryNodes()); }
        catch (Exception e) { Log.Error("Batteries", e); }
        Publish(() => { (Devices, Unread, Loaded) = (devices ?? [], devices == null, true); });
    }

    private static async Task<List<ConnectedDevice>> Connected()
    {
        const string address = "System.Devices.Aep.DeviceAddress", category = "System.Devices.Aep.Category";
        var found = new List<ConnectedDevice>();
        foreach (var selector in new[]
        {
            Bluetooth.BluetoothDevice.GetDeviceSelectorFromConnectionStatus(Bluetooth.BluetoothConnectionStatus.Connected),
            Bluetooth.BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(Bluetooth.BluetoothConnectionStatus.Connected),
        })
            foreach (var d in await DeviceInfo.FindAllAsync(selector, [address, category]).AsTask().WaitAsync(TimeSpan.FromSeconds(20)))
                found.Add(new(d.Properties.GetValueOrDefault(address) as string ?? "", d.Name, d.Properties.GetValueOrDefault(category) switch { string[] all => string.Join(' ', all), string one => one, _ => "" }));
        return found;
    }

    public override Glance Glance(DateTime now) => Batteries.Glance(Pc, Devices, Loaded, Unread);
}

internal sealed class BatteriesView(BatteriesStore store) : FeatureView<BatteriesStore>(store)
{
    private sealed record Cell(string Icon, string Name, double Level, bool Plugged, bool Low);

    protected override UIElement Build() => Build(Room.Small);

    protected override UIElement Build(Room room)
    {
        var cells = Store.Devices.Select(d => new Cell(d.Icon, d.Name, d.Level, false, d.Level < 0.15)).ToList();
        if (Store.Pc is { } pc) cells.Insert(0, new("computer", "This PC", pc.Level, pc.PluggedIn, pc.Low));
        if (cells.Count == 0)
            return !Store.Loaded ? DeskPieces.Note(room, "batteries", "battery", "Looking for batteries…")
                : Store.Unread ? DeskPieces.Note(room, "batteries", "bluetooth", "Can't read batteries", "Windows didn't list your Bluetooth devices.", "Try again", Store.RefreshNow)
                : DeskPieces.Note(room, "batteries", "battery", "No batteries", "Connect a Bluetooth mouse, keyboard or headset and it shows up here.");
        return room switch { Room.Small => Small(cells), Room.Medium => Medium(cells), _ => Large(cells) };
    }

    /// <summary>One battery is one big ring; several are four small ones, like on a phone.</summary>
    private static UIElement Small(List<Cell> cells)
    {
        if (cells.Count == 1)
        {
            var c = cells[0];
            var name = W.Line(5, Icons.Make(c.Plugged ? "bolt" : c.Icon, 11, Ui.Secondary), Ui.Label(c.Name.Length > 18 ? c.Name[..17].TrimEnd() + "…" : c.Name));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            var ring = Ring(c, 104, 8, DeskPieces.Big(Percent(c), "%", 32, c.Low ? Ui.Alert : null));
            return Named(W.Stack(10, ring, name), c);
        }
        var g = new Grid { Width = 132, Height = 132 };
        for (var i = 0; i < 4; i++)
        {
            FrameworkElement spot = i < cells.Count ? Named(Ring(cells[i], 58, 6, W.Stack(2, Icons.Make(cells[i].Icon, 19, cells[i].Low ? Ui.Alert : null), cells[i].Plugged ? Icons.Make("bolt", 9) : null)), cells[i]) : W.Ring(0, 58, 6);
            (spot.HorizontalAlignment, spot.VerticalAlignment) = (i % 2 == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right, i < 2 ? VerticalAlignment.Top : VerticalAlignment.Bottom);
            g.Children.Add(spot);
        }
        return g;
    }

    private UIElement Medium(List<Cell> cells)
    {
        if (cells.Count == 1) return W.Frame(W.Header("batteries"), Hero(cells[0], 92), 12);
        var row = new UniformGrid { Rows = 1, Columns = Math.Min(cells.Count, 4), Margin = new Thickness(-8, 0, -8, 0) };
        foreach (var c in cells.Take(4))
        {
            var ring = Ring(c, 62, 6, Icons.Make(c.Icon, 20, c.Low ? Ui.Alert : null));
            FrameworkElement level = DeskPieces.Big(Percent(c), "%", 17, c.Low ? Ui.Alert : null);
            if (c.Plugged) level = W.Line(3, Icons.Make("bolt", 10), level);
            var name = W.Quiet(c.Name);
            var cell = W.Stack(0, ring, level, name);
            cell.Margin = new Thickness(8, 0, 8, 0);
            level.Margin = new Thickness(0, 6, 0, 0);
            foreach (FrameworkElement e in cell.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
            row.Children.Add(Named(cell, c));
        }
        return W.Frame(W.Header("batteries"), row, 12);
    }

    /// <summary>The PC on top (or what runs out first), the rest as a list, and the last hours when there's room.</summary>
    private UIElement Large(List<Cell> cells)
    {
        if (Store.Pc == null && cells.Count < 3) return W.Frame(W.Header("batteries"), Alone(cells));
        var first = Store.Pc != null ? cells[0] : cells.MinBy(c => c.Level)!;
        var rest = cells.Where(c => c != first).OrderBy(c => c.Level).Take(4).ToList();
        var body = new DockPanel();
        var hero = Hero(first, 104);
        DockPanel.SetDock(hero, Dock.Top);
        body.Children.Add(hero);
        var list = new StackPanel();
        // Few devices get taller rows, so the list always fills its place.
        var tall = rest.Count switch { 4 => 44, 3 => 57, _ => 46 };
        foreach (var c in rest) { var r = Row(c); r.Height = tall; list.Children.Add(r); }
        list.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(list, Dock.Top);
        if (rest.Count > 0) body.Children.Add(list);
        if (rest.Count < 3)
        {
            if (Store.Pc != null && Store.Past.Count > 0)
            {
                var chart = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
                var words = W.Split(Ui.Label("Last 3 hours"), W.Quiet("now " + Format.Percent(first.Level)));
                DockPanel.SetDock(words, Dock.Top);
                chart.Children.Add(words);
                chart.Children.Add(new HistoryBars { Values = [.. Store.Past.Select(m => m.Level)], Full = 1, Places = Batteries.Moments, Margin = new Thickness(0, 8, 0, 0) });
                body.Children.Add(chart);
            }
            else
            {
                var more = W.Wrapped("Bluetooth devices that tell Windows their battery level show up here while they're connected.", 11, Ui.Tertiary, 2);
                more.VerticalAlignment = VerticalAlignment.Bottom;
                body.Children.Add(more);
            }
        }
        else body.Children.Add(new Border());
        return W.Frame(W.Header("batteries"), body, 14);
    }

    /// <summary>One or two devices and a PC without a battery: big rings, because there's nothing else to say.</summary>
    private static UIElement Alone(List<Cell> cells)
    {
        var size = cells.Count == 1 ? 196 : 148;
        return W.Columns(20, [.. cells.Select(c =>
        {
            var spot = Icons.Make(c.Icon, size * 0.13, Ui.Secondary);
            var ring = Ring(c, size, size * 0.07, W.Stack(4, spot, DeskPieces.Big(Percent(c), "%", size * 0.27, c.Low ? Ui.Alert : null)));
            var all = W.Stack(0, ring, Ui.Text(c.Name, 17, null, FontWeights.SemiBold, Ui.Display), Ui.Text(c.Low ? "Needs charging" : "Connected", 12, c.Low ? Ui.Alert : Ui.Secondary));
            ((FrameworkElement)all.Children[1]).Margin = new Thickness(0, 16, 0, 2);
            foreach (FrameworkElement e in all.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
            all.VerticalAlignment = VerticalAlignment.Center;
            return (UIElement)Named(all, c);
        })]);
    }

    private FrameworkElement Hero(Cell c, double size)
    {
        var ring = Ring(c, size, 8, DeskPieces.Big(Percent(c), "%", size * 0.31, c.Low ? Ui.Alert : null));
        ring.Margin = new Thickness(0, 0, 18, 0);
        var pc = c.Name == "This PC" ? Store.Pc : null;
        var state = W.Line(5, c.Plugged ? Icons.Make("bolt", 10, Ui.Secondary) : null, Ui.Text(pc?.State ?? (c.Low ? "Needs charging" : "Connected"), 12, c.Low ? Ui.Alert : Ui.Secondary));
        var words = W.Stack(3, Ui.Text(c.Name, 17, null, FontWeights.SemiBold, Ui.Display), state,
            pc?.Left is { } left ? Ui.Text($"About {Format.Duration(Math.Round(left.TotalMinutes) * 60).Replace("00s", "").TrimEnd()} left", 12, Ui.Secondary) : null);
        words.VerticalAlignment = VerticalAlignment.Center;
        var all = new DockPanel();
        all.Children.Add(ring);
        all.Children.Add(words);
        return Named(all, c);
    }

    private static FrameworkElement Row(Cell c)
    {
        var spot = DeskPieces.Spot(c.Icon, 30);
        spot.Margin = new Thickness(0, 0, 12, 0);
        var words = W.Split(Ui.Text(c.Name, 12.5, null, FontWeights.SemiBold), W.Number(Format.Percent(c.Level), 12.5, c.Low ? Ui.Alert : Ui.Primary));
        var right = W.Stack(6, words, W.MeterBar(c.Level, 4, c.Low ? Ui.Alert : null));
        right.VerticalAlignment = VerticalAlignment.Center;
        var row = new DockPanel();
        row.Children.Add(spot);
        row.Children.Add(right);
        return Named(row, c);
    }

    private static Grid Ring(Cell c, double size, double line, FrameworkElement inside)
    {
        (inside.HorizontalAlignment, inside.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        var g = new Grid { Width = size, Height = size, Children = { W.Ring(c.Level, size, line, c.Low ? Ui.Alert : null), inside } };
        return g;
    }

    private static string Percent(Cell c) => Format.Percent(c.Level)[..^1];

    private static FrameworkElement Named(FrameworkElement e, Cell c)
    {
        e.ToolTip = $"{c.Name}, {Format.Percent(c.Level)}";
        System.Windows.Automation.AutomationProperties.SetName(e, $"{c.Name}, {Format.Percent(c.Level)}");
        return e;
    }
}
