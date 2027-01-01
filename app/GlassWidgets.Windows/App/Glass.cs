using System;
using GlassWidgets.Windows.Looks;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlassWidgets.Windows;

/// <summary>
/// Tells BlockDeckLive where the widgets are, so it can blur and bend the moving picture behind each one. Windows can't do
/// that for other programs' pictures. The layout of the shared memory is described in live/Live.cs.
/// </summary>
internal sealed class GlassShare : IDisposable
{
    public const int Most = 96, Head = 256, Bytes = Head + Most * 32;
    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private float[] _last = [];
    private int _turn;

    public GlassShare(string name)
    {
        _file = MemoryMappedFile.CreateOrOpen(name, Bytes);
        _view = _file.CreateViewAccessor();
        _turn = _view.ReadInt32(4) & ~1;
        _view.Write(0, 0x31474442);
        _view.Write(16, Environment.ProcessId);
    }

    /// <summary>One piece of glass, in pixels of the whole desktop.</summary>
    public readonly record struct Pane(double Left, double Top, double Right, double Bottom, double Corner, double Tint, double Scale);

    public void Write(IReadOnlyList<Pane> panes)
    {
        var all = panes.Take(Most).SelectMany(p => new[] { (float)p.Left, (float)p.Top, (float)p.Right, (float)p.Bottom, (float)p.Corner, (float)p.Tint, 1f, (float)p.Scale }).ToArray();
        if (all.AsSpan().SequenceEqual(_last) && _turn != 0) return;
        _last = all;
        _view.Write(4, ++_turn | 1);
        _turn |= 1;
        System.Threading.Thread.MemoryBarrier();
        _view.Write(8, all.Length / 8);
        _view.Write(16, Environment.ProcessId);
        _view.WriteArray(Head, all, 0, all.Length);
        System.Threading.Thread.MemoryBarrier();
        _view.Write(4, ++_turn);
    }

    /// <summary>The moving wallpaper is on and draws the glass.</summary>
    public bool Drawn
    {
        get
        {
            var id = _view.ReadInt32(12);
            if (id == 0) return false;
            if (id == _known && (DateTime.UtcNow - _looked).TotalSeconds < 2) return true;
            try { using var p = System.Diagnostics.Process.GetProcessById(id); if (p.HasExited) return false; }
            catch (ArgumentException) { return false; }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            (_known, _looked) = (id, DateTime.UtcNow);
            return true;
        }
    }
    private int _known;
    private DateTime _looked;

    public void Dispose()
    {
        try { Write([]); } catch (ObjectDisposedException) { }
        _view.Dispose();
        _file.Dispose();
    }
}

/// <summary>
/// The same glass for wallpapers that don't move: a small blurred copy of what each monitor shows, made once per wallpaper.
/// </summary>
internal static class StillGlass
{
    private const int Small = 4;
    private sealed record Screen(System.Drawing.Rectangle Area, BitmapSource Picture);
    private static List<Screen> _screens = [];
    private static string _made = "";
    private static bool _busy;
    /// <summary>There are new pictures. UI thread.</summary>
    public static event Action? Changed;

    /// <summary>Looks whether the wallpaper is another one than before. Cheap when it isn't.</summary>
    public static void Look()
    {
        if (_busy) return;
        _busy = true;
        Task.Run(() =>
        {
            List<Screen>? fresh = null;
            try
            {
                var wall = Wall.Open();
                var files = wall.Monitors().Select(m => (m.r, File: wall.Plain ? "" : wall.Get(m.id))).ToList();
                var now = string.Join("|", files.Select(f => $"{f.r}{f.File}{(File.Exists(f.File) ? File.GetLastWriteTimeUtc(f.File).Ticks : 0)}"));
                if (now != _made)
                {
                    fresh = [.. files.Where(f => File.Exists(f.File)).Select(f => new Screen(f.r, Blurred(f.File, f.r.Width, f.r.Height)))];
                    _made = now;
                }
            }
            catch (Exception e) { Log.Error("Still glass", e); }
            return fresh;
        }).ContinueWith(t => AppHost.Post(() => { _busy = false; if (t.Result is { } got) { _screens = got; Changed?.Invoke(); } }));
    }

    /// <summary>What goes behind a widget at that place on the desktop, in pixels; null when nothing is known.</summary>
    public static Brush? Behind(System.Drawing.Rectangle at)
    {
        var s = _screens.Where(x => x.Area.IntersectsWith(at)).MaxBy(x => { var o = System.Drawing.Rectangle.Intersect(x.Area, at); return o.Width * o.Height; });
        if (s == null) return null;
        var b = new ImageBrush(s.Picture)
        {
            ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Stretch = Stretch.Fill,
            Viewbox = new Rect((double)(at.X - s.Area.X) / s.Area.Width, (double)(at.Y - s.Area.Y) / s.Area.Height, (double)at.Width / s.Area.Width, (double)at.Height / s.Area.Height),
        };
        b.Freeze();
        return b;
    }

    /// <summary>A quarter of the size, blurred, with stronger colours and bright places held back.</summary>
    public static BitmapSource Blurred(string file, int width, int height)
    {
        int w = Math.Max(8, width / Small), h = Math.Max(8, height / Small);
        var px = new byte[w * h * 4];
        using (var src = new System.Drawing.Bitmap(file))
        using (var to = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (var g = System.Drawing.Graphics.FromImage(to))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                // Filling the screen, as Windows does with BlockDeck's pictures.
                var k = Math.Max((double)w / src.Width, (double)h / src.Height);
                g.DrawImage(src, (float)((w - src.Width * k) / 2), (float)((h - src.Height * k) / 2), (float)(src.Width * k), (float)(src.Height * k));
            }
            var d = to.LockBits(new(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, to.PixelFormat);
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
            to.UnlockBits(d);
        }
        // Three box blurs look like a Gaussian one.
        var radius = Math.Max(2, (int)Math.Round(6 * Math.Min(width, height) / 1080.0));
        for (var i = 0; i < 3; i++) { Box(px, w, h, radius, 4, w * 4); Box(px, h, w, radius, w * 4, 4); }
        for (var i = 0; i < px.Length; i += 4)
        {
            double b = px[i], g = px[i + 1], r = px[i + 2], l = 0.3 * r + 0.59 * g + 0.11 * b;
            var t = Math.Clamp((l / 255 - 0.34) / 0.58, 0, 1);
            var k = (1 - 0.38 * t * t * (3 - 2 * t)) * 0.97;
            byte Put(double c) => (byte)Math.Clamp((l + (c - l) * 1.62) * k + 8, 0, 255);
            (px[i], px[i + 1], px[i + 2], px[i + 3]) = (Put(b), Put(g), Put(r), 255);
        }
        var made = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        made.Freeze();
        return made;
    }

    /// <summary>One box blur along lines of `length` pixels, `step` bytes apart.</summary>
    private static void Box(byte[] px, int length, int lines, int radius, int step, int next)
    {
        Parallel.For(0, lines, line =>
        {
            var at = line * next;
            var old = new byte[length];
            for (var c = 0; c < 3; c++)
            {
                for (var i = 0; i < length; i++) old[i] = px[at + i * step + c];
                var sum = 0;
                for (var i = -radius; i <= radius; i++) sum += old[Math.Clamp(i, 0, length - 1)];
                for (var i = 0; i < length; i++)
                {
                    px[at + i * step + c] = (byte)(sum / (radius * 2 + 1));
                    sum += old[Math.Min(length - 1, i + radius + 1)] - old[Math.Max(0, i - radius)];
                }
            }
        });
    }
}

internal sealed class GlassSelfTest : SelfTest
{
    public override Task Run()
    {
        var name = "BlockDeckGlassSelfTest" + Environment.ProcessId;
        using (var share = new GlassShare(name))
        using (var file = MemoryMappedFile.OpenExisting(name))
        using (var v = file.CreateViewAccessor())
        {
            Equal(v.ReadInt32(0), 0x31474442, "says what it is");
            Check(!share.Drawn, "nobody draws glass yet");
            share.Write([new(10, 20, 174, 184, 25, 0.3, 1), new(-500, 0, -100, 164, 25, 0.3, 1.5)]);
            var turn = v.ReadInt32(4);
            Check(turn > 0 && turn % 2 == 0, "a finished change is even");
            Equal(v.ReadInt32(8), 2, "two widgets");
            Equal(v.ReadSingle(GlassShare.Head + 32), -500f, "left of the second");
            share.Write([new(10, 20, 174, 184, 25, 0.3, 1), new(-500, 0, -100, 164, 25, 0.3, 1.5)]);
            Equal(v.ReadInt32(4), turn, "nothing new, nothing written");
            share.Write([]);
            Check(v.ReadInt32(8) == 0 && v.ReadInt32(4) > turn, "none left");
            share.Write([.. Enumerable.Range(0, 200).Select(i => new GlassShare.Pane(i, 0, i + 100, 100, 9, 0, 1))]);
            Equal(v.ReadInt32(8), GlassShare.Most, "no more than fit");
            v.Write(12, Environment.ProcessId);
            Check(share.Drawn, "drawn by a program that runs");
            v.Write(12, int.MaxValue - 3);
            Check(!share.Drawn, "not by one that's gone");
        }
        var png = Path.Combine(Path.GetTempPath(), name + ".png");
        try
        {
            using (var b = new System.Drawing.Bitmap(400, 300)) { using (var g = System.Drawing.Graphics.FromImage(b)) { g.Clear(System.Drawing.Color.Black); g.FillRectangle(System.Drawing.Brushes.White, 200, 0, 200, 300); } b.Save(png); }
            var s = StillGlass.Blurred(png, 1920, 1080);
            Check(s.PixelWidth == 480 && s.PixelHeight == 270 && s.IsFrozen, "a small copy for the screen");
            var px = new byte[480 * 270 * 4]; s.CopyPixels(px, 480 * 4, 0);
            int At(int x) => px[(135 * 480 + x) * 4];
            Check(At(20) < 20 && At(460) is > 120 and < 200, "dark stays dark, white is held back");
            Check(At(240) > At(228) && At(228) > At(216), "soft in between");
        }
        finally { File.Delete(png); }
        return Task.CompletedTask;
    }
}
