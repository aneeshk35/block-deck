using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using GlassWidgets.Features.Photos;
using GlassWidgets.Windows.Looks;

namespace GlassWidgets.Windows;

/// <summary>A made-up Unsplash for tests and drawings. Nothing in it is a real photo or photographer.</summary>
internal static class UnsplashSample
{
    public const string Key = "sample-sample-sample-sample-sample";
    private static readonly string[] People = ["Ada Example", "Bo Sample", "Maximiliana Longname-Placeholder", "Cy Test"], Titles = ["low fog between dark pine trees", "a lake under a very clear sky", "first light on the ridge", "the valley after the storm"];

    /// <summary>Answers like Unsplash does. With a status other than 200, every question gets that.</summary>
    public static UnsplashApi Make(int count = 12, int status = 200, List<string>? asked = null, string word = "p", Func<byte[]>? picture = null) => new(Key, (url, _, _, _) =>
    {
        asked?.Add(url);
        Net.Reply Text(string s) => new(status, Encoding.UTF8.GetBytes(s), []);
        if (status != 200) return Task.FromResult<Net.Reply?>(Text("Rate Limit Exceeded"));
        if (url.StartsWith("https://images.")) return Task.FromResult<Net.Reply?>(new(200, picture?.Invoke() ?? Picture(url), []));
        if (url.Contains("/download")) return Task.FromResult<Net.Reply?>(Text("{}"));
        var photos = Enumerable.Range(0, count).Select(i => new
        {
            id = word + i, width = 6000, height = 4000, color = "#2A3A44", alt_description = Titles[i % Titles.Length],
            urls = new { raw = $"https://images.unsplash.com/{word}{i}?ixid=x", small = $"https://images.unsplash.com/{word}{i}?ixid=x&w=400" },
            links = new { html = $"https://unsplash.com/photos/{word}{i}", download_location = $"https://api.unsplash.com/photos/{word}{i}/download?ixid=x" },
            user = new { name = People[i % People.Length], links = new { html = "https://unsplash.com/@sample" } },
        }).ToList();
        return Task.FromResult<Net.Reply?>(Text(url.Contains("/random") ? JsonSerializer.Serialize(photos) : JsonSerializer.Serialize(new { total = count * 9, total_pages = count == 0 ? 0 : 9, results = photos })));
    });

    /// <summary>One of the looks' own small pictures when there are any, or else a sky.</summary>
    private static byte[] Picture(string url)
    {
        var n = int.Parse(new string([.. new Uri(url).AbsolutePath.Where(char.IsAsciiDigit)]));
        var looks = Core.Themes().Where(t => Core.HasThumb(t) && t.mode != "restore").ToList();
        if (looks.Count > 0) return File.ReadAllBytes(Path.Combine(looks[n % looks.Count].dir, "thumb.jpg"));
        return Sky(600, 400, n);
    }

    public static byte[] Sky(int w, int h, int n = 0)
    {
        using var b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b))
        using (var brush = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(30 + n * 11 % 90, 60, 110), Color.FromArgb(230, 150 + n * 17 % 80, 110), 90f)) g.FillRectangle(brush, 0, 0, w, h);
        using var s = new MemoryStream();
        b.Save(s, ImageFormat.Jpeg);
        return s.ToArray();
    }
}
