using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.LocalCode;

namespace GlassWidgets.Windows.Features.LocalCode;

internal sealed class ConnectionView(ConnectionStore store) : FeatureView<ConnectionStore>(store)
{
    protected override TimeSpan? Tick => Store.Test == ConnectionStore.TestStep.Done ? TimeSpan.FromSeconds(60) : null;

    protected override UIElement Build() => Build(Room.Small)!;

    protected override UIElement? Build(Room room) => room switch { Room.Medium => Medium(), Room.Large => Large(), _ => Small() };

    private DockPanel Small()
    {
        var most = (ConnectionProbe.MostDown + ConnectionProbe.MostUp) / 1_000_000;
        UIElement body = Store.Test switch
        {
            ConnectionStore.TestStep.Asking => W.Hint($"Uses data: up to {most} MB, with Cloudflare's servers.", "Start test", Store.RunSpeedTest),
            ConnectionStore.TestStep.Running => Running(),
            ConnectionStore.TestStep.Done when Store.Speed is { } speed => Result(speed),
            ConnectionStore.TestStep.Failed => W.Hint("The speed test couldn't finish.", "Try again", Store.RunSpeedTest),
            _ => Status(Store.State),
        };
        return W.Frame(W.HeaderNamed("Connection", "wifi", TestButton()), body, 4);
    }

    private static DockPanel Status(ConnectionState s)
    {
        var all = new DockPanel { LastChildFill = true };
        var word = LocalParts.Fit(W.Number(s.Title, 26, s.Word == ConnectionWord.Good ? Ui.Primary : s.Word == ConnectionWord.Checking ? Ui.Secondary : Ui.Alert));
        var hasLine = s.Latency != null && s.Word is not (ConnectionWord.NoDns or ConnectionWord.SignIn);
        var top = W.Stack(1, word, W.Wrapped(ConnectionStore.Detail(s), 10.5, Ui.Secondary, hasLine ? 1 : 3));
        DockPanel.SetDock(top, Dock.Top);
        all.Children.Add(top);
        if (s.Word == ConnectionWord.SignIn)
        {
            var open = W.Chip("Open sign-in page", () => OpenIn.Url(ConnectionProbe.SignInUrl), prominent: true);
            open.VerticalAlignment = VerticalAlignment.Bottom;
            all.Children.Add(open);
        }
        else if (hasLine)
        {
            // Only worth a line when something's lost.
            if (s.Loss > 0)
            {
                var lost = Lost(s);
                lost.Margin = new Thickness(0, 4, 0, 0);
                DockPanel.SetDock(lost, Dock.Bottom);
                all.Children.Add(lost);
            }
            var line = W.SparkLine(s.History);
            line.MaxHeight = 46;
            line.Margin = new Thickness(0, 6, 0, 0);
            line.VerticalAlignment = VerticalAlignment.Stretch;
            all.Children.Add(line);
        }
        else all.Children.Add(new Border());
        return all;
    }

    // ---- Medium: how it is on the left, and the last minutes or the speed test on the right

    private FrameworkElement Medium()
    {
        var s = Store.State;
        var testing = Store.Test != ConnectionStore.TestStep.Hidden;
        FrameworkElement right = testing ? SpeedPanel() : HasLine(s) ? History(s.History, 62) : new Border();
        right.VerticalAlignment = testing ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        var left = Headline(s, 32, HasLine(s) || testing ? 3 : 2);
        left.VerticalAlignment = VerticalAlignment.Bottom;
        FrameworkElement body = testing || HasLine(s) ? W.Columns(20, left, right) : left;
        return W.Frame(W.HeaderNamed("Connection", "wifi", TestButton()), body);
    }

    private Button TestButton() => Store.Test switch
    {
        ConnectionStore.TestStep.Hidden => W.IconButton("gauge", "Speed test", Store.AskSpeedTest),
        ConnectionStore.TestStep.Running => W.IconButton("stop", "Stop the speed test", Store.StopSpeedTest, 9),
        _ => W.IconButton("x", "Close the speed test", Store.CloseSpeedTest, 9),
    };

    private static bool HasLine(ConnectionState s) => s.Latency != null && s.History.Count > 1 && s.Word is not (ConnectionWord.NoDns or ConnectionWord.SignIn);
    private static Brush ColorOf(ConnectionState s) => s.Word == ConnectionWord.Good ? Ui.Primary : s.Word == ConnectionWord.Checking ? Ui.Secondary : Ui.Alert;

    /// <summary>The word, and what it's based on.</summary>
    private static StackPanel Headline(ConnectionState s, double size, int lines)
    {
        var all = W.Stack(2, CodeRooms.Hero(s.Title, null, size, ColorOf(s)), W.Wrapped(ConnectionStore.Detail(s), 11.5, Ui.Secondary, lines));
        if (HasLine(s)) all.Children.Add(Lost(s));
        if (s.Word == ConnectionWord.SignIn) { var open = W.Chip("Open sign-in page", () => OpenIn.Url(ConnectionProbe.SignInUrl), prominent: true); open.Margin = new Thickness(0, 8, 0, 0); all.Children.Add(open); }
        return all;
    }

    private static TextBlock Lost(ConnectionState s)
    {
        var t = Ui.Text((s.Loss is { } l ? $"{Format.Percent(l)} lost" : "") + (s.Vpn ? ", VPN on" : ""), 11.5, s.Loss >= 0.1 ? Ui.Alert : Ui.Secondary);
        t.ToolTip = $"Of the last {s.Checks} checks";
        return t;
    }

    /// <summary>The answer times of a while. A check is made every 20 seconds.</summary>
    private static FrameworkElement History(IReadOnlyList<double> times, double height)
    {
        var minutes = Math.Max(1, (int)Math.Round(times.Count / 3.0));
        return CodeRooms.Chart(times, height, $"{minutes} min ago", $"peak {Math.Round(times.Max())} ms");
    }

    /// <summary>The speed test where there's room for it beside everything else.</summary>
    private FrameworkElement SpeedPanel()
    {
        switch (Store.Test)
        {
            case ConnectionStore.TestStep.Running: return W.Stack(5, W.Line(8, W.PulsingDot(), W.Strong("Testing your speed")), W.Quiet("About 20 seconds"));
            case ConnectionStore.TestStep.Asking: return W.Stack(8, W.Wrapped($"A test uses up to {(ConnectionProbe.MostDown + ConnectionProbe.MostUp) / 1_000_000} MB, with Cloudflare's servers.", 11.5, Ui.Secondary), W.Chip("Start test", Store.RunSpeedTest, prominent: true));
            case ConnectionStore.TestStep.Failed: return W.Stack(8, W.Wrapped("The speed test couldn't finish.", 11.5, Ui.Secondary), W.Chip("Try again", Store.RunSpeedTest, prominent: true));
        }
        if (Store.Speed is not { } speed) return W.Chip("Test your speed", Store.ConfirmSpeedTest);
        var ago = DateText.Short(speed.Date);
        var when = W.Quiet(ago == "now" ? "Just now" : $"{ago} ago");
        when.ToolTip = $"The last test used {Format.Size(speed.Bytes)}";
        return W.Stack(6, Rate("down", speed.Down, 22, true), Rate("up", speed.Up, 22, true), W.Line(8, W.Chip("Test again", Store.ConfirmSpeedTest), when));
    }

    // ---- Large: half an hour of answers, every number, and the last speed test

    private FrameworkElement Large()
    {
        var s = Store.State;
        var button = Store.Test == ConnectionStore.TestStep.Hidden ? null : TestButton();
        if (!HasLine(s) && s.Word != ConnectionWord.Checking)
        {
            var open = s.Word == ConnectionWord.SignIn ? CodeRooms.Next("Open sign-in page", () => OpenIn.Url(ConnectionProbe.SignInUrl)) : null;
            return W.Frame(W.HeaderNamed("Connection", "wifi", button), CodeRooms.State(Room.Large, s.Word == ConnectionWord.SignIn ? "lock" : "wifi", s.Title, ConnectionStore.Detail(s) + ".", open, true));
        }
        if (!HasLine(s)) return W.Frame(W.HeaderNamed("Connection", "wifi", button), CodeRooms.Waiting(Room.Large, "Checking your connection"));

        var times = s.Longer.Count > 1 ? s.Longer : s.History;
        var chart = History(times, 104);
        chart.Margin = new Thickness(0, 8, 0, 14);
        static string Ms(double? v) => v is { } n ? $"{Math.Round(n)}" : "–";
        var stats = CodeRooms.Stats((Ms(s.Latency), "ms to answer", s.Word == ConnectionWord.Slow), (Ms(s.Dns), "ms for names", s.Word == ConnectionWord.SlowDns),
            (s.Loss is { } l ? Format.Percent(l) : "–", "lost", s.Loss >= 0.1));
        stats.ToolTip = $"Of the last {s.Checks} checks";
        var word = new DockPanel { LastChildFill = true };
        if (s.Vpn) { var vpn = W.Line(5, Icons.Make("shield", 12, Ui.Secondary), Ui.Text("VPN on", 11.5, Ui.Secondary)); DockPanel.SetDock(vpn, Dock.Right); word.Children.Add(vpn); }
        word.Children.Add(CodeRooms.Hero(s.Title, null, 34, ColorOf(s)));
        return CodeRooms.Page(W.HeaderNamed("Connection", "wifi", button), CodeRooms.Pile(word, chart, stats, CodeRooms.Hairline(14, 12)), SpeedRow(), 0);
    }

    private FrameworkElement SpeedRow()
    {
        FrameworkElement all;
        if (Store.Test is ConnectionStore.TestStep.Hidden or ConnectionStore.TestStep.Done && Store.Speed is { } speed)
        {
            var ago = DateText.Short(speed.Date);
            var title = Ui.Text("Speed test, " + (ago == "now" ? "just now" : $"{ago} ago"), 11, Ui.Secondary);
            title.ToolTip = $"The last test used {Format.Size(speed.Bytes)}";
            all = W.Stack(4, W.Split(title, W.Chip("Test again", Store.ConfirmSpeedTest)), W.Columns(8, Rate("down", speed.Down, 20, true), Rate("up", speed.Up, 20, true)));
        }
        else if (Store.Test == ConnectionStore.TestStep.Hidden) all = W.Split(Ui.Text("How fast is it right now?", 12, Ui.Secondary), W.Chip("Test your speed", Store.ConfirmSpeedTest));
        else all = SpeedPanel();
        all.VerticalAlignment = VerticalAlignment.Top;
        return all;
    }

    private static StackPanel Rate(string icon, double bits, double size, bool main)
    {
        var (value, unit) = Format.Bits(bits / 8);
        var color = main ? Ui.Primary : Ui.Secondary;
        return W.Line(5, Icons.Make(icon, size * 0.55, color), W.Number(value, size, color), W.Quiet(unit));
    }

    private static StackPanel Running()
    {
        var s = W.Stack(6, W.Line(7, W.PulsingDot(), W.Strong("Testing")), W.Quiet("About 20 seconds"));
        s.VerticalAlignment = VerticalAlignment.Center;
        return s;
    }

    private DockPanel Result(SpeedResult speed)
    {
        var foot = W.Split(W.Chip("Test again", Store.ConfirmSpeedTest), W.Quiet(DateText.Short(speed.Date)));
        foot.ToolTip = $"The last test used {Format.Size(speed.Bytes)}";
        DockPanel.SetDock(foot, Dock.Bottom);
        var rates = W.Stack(2, Rate("down", speed.Down, 22, true), Rate("up", speed.Up, 15, false));
        rates.VerticalAlignment = VerticalAlignment.Center;
        var all = new DockPanel { LastChildFill = true };
        all.Children.Add(foot);
        all.Children.Add(rates);
        return all;
    }
}
