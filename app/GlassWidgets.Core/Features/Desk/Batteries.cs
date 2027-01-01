using System.Text;

namespace GlassWidgets.Features.Desk;

/// <summary>This PC's own battery. Level is 0 to 1. Left is how long Windows thinks it lasts, when it says.</summary>
public sealed record PcBattery(double Level, bool PluggedIn, bool Charging, TimeSpan? Left = null)
{
    /// <summary>"Charging", "Plugged in" or "On battery".</summary>
    public string State => Charging ? "Charging" : PluggedIn ? "Plugged in" : "On battery";
    public bool Low => Level < 0.15 && !PluggedIn;
}

/// <summary>How full this PC's battery was at some moment (UTC).</summary>
public sealed record BatteryMoment(DateTime At, double Level);

public sealed record DeviceBattery(string Name, double Level, string Icon);

/// <summary>A Bluetooth device that's connected now. Category is Windows' own word for it, such as "Input.Mouse".</summary>
public sealed record ConnectedDevice(string Address, string Name, string Category);

/// <summary>A battery level Windows keeps for one part of a Bluetooth device. The address is somewhere in the id.</summary>
public sealed record BatteryNode(string InstanceId, int Percent);

public static class Batteries
{
    /// <summary>From GetSystemPowerStatus. Null when there's no battery, or Windows can't say how full it is.</summary>
    public static PcBattery? Pc(byte line, byte flag, byte percent, uint left = uint.MaxValue)
    {
        const byte charging = 8, none = 128, unknown = 255;
        if (flag == unknown || (flag & none) != 0 || percent > 100) return null;
        return new PcBattery(percent / 100.0, line == 1, (flag & charging) != 0,
            // Right after unplugging Windows doesn't know yet, and now and then it says something silly.
            line == 0 && left is >= 60 and < 3 * 86_400 ? TimeSpan.FromSeconds(left) : null);
    }

    /// <summary>"a1:b2:c3:d4:e5:f6" as "A1B2C3D4E5F6", the way device ids hold it; null when it isn't an address.</summary>
    public static string? Address(string? text)
    {
        var hex = new StringBuilder();
        foreach (var c in text ?? "")
        {
            if (char.IsAsciiHexDigit(c)) hex.Append(char.ToUpperInvariant(c));
            else if (c is not (':' or '-')) return null;
        }
        return hex.Length == 12 ? hex.ToString() : null;
    }

    /// <summary>
    /// Levels of the devices that are connected now. Windows remembers the last level of every paired device, so one
    /// that isn't connected is left out: its number is old.
    /// </summary>
    public static List<DeviceBattery> Match(IEnumerable<ConnectedDevice> connected, IReadOnlyList<BatteryNode> nodes)
    {
        var found = new List<DeviceBattery>();
        // A device can be listed twice, once for classic Bluetooth and once for low energy.
        foreach (var device in connected.Select(d => (Device: d, Address: Address(d.Address))).Where(d => d.Address != null).GroupBy(d => d.Address!))
        {
            var levels = nodes.Where(n => n.Percent is >= 0 and <= 100 && n.InstanceId.Contains(device.Key, StringComparison.OrdinalIgnoreCase)).Select(n => n.Percent).ToList();
            if (levels.Count == 0) continue;
            var d = device.OrderByDescending(x => x.Device.Name.Length > 0).ThenByDescending(x => x.Device.Category.Length > 0).First().Device;
            // Buds report one level each; the lower one is what runs out first.
            // Some Apple devices add this to their name.
            var name = d.Name.EndsWith(" - Find My", StringComparison.OrdinalIgnoreCase) ? d.Name[..^10] : d.Name;
            found.Add(new DeviceBattery(name.Length > 0 ? name : "Bluetooth device", levels.Min() / 100.0, IconOf(d.Name, d.Category)));
        }
        return [.. found.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public static string IconOf(string name, string category)
    {
        bool Says(string word) => name.Contains(word, StringComparison.OrdinalIgnoreCase) || category.Contains(word, StringComparison.OrdinalIgnoreCase);
        if (Says("keyboard")) return "keyboard";
        if (Says("mouse") || Says("trackpad") || Says("touchpad")) return "mouse";
        if (Says("headphone") || Says("headset") || Says("airpods") || Says("buds") || Says("earphone")) return "headphones";
        if (Says("speaker")) return "speaker";
        if (Says("phone")) return "phone";
        return category.StartsWith("Audio", StringComparison.OrdinalIgnoreCase) ? "headphones" : "bluetooth";
    }

    /// <summary>One moment every few minutes, for the last hours. Returns what to keep.</summary>
    public static List<BatteryMoment> Remember(IReadOnlyList<BatteryMoment> past, double level, DateTime now)
    {
        var kept = past.Where(m => m.At <= now && now - m.At < TimeSpan.FromMinutes(MomentEvery * Moments)).ToList();
        if (kept.Count == 0 || now - kept[^1].At >= TimeSpan.FromMinutes(MomentEvery)) kept.Add(new(now, level));
        return kept;
    }

    public const int Moments = 36, MomentEvery = 5;

    /// <summary>Unread: Windows wouldn't list the Bluetooth devices, so "none" would be a guess.</summary>
    public static Glance Glance(PcBattery? pc, IReadOnlyList<DeviceBattery> devices, bool loaded, bool unread = false)
    {
        if (pc != null) return new($"{Percent(pc.Level)}", pc.Charging ? "charging" : pc.PluggedIn ? "plugged in" : "battery", "%", new Art.Ring(pc.Level), pc.Level < 0.15 && !pc.PluggedIn);
        if (!loaded) return new("", "one moment", Art: new Art.Icon("battery"));
        // A desktop PC has no battery of its own, so the mouse or headset that runs out first is the news.
        if (devices.MinBy(d => d.Level) is { } low) return new($"{Percent(low.Level)}", low.Name, "%", new Art.Ring(low.Level), low.Level < 0.15);
        return new("", unread ? "couldn't read devices" : "plugged in", Art: new Art.Icon("plug"));
    }

    private static int Percent(double level) => (int)Math.Round(level * 100, MidpointRounding.AwayFromZero);
}
