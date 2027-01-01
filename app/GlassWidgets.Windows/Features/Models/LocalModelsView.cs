using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.Models;

namespace GlassWidgets.Windows.Features.Models;

internal sealed class LocalModelsView(LocalModelsStore store) : FeatureView<LocalModelsStore>(store)
{
    /// <summary>For the time left, which counts seconds at the end.</summary>
    protected override TimeSpan? Tick => Store.Models.Any(m => m.Until != null) ? TimeSpan.FromSeconds(5) : null;

    protected override UIElement Build() => Build(Room)!;

    protected override UIElement? Build(Room room)
    {
        var now = DateTime.UtcNow;
        var header = W.Header("localModels");
        if (Store.Models.Count == 0) return Empty(room, header);
        var total = LocalModelsStore.Gigabytes(Store.TotalBytes) + " GB";
        var count = Store.Models.Count;
        var first = Store.Models[0];
        if (room == Room.Small)
        {
            var words = count == 1
                ? W.Stack(7, W.Stack(0, M.Tip(W.Strong(first.Name), first.Name), Left(first, now)), Unload(first))
                : W.Stack(3, [.. Store.Models.Take(count > 2 ? 2 : count).Select(m => M.Tip(W.Split(W.Strong(m.Name), W.Number(LocalModelsStore.Gigabytes(m.Bytes))), m.Name)), count > 2 ? W.Quiet($"+{count - 2} more") : null]);
            return W.Frame(header, M.Ends(M.Big(total, count == 2 ? "in memory" : null, 32, 132), words), 8);
        }
        if (room == Room.Medium)
        {
            var most = count > 3 ? 2 : 3;
            var rows = Store.Models.Take(most).Select(m => (UIElement)Block(m, now, 12)).ToList();
            return W.Frame(header, M.Sides(110, 20, M.Ends(M.Big(total, "in memory", 32, 110), W.Quiet(count == 1 ? "1 model loaded" : $"{count} models loaded")),
                M.Ends(M.Share(36, rows), count > most ? W.Quiet($"+{count - most} more") : null)), 8);
        }
        var top = W.Stack(0, W.Split(M.Big(total, count == 1 ? "1 model in memory" : $"{count} models in memory", 38, 220)), M.Down(10, Parts()), M.Rule(14, 4));
        DockPanel.SetDock(top, Dock.Top);
        var shown = count > 4 ? 3 : count;
        var list = M.Share(count < 3 ? 60 : 46, Store.Models.Take(shown).Select(m => Block(m, now, 13)).Append<UIElement?>(count > shown ? M.Middle(W.Quiet($"+{count - shown} more, {LocalModelsStore.Gigabytes(Store.Models.Skip(shown).Sum(m => m.Bytes))} GB")) : null).OfType<UIElement>());
        return W.Frame(header, M.Ends(new DockPanel { Children = { top, list } }, Apps()), 10);
    }

    /// <summary>How the memory is shared out, biggest first.</summary>
    private Grid Parts()
    {
        var g = new Grid { Height = 6 };
        var i = 0;
        foreach (var m in Store.Models.Take(6))
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(m.Bytes, Store.TotalBytes * 0.03) + 1, GridUnitType.Star) });
            var part = new Border { Background = Ui.White(Math.Max(0.2, 0.92 - i * 0.24)), CornerRadius = new CornerRadius(3), Margin = new Thickness(i > 0 ? 3 : 0, 0, 0, 0), ToolTip = m.Name };
            Grid.SetColumn(part, i++);
            g.Children.Add(part);
        }
        return g;
    }

    /// <summary>Whether the two apps are there, at the bottom of the large shape.</summary>
    private StackPanel Apps() => W.Stack(5, [M.Rule(0, 4), .. LocalModelsStore.Apps.Where(Store.States.ContainsKey).Select(a =>
    {
        var state = Store.States[a];
        var port = a == LocalApp.Ollama ? Store.Ports.Ollama : Store.Ports.LmStudio;
        var words = state switch { LocalAppState.Running => $"running on port {port}", LocalAppState.NotRunning => "not running", LocalAppState.Refused => "asks for a token", _ => "not installed" };
        return W.Split(W.Line(8, W.Dot(state == LocalAppState.Running ? Ui.White(0.9) : Ui.Tertiary), W.Body(LocalModelsStore.Title(a))), W.Quiet(words));
    })]);

    private UIElement? Left(LocalModel m, DateTime now) => Store.Stuck == m.Id ? Ui.Text("still loaded", 10.5, Ui.Alert) : LocalModelsStore.Remaining(m, now) is { } words ? W.Quiet(words == "stays" ? "stays loaded" : words) : null;

    private UIElement Unload(LocalModel m) => Store.Unloading.Contains(m.Id) ? W.PulsingDot() : Confirm("unload " + m.Id, "Unload", () => Store.Unload(m), tip: "Free this memory. It loads again the next time it's used.");

    private UIElement Block(LocalModel m, DateTime now, double size)
    {
        var facts = W.Line(0, W.Number(LocalModelsStore.Gigabytes(m.Bytes) + " GB"), Left(m, now) is { } left ? W.Line(0, W.Quiet(",  "), left) : null);
        return M.Middle(W.Split(W.Stack(1, M.Tip(Ui.Text(m.Name, size, null, FontWeights.SemiBold), m.Name), facts), Unload(m)));
    }

    private UIElement Empty(Room room, FrameworkElement header)
    {
        UIElement Ask(string icon, string title, string detail, string? button = null, Action? onClick = null) => M.Ask(room, header, icon, title, detail, button, onClick);
        if (Store.States.Count == 0) return Ask("database", "Checking", "Looking for Ollama and LM Studio");
        if (Store.RunningApps is { Count: > 0 } apps) return Ask("moon", "Nothing loaded", $"{string.Join(" and ", apps.Select(LocalModelsStore.Title))} {(apps.Count == 1 ? "is" : "are")} ready. A model shows up here when it's in memory.");
        if (Store.IdleApp is not { } app) return Ask("database", "No local models", "Shows models you run with Ollama or LM Studio, and how much memory they take.", "Get Ollama", () => OpenIn.Url(CommandTool.Ollama.Website));
        var program = Store.Programs.GetValueOrDefault(app);
        if (Store.States[app] == LocalAppState.Refused) return Ask("lock", "LM Studio is locked", "Its server asks for a token, which this widget can't send.");
        if (app == LocalApp.LmStudio) return Ask("database", "LM Studio is off", "Its local server is off, or older than 0.4.", program == null ? null : "Open", () => Open(program!));
        return program == null ? Ask("database", "Ollama is off", "Start it with \"ollama serve\" in a terminal.") : Ask("database", "Ollama is off", "Open it to see which models are in memory.", "Open Ollama", () => Open(program));
    }

    /// <summary>File Explorer starts it, as a double-click would: Shell.Run stops what it started itself when the time is up.</summary>
    private void Open(string program)
    {
        _ = Task.Run(() => Shell.Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), [program]));
        W.Later(4, Store.RefreshNow);
    }

    public static UIElement Options(LocalModelsStore store) => O.Stack(
        PortField("Ollama port", store, p => p.Ollama, (p, v) => p with { Ollama = v }),
        PortField("LM Studio port", store, p => p.LmStudio, (p, v) => p with { LmStudio = v }),
        O.Note("Only change these if you moved the servers. The widget only talks to this PC."));

    /// <summary>Used on Enter, or once the field is left: half a number is another port.</summary>
    private static UIElement PortField(string title, LocalModelsStore store, Func<LocalPorts, int> get, Func<LocalPorts, int, LocalPorts> set)
    {
        string Now() => get(store.Ports).ToString(CultureInfo.InvariantCulture);
        var shown = Now();
        TextBox? box = null;
        void Apply()
        {
            // Only what was typed here. An older copy of this page mustn't put its number back when it goes away.
            if (box!.Text == shown) return;
            store.SetPorts(set(store.Ports, LocalModelsStore.Port(box.Text, get(store.Ports))));
            box.Text = shown = Now();
        }
        box = O.Field("", shown, onEnter: _ => Apply());
        box.Width = 80;
        box.LostKeyboardFocus += (_, _) => Apply();
        // Closing the window takes the field away without that.
        box.Unloaded += (_, _) => Apply();
        System.Windows.Automation.AutomationProperties.SetName(box, title);
        return O.Setting(title, null, box);
    }
}
