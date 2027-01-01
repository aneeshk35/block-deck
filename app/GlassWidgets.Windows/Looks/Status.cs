// What other programs can know about BlockDeck: status.json, and what --status prints.
#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace GlassWidgets.Windows.Looks;

/// <summary>
/// %LOCALAPPDATA%\BlockDeck\status.json, for widgets and scripts of any kind. Written whenever the look, the rain or the
/// list of looks changes. New fields may be added; "api" only goes up when something existing readers use changes.
/// </summary>
static class Status {
    public const int Api = 1;
    public static string FilePath { get { return Path.Combine(AppPaths.Shared, "status.json"); } }
    public static string Version { get { return typeof(Status).Assembly.GetName().Version.ToString(3); } }
    // Plain ASCII: a console or script that reads it in another encoding still gets every name and path right.
    static readonly JsonSerializerOptions Ascii = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin) };

    public static string Make(string version, string exe, string current, List<Theme> looks, Func<Theme, string> thumb) {
        var now = looks.FirstOrDefault(t => t.id == current);
        return JsonSerializer.Serialize(new {
            api = Api, version, exe, current = now == null ? "" : now.id, rain = now != null && Rains(now),
            looks = looks.Select(t => new { t.id, t.name, t.category, t.still, moving = t.Live, rain = Rains(t), canRain = t.mode != "restore", thumb = thumb(t) })
        }, Ascii);
    }
    static bool Rains(Theme t) { return t.rain && t.mode != "restore"; }
    public static string Make() { return Make(Version, Environment.ProcessPath, Core.Current(), Core.Themes(), Core.AnyThumb); }

    /// <summary>Call while nothing else can switch (see Core.Locked), so an older state never lands on top of a newer one.</summary>
    public static string Write() {
        var s = Make();
        // Without looks this is a copy that can't do anything, such as one started inside the zip. It doesn't take a working one's place.
        if (!Core.Here) return s;
        try { if (File.Exists(FilePath) && File.ReadAllText(FilePath) == s) return s; } catch (Exception) { }
        if (!AppPaths.WriteSafely(FilePath, Encoding.UTF8.GetBytes(s))) Log.Error("Status", new IOException("status.json"));
        return s;
    }

    [DllImport("kernel32")] static extern IntPtr GetStdHandle(int n);
    [DllImport("kernel32")] static extern int GetFileType(IntPtr h);
    [DllImport("kernel32")] static extern bool AttachConsole(int pid);
    /// <summary>A windowed program has no console of its own: this uses the file or pipe it was given, or else the console it was started from.</summary>
    public static void Print(string s) {
        var h = GetStdHandle(-11); if (h == IntPtr.Zero || h == new IntPtr(-1) || GetFileType(h) == 0) AttachConsole(-1);
        using (var o = Console.OpenStandardOutput()) { var b = Encoding.UTF8.GetBytes(s + "\r\n"); o.Write(b, 0, b.Length); o.Flush(); }
    }
}
