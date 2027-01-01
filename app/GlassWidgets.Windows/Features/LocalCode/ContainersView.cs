using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GlassWidgets.Features.LocalCode;

namespace GlassWidgets.Windows.Features.LocalCode;

internal sealed class ContainersView(ContainersStore store) : FeatureView<ContainersStore>(store)
{
    private int _page;

    protected override UIElement Build()
    {
        if (Store.HasList && Store.Containers.FirstOrDefault(c => c.Id == Store.Open) is { } open) return Page(open);
        var list = Store.Containers;
        var up = list.Count(c => c.State == "running");
        return W.Frame(W.HeaderNamed("Containers", "package", Store.HasList && list.Count > 0 ? W.Quiet($"{up} of {list.Count} running{(Store.Place is { } p ? " " + p : "")}") : null), Body(), 7);
    }

    /// <summary>Small: how many run and whether one is in trouble. Large: two lines for each, and a full page for one.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        var list = Store.Containers;
        if (room == Room.Large && Store.HasList && list.FirstOrDefault(c => c.Id == Store.Open) is { } open) return LargePage(open);
        if (!Store.HasList || list.Count == 0) return W.Frame(W.HeaderNamed("Containers", "package"), Nothing(room));
        var up = list.Count(c => c.State == "running");
        var troubled = list.Where(c => c.Troubled).ToList();
        if (room == Room.Small)
        {
            var caption = troubled.Count > 1 ? $"{troubled.Count} need a look" : troubled.Count == 1 ? CodePath.Short(troubled[0].Name, 18) : up == 0 ? "all stopped" : "running";
            var detail = troubled.Count == 1 ? troubled[0].Summary : Store.State == ContainersStore.Phase.Failed ? "Docker isn't answering" : up < list.Count ? $"{list.Count - up} stopped" : Store.Place;
            var lights = new WrapPanel();
            foreach (var c in list.Take(16)) { var dot = W.Dot(Light(c), 9); dot.Margin = new Thickness(0, 0, 6, 6); dot.ToolTip = $"{c.Name}, {c.Summary}"; lights.Children.Add(dot); }
            lights.Margin = new Thickness(0, 3, 0, 0);
            return CodeRooms.Small(W.HeaderNamed("Containers", "package"), lights, CodeRooms.Hero($"{up}", $"of {list.Count}"), caption, detail, troubled.Count > 0);
        }
        var stats = CodeRooms.Stats(($"{up}", "running", false), ($"{list.Count(c => !c.Running)}", "stopped", false), ($"{troubled.Count}", "in trouble", true));
        return CodeRooms.Page(W.HeaderNamed("Containers", "package", Store.Place is { } p ? W.Quiet(p) : null), stats,
            CodeRooms.List(list, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, n => { _page = n; Rebuild(); }, Tall, Row, Footer, Store.Note.Text != null ? Store.Note.Alert : Store.State != ContainersStore.Phase.Ready));
    }

    private UIElement Nothing(Room room)
    {
        if (Store.Note.Text is { } said && Store.State == ContainersStore.Phase.NotRunning) return CodeRooms.State(room, "package", said + ".");
        return Store.State switch
        {
            ContainersStore.Phase.Loading => CodeRooms.Waiting(room, "Asking Docker"),
            ContainersStore.Phase.Missing => CodeRooms.State(room, "package", "Docker isn't installed", "This widget shows the containers of Docker Desktop and anything else with the docker command.", CodeRooms.Next("Get Docker", () => OpenIn.Url(CommandTool.Docker.Website))),
            ContainersStore.Phase.NotRunning => CodeRooms.State(room, "moon", "Docker isn't running", "Your containers show up here once it is.", Store.App == null ? null : CodeRooms.Next("Start Docker", Store.StartDocker)),
            ContainersStore.Phase.Failed => CodeRooms.State(room, "warning", room == Room.Small ? "Couldn't check Docker" : Store.Why, null, CodeRooms.Next("Try again", Store.RefreshNow)),
            _ => CodeRooms.State(room, "package", "No containers", "They show up here when you run one."),
        };
    }

    private FrameworkElement Tall(Container c)
    {
        void Show() => Store.Show(c.Id);
        var image = c.Image.Length > 0 && c.Image != c.Name ? $"{c.Image} · " : "";
        return CodeRooms.Tall(CodeRooms.Light(W.Dot(Light(c), 8)), c.Name, Store.Busy(c) ?? image + c.Summary, Show, $"{c.Name}\n{c.Image}\n{c.Status}", c.Running, c.Troubled && Store.Busy(c) == null,
            QuickButton(c), W.Flat(Icons.Make("chevronRight", 9, Ui.Tertiary), Show, $"More about {c.Name}"));
    }

    /// <summary>Everything known about one container.</summary>
    private DockPanel LargePage(Container c)
    {
        var dot = W.Dot(Light(c), 9);
        dot.Margin = new Thickness(1, 2, 9, 0);
        var name = new DockPanel { Children = { dot, Ui.Text(c.Name, 20, null, FontWeights.SemiBold, Ui.Display) } };
        var said = Ui.Text(c.Status, 12, c.Troubled ? Ui.Alert : Ui.Secondary);
        List<UIElement?> facts = [CodeRooms.Hairline(), CodeRooms.Fact("Image", c.Image)];
        if (c.Project is { } project) facts.Add(CodeRooms.Fact("Project", project));
        if (c.State == "running") { facts.Add(CodeRooms.Fact("Processor", c.Cpu ?? "Measuring")); facts.Add(CodeRooms.Fact("Memory", c.Memory ?? "Measuring")); }
        if (c.Ports.Count > 0) facts.Add(CodeRooms.Fact("Ports", string.Join(", ", c.Ports.Take(6).Select(p => p.Host == p.Inside ? $"{p.Host}" : $"{p.Host} to {p.Inside}")) + (c.Ports.Count > 6 ? "…" : "")));
        facts.Add(CodeRooms.Hairline());
        var buttons = Buttons(c);
        var body = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(buttons, Dock.Bottom);
        body.Children.Add(buttons);
        var top = W.Stack(0, name, said, W.Stack(7, [.. facts]));
        ((FrameworkElement)top.Children[1]).Margin = new Thickness(0, 2, 0, 0);
        ((FrameworkElement)top.Children[2]).Margin = new Thickness(0, 14, 0, 0);
        top.VerticalAlignment = VerticalAlignment.Top;
        body.Children.Add(top);
        return W.Frame(PageHeader(c), body, 12);
    }

    private UIElement Body() => Store.State switch
    {
        ContainersStore.Phase.Loading => W.Hint("Asking Docker…"),
        ContainersStore.Phase.Missing => W.Hint("Docker isn't installed. This widget shows the containers of Docker Desktop and anything else with the docker command.", "Get Docker", () => OpenIn.Url(CommandTool.Docker.Website)),
        ContainersStore.Phase.NotRunning when Store.Note.Text is { } said => W.Hint(said + "."),
        ContainersStore.Phase.NotRunning => W.Hint("Docker isn't running. Your containers show up here once it is.", Store.App == null ? null : "Start Docker", Store.StartDocker),
        ContainersStore.Phase.Failed when Store.Containers.Count == 0 => W.Hint(Store.Why + ".", "Try again", Store.RefreshNow),
        _ when Store.Containers.Count == 0 => W.Empty("package", "No containers", "They show up here when you run one."),
        _ => LocalParts.Rows(Store.Containers, _page, p => { _page = p; Rebuild(); }, Row, Footer, Store.Note.Text != null ? Store.Note.Alert : Store.State != ContainersStore.Phase.Ready),
    };

    private string? Footer
    {
        get
        {
            if (Store.Note.Text is { } note) return note;
            if (Store.State != ContainersStore.Phase.Failed) return null;
            var age = Store.Updated is { } at ? DateText.Short(at) : "now";
            return age == "now" ? Store.Why : $"{Store.Why}. This is from {age} ago";
        }
    }

    private static Brush Light(Container c) => c.Troubled ? Ui.Alert : c.State == "running" ? Ui.Primary : Ui.Tertiary;
    private void Open(ContainerPort p) { if (!Store.IsSample) OpenIn.Url("http://" + Store.Address(p)); }

    /// <summary>Start, or its first port: to open when it's a page, to copy when it isn't.</summary>
    private Button? QuickButton(Container c)
    {
        if (Store.Busy(c) != null) return null;
        if (!c.Running) return W.Chip("Start", () => Store.Perform("start", c));
        if (c.Ports.Count == 0) return null;
        var port = c.Ports[0];
        return port.IsWeb ? W.Chip($":{port.Host}", () => Open(port), tip: $"Open http://{Store.Address(port)}") : LocalParts.CopyChip($":{port.Host}", Store.Address(port), $"Copy {Store.Address(port)}");
    }

    private FrameworkElement Row(Container c)
    {
        void Show() => Store.Show(c.Id);
        return W.Row(c.Name, Store.Busy(c) ?? c.Summary, Mark.Colored(Light(c)), strong: c.Running, onClick: Show, tip: $"{c.Name}\n{c.Image}\n{c.Status}",
            trailing: [QuickButton(c), W.Flat(Icons.Make("chevronRight", 8, Ui.Tertiary), Show, $"More about {c.Name}")]);
    }

    private DockPanel PageHeader(Container c)
    {
        var back = W.Flat(W.Line(6, Icons.Make("chevronLeft", 10, Ui.Secondary), Ui.Label("Containers")), () => Store.Show(null), "Back to all containers");
        back.HorizontalAlignment = HorizontalAlignment.Left;
        var header = W.Split(back, (Store.Busy(c) ?? Store.Place) is { } text ? W.Quiet(text) : null);
        header.Height = 16;
        return header;
    }

    private DockPanel Page(Container c)
    {
        var name = new DockPanel();
        var dot = W.Dot(Light(c));
        dot.Margin = new Thickness(0, 1, 7, 0);
        name.Children.Add(dot);
        name.Children.Add(Ui.Text(c.Name, 14, null, FontWeights.SemiBold));

        List<string> facts = [c.Summary];
        if (c is { State: "running", Cpu: { } cpu }) facts.Add(cpu + " cpu");
        if (c is { State: "running", Memory: { } memory }) facts.Add(memory);
        facts.Add(c.Image);

        var buttons = Buttons(c);
        DockPanel.SetDock(buttons, Dock.Bottom);
        var body = new DockPanel { LastChildFill = true };
        body.Children.Add(buttons);
        var top = W.Stack(5, name, W.Quiet(string.Join(" · ", facts)));
        top.VerticalAlignment = VerticalAlignment.Top;
        body.Children.Add(top);
        return W.Frame(PageHeader(c), body, 7);
    }

    /// <summary>What can be done with one container, and its logs.</summary>
    private StackPanel Buttons(Container c)
    {
        List<UIElement?> actions = [];
        if (c.Running)
        {
            if (c.Ports.Count > 0)
            {
                var port = c.Ports[0];
                actions.Add(port.IsWeb ? W.Chip($"Open :{port.Host}", () => Open(port), prominent: true) : LocalParts.CopyChip("Copy " + Store.Address(port), Store.Address(port), $"Copy {Store.Address(port)}"));
            }
            actions.Add(Confirm("restart." + c.Id, "Restart", () => Store.Perform("restart", c)));
            actions.Add(c.DeletesItself == true
                ? Confirm("delete." + c.Id, "Stop and delete", () => Store.Perform("stop", c), "Delete it?", "Started with --rm, so Docker deletes it and its data when it stops")
                : Confirm("stop." + c.Id, "Stop", () => Store.Perform("stop", c)));
        }
        else actions.Add(W.Chip("Start", () => Store.Perform("start", c), prominent: true));

        string[] logs = ["docker", .. Store.Place == null ? [] : Docker.On(Store.ContextName), "logs", "-f", "--tail", "200", c.Name];
        var more = new DockPanel { LastChildFill = true };
        var copy = W.Line(6, W.Chip("Copy logs", () => Store.CopyLogs(c), tip: "Copies the last 200 lines"), LocalParts.CopyChip("Copy logs command", string.Join(" ", logs.Select(Shell.Quote)), "Follows the logs in a terminal"));
        more.Children.Add(copy);
        var note = Ui.Text(Store.Note.Text ?? "", 10.5, Store.Note.Alert ? Ui.Alert : Ui.Secondary);
        note.Margin = new Thickness(8, 0, 0, 0);
        note.VerticalAlignment = VerticalAlignment.Center;
        note.ToolTip = Store.Note.Text;
        more.Children.Add(note);

        return W.Stack(7, W.Line(6, [.. actions]), more);
    }
}
