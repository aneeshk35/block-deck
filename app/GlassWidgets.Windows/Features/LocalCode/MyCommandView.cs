using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.LocalCode;

namespace GlassWidgets.Windows.Features.LocalCode;

internal sealed class MyCommandView(MyCommandStore store) : FeatureView<MyCommandStore>(store)
{
    private static readonly FontFamily Mono = new("Cascadia Mono, Consolas");
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(30);

    /// <summary>A longer output in the simple look.</summary>
    public static object Words(string text)
    {
        var t = W.Wrapped(text, 13, lines: 4);
        t.TextAlignment = TextAlignment.Center;
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    protected override UIElement Build() => Build(Room.Small)!;

    /// <summary>Small is the value alone. Medium puts what else it printed beside it. Large adds how the value changed, all the lines and the command.</summary>
    protected override UIElement? Build(Room room)
    {
        Button? again = null;
        if (!Store.Setup.IsEmpty) { again = W.IconButton("refresh", "Run it now", Store.RunAgain); again.IsEnabled = !Store.Running; }
        var header = W.HeaderNamed(Store.Title, "terminal", again);
        if (Store.Setup.IsEmpty)
            return W.Frame(header, CodeRooms.State(room, "terminal", room == Room.Small ? "Show any command" : "Your own command", "Shows the output of any command you type, and runs it again as often as you like.", CodeRooms.Next("Set a command", () => LocalParts.ShowOptions("myCommand"))));
        if (Store.Result is not { } last) return W.Frame(header, CodeRooms.Waiting(room, "Running"));
        var old = CommandResult.StillShown(Store.Good, last);
        var shown = old ?? last;
        var lines = (old != null || last.Problem != null ? last : shown).Rest;
        var chart = Store.History.Count > 1 && shown.Number != null;

        if (room == Room.Small)
        {
            var value = Value(shown, old == null ? null : last, 42, 16, 4);
            value.VerticalAlignment = VerticalAlignment.Bottom;
            var all = string.Join("\n", lines.Prepend(last.Problem ?? shown.Hero).Where(l => l.Length > 0));
            return W.Frame(header, new Grid { Background = Brushes.Transparent, ToolTip = all.Length > 0 ? all : null, Children = { value } });
        }
        if (room == Room.Medium)
        {
            var value = Value(shown, old == null ? null : last, 42, 15, 3);
            value.VerticalAlignment = VerticalAlignment.Bottom;
            FrameworkElement? right = chart ? CodeRooms.Chart(Shape(), lines.Count > 0 ? 42 : 76, Span(), Range()) : null;
            var rest = Lines(lines.TakeLast(chart ? 2 : 6), 10);
            if (right == null && rest == null) return W.Frame(header, value);
            var side = W.Stack(8, rest, right);
            side.VerticalAlignment = VerticalAlignment.Bottom;
            return W.Frame(header, W.Columns(20, value, side));
        }

        var foot = W.Split(Ui.Text(Store.Setup.Command.ReplaceLineEndings(" "), 10.5, Ui.Tertiary, family: Mono), Ui.Text("Every " + Every(Store.Setup.Seconds), 10.5, Ui.Tertiary));
        foot.ToolTip = Store.Setup.Command;
        foot.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(foot, Dock.Bottom);
        var top = Value(shown, old == null ? null : last, 48, 19, 4);
        DockPanel.SetDock(top, Dock.Top);
        var body = new DockPanel { LastChildFill = true, Children = { foot, top } };
        var left = CodeRooms.LargeBody - 24 - (old == null ? 71.0 : 88);
        if (chart)
        {
            // Without many lines the chart gets their room.
            var height = Math.Clamp(left - 48 - lines.Count * 20, 56, 150);
            var line = CodeRooms.Chart(Shape(), height, Span(), Range());
            line.Margin = new Thickness(0, 12, 0, 0);
            DockPanel.SetDock(line, Dock.Top);
            body.Children.Add(line);
            left -= height + 30;
        }
        if (Lines(lines.TakeLast(Math.Max(1, (int)((left - 18) / 20))), 11) is { } words)
        {
            var rule = CodeRooms.Hairline(12, 10);
            DockPanel.SetDock(rule, Dock.Top);
            body.Children.Add(rule);
            words.VerticalAlignment = VerticalAlignment.Top;
            body.Children.Add(words);
        }
        else body.Children.Add(new Border());
        return W.Frame(header, body);
    }

    /// <summary>The value, how old it is, and what went wrong since.</summary>
    private StackPanel Value(CommandResult r, CommandResult? failed, double size, double small, int lines)
    {
        var color = r.Problem != null || r.Alert ? Ui.Alert : Ui.Primary;
        var text = r.Problem ?? r.Hero;
        UIElement hero;
        if (text.Length == 0) hero = Ui.Text("No output", small, Ui.Secondary, FontWeights.SemiBold, Ui.Display);
        else if (text.Length <= 12) hero = CodeRooms.Hero(text, r.Problem == null ? Store.Setup.Unit : null, size, color);
        else { var t = W.Wrapped(text, small, color, lines); (t.FontWeight, t.FontFamily) = (FontWeights.SemiBold, Ui.Display); hero = t; }
        if (failed != null) hero.Opacity = 0.5;
        var ago = DateText.Short(r.At);
        var age = Ui.Text(ago == "now" ? "Just now" : $"{ago} ago", 11, Ui.Secondary);
        return W.Stack(2, hero, failed?.Problem is { } problem ? Ui.Text(problem, 11.5, Ui.Alert, FontWeights.SemiBold) : null, age);
    }

    private static FrameworkElement? Lines(IEnumerable<string> lines, double size)
    {
        List<UIElement?> all = [.. lines.Select(l => { var t = Ui.Text(l, size, Ui.Secondary, family: Mono); t.ToolTip = l; return t; })];
        return all.Count == 0 ? null : W.Stack(size > 10 ? 5 : 3, [.. all]);
    }

    /// <summary>The numbers from just under their lowest, or a change of a few percent wouldn't show. Range says what they are.</summary>
    private List<double> Shape()
    {
        double low = Store.History.Min(), high = Store.History.Max(), under = high == low ? 1 : (high - low) * 0.25;
        return [.. Store.History.Select(v => v - low + under)];
    }

    /// <summary>How long the chart goes back.</summary>
    private string Span()
    {
        var s = (Store.History.Count - 1.0) * Store.Setup.Seconds;
        return s < 3600 ? $"{Math.Max(1, Math.Round(s / 60))} min ago" : s < 86_400 * 2 ? $"{Math.Round(s / 3600)} h ago" : $"{Math.Round(s / 86_400)} days ago";
    }

    private string Range()
    {
        static string F(double v) => Math.Abs(v) < 1000 ? v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : Format.Compact(v);
        double low = Store.History.Min(), high = Store.History.Max();
        return low == high ? $"always {F(low)}" : $"{F(low)} to {F(high)}";
    }

    private static string Every(int seconds) => Times.FirstOrDefault(t => t.Seconds == seconds).Title ?? $"{seconds} seconds";

    // ---- Options

    private static readonly (int Seconds, string Title)[] Times =
        [(5, "5 seconds"), (10, "10 seconds"), (30, "30 seconds"), (60, "minute"), (300, "5 minutes"), (900, "15 minutes"), (1800, "30 minutes"), (3600, "hour")];

    private sealed class Draft { public required CommandSetup Setup; }
    private static DraftOptions<Draft>? _options;

    public static UIElement Options(MyCommandStore store) => (_options ??= new(() => new Draft { Setup = store.Setup }, (d, draw) => Form(store, d, draw))).Make();

    private static StackPanel Form(MyCommandStore store, Draft d, Action draw)
    {
        var save = O.Button("Save and run", () => { store.Change(d.Setup); draw(); }, primary: true);
        var state = O.Note("");
        state.VerticalAlignment = VerticalAlignment.Center;
        void Edit(CommandSetup next)
        {
            d.Setup = next;
            var changed = store.Setup != next;
            state.Text = changed ? "Not saved" : "";
            save.IsEnabled = changed && !(next.IsEmpty && store.Setup.IsEmpty);
        }
        Edit(d.Setup);

        var command = O.Field("Get-Date", d.Setup.Command, t => Edit(d.Setup with { Command = t }));
        command.AcceptsReturn = true;
        command.TextWrapping = TextWrapping.Wrap;
        command.FontFamily = Mono;
        command.FontSize = 12;
        command.MinHeight = 52;
        command.MaxHeight = 110;
        command.MaxLength = 8000;
        var unit = O.Field("Unit", d.Setup.Unit, t => Edit(d.Setup with { Unit = t.Trim() }));
        unit.Width = 90;
        unit.MaxLength = 12;
        var label = O.Field("Label", d.Setup.Label, t => Edit(d.Setup with { Label = t.Trim() }));
        label.MaxLength = 40;
        var alert = O.Field("error", d.Setup.Alert, t => Edit(d.Setup with { Alert = t }));
        alert.Width = 150;
        return O.Stack(
            W.Stack(5, O.Note("Command"), command, O.Note("Runs in PowerShell, from your home folder. The first line it prints is the big value.")),
            W.Split(label, unit),
            O.Pick("Run every", Times, d.Setup.Seconds, s => Edit(d.Setup with { Seconds = s })),
            O.Setting("Alert when it contains", null, alert),
            O.Pick("Start from", CommandSetup.Presets.Select(p => ((CommandSetup?)p.Setup, p.Name)).Prepend((null, "Choose…")), null, p => { if (p != null) { d.Setup = p; draw(); } }),
            W.Split(save, state),
            O.Note("Nothing runs until you save. A command is stopped after 30 seconds. It's kept in this app's settings, so leave passwords out of it."));
    }
}
