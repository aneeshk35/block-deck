using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GlassWidgets.Features.LocalCode;

namespace GlassWidgets.Windows.Features.LocalCode;

internal sealed class WorktreesView(WorktreesStore store) : FeatureView<WorktreesStore>(store)
{
    private int _page;

    protected override UIElement Build()
    {
        if (Store.Scan is not { } scan) return W.Frame(W.HeaderNamed("Worktrees", "branch"), W.Hint("Looking through your projects…"), 7);
        if (scan.Missing != CodeScan.Lack.None) return W.Frame(W.HeaderNamed("Worktrees", "branch"), ProjectFolders.Missing(scan, "worktrees"), 7);
        UIElement body;
        if (Store.Linked == 0)
            body = W.Empty(scan.Caveat == null ? "branch" : "question", scan.Caveat ?? (scan.Unseen > 0 ? $"No extra worktrees in {scan.Projects}" : "No extra worktrees"),
                Store.Note.Text ?? (scan.LeftOut is { } left ? left + "." : $"Looked in {scan.Projects}."));
        else
        {
            var note = Store.Note.Text ?? scan.Caveat ?? scan.LeftOut;
            body = LocalParts.Rows(Store.Rows, _page, p => { _page = p; Rebuild(); }, Row, note, Store.Note is { Text: not null, Alert: true },
                note != null && Store.Note.Text == null ? () => LocalParts.ShowOptions("worktrees") : null);
        }
        return W.Frame(W.HeaderNamed("Worktrees", "branch", Store.Safe > 0 ? W.Quiet($"{Store.Safe} safe to delete") : null), body, 7);
    }

    /// <summary>Small: how many can go. Large: a strip of numbers and two lines for each worktree.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        var header = W.HeaderNamed("Worktrees", "branch");
        if (ProjectFolders.NotReady(Store.Scan, room, "worktrees") is { } wait) return W.Frame(header, wait);
        var scan = Store.Scan!;
        if (Store.Linked == 0)
            return W.Frame(header, CodeRooms.State(room, scan.Caveat != null ? "question" : scan.Unseen > 0 ? "folder" : "check", scan.Caveat ?? "No extra worktrees", Store.Note.Text ?? (scan.LeftOut is { } left ? left + "." : $"Looked in {scan.Projects}.")));
        if (room == Room.Small)
        {
            var lights = new WrapPanel { Margin = new Thickness(0, 3, 0, 0) };
            foreach (var r in Store.Rows.Where(r => !r.IsMain).Take(16)) { var i = Icons.Make(r.Agent ? "robot" : r.Verdict.Safe ? "check" : "branch", 13, r.Verdict.Safe ? Ui.Primary : Ui.Tertiary); i.Margin = new Thickness(0, 0, 9, 6); i.ToolTip = $"{r.Name}, {r.Verdict.Text}"; lights.Children.Add(i); }
            return Store.Safe > 0 ? CodeRooms.Small(header, lights, CodeRooms.Hero($"{Store.Safe}", $"of {Store.Linked}"), "safe to delete", Store.Note.Text ?? $"{Store.Linked - Store.Safe} still needed")
                : CodeRooms.Small(header, lights, CodeRooms.Hero($"{Store.Linked}"), Store.Linked == 1 ? "worktree in use" : "worktrees in use", Store.Note.Text ?? "Nothing to clean up");
        }
        var note = Store.Note.Text ?? scan.Caveat ?? scan.LeftOut;
        var stats = CodeRooms.Stats(($"{Store.Safe}", "safe to delete", false), ($"{Store.Rows.Count(r => r.Agent)}", "with an agent", false), ($"{Store.Rows.Count(r => !r.IsMain && !r.Agent && !r.Verdict.Safe)}", "still needed", false));
        return CodeRooms.Page(header, stats, CodeRooms.List(Store.Rows, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, p => { _page = p; Rebuild(); }, Tall, Row, note, Store.Note is { Text: not null, Alert: true },
            note != null && Store.Note.Text == null ? () => LocalParts.ShowOptions("worktrees") : null));
    }

    private FrameworkElement Tall(WorktreeRow r) => CodeRooms.Tall(CodeRooms.Icon(IconOf(r)), r.Name, $"{r.Repo} · {r.Verdict.Text}", () => { if (!Store.IsSample) OpenIn.Editor(r.Path); }, TipOf(r), !r.IsMain, right: ActionOf(r));

    private static string IconOf(WorktreeRow r) => r.Agent ? "robot" : r.IsMain ? "home" : r.Verdict.Safe ? "check" : "branch";
    private static string TipOf(WorktreeRow r) => $"{r.Name}\n{CodePath.Tidy(r.Path, AppPaths.Home)}\n{r.Verdict.Text}";
    private UIElement? ActionOf(WorktreeRow r) => Store.IsRemoving(r) ? W.Quiet("Removing") : r.Verdict.Safe ? Confirm("remove." + r.Path, "Remove", () => Store.Remove(r)) : null;

    private FrameworkElement Row(WorktreeRow r)
    {
        var name = CodePath.Short(r.Name, 24);
        // The verdict matters more than the project's name when there isn't room for both.
        var detail = name.Length + r.Repo.Length + r.Verdict.Text.Length <= (r.Verdict.Safe ? 36 : 46) ? r.Repo : null;
        var verdict = W.Quiet(r.Verdict.Text);
        verdict.MaxWidth = 170;
        return W.Row(name, detail, Mark.Of(IconOf(r)), strong: !r.IsMain, onClick: () => { if (!Store.IsSample) OpenIn.Editor(r.Path); },
            tip: TipOf(r), trailing: [verdict, ActionOf(r)]);
    }
}

internal sealed class UnpushedView(UnpushedStore store) : FeatureView<UnpushedStore>(store)
{
    private int _page;
    protected override TimeSpan? Tick => TimeSpan.FromSeconds(60);

    protected override UIElement Build()
    {
        if (Store.Scan is not { } scan) return W.Frame(W.HeaderNamed("Unpushed work", "cloud"), W.Hint("Looking through your projects…"), 7);
        if (scan.Missing != CodeScan.Lack.None) return W.Frame(W.HeaderNamed("Unpushed work", "cloud"), ProjectFolders.Missing(scan, "unpushed"), 7);
        if (Store.Rows.Count == 0)
        {
            // A tick is only for when everything was looked at.
            var detail = scan.LeftOut is { } left ? left + "." : scan.Caveat == null ? $"Looked in {scan.Projects}." : scan.Repos.Count == 0 ? null : "The rest is pushed.";
            return W.Frame(W.HeaderNamed("Unpushed work", "cloud"), W.Empty(scan.Caveat != null ? "question" : scan.Unseen > 0 ? "folder" : "check", scan.Caveat ?? (scan.Unseen > 0 ? $"Nothing to push in {scan.Projects}" : "Everything is pushed"), detail), 7);
        }
        var note = scan.Caveat ?? scan.LeftOut;
        return W.Frame(W.HeaderNamed("Unpushed work", "cloud", W.Quiet($"{Store.Rows.Count} to look at")),
            LocalParts.Rows(Store.Rows, _page, p => { _page = p; Rebuild(); }, Row, note, noteAction: note == null ? null : () => LocalParts.ShowOptions("unpushed")), 7);
    }

    /// <summary>Small: how many projects, and the oldest. Large: what it adds up to, and two lines for each.</summary>
    protected override UIElement? Build(Room room)
    {
        if (room == Room.Medium) return null;
        var header = W.HeaderNamed("Unpushed work", "cloud");
        if (ProjectFolders.NotReady(Store.Scan, room, "unpushed") is { } wait) return W.Frame(header, wait);
        var scan = Store.Scan!;
        if (Store.Rows.Count == 0)
            return W.Frame(header, CodeRooms.State(room, scan.Caveat != null ? "question" : scan.Unseen > 0 ? "folder" : "check", scan.Caveat ?? (scan.Unseen > 0 ? "Nothing to push here" : "Everything is pushed"), scan.LeftOut is { } left ? left + "." : scan.Caveat == null ? $"Looked in {scan.Projects}." : null));
        var oldest = Store.Rows[0];
        var age = oldest.Since is { } since ? DateText.Short(since) : null;
        if (room == Room.Small)
            return CodeRooms.Small(header, null, CodeRooms.Hero($"{Store.Rows.Count}"), Store.Rows.Count == 1 ? oldest.Title : "projects to push", Store.Rows.Count == 1 ? oldest.Detail : age == null ? oldest.Title : $"{CodePath.Short(oldest.Title, 14)}, {age} old",
                open: () => { if (!Store.IsSample) OpenIn.Editor(oldest.Path); }, tip: $"Open {oldest.Title}");
        var note = scan.Caveat ?? scan.LeftOut;
        var stats = CodeRooms.Stats(($"{Store.Rows.Count}", "to look at", false), ($"{Store.Rows.Sum(r => r.Changes)}", "files changed", false), ($"{Store.Rows.Sum(r => r.Commits)}", "commits here", false), (age ?? "–", "oldest", false));
        return CodeRooms.Page(header, stats, CodeRooms.List(Store.Rows, CodeRooms.LargeBody - CodeRooms.StatsRoom, _page, p => { _page = p; Rebuild(); }, Tall, Row, note, noteAction: note == null ? null : () => LocalParts.ShowOptions("unpushed")));
    }

    private FrameworkElement Tall(UnpushedRow r) => CodeRooms.Tall(CodeRooms.Icon(r.Changes > 0 ? "edit" : r.Commits > 0 ? "upload" : "cloud"), r.Title, r.Detail, () => { if (!Store.IsSample) OpenIn.Editor(r.Path); }, $"{r.Title}\n{CodePath.Tidy(r.Path, AppPaths.Home)}\n{r.Detail}",
        right: [r.Since is { } since ? W.Number(DateText.Short(since), 12) : null, LocalParts.CopyIcon("Copy the folder's path", r.Path)]);

    private FrameworkElement Row(UnpushedRow r) => W.Row(CodePath.Short(r.Title, 24), r.Detail, value: r.Since is { } since ? DateText.Short(since) : null, onClick: () => { if (!Store.IsSample) OpenIn.Editor(r.Path); },
        tip: $"{r.Title}\n{CodePath.Tidy(r.Path, AppPaths.Home)}\n{r.Detail}", trailing: LocalParts.CopyIcon("Copy the folder's path", r.Path));
}

/// <summary>Which projects both widgets look at: the hints when there are none, and the options.</summary>
internal static class ProjectFolders
{
    /// <summary>Why the last folder they picked can't be used.</summary>
    private static string? _problem;
    private static double _scrolled;

    /// <summary>Missing for Small and Large, also while the first look isn't done. Null when there are projects to show.</summary>
    public static UIElement? NotReady(CodeScan? scan, Room room, string kind)
    {
        if (scan == null) return CodeRooms.Waiting(room, room == Room.Small ? "Looking" : "Looking through your projects");
        return scan.Missing switch
        {
            CodeScan.Lack.None => null,
            CodeScan.Lack.Git => CodeRooms.State(room, "download", "Git isn't installed", "This widget asks git about your projects.", CodeRooms.Next("Get Git", () => OpenIn.Url(CommandTool.Git.Website))),
            CodeScan.Lack.Blocked => CodeRooms.State(room, "lock", "Can't read your projects", $"Windows won't let BlockDeck read “{CodePath.Name(scan.Blocked[0])}”.", CodeRooms.Next("Choose folders", () => LocalParts.ShowOptions(kind))),
            CodeScan.Lack.Ask => CodeRooms.State(room, "cloud", "Projects in OneDrive", $"Your agents worked in {(scan.Skipped == 1 ? "a folder" : $"{scan.Skipped} folders")} in OneDrive. Looking there can make OneDrive download files.",
                CodeRooms.Next(scan.Skipped == 1 ? "Include it" : "Include them", () => LocalFolders.Change(c => c with { IncludeCloud = true }))),
            _ => CodeRooms.State(room, "folderOpen", "Choose your projects", "Projects you open with Claude Code or Codex show up here. You can also add a folder.", CodeRooms.Next("Add a folder", () => { Add(); if (_problem != null) LocalParts.ShowOptions(kind); })),
        };
    }

    public static UIElement Missing(CodeScan scan, string kind) => scan.Missing switch
    {
        CodeScan.Lack.Git => W.Hint("Git isn't installed on this PC.", "Get Git", () => OpenIn.Url(CommandTool.Git.Website)),
        CodeScan.Lack.Blocked => W.Hint($"Windows won't let BlockDeck read “{CodePath.Name(scan.Blocked[0])}”.", "Choose folders", () => LocalParts.ShowOptions(kind)),
        CodeScan.Lack.Ask => W.Hint($"Your agents worked in {(scan.Skipped == 1 ? "a folder" : $"{scan.Skipped} folders")} in OneDrive. Looking there can make OneDrive download files.",
            scan.Skipped == 1 ? "Include it" : "Include them", () => LocalFolders.Change(c => c with { IncludeCloud = true })),
        _ => W.Hint("Projects you open with Claude Code or Codex show up here. You can also add a folder.", "Add a folder", () => { Add(); if (_problem != null) LocalParts.ShowOptions(kind); }),
    };

    private static void Add()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose a project, or a folder that holds projects", Multiselect = true };
        if (dialog.ShowDialog() != true) return;
        var picked = dialog.FolderNames.Where(CodePath.IsFull).Select(CodePath.Clean).ToList();
        // Everything on a drive, or in the home folder, would take forever and isn't what anyone means.
        var fine = picked.Where(p => CodePath.Split(p).Parts.Count > 0 && !CodePath.IsInside(AppPaths.Home, p)).ToList();
        _problem = fine.Count < picked.Count ? "Pick a folder inside your home folder or a drive, not all of it." : null;
        LocalFolders.Change(c => c with { Added = [.. c.Added.Concat(fine).Distinct(StringComparer.OrdinalIgnoreCase)] });
    }

    public static UIElement Options()
    {
        var saved = LocalFolders.Saved;
        List<UIElement?> parts =
        [
            O.Note("Finds the folders Claude Code and Codex worked in, plus any you add. Used by Worktree Board and Unpushed Work. Projects you haven't used for two weeks are checked once an hour."),
            O.Toggle("Include projects in OneDrive", saved.IncludeCloud, on => LocalFolders.Change(c => c with { IncludeCloud = on }), "Looking there can make OneDrive download files. Until you turn this on, those folders aren't touched."),
            LocalParts.Line(),
            W.Split(O.Note("Folders you added"), O.Button("Add…", Add)),
        ];
        if (_problem != null) parts.Add(O.Text(_problem, 11.5, Ui.Alert));
        foreach (var path in saved.Added)
        {
            var name = Ui.Text(CodePath.Short(CodePath.Tidy(path, AppPaths.Home), 46), 12.5);
            name.ToolTip = path;
            name.VerticalAlignment = VerticalAlignment.Center;
            parts.Add(W.Split(name, LocalParts.SmallIcon("x", $"Stop looking in {path}", () => LocalFolders.Change(c => c with { Added = [.. c.Added.Where(a => a != path)] }))));
        }
        parts.Add(LocalParts.Line());
        parts.Add(O.Note("Projects"));
        if (LocalFolders.Known.Count == 0) parts.Add(O.Note("They're listed here once the widget has looked for them."));
        else
        {
            var list = W.Stack(8, [.. LocalFolders.Known.Select(p =>
            {
                var row = (FrameworkElement)O.Toggle(p.Name, !saved.Hides(p.Path), on => LocalFolders.Change(c => c with { Hidden = on ? [.. c.Hidden.Where(h => !CodePath.Same(h, p.Path))] : [.. c.Hidden, p.Path] }));
                row.ToolTip = p.Path;
                return row;
            })]);
            list.Margin = new Thickness(0, 0, 14, 0);
            // The list is made anew after every switch, so it goes back to where it was.
            var scroll = new ScrollViewer { Content = list, MaxHeight = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            var old = _scrolled;
            scroll.Loaded += (_, _) => { scroll.ScrollToVerticalOffset(old); scroll.ScrollChanged += (_, e) => _scrolled = e.VerticalOffset; };
            parts.Add(scroll);
        }
        return O.Stack([.. parts]);
    }
}
