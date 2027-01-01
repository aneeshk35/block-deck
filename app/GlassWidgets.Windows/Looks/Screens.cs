// The screens and their wallpaper, and where a picture lands on them.
#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace GlassWidgets.Windows.Looks;

/// <summary>A screen, in real pixels whatever its scaling.</summary>
class Mon { public string id; public Rectangle r; }

/// <summary>Where pictures go. Only arithmetic, so it can be checked for any set of screens.</summary>
static class Layout {
    public static Rectangle Union(List<Mon> m) {
        if (m.Count == 0) throw new InvalidOperationException("no screen is connected right now");
        var u = m[0].r; foreach (var x in m) u = Rectangle.Union(u, x.r); return u;
    }
    /// <summary>
    /// The crop rule, used for everything the app draws: the picture fills `area` without being stretched, centred, and
    /// what sticks out is cut off. Returns where the whole picture lands, measured from the top left corner of `screen`.
    /// </summary>
    public static RectangleF Cover(Size pic, Rectangle area, Rectangle screen, out double k) {
        k = Math.Max((double)area.Width / pic.Width, (double)area.Height / pic.Height);
        double ox = (pic.Width * k - area.Width) / 2, oy = (pic.Height * k - area.Height) / 2;
        return new RectangleF((float)(area.X - screen.X - ox), (float)(area.Y - screen.Y - oy), (float)(pic.Width * k), (float)(pic.Height * k));
    }
    /// <summary>"span": one picture across every screen. "each": the whole picture on each screen.</summary>
    public static Rectangle Area(string mode, Mon m, Rectangle all) { return mode == "each" ? m.r : all; }
}

/// <summary>The part of Windows a look changes. Test copies get a made-up one that only writes down what it was asked.</summary>
abstract class Wall {
    public abstract List<Mon> Monitors();
    public abstract string Get(string id);
    public abstract void Set(string id, string file);
    public abstract int Position { get; set; }
    /// <summary>The colour behind or instead of a picture, as 0xBBGGRR.</summary>
    public abstract uint Color { get; }
    /// <summary>A plain colour, no picture.</summary>
    public abstract bool Plain { get; }
    /// <summary>Windows' own copy of the picture that's showing, for when the original is gone.</summary>
    public abstract string Copy { get; }
    public static Wall Open() { return Core.Dry ? new DryWall() : new RealWall(); }
}

sealed class RealWall : Wall {
    readonly IDesktopWallpaper w = (IDesktopWallpaper)new DesktopWallpaperClass();
    public override List<Mon> Monitors() {
        return Dpi.Real(() => {
            var l = new List<Mon>();
            for (uint i = 0; i < w.GetMonitorDevicePathCount(); i++) { try { var id = w.GetMonitorDevicePathAt(i); var r = w.GetMonitorRECT(id); if (r.R > r.L && r.B > r.T) l.Add(new Mon { id = id, r = Rectangle.FromLTRB(r.L, r.T, r.R, r.B) }); } catch (Exception) { } } // unplugged monitors throw
            return l;
        });
    }
    public override string Get(string id) { return w.GetWallpaper(id); }
    public override void Set(string id, string file) { w.SetWallpaper(id, file); }
    public override int Position { get { return w.GetPosition(); } set { w.SetPosition(value); } }
    public override uint Color { get { return w.GetBackgroundColor(); } }
    public override bool Plain { get { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "") is not string { Length: > 0 }; } }
    public override string Copy { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper"); } }
}

/// <summary>For BLOCKDECK_TEST: two screens, or the ones in BLOCKDECK_SCREENS ("x,y,width,height;…"). Nothing on the real desktop changes.</summary>
sealed class DryWall : Wall {
    static string Keep { get { return AppPaths.File("dry-wall.txt"); } }
    public override List<Mon> Monitors() {
        var s = Environment.GetEnvironmentVariable("BLOCKDECK_SCREENS"); if (string.IsNullOrEmpty(s)) s = "0,0,1920,1080;1920,-300,1080,1920";
        return s.Split(';').Select((x, i) => { var n = x.Split(',').Select(int.Parse).ToArray(); return new Mon { id = @"\\?\TEST#" + i, r = new Rectangle(n[0], n[1], n[2], n[3]) }; }).ToList();
    }
    public override string Get(string id) { return File.Exists(Keep) ? File.ReadAllLines(Keep).Where(l => l.StartsWith(id + "|")).Select(l => l.Substring(id.Length + 1)).LastOrDefault() ?? "" : ""; }
    public override void Set(string id, string file) { File.AppendAllText(Keep, id + "|" + file + "\r\n"); Core.Note("wallpaper " + id + " " + file); }
    public override int Position { get { return 4; } set { Core.Note("position " + value); } }
    public override uint Color { get { return 0x804020; } }
    public override bool Plain { get { return !File.Exists(Copy); } }
    public override string Copy { get { return AppPaths.File("TranscodedWallpaper"); } }
}

/// <summary>Windows tells a program that isn't made for mixed scaling rounded, scaled sizes. Pictures need the real ones.</summary>
static class Dpi {
    [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    public static T Real<T>(Func<T> f) { var was = SetThreadDpiAwarenessContext(new IntPtr(-4)); try { return f(); } finally { if (was != IntPtr.Zero) SetThreadDpiAwarenessContext(was); } }

    delegate bool MonProc(IntPtr m, IntPtr dc, IntPtr r, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct MINFO { public int size; public RECT all, work; public int flags; }
    [DllImport("user32")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonProc p, IntPtr l);
    [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr m, ref MINFO i);
    /// <summary>Every screen with the part the taskbar leaves free, the main one marked.</summary>
    public static List<(Rectangle Bounds, Rectangle Work, bool Primary)> Screens() {
        return Real(() => {
            var l = new List<(Rectangle, Rectangle, bool)>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, dc, r, x) => { var i = new MINFO { size = Marshal.SizeOf<MINFO>() }; if (GetMonitorInfoW(m, ref i)) l.Add((Rectangle.FromLTRB(i.all.L, i.all.T, i.all.R, i.all.B), Rectangle.FromLTRB(i.work.L, i.work.T, i.work.R, i.work.B), (i.flags & 1) != 0)); return true; }, IntPtr.Zero);
            return l;
        });
    }
}
