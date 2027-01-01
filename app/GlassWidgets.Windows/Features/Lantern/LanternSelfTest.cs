using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Desk;
using GlassWidgets.Windows.Features.Desk;

namespace GlassWidgets.Windows.Features.Lantern;

/// <summary>The page's files and what goes between it and the widget. The room itself is tried by `--lantern-test`.</summary>
internal sealed class LanternSelfTest : SelfTest
{
    public override Task Run()
    {
        foreach (var name in new[] { "index.html", "room.js", "room.css", "newsreader-latin-400-normal.woff2" })
        {
            using var data = LanternPage.Open(LanternPage.Site + name)?.Data;
            Check(data is { Length: > 100 }, name + " is in the program");
        }
        foreach (var other in new[] { "https://example.com/index.html", LanternPage.Site, LanternPage.Site + "stills/small-song.jpg", LanternPage.Site + "../index.html", LanternPage.Site + "index.html?x", LanternPage.Site + "nothing.js", "file:///C:/index.html" })
            Check(LanternPage.Open(other) == null, "not served: " + other);

        Equal(LanternPage.Heard(LanternPage.Home, "ready"), LanternPage.Word.Ready, "a word it has");
        Equal(LanternPage.Heard(LanternPage.Home, "Ready"), null, "a word it hasn't");
        Equal(LanternPage.Heard(LanternPage.Home, null), null, "not a word");
        Equal(LanternPage.Heard("https://example.com/", "ready"), null, "another page");

        var at = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var t = new MediaTrack("Player.exe", "A \"song\" </script>", "B", "C", 200, 10, true, 1, at);
        var song = JsonDocument.Parse(LanternPage.Song(t, "", at.AddSeconds(5))).RootElement;
        Equal(song.GetProperty("type").GetString(), "song", "its type");
        Equal(song.GetProperty("song").GetProperty("title").GetString(), t.Title, "the title as it is");
        Check(Math.Abs(song.GetProperty("song").GetProperty("position").GetDouble() - 15) < 0.01, "where the song is now");
        Equal(JsonDocument.Parse(LanternPage.Words(t, "x")).RootElement.GetProperty("key").GetString(), song.GetProperty("song").GetProperty("key").GetString(), "words belong to their song");
        Equal(JsonDocument.Parse(LanternPage.Song(null, "", at)).RootElement.GetProperty("song").ValueKind, JsonValueKind.Null, "no song");

        var done = new TaskCompletionSource();
        var thread = new Thread(() => { try { Pictures(); done.SetResult(); } catch (Exception e) { done.SetException(e); } finally { System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown(); } }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    private void Pictures()
    {
        foreach (var shape in Enum.GetValues<Room>())
            foreach (var playing in new[] { true, false }) Check(LanternPage.Still(shape, playing) is { PixelWidth: >= 300 }, $"a picture of {shape}, {playing}");
        var cover = LanternPage.Cover(new NowPlayingStore(true).Artwork);
        Check(cover.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal), "the cover is a picture the page takes");
        using var s = new MemoryStream(Convert.FromBase64String(cover[(cover.IndexOf(',') + 1)..]));
        Check(BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).PixelWidth == 336, "whole");
        Equal(LanternPage.Cover(null), "", "no cover");
    }
}
