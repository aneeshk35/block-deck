using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Desk;

namespace GlassWidgets.Windows.Features.Lantern;

/// <summary>What the room's page is made of, and the messages it gets and gives. Its source is in app/lantern-room.</summary>
internal static class LanternPage
{
    /// <summary>An address that can't exist, so nothing outside this program ever answers for it.</summary>
    public const string Site = "https://lantern-room.invalid/";
    public const string Home = Site + "index.html";
    private const string Prefix = "lantern/";

    private static readonly Dictionary<string, string> Types = new() { [".html"] = "text/html; charset=utf-8", [".js"] = "text/javascript; charset=utf-8", [".css"] = "text/css; charset=utf-8", [".woff2"] = "font/woff2" };

    /// <summary>A file of the page, or null for anything else anyone could ask for.</summary>
    public static (Stream Data, string Type)? Open(string address)
    {
        if (!address.StartsWith(Site, StringComparison.Ordinal)) return null;
        var name = address[Site.Length..];
        if (name.Contains('/') || !Types.TryGetValue(Path.GetExtension(name), out var type)) return null;
        return typeof(LanternPage).Assembly.GetManifestResourceStream(Prefix + name) is { } s ? (s, type) : null;
    }

    public static string NameOf(Room shape) => shape switch { Room.Small => "small", Room.Medium => "medium", _ => "large" };

    private static readonly Dictionary<string, BitmapSource?> Stills = [];
    /// <summary>A picture of the room: with a song of the project's own, or without music.</summary>
    public static BitmapSource? Still(Room shape, bool song)
    {
        var name = $"{NameOf(shape)}-{(song ? "song" : "empty")}.jpg";
        if (Stills.TryGetValue(name, out var known)) return known;
        using var s = typeof(LanternPage).Assembly.GetManifestResourceStream(Prefix + "stills/" + name);
        return Stills[name] = s == null ? null : Desk.DeskImages.Read(s, 0);
    }

    // ---- To the page

    /// <summary>Short, and the same for every report about one song.</summary>
    public static string KeyOf(MediaTrack t) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(t.Key)))[..24];

    public static string Song(MediaTrack? t, string cover, DateTime now) => JsonSerializer.Serialize(new
    {
        type = "song",
        song = t == null ? null : new { key = KeyOf(t), title = t.Title, artist = t.Artist, album = t.Album, cover, duration = t.Duration, position = t.LivePosition(now), playing = t.Playing },
    });

    public static string Words(MediaTrack t, string? text) => JsonSerializer.Serialize(new { type = "lyrics", key = KeyOf(t), text = text ?? "" });
    public static string Look(Room shape, bool words, bool dim) => JsonSerializer.Serialize(new { type = "look", shape = NameOf(shape), words, dim });

    /// <summary>The picture as the page takes it, or nothing. UI thread.</summary>
    public static string Cover(ImageSource? art)
    {
        if (art == null || art.Width <= 0 || art.Height <= 0) return "";
        var bitmap = art as BitmapSource;
        if (bitmap == null)
        {
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen()) dc.DrawImage(art, new System.Windows.Rect(0, 0, 336, 336));
            var drawn = new RenderTargetBitmap(336, 336, 96, 96, PixelFormats.Pbgra32);
            drawn.Render(v);
            bitmap = drawn;
        }
        using var s = new MemoryStream();
        new JpegBitmapEncoder { QualityLevel = 90, Frames = { BitmapFrame.Create(bitmap) } }.Save(s);
        return "data:image/jpeg;base64," + Convert.ToBase64String(s.ToArray());
    }

    // ---- From the page

    public enum Word { Ready, Drawn, Still, Broken }

    /// <summary>One of the few words it has, said by our own page; null for anything else.</summary>
    public static Word? Heard(string source, string? message) => source != Home ? null : message switch { "ready" => Word.Ready, "drawn" => Word.Drawn, "still" => Word.Still, "broken" => Word.Broken, _ => null };
}
