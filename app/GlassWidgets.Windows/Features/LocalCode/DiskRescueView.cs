using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.LocalCode;

namespace GlassWidgets.Windows.Features.LocalCode;

internal sealed class DiskRescueView(DiskRescueStore store) : FeatureView<DiskRescueStore>(store)
{
    private const int PerPage = 3;
    private int _page;
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(60);

    protected override UIElement Build()
    {
        var all = new DockPanel { LastChildFill = true };
        var space = Space();
        DockPanel.SetDock(space, Dock.Top);
        all.Children.Add(space);
        all.Children.Add(Folders());
        return W.Frame(W.HeaderNamed("Disk Space Rescue", "disk", [.. Side()]), all, 3);
    }

    /// <summary>When it last looked, and a button to look again.</summary>
    private List<UIElement?> Side()
    {
        List<UIElement?> side = [];
        if (Store.Scanning is { } scanning)
        {
            side.Add(W.Quiet($"Checking {scanning}"));
            side.Add(W.IconButton("x", "Stop looking for today", Store.StopLooking, 9));
        }
        else if (Store.Clearing == null)
        {
            if (Store.ScannedAt is { } at) side.Add(Ui.Text(DateText.Short(at) is var age && age == "now" ? "Checked now" : $"Checked {age} ago", 10.5, Ui.Tertiary));
            side.Add(W.IconButton("refresh", "Look again", () => Store.Look(byHand: true)));
        }
        return side;
    }

    /// <summary>Small: the space that's free. Large: every folder worth clearing, with room to say what's in it.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        var (value, unit) = Store.Free is { } f && DiskRescueStore.Size(f).Split(' ') is [var n, var u] ? (n, u) : ("–", null);
        var color = Store.IsLow ? Ui.Alert : Ui.Primary;
        if (room == Room.Small)
        {
            var bar = W.MeterBar(Store.Used ?? 0, 8, Store.IsLow ? Ui.Alert : null);
            bar.Margin = new Thickness(0, 6, 0, 0);
            var clear = Store.Note.Text is null && Store.Clearable > 0 && Store.Scanning == null ? $"{DiskRescueStore.Size(Store.Clearable)} to clear" : null;
            return CodeRooms.Small(W.HeaderNamed("Disk space", "disk"), bar, CodeRooms.Hero(value, unit, color: color), Store.Total is { } all ? $"free of {DiskRescueStore.Size(all)}" : "free",
                Store.Clearing != null ? "Clearing" : Store.Scanning != null ? "Looking through folders" : clear ?? (Store.ScannedAt != null ? "Nothing big to clear" : "Not checked yet"), tip: clear == null ? null : "Make the widget bigger to clear folders");
        }
        var note = Store.Note;
        var hero = new DockPanel { LastChildFill = true };
        var free = CodeRooms.Hero(value, unit, 40, color);
        hero.Children.Add(free);
        var right = W.Stack(1, Ui.Text(Store.Total is { } total ? $"free of {DiskRescueStore.Size(total)}" : "", 11.5, Ui.Secondary), Ui.Text(Store.Clearable > 0 ? $"{DiskRescueStore.Size(Store.Clearable)} to clear" : Store.Used is { } used ? $"{Format.Percent(used)} used" : "", 11.5, Ui.Primary, FontWeights.SemiBold));
        foreach (TextBlock t in right.Children) t.TextAlignment = TextAlignment.Right;
        right.HorizontalAlignment = HorizontalAlignment.Right;
        right.VerticalAlignment = VerticalAlignment.Bottom;
        right.Margin = new Thickness(8, 0, 0, 6);
        hero.Children.Add(right);
        var top = W.Stack(6, hero, W.MeterBar(Store.Used ?? 0, 8, Store.IsLow ? Ui.Alert : null));
        UIElement list;
        if (Store.Items.Count > 0) list = CodeRooms.List(Store.Items, CodeRooms.LargeBody - 72, _page, p => { _page = p; Rebuild(); }, Tall, Row, note.Text, note.Alert);
        else if (Store.Scanning != null) list = CodeRooms.Waiting(room, "Adding up the big folders");
        else if (Store.ScannedAt != null) list = CodeRooms.State(room, "check", "Nothing big to clear", note.Text ?? "Caches and downloads that take more than 50 MB show up here.");
        else list = CodeRooms.State(room, "folder", "Find space to clear", "Looks for caches that your tools make again by themselves.", CodeRooms.Next("Look for big folders", () => Store.Look(byHand: true)));
        return CodeRooms.Page(W.HeaderNamed("Disk Space Rescue", "disk", [.. Side()]), top, list, 14);
    }

    private FrameworkElement Tall(CleanupItem item)
    {
        var t = item.Target;
        return CodeRooms.Tall(null, t.Title, t.Kind == CleanupKind.ShowOnly ? "Download again if removed" : t.About, t.Kind == CleanupKind.Docker ? null : () => { if (!Store.IsSample) OpenIn.Explorer(t.Path); }, t.About + ".", right: [W.Number(DiskRescueStore.Size(item.Bytes), 12, Ui.Primary), Action(item)]);
    }

    private StackPanel Space()
    {
        var free = W.Number(Store.Free is { } f ? DiskRescueStore.Size(f) : "–", 20, Store.IsLow ? Ui.Alert : Ui.Primary);
        var note = Store.Note;
        var of = W.Quiet(Store.Total is not { } total ? "" : note is { Text: not null, Alert: true } ? "free" : $"free of {DiskRescueStore.Size(total)}");
        of.Margin = new Thickness(5, 0, 0, 3);
        of.VerticalAlignment = VerticalAlignment.Bottom;
        var line = new DockPanel { LastChildFill = true, Height = 27 };
        line.Children.Add(free);
        line.Children.Add(of);
        var right = note.Text is { } said ? Ui.Text(said, 10.5, note.Alert ? Ui.Alert : Ui.Primary) : W.Quiet(Store.Clearable > 0 ? $"{DiskRescueStore.Size(Store.Clearable)} to clear" : "");
        right.HorizontalAlignment = HorizontalAlignment.Right;
        right.VerticalAlignment = VerticalAlignment.Bottom;
        right.Margin = new Thickness(8, 0, 0, 3);
        right.ToolTip = note.Text != null && Store.Recycled ? "Empty the Recycle Bin to get the space back" : note.Text;
        line.Children.Add(right);
        return W.Stack(3, line, W.MeterBar(Store.Used ?? 0));
    }

    private UIElement Folders()
    {
        var all = Store.Items;
        if (all.Count == 0)
        {
            UIElement calm = Store.Scanning != null ? Ui.Text("Adding up the big folders", 12, Ui.Secondary) : Store.ScannedAt != null ? Ui.Text("Nothing big to clear", 12, Ui.Secondary)
                : W.Chip("Look for big folders", () => Store.Look(byHand: true), prominent: true);
            ((FrameworkElement)calm).VerticalAlignment = VerticalAlignment.Center;
            return calm;
        }
        int pages = (all.Count + PerPage - 1) / PerPage, at = Math.Min(_page, pages - 1), more = all.Count - (at + 1) * PerPage;
        var body = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 4, 0, 0) };
        if (pages > 1)
        {
            var next = W.Flat(W.Quiet(more > 0 ? $"+{more} more" : "Back to the biggest"), () => { _page = (at + 1) % pages; Rebuild(); }, "Next page");
            next.Height = 13;
            next.HorizontalAlignment = HorizontalAlignment.Left;
            DockPanel.SetDock(next, Dock.Bottom);
            body.Children.Add(next);
        }
        var rows = W.Stack(1, [.. all.Skip(at * PerPage).Take(PerPage).Select(Row)]);
        rows.VerticalAlignment = VerticalAlignment.Top;
        body.Children.Add(rows);
        return body;
    }

    private FrameworkElement Row(CleanupItem item)
    {
        var t = item.Target;
        // Keeps the word that says what will be cleared when a project has a long name.
        var title = t.Title.Length > 30 ? $"{t.Title[..17]}…{t.Title[^12..]}" : t.Title;
        return W.Row(title, t.Kind == CleanupKind.ShowOnly ? "download again if removed" : null, value: DiskRescueStore.Size(item.Bytes), strong: false,
            onClick: t.Kind == CleanupKind.Docker ? null : () => { if (!Store.IsSample) OpenIn.Explorer(t.Path); }, tip: t.About + ".", trailing: Action(item));
    }

    private UIElement? Action(CleanupItem item) => Store.Clearing == item.Target.Id ? W.Quiet("Clearing") : item.Target.IsClearable ? Clear(item)
        : item.Target.Kind == CleanupKind.Settings ? W.Chip("Open Settings", () => { if (!Store.IsSample) OpenIn.Settings("storagesense"); }) : null;

    private Button Clear(CleanupItem item)
    {
        var b = Confirm("clear." + item.Target.Id, "Clear", () => Store.Clear(item), item.Target.Kind is CleanupKind.Recycle or CleanupKind.Project ? "Recycle?" : "Delete?", item.Target.About + ".");
        b.IsEnabled = Store.Clearing == null;
        return b;
    }

    // ---- Options

    private static string? _problem;

    public static UIElement Options(DiskRescueStore store)
    {
        List<UIElement?> parts = [O.Title("Old projects")];
        foreach (var project in store.Projects)
        {
            var name = Ui.Text(CodePath.Short(CodePath.Tidy(project, AppPaths.Home), 44), 12.5);
            name.ToolTip = project;
            name.VerticalAlignment = VerticalAlignment.Center;
            parts.Add(W.Split(name, LocalParts.SmallIcon("x", $"Take {CodePath.Name(project)} off the list", () => store.RemoveProject(project))));
        }
        var problem = O.Text("", 11.5, Ui.Alert);
        void Say() { problem.Text = _problem ?? ""; problem.Visibility = _problem == null ? Visibility.Collapsed : Visibility.Visible; }
        Say();
        problem.Unloaded += (_, _) => _problem = null;
        parts.Add(O.Button("Add a project folder", () =>
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose a project you don't work on now. Only its node_modules folder can be cleared." };
            if (dialog.ShowDialog() != true) return;
            _problem = store.AddProject(dialog.FolderName);
            Say();
        }));
        parts.Add(problem);
        parts.Add(O.Note("Looks through a fixed list of caches once a day while the widget is visible, or when you press the arrow. Clear asks the tool to empty its own cache, which deletes it right away, or moves the folder to the Recycle Bin. Tools download or make those things again. Models are only listed."));
        return O.Stack([.. parts]);
    }
}
