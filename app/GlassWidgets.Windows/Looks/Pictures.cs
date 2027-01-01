// Pictures people add: any camera, size or name.
#nullable disable
using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlassWidgets.Windows.Looks;

static class Pictures {
    // Far more than six big screens can show. Beyond it, one picture could take gigabytes of memory.
    const double MostPixels = 50e6; const int Longest = 16000;

    /// <summary>The size as seen when it's upright, and how the camera was held (1 = upright already, else the Exif number).</summary>
    public static (int Width, int Height, int Turn) Probe(string file) {
        using (var s = File.OpenRead(file)) {
            var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; int turn = 1;
            try { if (f.Metadata is BitmapMetadata m && m.GetQuery("System.Photo.Orientation") is ushort n && n >= 1 && n <= 8) turn = n; } catch (Exception) { } // many kinds of picture have none
            return turn >= 5 ? (f.PixelHeight, f.PixelWidth, turn) : (f.PixelWidth, f.PixelHeight, turn);
        }
    }
    /// <summary>How much smaller to make a picture of this size. 1 = leave it.</summary>
    public static double Shrink(int w, int h) { return Math.Min(1, Math.Min(Math.Sqrt(MostPixels / ((double)w * h)), (double)Longest / Math.Max(w, h))); }

    /// <summary>Puts the picture into `dir` and returns its name there. Copied as it is when possible; turned upright or made smaller when needed.</summary>
    public static string Bring(string file, string dir) {
        var p = Probe(file); var k = Shrink(p.Width, p.Height); var ext = Path.GetExtension(file).ToLowerInvariant();
        if (p.Turn == 1 && k == 1 && new[] { ".jpg", ".jpeg", ".png", ".bmp" }.Contains(ext)) {
            var to = Path.Combine(dir, "wallpaper" + ext); File.Copy(file, to); File.SetAttributes(to, FileAttributes.Normal);
            try { using (var b = new System.Drawing.Bitmap(to)) b.GetPixel(b.Width - 1, b.Height - 1); return Path.GetFileName(to); } catch (Exception) { File.Delete(to); } // another kind of picture under this name
        }
        BitmapSource src; using (var s = File.OpenRead(file)) {
            var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (k < 1) i.DecodePixelWidth = Math.Max(1, (int)((p.Turn >= 5 ? p.Height : p.Width) * k)); i.StreamSource = s; i.EndInit(); i.Freeze(); src = i;
        }
        var t = Upright(p.Turn); if (!t.IsIdentity) src = new TransformedBitmap(src, new MatrixTransform(t));
        var e = new JpegBitmapEncoder { QualityLevel = 96 }; e.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(src, PixelFormats.Bgr24, null, 0)));
        using (var o = File.Create(Path.Combine(dir, "wallpaper.jpg"))) e.Save(o); return "wallpaper.jpg";
    }
    public static Matrix Upright(int turn) {
        switch (turn) {
            case 2: return new Matrix(-1, 0, 0, 1, 0, 0); case 3: return new Matrix(-1, 0, 0, -1, 0, 0); case 4: return new Matrix(1, 0, 0, -1, 0, 0);
            case 5: return new Matrix(0, 1, 1, 0, 0, 0); case 6: return new Matrix(0, 1, -1, 0, 0, 0); case 7: return new Matrix(0, -1, -1, 0, 0, 0); case 8: return new Matrix(0, -1, 1, 0, 0, 0);
            default: return Matrix.Identity;
        }
    }
}
