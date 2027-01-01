using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GlassWidgets.Features.Lantern;

/// <summary>
/// The words of a song with their times (LRC), for the wall of the Lantern Room. Found the way that project does it
/// (electron/lyrics.ts): what was found before, else LRCLIB, a free collection that needs no account. It gets the title,
/// artist, album and length of the song and nothing else.
/// </summary>
public static class SongWords
{
    private const int Most = 400;
    private const int Longest = 200_000;
    private static readonly TimeSpan AskAgain = TimeSpan.FromDays(3);

    private static string Folder => AppPaths.File("lantern-words");
    private static string FileOf(string title, string artist, double duration) =>
        Path.Combine(Folder, Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes($"{title}|{artist}|{Math.Round(duration)}".ToLowerInvariant())))[..20] + ".json");

    /// <summary>Null when nobody wrote them down, or there's no connection. Any thread.</summary>
    public static async Task<string?> Find(string title, string artist, string album, double duration)
    {
        if (title.Length == 0 || artist.Length == 0) return null;
        var file = FileOf(title, artist, duration);
        try
        {
            var known = J.Parse(File.ReadAllBytes(file));
            if (known.Get("text").Words is { Length: > 0 } text) return text;
            if (known.Get("at").Date is { } at && DateTime.UtcNow - at < AskAgain && at <= DateTime.UtcNow) return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        string? found = null;
        if (album.Length > 0 && duration > 0)
        {
            if (await Ask("get", ("track_name", title), ("artist_name", artist), ("album_name", album), ("duration", Math.Round(duration).ToString(System.Globalization.CultureInfo.InvariantCulture))) is not { } exact) return null;
            found = Words(exact);
        }
        if (found == null)
        {
            if (await Ask("search", ("track_name", title), ("artist_name", artist)) is not { } list) return null;
            found = Best(list, duration);
        }
        Keep(file, found);
        return found;
    }

    /// <summary>Null without an answer; something empty when the answer is that there's nothing.</summary>
    private static async Task<JsonElement?> Ask(string what, params (string Name, string Value)[] about)
    {
        var url = $"https://lrclib.net/api/{what}?{string.Join("&", about.Select(a => $"{a.Name}={Uri.EscapeDataString(a.Value)}"))}";
        var reply = await Net.Send(url, timeout: 12, limit: 4 << 20);
        return reply == null || (!reply.Ok && reply.Status != 404) ? null : reply.Ok ? reply.Json : default(JsonElement);
    }

    private static string? Words(JsonElement song) => song.Get("syncedLyrics").Words is { Length: > 0 and < Longest } t ? t : null;

    /// <summary>The one whose length is closest, if that's within a few seconds: another recording has its words at other times.</summary>
    public static string? Best(JsonElement list, double duration) =>
        list.Items.Where(s => Words(s) != null).Select(s => (Song: s, Off: duration > 0 ? Math.Abs((s.Get("duration").Num ?? 0) - duration) : 0)).Where(s => s.Off <= 4).OrderBy(s => s.Off).Select(s => Words(s.Song)).FirstOrDefault();

    private static void Keep(string file, string? text)
    {
        AppPaths.WriteSafely(file, JsonSerializer.SerializeToUtf8Bytes(new { text, at = DateTime.UtcNow }));
        try { foreach (var old in new DirectoryInfo(Folder).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Skip(Most)) old.Delete(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

internal sealed class SongWordsSelfTest : SelfTest
{
    public override async Task Run()
    {
        var asked = new List<string>();
        var answers = new Queue<Net.Reply?>();
        var before = Net.Stub;
        Net.Stub = r => { asked.Add(r.RequestUri!.AbsoluteUri); return Task.FromResult(answers.Dequeue()); };
        static Net.Reply Json(string t, int status = 200) => new(status, Encoding.UTF8.GetBytes(t), []);
        try
        {
            answers.Enqueue(Json("""{"syncedLyrics":"[00:01.00]hello","duration":100}"""));
            Equal(await SongWords.Find("A & B", "C", "D", 100.4), "[00:01.00]hello", "the exact song");
            Equal(asked.Single(), "https://lrclib.net/api/get?track_name=A%20%26%20B&artist_name=C&album_name=D&duration=100", "only the song is sent");
            Equal(await SongWords.Find("a & b", "c", "", 100), "[00:01.00]hello", "remembered");
            Equal(asked.Count, 1, "without asking again");

            answers.Enqueue(Json("{}", 404));
            answers.Enqueue(Json("""[{"syncedLyrics":"far","duration":180},{"syncedLyrics":"near","duration":202},{"syncedLyrics":null,"duration":200},5]"""));
            Equal(await SongWords.Find("E", "C", "D", 200), "near", "the closest recording");
            answers.Enqueue(Json("""[{"syncedLyrics":"far","duration":180}]"""));
            Equal(await SongWords.Find("F", "C", "", 200), null, "another recording isn't it");
            Equal(await SongWords.Find("F", "C", "", 200), null, "nothing, remembered too");
            answers.Enqueue(null);
            Equal(await SongWords.Find("G", "C", "", 10), null, "no connection");
            answers.Enqueue(Json("""[{"syncedLyrics":"now","duration":11}]"""));
            Equal(await SongWords.Find("G", "C", "", 10), "now", "asked again when there is one");
            answers.Enqueue(Json("busy", 503));
            Equal(await SongWords.Find("H", "C", "", 10), null, "a server in trouble");
            Equal(await SongWords.Find("Radio", "", "", 0), null, "nobody to ask about");
            Equal(answers.Count, 0, "every answer was asked for");
        }
        finally { Net.Stub = before; }
    }
}
