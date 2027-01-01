// BlockDeck's looks: wallpapers, living scenes, rain, the dock, Hide all. From the first BlockDeck app.
#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;

namespace GlassWidgets.Windows.Looks;

/// <summary>Reads and writes the small settings files as plain dictionaries.</summary>
static class LookFile {
    public static Dictionary<string, object> Read(string s) { using (var d = JsonDocument.Parse(s)) return (Dictionary<string, object>)Plain(d.RootElement); }
    public static string Write(Dictionary<string, object> d) { return JsonSerializer.Serialize(d, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); }
    static object Plain(JsonElement e) {
        switch (e.ValueKind) {
            case JsonValueKind.Object: return e.EnumerateObject().ToDictionary(p => p.Name, p => Plain(p.Value));
            case JsonValueKind.Array: return e.EnumerateArray().Select(Plain).ToArray();
            case JsonValueKind.String: return e.GetString(); case JsonValueKind.True: return true; case JsonValueKind.False: return false; case JsonValueKind.Null: return null;
            default: long n; return e.TryGetInt64(out n) ? (object)n : e.GetDouble();
        }
    }
}

[ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDesktopWallpaper {
    void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string path);
    [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);
    [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint i);
    uint GetMonitorDevicePathCount();
    RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor);
    void SetBackgroundColor(uint c);
    uint GetBackgroundColor();
    void SetPosition(int p);
    int GetPosition();
}
[ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] class DesktopWallpaperClass { }
[StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

class Theme {
    public string id, dir, name, accent, widgets, mode, category; public bool rain, still; public int order; public Dictionary<string, object> raw;
    public string Image { get { object o; return raw.TryGetValue("image", out o) && o is string s && s != "" ? Path.Combine(dir, s) : null; } }
    // a look with its own moving scene or video, as opposed to a plain picture
    /// <summary>A photo with a ready-made effect, drawn by the engine.</summary>
    public bool Moves { get { object o; return mode == "span" && raw.TryGetValue("effect", out o) && o is string s && s != "" && s != "none" && GlassWidgets.Features.Photos.PhotoEffects.Checked(s) == s; } }
    public bool Live { get { object o; return Moves || File.Exists(Path.Combine(dir, "look.hlsl")) || File.Exists(Path.Combine(dir, raw.TryGetValue("video", out o) && o is string s && s != "" ? s : "video.mp4")); } }
    /// <summary>What's known about the photo a look was made from: "artist", "title", "page", "source" and so on. Null when there's nothing.</summary>
    public string Photo(string what) { object o; return raw.TryGetValue("photo", out o) && o is Dictionary<string, object> d && d.TryGetValue(what, out o) && o is string s && s != "" ? s : null; }
    public bool Unsplash { get { return Photo("source") == "unsplash"; } }
    /// <summary>Came as the photo of the day, and goes when the next one comes.</summary>
    public bool Daily { get { object o; return Unsplash && raw.TryGetValue("daily", out o) && o is true; } }
}

static class Core {
    // Where the looks are: beside the program. Test copies name another folder.
    public static readonly string Root = Path.GetFullPath(Environment.GetEnvironmentVariable("BLOCKDECK_ROOT") is { Length: > 0 } f ? f : Path.GetDirectoryName(Environment.ProcessPath));
    static readonly string Test = AppPaths.TestFolder == null ? "" : "Test";
    /// <summary>A test copy or a self-test: the wallpaper, the moving picture, Rainmeter and other windows are left alone, and dry.log says what would have happened.</summary>
    public static bool Dry { get { return AppPaths.TestFolder != null || AppPaths.IsTemporary; } }
    static readonly object Noting = new object();
    public static void Note(string s) { lock (Noting) for (int i = 0; i < 20; i++) try { Directory.CreateDirectory(AppPaths.Data); File.AppendAllText(AppPaths.File("dry.log"), s + "\r\n"); return; } catch (IOException) { Thread.Sleep(10); } }
    public static bool Here { get { return Directory.Exists(Path.Combine(Root, "themes")); } }
    static string StateFile { get { return Path.Combine(Root, "state.json"); } }
    static string Looks { get { return Path.Combine(Root, "themes"); } }
    static string Cache { get { var d = Path.Combine(Root, "cache"); Directory.CreateDirectory(d); return d; } }
    static readonly Lazy<bool> Open = new Lazy<bool>(() => CanWrite(Root));
    /// <summary>Looks, pictures and what's on are all kept beside the program.</summary>
    public static bool Writable { get { return Open.Value; } }
    public static bool CanWrite(string dir) { try { using (new FileStream(Path.Combine(dir, "." + Guid.NewGuid().ToString("N")), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) return true; } catch (Exception) { return false; } }
    /// <summary>What's wrong with the folder BlockDeck is in, in words for the person, or null.</summary>
    public static string Problem(int looks) { return Problem(looks, Folders(Looks).Length, Writable, Temporary); }
    static bool Temporary { get { return Root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase); } }
    /// <summary>Opened from inside the zip: Windows throws that folder away, so nothing should be added to it.</summary>
    public static bool InZip { get { return Temporary && Folders(Looks).Length == 0; } }
    public static string Problem(int looks, int folders, bool writable, bool temp) {
        if (folders == 0 && looks == 0 && temp) return "BlockDeck was opened from inside the zip file, so it can't see its looks. Close it, right-click the zip file, choose Extract All, and start BlockDeck from the new folder.";
        if (!writable) return "BlockDeck isn't allowed to save anything in its folder, so looks can't be switched. Move the whole folder somewhere of your own, such as Documents, and start it from there.";
        if (looks > 0) return null;
        return folders > 0 ? "The looks are here, but their pictures are missing. The BlockDeck download has them: extract all of it, and keep the “themes” folder next to BlockDeck.exe."
            : "No looks were found. The “themes” folder from the download belongs next to BlockDeck.exe. You can also start with a picture or video of your own.";
    }
    static string[] Folders(string dir) { try { return Directory.Exists(dir) ? Directory.GetDirectories(dir) : new string[0]; } catch (Exception) { return new string[0]; } }
    // In one step, so nobody ever reads half a file.
    static void Put(string file, Dictionary<string, object> d) { if (!AppPaths.WriteSafely(file, System.Text.Encoding.UTF8.GetBytes(LookFile.Write(d)))) throw new IOException(Path.GetFileName(file) + " couldn't be saved"); }

    static string S(Dictionary<string, object> d, string k, string def) { object o; return d.TryGetValue(k, out o) && o != null ? o.ToString() : def; }
    public static List<Theme> Themes() { return Themes(Looks); }
    /// <summary>Every look that can be used. One with a damaged file or without its picture is left out; the others are fine.</summary>
    public static List<Theme> Themes(string folder) {
        var l = new List<Theme>();
        foreach (var d in Folders(folder)) {
            var f = Path.Combine(d, "theme.json"); if (!File.Exists(f)) continue; int n;
            try { var r = LookFile.Read(File.ReadAllText(f)); var t = new Theme { id = Path.GetFileName(d), dir = d, raw = r, name = S(r, "name", Path.GetFileName(d)), accent = S(r, "accent", "255,255,255"), widgets = S(r, "widgets", "blockdeck"), mode = S(r, "mode", "span"), category = S(r, "category", "Mine"), rain = S(r, "rain", "False") == "True", still = S(r, "still", "False") == "True", order = int.TryParse(S(r, "order", "50"), out n) ? n : 50 }; if (t.Image != null && File.Exists(t.Image)) l.Add(t); } catch (Exception) { }
        }
        return l.OrderBy(t => t.still).ThenBy(t => t.order).ThenBy(t => t.name).ToList();
    }
    public static string Current() { try { return S(LookFile.Read(File.ReadAllText(StateFile)), "current", ""); } catch (Exception) { return ""; } }

    /// <summary>The accent colour of the look that's on, as "255,200,90", or null.</summary>
    public static string AccentNow() { try { var c = Current(); return c == "" ? null : S(LookFile.Read(File.ReadAllText(Path.Combine(Looks, c, "theme.json"))), "accent", null); } catch (Exception) { return null; } }

    public static void Locked(Action a) { if (!Locked(20000, a)) throw new Exception("another switch is still running"); }
    public static bool Locked(int ms, Action a) { using (var m = new Mutex(false, "BlockDeckSwitch" + Test)) { bool got; try { got = m.WaitOne(ms); } catch (AbandonedMutexException) { got = true; } if (!got) return false; try { a(); return true; } finally { m.ReleaseMutex(); } } }
    public static void Apply(Theme t) { Locked(() => ApplyNow(t)); }
    static void ApplyNow(Theme t) {
        var w = Wall.Open(); if (t.mode != "restore") KeepOwn(w);
        StopLive(); try { if (t.mode == "restore") Restore(t, w); else Paint(t, w); } catch (Exception) { Resume(); throw; } // the look from before keeps moving
        Put(StateFile, new Dictionary<string, object> { { "current", t.id } }); Status.Write(); if (t.mode != "restore") StartLive(t); Widgets(t);
    }
    static void Paint(Theme t, Wall w) {
        var mons = w.Monitors(); var u = Layout.Union(mons); var made = new List<KeyValuePair<string, string>>();
        using (var src = new Bitmap(t.Image)) {
            foreach (var m in mons) using (var b = Draw(src, m.r, Layout.Area(t.mode, m, u))) {
                var f = Path.Combine(Cache, t.id + "_" + m.r.X + "_" + m.r.Y + "_" + m.r.Width + "x" + m.r.Height + "_" + File.GetLastWriteTimeUtc(t.Image).Ticks % 100000000 + ".png");
                b.Save(f, ImageFormat.Png); made.Add(new KeyValuePair<string, string>(m.id, f));
            }
        }
        if (t.rain && !t.Live) SceneImage(t);
        w.Position = 4; foreach (var p in made) w.Set(p.Key, p.Value);
        foreach (var f in Directory.GetFiles(Cache)) if (!made.Any(p => p.Value == f) && Path.GetFileName(f) != "scene.png" && Path.GetFileName(f) != "live.txt") try { File.Delete(f); } catch (Exception) { }
    }
    /// <summary>What one screen shows of a picture that fills `area`.</summary>
    public static Bitmap Draw(Bitmap src, Rectangle screen, Rectangle area) {
        var b = new Bitmap(screen.Width, screen.Height, PixelFormat.Format24bppRgb); double k; using (var g = Graphics.FromImage(b)) Fit(g, src, area, screen, out k);
        if (k < .95) Sharpen(b); return b;
    }
    public static Rectangle Desk() { return Layout.Union(Wall.Open().Monitors()); }
    static Theme Cur() { var c = Current(); var t = Themes().FirstOrDefault(x => x.id == c); if (t == null) throw new Exception("pick a look first"); return t; }
    static void Save(Theme t, string k, object v) { t.raw[k] = v; Put(Path.Combine(t.dir, "theme.json"), t.raw); }
    static void Fit(Graphics g, Bitmap src, Rectangle area, Rectangle screen, out double k) {
        var to = Layout.Cover(src.Size, area, screen, out k); g.PixelOffsetMode = PixelOffsetMode.Half; g.InterpolationMode = Math.Abs(k - 1) < 1e-6 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        // Mirrored past its edges: otherwise the outermost pixels of an enlarged picture fade to black.
        using (var a = new ImageAttributes()) { a.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(src, new[] { to.Location, new PointF(to.Right, to.Y), new PointF(to.X, to.Bottom) }, new RectangleF(0, 0, src.Width, src.Height), GraphicsUnit.Pixel, a); }
    }
    // Shrinking a big picture softens it slightly. This puts the edge contrast back, and skips faint detail so grain is not boosted.
    static unsafe void Sharpen(Bitmap b) {
        int w = b.Width, h = b.Height; var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb); int st = d.Stride; var src = new byte[st * h]; Marshal.Copy(d.Scan0, src, 0, src.Length); byte* o = (byte*)d.Scan0;
        System.Threading.Tasks.Parallel.For(1, h - 1, y => { for (int x = 1; x < w - 1; x++) { int i = y * st + x * 3, sum = 0; for (int c = 0; c < 3; c++) { int j = i + c, bl = (src[j - 3 - st] + src[j + 3 - st] + src[j - 3 + st] + src[j + 3 + st] + 2 * (src[j - 3] + src[j + 3] + src[j - st] + src[j + st]) + 4 * src[j]) / 16; sum += (src[j] - bl) * (c == 1 ? 6 : c == 2 ? 3 : 1); }
            double v = sum / 10.0, a = Math.Abs(v); if (a < 1.5) continue; double add = Math.Sign(v) * Math.Min((a - 1.5) * .85, 22); for (int c = 0; c < 3; c++) { double q = src[i + c] + add; o[i + c] = (byte)(q < 0 ? 0 : q > 255 ? 255 : q); } } }); b.UnlockBits(d);
    }
    static void Jpeg(Bitmap b, string f, long q) { using (var ep = new EncoderParameters(1)) { ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q); b.Save(f, ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"), ep); } }
    static string ThumbFile(Theme t) { return Path.Combine(t.dir, "thumb.jpg"); }
    // A little later doesn't count: unpacking a download can give the picture the newer time.
    public static bool HasThumb(Theme t) { var f = ThumbFile(t); return File.Exists(f) && File.GetLastWriteTimeUtc(f) >= File.GetLastWriteTimeUtc(t.Image).AddMinutes(-2); }
    public static string Thumb(Theme t) { // small previews keep the app quick: the originals are up to 6000 x 3840
        var f = ThumbFile(t); if (HasThumb(t)) return f; var tmp = f + "." + Guid.NewGuid().ToString("N") + ".tmp"; double k; var r = new Rectangle(0, 0, 632, 404);
        try { using (var s = new Bitmap(t.Image)) using (var b = new Bitmap(r.Width, r.Height)) { using (var g = Graphics.FromImage(b)) Fit(g, s, r, r, out k); Jpeg(b, tmp, 90); } File.Move(tmp, f, true); } catch (Exception) { try { File.Delete(tmp); } catch (Exception) { } throw; } return f;
    }
    /// <summary>The preview there is, made first if there's none. "" when the picture can't be read.</summary>
    public static string AnyThumb(Theme t) { var f = ThumbFile(t); if (File.Exists(f)) return f; try { return Thumb(t); } catch (Exception) { return ""; } }
    // ---- the moving picture: a separate small program behind the icons, only running while a living or rainy look is on
    static string LiveExe { get { return Path.Combine(Root, "BlockDeckLive.exe"); } }
    static bool Up(string n) { Mutex m; if (!Mutex.TryOpenExisting(n, out m)) return false; m.Dispose(); return true; }
    static void Stop(string ev, string mx) { EventWaitHandle e; if (!EventWaitHandle.TryOpenExisting(ev, out e)) return; e.Set(); e.Dispose(); for (int i = 0; i < 100 && Up(mx); i++) Thread.Sleep(50); }
    static void StopLive() { if (Dry) { Note("live stop"); return; } Stop("BlockDeckLiveStop" + Test, "BlockDeckLiveRunning" + Test); Stop("BlockDeckRainStop", "BlockDeckRainRunning"); } // the second is the older rain program
    static void StartLive(Theme t) {
        if (!t.Live && !t.rain) return; File.WriteAllText(Path.Combine(Cache, "live.txt"), "dir=" + t.dir + "\r\nrain=" + (t.rain ? "1" : "0") + "\r\n");
        if (Dry) { Note("live start " + t.id + (t.rain ? " rain" : "")); return; }
        if (!File.Exists(LiveExe) || Up("BlockDeckLiveRunning" + Test)) return;
        // Until it can be asked to stop: a second switch right after this one would otherwise miss it, and the old look would stay.
        using (var p = Process.Start(new ProcessStartInfo(LiveExe) { UseShellExecute = true, WorkingDirectory = Root })) for (int i = 0; i < 250 && !Up("BlockDeckLiveRunning" + Test) && (p == null || !p.HasExited); i++) Thread.Sleep(20);
    }
    // One full-size frame of a moving look: shown before it starts, while it is paused, and in the app.
    static void Poster(string dir, string file) {
        if (Dry) { Note("poster " + Path.GetFileName(dir)); using (var b = new Bitmap(1920, 1080)) Jpeg(b, file, 96); return; }
        if (!File.Exists(LiveExe)) throw new Exception("BlockDeckLive.exe, which plays videos, is missing from BlockDeck's folder");
        var o = Path.Combine(Cache, "poster.png"); var log = o + ".error.txt"; if (File.Exists(o)) File.Delete(o);
        using (var p = Process.Start(new ProcessStartInfo(LiveExe, "--shot \"" + dir + "\" \"" + o + "\" 30") { UseShellExecute = false, CreateNoWindow = true })) if (!p.WaitForExit(60000)) { p.Kill(); throw new Exception("the video took too long to open"); }
        if (!File.Exists(o)) { var m = File.Exists(log) ? File.ReadAllLines(log).Skip(1).FirstOrDefault() ?? "" : ""; if (File.Exists(log)) File.Delete(log); int i = m.IndexOf(": "); throw new Exception(m == "" ? "it could not be opened" : i > 0 ? m.Substring(i + 2) : m); }
        using (var b = new Bitmap(o)) Jpeg(b, file, 96); File.Delete(o);
    }
    public static Theme AddVideo(string file, string name, bool each, bool rain) {
        var dir = NewDir(name); try {
            var v = "video" + Path.GetExtension(file).ToLowerInvariant(); File.Copy(file, Path.Combine(dir, v)); File.SetAttributes(Path.Combine(dir, v), FileAttributes.Normal); File.WriteAllText(Path.Combine(dir, "live.txt"), "video=" + v + "\r\nfit=" + (each ? "main" : "span") + "\r\nfocus=0.5\r\n");
            var img = Path.Combine(dir, "wallpaper.jpg"); Poster(dir, img); string acc; using (var b = new Bitmap(img)) acc = Accent(b);
            Put(Path.Combine(dir, "theme.json"), new Dictionary<string, object> { { "name", Plain(name) }, { "image", "wallpaper.jpg" }, { "video", v }, { "mode", "span" }, { "accent", acc }, { "widgets", "clean" }, { "category", "Mine" }, { "rain", rain }, { "order", 50 } });
        } catch (Exception) { try { Directory.Delete(dir, true); } catch (Exception) { } throw; } // only the folder made a moment ago
        return Themes().First(t => t.dir == dir);
    }
    static string NewDir(string name) { string dir = null; Locked(() => { var id = Id(name, x => Directory.Exists(Path.Combine(Looks, x)) || File.Exists(Path.Combine(Looks, x))); dir = Path.Combine(Looks, id); Directory.CreateDirectory(dir); }); return dir; }
    const string Own = "my-old-setup"; static readonly string[] Reserved = { "con", "prn", "aux", "nul" };
    /// <summary>A folder name for a look: letters, digits and dashes, short, nothing Windows keeps for itself, and not used yet.</summary>
    public static string Id(string name, Func<string, bool> used) {
        var id = new string((name ?? "").ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()); while (id.Contains("--")) id = id.Replace("--", "-"); id = id.Trim('-'); if (id.Length > 48) id = id.Substring(0, 48).Trim('-');
        if (id == "") id = "look"; if (Reserved.Contains(id) || id.Length == 4 && (id.StartsWith("com") || id.StartsWith("lpt")) && char.IsDigit(id[3])) id = "look-" + id;
        var first = id; for (int n = 2; id == Own || used(id); n++) id = first + "-" + n; return id;
    }
    /// <summary>A name to show: one line, not endless.</summary>
    public static string Plain(string name) { var s = new string((name ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim(); if (s.Length > 80) s = s.Substring(0, char.IsHighSurrogate(s[79]) ? 79 : 80).Trim(); return s == "" ? "New look" : s; }
    static void SceneImage(Theme t) {
        var mons = Wall.Open().Monitors(); var u = Layout.Union(mons); double k; using (var s = new Bitmap(t.Image)) using (var b = new Bitmap(u.Width, u.Height, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(b)) { Fit(g, s, u, u, out k); if (t.mode == "each") foreach (var m in mons) { g.SetClip(new Rectangle(m.r.X - u.X, m.r.Y - u.Y, m.r.Width, m.r.Height)); Fit(g, s, m.r, u, out k); } }
            if (k < .95) Sharpen(b); b.Save(Path.Combine(Cache, "scene.png"), ImageFormat.Png); }
    }
    /// <summary>Rain on the look that's on. null = the other way round.</summary>
    public static void SetRain(bool? want) { Locked(() => { var t = Cur(); CanRain(t); RainNow(new List<Theme> { t }, want ?? !t.rain); }); }
    /// <summary>Rain on one look, whichever is on. If it's that one, the rain starts or stops right away.</summary>
    public static void SetRain(string id, bool on) { Locked(() => { var t = Themes().FirstOrDefault(x => x.id == id); if (t == null) throw new Exception("that look isn't there any more"); CanRain(t); RainNow(new List<Theme> { t }, on); }); }
    /// <summary>Rain on every look, or on none.</summary>
    public static void SetRainOnAll(bool on) { Locked(() => RainNow(Themes().Where(t => t.mode != "restore" && t.rain != on).ToList(), on)); }
    static void CanRain(Theme t) { if (t.mode == "restore") throw new Exception("rain needs one of BlockDeck's looks"); }
    static void RainNow(List<Theme> l, bool on) {
        Exception bad = null; var now = Current();
        try { foreach (var t in l) try { Save(t, "rain", on); t.rain = on; if (t.id != now) continue; StopLive(); if (on && !t.Live) SceneImage(t); StartLive(t); } catch (Exception e) { bad = bad ?? e; } } // one that can't be saved doesn't keep the others from it
        finally { Status.Write(); }
        if (bad != null) throw new Exception(bad.Message, bad);
    }
    public static void Resume() { var t = Themes().FirstOrDefault(x => x.id == Current()); if (t != null && t.mode != "restore") StartLive(t); }
    /// <summary>Starts the moving picture again if it stopped by itself and `may` agrees. Never in the middle of a switch, which stops it on purpose. True while all is well.</summary>
    public static bool Watch(Func<string, bool> may) {
        var fine = true; Locked(0, () => { Status.Write(); if (!Stopped()) return; fine = false; if (may(Current())) Resume(); }); return fine;
    }
    static bool Stopped() { if (Dry) return false; var t = Themes().FirstOrDefault(x => x.id == Current()); return t != null && t.mode != "restore" && (t.Live || t.rain) && File.Exists(LiveExe) && !Up("BlockDeckLiveRunning" + Test); }
    public static void SetWidgets(string k) { Locked(() => { var t = Cur(); Save(t, "widgets", k); t.widgets = k; Widgets(t); }); }
    static void Restore(Theme t, Wall w) { int p; w.Position = int.TryParse(S(t.raw, "position", "4"), out p) ? p : 4; foreach (var x in Restored(t, w.Monitors())) w.Set(x.Key, x.Value); }
    /// <summary>Which saved picture goes on which screen. Screens that weren't there then get the first one.</summary>
    public static List<KeyValuePair<string, string>> Restored(Theme t, List<Mon> mons) {
        object o; var per = t.raw.TryGetValue("monitors", out o) && o is Dictionary<string, object> d ? d : new Dictionary<string, object>(); var l = new List<KeyValuePair<string, string>>();
        foreach (var m in mons) { var f = Path.Combine(t.dir, S(per, m.id, S(t.raw, "image", ""))); if (!File.Exists(f)) f = t.Image; if (File.Exists(f)) l.Add(new KeyValuePair<string, string>(m.id, f)); }
        return l;
    }
    // ---- the person's own wallpaper
    public const string OwnName = "My old setup";
    public static void Backup() { Locked(() => { if (Backup(Wall.Open(), Path.Combine(Looks, Own), Cache)) Status.Write(); }); }
    // Before the very first look. Someone who threw the saved one away later doesn't get another: by then it would only show a look.
    static void KeepOwn(Wall w) {
        if (Current() != "") return;
        try { var dir = Path.Combine(Looks, Own); if (!File.Exists(Path.Combine(dir, "theme.json"))) { var e = Earlier(w, SharedOwn); if (e != null) CopyOwn(e, dir); else Backup(w, dir, Cache); } if (File.Exists(Path.Combine(dir, "theme.json"))) CopyOwn(dir, SharedOwn); } catch (Exception e) { Log.Error("Backup", e); throw new Exception("your own wallpaper couldn't be saved first, so nothing was changed"); }
    }
    // A second copy, for when BlockDeck's folder is replaced by a newer one.
    static string SharedOwn { get { return Path.Combine(AppPaths.Shared, Own); } }
    static void CopyOwn(string from, string to) {
        if (!Directory.Exists(from) || string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return; Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from).OrderBy(f => Path.GetFileName(f) == "theme.json")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); // theme.json last: it's what makes it a look
    }
    /// <summary>When every screen shows a picture made by a BlockDeck in another folder, the saved setup that one had: in its folder, or the copy in `shared`. Otherwise null.</summary>
    public static string Earlier(Wall w, string shared) {
        string found = null; var mons = w.Monitors(); if (mons.Count == 0) return null;
        foreach (var m in mons) {
            string p = null; try { p = w.Get(m.id); } catch (Exception) { }
            if (string.IsNullOrEmpty(p) || !System.Text.RegularExpressions.Regex.IsMatch(p, @"\\cache\\[^\\]+_-?\d+_-?\d+_\d+x\d+_\d+\.png$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return null;
            var d = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(p)), "themes", Own); if (found == null && File.Exists(Path.Combine(d, "theme.json"))) found = d;
        }
        return found ?? (File.Exists(Path.Combine(shared, "theme.json")) ? shared : null);
    }
    /// <summary>
    /// Saves what the desktop looks like right now as its own look, so it can always be switched back to. A slideshow or
    /// Spotlight is saved as the picture showing now; a plain colour as a picture of that colour. False when there's
    /// nothing to save: it was done before, or every screen shows one of BlockDeck's own pictures (in `ours`).
    /// </summary>
    public static bool Backup(Wall w, string dir, string ours) {
        if (File.Exists(Path.Combine(dir, "theme.json"))) return false;
        var mons = w.Monitors(); var show = new Dictionary<string, string>();
        foreach (var m in mons) { string p = null; try { p = w.Get(m.id); } catch (Exception) { } if (p == null || !p.StartsWith(ours + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) show[m.id] = p; }
        if (mons.Count > 0 && show.Count == 0) return false; if (mons.Count == 0) show[""] = null;
        Directory.CreateDirectory(dir); int i = 0, pos = 4; try { pos = w.Position; } catch (Exception) { } var per = new Dictionary<string, object>(); string first = null;
        foreach (var x in show) { var n = Take(x.Value, dir, i) ?? (w.Plain ? null : Take(w.Copy, dir, i)) ?? Flat(w, dir, i); i++; per[x.Key] = n; first = first ?? n; }
        var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Rainmeter\Rainmeter.ini"); if (!Dry && Skins) Take(ini, dir, 0, "Rainmeter.ini.backup");
        Put(Path.Combine(dir, "theme.json"), new Dictionary<string, object> { { "name", OwnName }, { "mode", "restore" }, { "image", first }, { "position", pos }, { "monitors", per }, { "widgets", "none" }, { "accent", "255,255,255" }, { "category", "Mine" }, { "order", 99 } });
        return true;
    }
    // The name of the copy, or null when there's nothing to copy.
    static string Take(string file, string dir, int i, string name = null) {
        try {
            if (string.IsNullOrEmpty(file) || !File.Exists(file) || new FileInfo(file).Length == 0) return null; var ext = Path.GetExtension(file); var n = name ?? "wallpaper" + i + (ext == "" ? ".jpg" : ext.ToLowerInvariant());
            var to = Path.Combine(dir, n); if (File.Exists(to)) File.SetAttributes(to, FileAttributes.Normal); File.Copy(file, to, true); File.SetAttributes(to, FileAttributes.Normal); return n;
        } catch (Exception e) { Log.Error("Backup", e); return null; }
    }
    static string Flat(Wall w, string dir, int i) {
        uint c = 0; try { c = w.Color; } catch (Exception) { } var n = "wallpaper" + i + ".png";
        using (var b = new Bitmap(1920, 1080, PixelFormat.Format24bppRgb)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.FromArgb((int)(c & 255), (int)(c >> 8 & 255), (int)(c >> 16 & 255))); b.Save(Path.Combine(dir, n), ImageFormat.Png); } return n;
    }

    static string RmExe { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Rainmeter\Rainmeter.exe"); } }
    // One batch per switch, run by Rainmeter in order. The full list of widgets is always stated, never guessed from Rainmeter.ini, which it saves late.
    static void Send(List<string> b) { if (b.Count > 0) using (var p = Process.Start(new ProcessStartInfo(RmExe, string.Concat(b)) { UseShellExecute = false })) p.WaitForExit(4000); }
    static string Bg(string n, params string[] a) { return "[" + n + string.Concat(a.Select(x => " \"" + x + "\"")) + "]"; }
    static readonly string[] Blocks = { "Clock", "Hotbar", "Debug", "Calendar" }, Clean = { "CleanClock", "CleanDock", "CleanStats", "CleanCalendar" };
    public static string SkinPath() {
        var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Rainmeter\Rainmeter.ini");
        var line = File.Exists(ini) ? File.ReadAllLines(ini).FirstOrDefault(l => l.StartsWith("SkinPath=")) : null;
        return line != null ? line.Substring(9).Trim() : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"Rainmeter\Skins\");
    }
    /// <summary>The dock is a set of Rainmeter skins that most people don't have. Without them Rainmeter isn't touched at all.</summary>
    public static bool Skins { get { if (SkinsForTest != null) return SkinsForTest.Value; try { return HasSkins(RmExe, SkinPath()); } catch (Exception) { return false; } } }
    public static bool? SkinsForTest;
    public static bool HasSkins(string exe, string skins) { return File.Exists(exe) && File.Exists(Path.Combine(skins, @"BlockDeck\@Resources\Theme.inc")); }
    static void Widgets(Theme t) {
        if (!Skins) return; if (Dry) { Note("rainmeter " + string.Join(" ", Set(t))); return; }
        if (Process.GetProcessesByName("Rainmeter").Length == 0) { using (Process.Start(new ProcessStartInfo(RmExe) { UseShellExecute = true })) { } Thread.Sleep(2500); }
        var inc = Path.Combine(SkinPath(), @"BlockDeck\@Resources\Theme.inc"); var use = Set(t);
        File.WriteAllText(inc, "[Variables]\r\nAccent=" + t.accent + "\r\n", System.Text.Encoding.Unicode); var b = new List<string>();
        foreach (var s in Blocks.Concat(Clean).Concat(new[] { "Resume" })) b.Add(Bg("!DeactivateConfig", @"BlockDeck\" + s)); if (Directory.Exists(Path.Combine(SkinPath(), @"Mond\Clock"))) b.Add(Bg("!DeactivateConfig", @"Mond\Clock")); // another clock, which the app's own replaces
        Place(use, b); if (t.mode != "restore") { var c = @"BlockDeck\Resume"; b.Add(Under(c)); b.Add(Bg("!ActivateConfig", c, "Resume.ini")); b.Add(Bg("!ZPos", "-2", c)); b.Add(Bg("!ClickThrough", "1", c)); } Send(b);
    }
    static string Under(string c) { return Bg("!WriteKeyValue", c, "AlwaysOnTop", "-2", "#SETTINGSPATH#Rainmeter.ini"); } // set before loading, so a widget never flashes on top
    static string[] Set(Theme t) { var gone = Replaced(); return (t.widgets == "blockdeck" ? Blocks : t.widgets == "clean" ? Clean : new string[0]).Where(s => !gone.Contains(s)).ToArray(); }
    // The app's own widgets show the clock, calendar and PC stats, so of the Rainmeter ones only the dock is used.
    static string[] Replaced() { return new[] { "CleanClock", "CleanStats", "CleanCalendar", "Clock", "Debug", "Calendar" }; }
    /// <summary>For the self-test: what a look switches on in Rainmeter.</summary>
    public static string[] Used(string widgets) { return Set(new Theme { widgets = widgets }); }
    public static void Snap() { if (!Skins) throw new Exception("the dock isn't installed"); Locked(() => Widgets(Cur())); }
    // !ZPos -2 = on the desktop itself, under every window. Rainmeter otherwise loads widgets as normal windows, on top of your work.
    // Places widgets from the monitors that exist right now, so swapping screens can't strand them.
    static void Place(string[] use, List<string> b) {
        var scr = Dpi.Screens(); if (scr.Count == 0) return; var a = scr.OrderByDescending(s => s.Primary).First(); var others = scr.Where(s => s.Bounds != a.Bounds).OrderByDescending(s => s.Bounds.Height).ToList(); var A = a.Bounds; var WA = a.Work;
        Action<string, int, int> put = (s, x, y) => { if (!use.Contains(s)) return; var c = @"BlockDeck\" + s; b.Add(Under(c)); b.Add(Bg("!ActivateConfig", c, s + ".ini")); b.Add(Bg("!ZPos", "-2", c)); b.Add(Bg("!KeepOnScreen", "0", c)); b.Add(Bg("!Move", x.ToString(), y.ToString(), c)); };
        put("Clock", A.X + (A.Width - 1500) / 2, A.Y + (int)(A.Height * .075)); put("Hotbar", A.X + (A.Width - 558) / 2, WA.Bottom - 165 - 6);
        put("CleanClock", A.X + (A.Width - 1200) / 2, A.Y + (int)(A.Height * .085)); put("CleanDock", A.X + (A.Width - 546) / 2, WA.Bottom - 104 - 14);
        if (others.Count > 0) { var B = others[0].Bounds; int bt = others[0].Work.Bottom; put("Debug", B.X + 40, B.Y + 40); put("Calendar", B.X + (B.Width - 700) / 2, bt - 740 - 50); put("CleanStats", B.X + 56, B.Y + 56); put("CleanCalendar", B.X + (B.Width - 500) / 2, bt - 450 - 60); }
        else { put("Debug", A.X + 24, A.Y + 24); put("CleanStats", A.X + 32, A.Y + 32); }
    }
    // ---- real app icons for the clean dock, taken from the programs named in Slots.inc
    [DllImport("shell32", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string p, IntPtr b, [MarshalAs(UnmanagedType.LPStruct)] Guid g, out IShellItemImageFactory f);
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItemImageFactory { [PreserveSig] int GetImage(System.Drawing.Size s, int f, out IntPtr h); }
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int type, w, h, stride; public short planes, bpp; public IntPtr bits; }
    public static void Icons() {
        if (Dry) { Note("icons"); return; } if (!Skins) throw new Exception("the dock isn't installed");
        var res = Path.Combine(SkinPath(), @"BlockDeck\@Resources"); var v = File.ReadAllLines(Path.Combine(res, "Slots.inc")).Where(l => l.Contains("=") && !l.StartsWith(";")).ToDictionary(l => l.Split('=')[0], l => l.Substring(l.IndexOf('=') + 1)); Directory.CreateDirectory(Path.Combine(res, @"Images\app"));
        for (int i = 1; i <= 9; i++) { string run, icon; if (!v.TryGetValue("Run" + i, out run) || !v.TryGetValue("Icon" + i, out icon)) continue; var q = run.Split('"').Where(x => x.Trim() != "").ToArray(); var target = Environment.ExpandEnvironmentVariables(q[q.Length - 1]); if (target == "explorer.exe") target = @"C:\Windows\explorer.exe";
            try { IShellItemImageFactory f; SHCreateItemFromParsingName(target, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out f); IntPtr h; if (f.GetImage(new System.Drawing.Size(96, 96), 0x4, out h) != 0) continue; BITMAP bm; GetObject(h, Marshal.SizeOf(typeof(BITMAP)), out bm);
                using (var raw = new Bitmap(bm.w, bm.h, bm.stride, PixelFormat.Format32bppPArgb, bm.bits)) using (var o = new Bitmap(raw)) { o.RotateFlip(RotateFlipType.RotateNoneFlipY); o.Save(Path.Combine(res, @"Images\app", icon + ".png"), ImageFormat.Png); } DeleteObject(h);
            } catch (Exception e) { File.AppendAllText(Path.Combine(Root, "error.log"), "icon " + target + ": " + e.Message + "\r\n"); } }
    }
    /// <summary>Next and Previous go round the moving looks. The person's own old wallpaper isn't one of them.</summary>
    public static List<Theme> Round(List<Theme> all) { return all.Where(t => !t.still && t.mode != "restore").ToList(); }
    public static Theme Beside(List<Theme> l, string now, int d) { if (l.Count == 0) throw new Exception("there are no looks to switch to"); int i = l.FindIndex(t => t.id == now); return l[((i < 0 ? (d > 0 ? -1 : 0) : i) + d + l.Count) % l.Count]; }
    public static Theme Any(List<Theme> l, string now, Random r) { l = l.Where(t => t.id != now).ToList(); if (l.Count == 0) throw new Exception("there is no other look to switch to"); return l[r.Next(l.Count)]; }
    // Chosen inside the lock, so two presses in a row move on twice.
    public static void Step(int d) { Locked(() => ApplyNow(Beside(Round(Themes()), Current(), d))); }
    public static void Shuffle() { Locked(() => ApplyNow(Any(Round(Themes()), Current(), Random.Shared))); }

    /// <param name="more">What else to keep in theme.json.</param>
    public static Theme Add(string file, string name, string mode, bool rain, Dictionary<string, object> more = null) {
        var dir = NewDir(name); try {
            var img = Pictures.Bring(file, dir); string acc; using (var b = new Bitmap(Path.Combine(dir, img))) acc = Accent(b);
            var d = new Dictionary<string, object> { { "name", Plain(name) }, { "image", img }, { "mode", mode }, { "accent", acc }, { "widgets", "clean" }, { "category", "Mine" }, { "rain", rain }, { "order", 50 } };
            if (more != null) foreach (var x in more) d[x.Key] = x.Value; Put(Path.Combine(dir, "theme.json"), d);
        } catch (Exception) { try { Directory.Delete(dir, true); } catch (Exception) { } throw; } // only the folder made a moment ago
        return Themes().First(t => t.dir == dir);
    }
    /// <summary>The look made from this photo of Unsplash's, if there's one.</summary>
    public static Theme OfPhoto(string photo) { return Themes().FirstOrDefault(t => t.Unsplash && t.Photo("id") == photo); }
    /// <summary>The same photo picked again: what was chosen this time counts, and it's theirs to keep.</summary>
    public static Theme Renew(Theme t, string effect, bool rain) { Locked(() => { t.raw["effect"] = effect; t.raw.Remove("daily"); Save(t, "rain", rain); t.rain = rain; }); return t; }
    /// <summary>The photo of the day stays when the next one comes.</summary>
    public static void Keep(string id) { Locked(() => { var t = Themes().FirstOrDefault(x => x.id == id); if (t != null && t.raw.Remove("daily")) Put(Path.Combine(t.dir, "theme.json"), t.raw); }); }
    /// <summary>Removes photos of earlier days that weren't kept. Never the look that's on.</summary>
    public static void DropDaily() { Locked(() => { var now = Current(); foreach (var t in Themes().Where(t => t.Daily && t.id != now)) try { Directory.Delete(t.dir, true); } catch (Exception e) { Log.Error("Looks", e); } Status.Write(); }); }
    static string Accent(Bitmap b) { // most colourful common hue, lifted so it reads on any wallpaper
        var w = new double[24]; for (int y = 0; y < 60; y++) for (int x = 0; x < 60; x++) { var c = b.GetPixel(x * (b.Width - 1) / 59, y * (b.Height - 1) / 59); w[(int)(c.GetHue() / 15) % 24] += c.GetSaturation() * c.GetBrightness(); }
        double h = (Array.IndexOf(w, w.Max()) * 15 + 7.5) / 60, xx = 1 - Math.Abs(h % 2 - 1); double[] q = h < 1 ? new[] { 1, xx, 0 } : h < 2 ? new[] { xx, 1, 0 } : h < 3 ? new[] { 0, 1, xx } : h < 4 ? new[] { 0, xx, 1 } : h < 5 ? new[] { xx, 0, 1 } : new[] { 1, 0, xx };
        return string.Join(",", q.Select(v => ((int)(150 + 105 * v)).ToString()));
    }
}

// Hide all / Bring back. Keeps its own list, so only windows it minimized come back, in the same order, even if the app was closed in between.
static class Desk {
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct INFO { public int size; public RECT win, client; public int style, ex, status; public uint bx, by; public ushort atom, ver; }
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] static extern bool GetWindowInfo(IntPtr h, ref INFO i);
    [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h, int c);
    [DllImport("user32")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder b, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder b, int n);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, int f);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    static readonly string[] Shell = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "RainmeterMeterWindow" };
    static string ListFile { get { return Core.Dry ? AppPaths.File("hidden.txt") : Path.Combine(Core.Writable ? Core.Root : Directory.CreateDirectory(AppPaths.Shared).FullName, "hidden.txt"); } }
    static string Class(IntPtr h) { var b = new System.Text.StringBuilder(256); GetClassName(h, b, 256); return b.ToString(); }
    static int Pid(IntPtr h) { int p; GetWindowThreadProcessId(h, out p); return p; }
    static string Key(IntPtr h) { return h.ToInt64() + "|" + Pid(h) + "|" + Class(h); }
    static INFO Info(IntPtr h) { var i = new INFO(); i.size = Marshal.SizeOf(typeof(INFO)); GetWindowInfo(h, ref i); return i; }
    // Ordinary open windows, front to back: what the taskbar would show, without the desktop, widgets and overlays.
    static List<IntPtr> Open() {
        var l = new List<IntPtr>();
        EnumWindows((h, x) => {
            if (!IsWindowVisible(h) || IsIconic(h)) return true; int cloak; if (DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0) return true; // other virtual desktops, sleeping store apps
            var i = Info(h); bool app = (i.ex & 0x40000) != 0; if (!app && (i.ex & (0x80 | 0x08000000 | 0x20)) != 0) return true; // tool windows and click-through overlays
            var own = GetWindow(h, 4); if (!app && own != IntPtr.Zero && IsWindowVisible(own)) return true; // dialogs follow the window they belong to
            if (i.win.R <= i.win.L || i.win.B <= i.win.T || (!app && GetWindowTextLength(h) == 0) || Shell.Contains(Class(h))) return true;
            l.Add(h); return true; }, IntPtr.Zero);
        return l;
    }
    static List<IntPtr> Stack() { var l = new List<IntPtr>(); EnumWindows((h, x) => { l.Add(h); return true; }, IntPtr.Zero); return l; }
    static List<IntPtr> Hidden() {
        var l = new List<IntPtr>(); if (!File.Exists(ListFile)) return l;
        foreach (var k in File.ReadAllLines(ListFile)) { long n; if (!long.TryParse(k.Split('|')[0], out n)) continue; var h = new IntPtr(n); if (Key(h) == k && IsIconic(h)) l.Add(h); } // closed or already reopened ones drop out
        return l;
    }
    public static bool Any { get { return Core.Dry ? File.Exists(ListFile) : Hidden().Count > 0; } }
    static void Wait(Func<bool> done, int ms) { for (int i = 0; i < ms / 15 && !done(); i++) Thread.Sleep(15); }
    public static int Hide() { // returns how many refused, usually programs running as administrator
        if (Core.Dry) { Core.Note("hide windows"); File.WriteAllText(ListFile, ""); return 0; }
        var l = Open(); File.WriteAllLines(ListFile, l.Concat(Hidden()).Distinct().Select(Key)); foreach (var h in l) ShowWindowAsync(h, 7);
        Wait(() => l.All(h => IsIconic(h) || !IsWindowVisible(h)), 900);
        return l.Count(h => IsWindowVisible(h) && !IsIconic(h));
    }
    public static void Show() {
        if (Core.Dry) { Core.Note("show windows"); File.Delete(ListFile); return; }
        var l = Hidden(); for (int i = l.Count - 1; i >= 0; i--) { var h = l[i]; ShowWindowAsync(h, 9); Wait(() => !IsIconic(h), 300); }
        // Same stacking as before; always-on-top windows keep theirs. Programs come forward in their own time as they reopen, so check and repeat until it holds.
        var n = l.Where(h => !IsIconic(h) && (Info(h).ex & 8) == 0).ToList(); int good = 0;
        for (int t = 0; t < 12 && good < 3; t++) { Thread.Sleep(50); if (n.SequenceEqual(Stack().Where(n.Contains))) { good++; continue; } good = 0; var after = IntPtr.Zero; foreach (var h in n) { SetWindowPos(h, after, 0, 0, 0, 0, 0x4013); after = h; } }
        if (l.Count > 0) SetForegroundWindow(l[0]); if (File.Exists(ListFile)) File.Delete(ListFile);
    }
    // What both the button and Ctrl+Alt+B do: hide everything, or bring back what is still hidden.
    public static int Toggle() { if (Any) { Show(); return 0; } return Hide(); }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public int m; public IntPtr w, l; public int t, x, y; }
    [DllImport("user32", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int key);
    [DllImport("user32")] static extern bool KillTimer(IntPtr h, IntPtr id);
    [DllImport("user32")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, int ms, IntPtr f);
    [DllImport("user32")] static extern int GetMessage(out MSG m, IntPtr h, int a, int b);
    static readonly object Busy = new object();
    /// <summary>Toggle away from the UI thread, which has to stay free: the app's own window is hidden along with the rest.</summary>
    public static void ToggleSoon(Action<int> then = null) { var th = new Thread(() => { int left = 0; try { lock (Busy) left = Toggle(); } catch (Exception e) { Log.Error("HideAll", e); } if (then != null) AppHost.Post(() => then(left)); }) { IsBackground = true }; th.Start(); }
    /// <summary>Ctrl+Alt+B from anywhere, for as long as the app runs.</summary>
    public static void Listen() {
        if (AppPaths.TestFolder != null) return;
        // The first BlockDeck had a helper program for this.
        EventWaitHandle old; if (EventWaitHandle.TryOpenExisting("BlockDeckHotkeyStop", out old)) { old.Set(); old.Dispose(); }
        new Thread(() => {
            bool keys = RegisterHotKey(IntPtr.Zero, 1, 0x4003, 'B'); var timer = keys ? IntPtr.Zero : SetTimer(IntPtr.Zero, IntPtr.Zero, 3000, IntPtr.Zero); MSG m; // if another program holds the keys, keep trying
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) {
                if (m.m == 0x312) ToggleSoon();
                else if (!keys && (keys = RegisterHotKey(IntPtr.Zero, 1, 0x4003, 'B'))) KillTimer(IntPtr.Zero, timer);
            }
        }, 262144) { IsBackground = true, Name = "Ctrl+Alt+B" }.Start();
    }
    public static void List(string f) { File.WriteAllLines(f, Open().Select(h => { var b = new System.Text.StringBuilder(200); GetWindowText(h, b, 200); var i = Info(h).win; return Key(h) + "|" + i.L + "," + i.T + "," + i.R + "," + i.B + "|" + b; })); }
}

/// <summary>What shortcuts, other programs, the dock and Rainmeter ask for: one thing, then the program ends.</summary>
static class Commands {
    // Words that take a value, and the ones for the app itself.
    static readonly string[] Plain = { "--status", "--open", "--next", "--prev", "--random", "--fix", "--backup", "--resume", "--icons", "--hide", "--show", "--toggle", "--keys", "--nokeys" }, Valued = { "--apply", "--rain", "--windows" };
    /// <summary>Everything that starts with two dashes, except how the app itself is started. An unknown one must not open the app.</summary>
    public static bool Handles(string[] a) { return a.Length > 0 && a[0].StartsWith("--") && !a.Contains("--quiet"); }
    /// <summary>The command and its value, or null if there's no such command or its value is missing or wrong.</summary>
    public static (string Name, string Value)? Parse(string[] a) {
        if (a.Length == 0) return null; var n = a[0].ToLowerInvariant(); if (Plain.Contains(n)) return a.Length == 1 ? (n, "") : null;
        if (!Valued.Contains(n) || a.Length != 2 || a[1].Trim() == "") return null;
        var v = n == "--rain" ? a[1].ToLowerInvariant() : a[1]; return n == "--rain" && v != "on" && v != "off" && v != "toggle" ? null : (n, v);
    }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    /// <summary>0 done, 1 failed, 2 no such command or look, 3 some windows couldn't be hidden.</summary>
    public static int Run(string[] a) {
        try {
            if (Parse(a) is not { } c) return 2;
            SetProcessDPIAware(); // real screen sizes, whatever the scaling
            switch (c.Name) {
                case "--status": string s = null; if (!Core.Locked(3000, () => s = Status.Write())) s = Status.Make(); Status.Print(s); break;
                case "--open": Program.Open(); break;
                case "--next": Core.Step(1); break; case "--prev": Core.Step(-1); break; case "--random": Core.Shuffle(); break; case "--fix": Core.Snap(); break; case "--backup": Core.Backup(); break;
                case "--rain": Core.SetRain(c.Value == "toggle" ? null : c.Value == "on"); break;
                case "--resume": Core.Resume(); break; case "--icons": Core.Icons(); break; case "--hide": return Desk.Hide() == 0 ? 0 : 3; case "--show": Desk.Show(); break; case "--toggle": return Desk.Toggle() == 0 ? 0 : 3;
                case "--keys": using (Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--quiet") { UseShellExecute = true })) { } break; // the app itself listens now
                case "--windows": Desk.List(c.Value); break;
                case "--apply": var t = Core.Themes().FirstOrDefault(x => string.Equals(x.id, c.Value, StringComparison.OrdinalIgnoreCase)); if (t == null) return 2; Core.Apply(t); break;
            }
            return 0;
        } catch (Exception e) { Log.Error("Command", e); return 1; }
    }
}
