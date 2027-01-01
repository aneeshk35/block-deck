using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using GlassWidgets.Features.Desk;
using GlassWidgets.Windows.Features.Desk;

namespace GlassWidgets.Windows.Features.Lantern;

/// <summary>
/// The real room in a real widget on the real screen, for a little while: `--lantern-test dir`. Nothing plays and nothing
/// is asked of the network; the song is made up. It takes pictures of each shape and measures what the room costs.
/// </summary>
internal static class LanternTest
{
    private const string Lrc = "[00:01.80]there's a slow rain on the window\n[00:05.00]and the kettle's almost warm\n[00:08.10]leave your coat across the chair\n[00:12.40]we can let the evening wander\n[00:15.50]we can let the record turn\n[00:18.60]nobody needs us anywhere\n[00:22.00]\n[00:23.00]la\n[00:60.00]";

    public static async Task Run(string dir, string[] only, Action<string> say, Action<string> problem)
    {
        LanternView.InTests = true;
        Net.Stub = r => Task.FromResult<Net.Reply?>(new(200, System.Text.Encoding.UTF8.GetBytes(r.RequestUri!.AbsolutePath.EndsWith("get", StringComparison.Ordinal) ? System.Text.Json.JsonSerializer.Serialize(new { syncedLyrics = Lrc, duration = 200 }) : "[]"), []));
        void Check(bool ok, string what) { if (ok) say("ok   " + what); else problem(what); }
        var rooms = only.Length > 0 ? Enum.GetValues<Room>().Where(r => only.Contains(r.ToString(), StringComparer.OrdinalIgnoreCase)).ToArray() : Enum.GetValues<Room>();
        var store = new NowPlayingStore(false);
        var cover = Picture()!;
        MediaTrack Song(double at, bool playing, string title = "Kettle Weather") => new("Test.exe", title, "The Quiet Cartographers", "Olive Hours", 200, at, playing, 1, DateTime.UtcNow);
        store.Pretend(null, null);
        var feature = new Feature("lanternRoom", _ => store, s => new LanternView((NowPlayingStore)s));
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
        var w = new GlassWindow(feature, false, AppSettings.DefaultTint, WidgetSizes.Of(rooms[0]));
        w.MoveTo(screen.X + 60, screen.Y + 60);
        w.Show();
        w.OverDesktop = true;
        var view = (LanternView)w.Glance!;
        async Task<bool> Until(Func<bool> done, double seconds) { var c = Stopwatch.StartNew(); while (!done()) { if (c.Elapsed.TotalSeconds > seconds) return false; await Task.Delay(30); } return true; }
        void Shot(string name) => Grab(w, Path.Combine(dir, name + ".png"));
        try
        {
            await Task.Delay(700);
            Shot("1-nothing-playing");
            Check(view.StageForTest == null, "without music there is no room running");
            say("without the room: " + Cost([]));

            store.Pretend(Song(3.2, true), cover);
            var clock = Stopwatch.StartNew();
            Check(await Until(() => view.StageForTest is { Drawn: true }, 20), $"the room is there after {clock.ElapsedMilliseconds} ms");
            await Task.Delay(2600);
            foreach (var room in rooms)
            {
                w.SetSpan(WidgetSizes.Of(room));
                store.Pretend(Song(3.2, true), cover);
                await Task.Delay(3000);
                Shot($"2-playing-{room.ToString().ToLowerInvariant()}");
                await Measure($"playing, {room}", 6);
            }
            var stage = view.StageForTest!;
            var (x, y) = (w.Left, w.Top);
            w.MoveTo(screen.X + 260, screen.Y + 200);
            await Task.Delay(60);
            Check(Under(w, stage), "the room follows the widget, right under it");
            Shot("3-moved");
            (w.Left, w.Top) = (x, y);

            view.Hover(true);
            await Task.Delay(400);
            Shot("3-pointed-at");
            view.Hover(false);

            // Where it is in everyday use: under every other window, above the wallpaper.
            w.OverDesktop = false;
            w.Seen = true;
            for (var i = 0; i < 20; i++) { w.MoveTo(x + i * 3, y + i * 2); await Task.Delay(15); }
            Check(Under(w, stage), "right under it at the bottom of the stack too");
            Check((Native.GetWindowLongPtr(stage.Handle, Native.GWL_EXSTYLE).ToInt64() & 8) == 0, "and no longer above everything");
            var below = stage.Handle;
            while ((below = GetWindow(below, 2)) != IntPtr.Zero && !IsWindowVisible(below)) { }
            say("below it: " + Native.ClassOf(below));
            (w.Left, w.Top) = (x, y);
            w.OverDesktop = true;
            await Task.Delay(300);
            Check(Under(w, stage), "and back on top of the desktop");

            // A screen picture twice: something turns.
            using (var a = Region(w)) { await Task.Delay(400); using var b = Region(w); Check(Differ(a, b) > 0.005, "it moves while music plays"); }
            view.Clicked();
            Check(store.Track is { Playing: false }, "a click pauses");
            await Task.Delay(2500);
            using (var a = Region(w)) { await Task.Delay(500); using var b = Region(w); Check(Differ(a, b) == 0, "it stands still while paused"); }
            Shot("4-paused");
            await Measure("paused", 5);

            w.Seen = false;
            await Task.Delay(3500);
            Check(stage.Asleep, "covered, it sleeps");
            await Measure("covered", 5);
            w.Seen = true;
            store.Pretend(Song(9, true), cover);
            Check(await Until(() => !stage.Asleep, 3), "and wakes");
            await Task.Delay(1200);
            Shot("5-awake-again");

            LanternView.PausedFor = TimeSpan.FromSeconds(2);
            store.Pretend(Song(11, false), cover);
            await Task.Delay(1800);
            using (var before = Region(w))
            {
                Check(await Until(() => view.StageForTest == null, 8), "paused for a while, a picture takes over");
                await Task.Delay(1500);
                Shot("6-picture");
                using var after = Region(w);
                var off = Differ(before, after);
                Check(off < 0.03, $"which looks the same ({off:P1} of it differs)");
            }
            await Task.Delay(2500);
            say("with the picture: " + Cost([]));
            clock.Restart();
            view.Clicked();
            Check(await Until(() => view.StageForTest is { Drawn: true }, 20), $"playing again, the room is back after {clock.ElapsedMilliseconds} ms");
            // Over and over, as in everyday use.
            LanternView.CoveredFor = TimeSpan.Zero;
            for (var i = 0; i < 4; i++)
            {
                w.Seen = false;
                Check(await Until(() => view.StageForTest == null, 8), "put away when covered for long");
                w.Seen = true;
                Check(await Until(() => view.StageForTest is { Drawn: true }, 20), "and back");
            }
            await Measure("after coming and going", 4);
        }
        finally { w.Close(); Net.Stub = null; }
        await Task.Delay(1500);
        Check(Processes().Count == 0, "nothing is left running");
        return;

        async Task Measure(string what, double seconds)
        {
            var all = Processes();
            TimeSpan Busy(Process p) { try { p.Refresh(); return p.TotalProcessorTime; } catch (InvalidOperationException) { return default; } }
            var mine = Process.GetCurrentProcess();
            var (was, wasMine) = (all.Sum(p => Busy(p).TotalSeconds), Busy(mine).TotalSeconds);
            var c = Stopwatch.StartNew();
            File.WriteAllText(Path.Combine(dir, "now.txt"), what + "|" + string.Join(",", all.Select(p => p.Id)));
            await Task.Delay(TimeSpan.FromSeconds(seconds));
            var took = c.Elapsed.TotalSeconds;
            say($"{what}: {Cost(all)}; CPU {(all.Sum(p => Busy(p).TotalSeconds) - was) / took * 100:0.0}% of one core for the room, {(Busy(mine).TotalSeconds - wasMine) / took * 100:0.0}% for the app");
        }
    }

    private static System.Windows.Media.ImageSource? Picture()
    {
        // The song's picture from the sample, as a picture of pixels like players send.
        var sample = new NowPlayingStore(true).Artwork;
        var data = LanternPage.Cover(sample);
        return DeskImages.Read(Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]), 0);
    }

    private static bool Under(GlassWindow w, LanternStage stage) =>
        Native.GetWindowRect(w.Handle, out var a) && Native.GetWindowRect(stage.Handle, out var b) && b.Left - a.Left == a.Right - b.Right && b.Top - a.Top == a.Bottom - b.Bottom && b.Left > a.Left && GetWindow(w.Handle, 2) == stage.Handle;

    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint which);

    private static Bitmap Region(GlassWindow w)
    {
        Native.GetWindowRect(w.Handle, out var r);
        var b = new Bitmap(r.Right - r.Left, r.Bottom - r.Top);
        using var g = Graphics.FromImage(b);
        g.CopyFromScreen(r.Left, r.Top, 0, 0, b.Size);
        return b;
    }

    private static void Grab(GlassWindow w, string path) { using var b = Region(w); b.Save(path); }

    /// <summary>How much of the middle of two pictures isn't the same.</summary>
    private static double Differ(Bitmap a, Bitmap b)
    {
        int edge = (int)GlassPanel.Edge + 8, off = 0, all = 0;
        for (var y = edge; y < a.Height - edge; y += 2)
            for (var x = edge; x < a.Width - edge; x += 2)
            {
                Color p = a.GetPixel(x, y), q = b.GetPixel(x, y);
                all++;
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24) off++;
            }
        return (double)off / all;
    }

    // ---- What it costs

    /// <summary>The engine's processes that belong to this one.</summary>
    private static List<Process> Processes()
    {
        var parents = new Dictionary<int, int>();
        var snapshot = CreateToolhelp32Snapshot(2, 0);
        var e = new PROCESSENTRY32W { dwSize = Marshal.SizeOf<PROCESSENTRY32W>() };
        for (var ok = Process32FirstW(snapshot, ref e); ok; ok = Process32NextW(snapshot, ref e)) parents[e.th32ProcessID] = e.th32ParentProcessID;
        CloseHandle(snapshot);
        var mine = new HashSet<int> { System.Environment.ProcessId };
        for (var grew = true; grew;) { grew = false; foreach (var (id, parent) in parents) if (mine.Contains(parent) && mine.Add(id)) grew = true; }
        var found = new List<Process>();
        foreach (var id in mine.Where(i => i != System.Environment.ProcessId))
            try { var p = Process.GetProcessById(id); if (p.ProcessName == "msedgewebview2") found.Add(p); } catch (ArgumentException) { }
        return found;
    }

    private static string Cost(List<Process> room)
    {
        var own = Memory(Process.GetCurrentProcess());
        var all = room.Select(Memory).ToList();
        return $"room {all.Sum(m => m.Private)} MB in {all.Count} processes ({all.Sum(m => m.Commit)} MB committed), app {own.Private} MB";
    }

    /// <summary>Memory no other program shares, as Task Manager shows it, and all it asked for.</summary>
    private static (long Private, long Commit) Memory(Process p)
    {
        var m = new Counters { cb = Marshal.SizeOf<Counters>() };
        try { return K32GetProcessMemoryInfo(p.Handle, ref m, m.cb) ? ((long)m.PrivateWorkingSetSize >> 20, (long)m.PrivateUsage >> 20) : default; }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { return default; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Counters { public int cb; public uint PageFaultCount; public nuint PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage, PrivateWorkingSetSize; public ulong SharedCommitUsage; }
    [DllImport("kernel32.dll")] private static extern bool K32GetProcessMemoryInfo(IntPtr process, ref Counters counters, int size);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PROCESSENTRY32W { public int dwSize, cntUsage, th32ProcessID; public IntPtr th32DefaultHeapID; public int th32ModuleID, cntThreads, th32ParentProcessID, pcPriClassBase, dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile; }
    [DllImport("kernel32.dll")] private static extern IntPtr CreateToolhelp32Snapshot(uint flags, int process);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32FirstW(IntPtr snapshot, ref PROCESSENTRY32W entry);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32NextW(IntPtr snapshot, ref PROCESSENTRY32W entry);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
}
