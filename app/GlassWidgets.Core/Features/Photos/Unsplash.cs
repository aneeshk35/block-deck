using System.Globalization;
using System.Text;
using System.Text.Json;

namespace GlassWidgets.Features.Photos;

/// <summary>Why there's no answer that can be used.</summary>
public enum PhotoProblem { None, Offline, WrongKey, Limit, Gone, Odd }

/// <summary>One photo from Unsplash. Every address in it was checked to be one of theirs.</summary>
/// <param name="Color">"#rrggbb", shown until the picture is there.</param>
/// <param name="Raw">The original, which takes a size. Kept as it came: it holds the code that counts the view.</param>
/// <param name="Small">About 400 wide, for the grid.</param>
/// <param name="Page">The photo on unsplash.com.</param>
/// <param name="ArtistPage">The photographer on unsplash.com.</param>
/// <param name="Used">What Unsplash wants to be called when the photo is taken.</param>
public sealed record UnsplashPhoto(string Id, string Title, string Color, int Width, int Height, string Raw, string Small, string Page, string Artist, string ArtistPage, string Used)
{
    /// <summary>A short name for a look: "Fog over a pine forest".</summary>
    public string Name
    {
        get
        {
            var s = Title;
            if (s.Length > 42)
            {
                var end = s.LastIndexOf(' ', 42);
                s = s[..(end > 12 ? end : char.IsHighSurrogate(s[41]) ? 41 : 42)].TrimEnd(' ', ',', '.', ';', ':', '-');
            }
            return s.Length == 0 ? "Photo by " + Artist : char.ToUpper(s[0], CultureInfo.CurrentCulture) + s[1..];
        }
    }
    public string Credit => $"Photo by {Artist} on Unsplash";
}

/// <param name="Pages">How many pages there are for this search.</param>
public sealed record PhotoPage(PhotoProblem Problem, List<UnsplashPhoto> Photos, int Page = 1, int Pages = 0);

/// <summary>
/// Unsplash's official API (unsplash.com/documentation) with the person's own free Access Key. The key only ever goes to
/// api.unsplash.com. What comes back is treated as untrusted: a photo with anything odd about it is left out.
/// </summary>
/// <param name="send">Tests put a stand-in here; null means the real network. Address, headers, seconds, most bytes.</param>
public sealed class UnsplashApi(string key, Func<string, Dictionary<string, string>, double, int, Task<Net.Reply?>>? send = null)
{
    public const int PerPage = 24, Biggest = 6000, MostBytes = 80 << 20;
    private const string Api = "https://api.unsplash.com";
    /// <summary>Unsplash asks that links say where people come from.</summary>
    private const string From = "utm_source=blockdeck&utm_medium=referral";
    public const string Home = "https://unsplash.com/?" + From;
    /// <summary>Where a key is made. The person does that themselves.</summary>
    public const string KeyPage = "https://unsplash.com/developers";

    public static readonly string[] Topics = ["Mountains", "Forest", "Rain", "City at night", "Ocean", "Snow", "Desert", "Space", "Autumn", "Waterfall", "Northern lights", "Clouds"];

    private readonly Func<string, Dictionary<string, string>, double, int, Task<Net.Reply?>> _send = send ?? ((url, headers, timeout, limit) => Net.Send(url, "GET", headers, null, timeout, limit));

    /// <summary>What an Access Key can look like. Anything else isn't even sent, so nothing typed by mistake leaves this PC.</summary>
    public static bool LooksLikeKey(string? s) => s is { Length: >= 20 and <= 128 } && s.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public static string Words(PhotoProblem p) => p switch
    {
        PhotoProblem.Offline => "Couldn't reach Unsplash. Check your internet connection and try again.",
        PhotoProblem.WrongKey => "Unsplash doesn't accept this key. Copy the Access Key (not the Secret Key) again.",
        PhotoProblem.Limit => "That was this hour's share of Unsplash requests. A new key has 50 an hour. Try again a little later.",
        PhotoProblem.Gone => "That photo isn't on Unsplash any more. Pick another one.",
        PhotoProblem.Odd => "Unsplash sent something BlockDeck can't use. Try again, or pick another photo.",
        _ => "",
    };

    // ---- Asking

    /// <summary>One page of landscape photos.</summary>
    public async Task<PhotoPage> Search(string words, int page)
    {
        page = Math.Clamp(page, 1, 400);
        var (problem, json) = await Ask($"{Api}/search/photos?query={Uri.EscapeDataString(Query(words))}&page={page}&per_page={PerPage}&orientation=landscape&content_filter=high");
        if (problem != PhotoProblem.None) return new(problem, []);
        var results = json.Get("results");
        if (!results.IsArray) return new(PhotoProblem.Odd, []);
        return new(PhotoProblem.None, [.. results.Items.Take(PerPage).Select(Read).OfType<UnsplashPhoto>().DistinctBy(p => p.Id)], page, (int)Math.Clamp(json.Get("total_pages").Int ?? 1, 0, 400));
    }

    /// <summary>Any landscape photo that fits these words. A few are asked for at once, as some can't be used.</summary>
    public async Task<(PhotoProblem Problem, UnsplashPhoto? Photo)> Random(string words)
    {
        var (problem, json) = await Ask($"{Api}/photos/random?query={Uri.EscapeDataString(Query(words))}&orientation=landscape&content_filter=high&count=5");
        if (problem != PhotoProblem.None) return (problem, null);
        var photo = (json.IsArray ? json.Items : [json]).Select(Read).FirstOrDefault(p => p != null);
        return photo == null ? (PhotoProblem.Odd, null) : (PhotoProblem.None, photo);
    }

    /// <summary>The small picture for the grid, from Unsplash's own address. Null when there's none to show.</summary>
    public async Task<byte[]?> Thumb(UnsplashPhoto p) => await Picture(p.Small, 20, 4 << 20) is (PhotoProblem.None, { } data) ? data : null;

    /// <summary>The picture, big enough for a desktop of this size. Tells Unsplash first that it's being used, as they ask.</summary>
    public async Task<(PhotoProblem Problem, byte[]? Data)> Download(UnsplashPhoto p, int width, int height)
    {
        if (!IsUsed(p.Used)) return (PhotoProblem.Odd, null);
        var (problem, _) = await Ask(p.Used);
        return problem != PhotoProblem.None ? (problem, null) : await Picture(Sized(p, width, height), 180, MostBytes);
    }

    private async Task<(PhotoProblem, JsonElement)> Ask(string url)
    {
        if (!LooksLikeKey(key)) return (PhotoProblem.WrongKey, default);
        var r = await _send(url, new() { ["Authorization"] = "Client-ID " + key, ["Accept-Version"] = "v1" }, 20, 8 << 20);
        if (r == null) return (PhotoProblem.Offline, default);
        // Over the limit is a 403 with plain words, and so is a key that isn't allowed something: the counter tells them apart.
        if (r.Status == 429 || r.Status == 403 && (r.Headers.GetValueOrDefault("x-ratelimit-remaining")?.Trim() == "0" || r.Text.Contains("Rate Limit", StringComparison.OrdinalIgnoreCase))) return (PhotoProblem.Limit, default);
        if (r.Status is 401 or 403) return (PhotoProblem.WrongKey, default);
        if (r.Status == 404) return (PhotoProblem.Gone, default);
        if (!r.Ok) return (PhotoProblem.Odd, default);
        var json = r.Json;
        return json.IsObject || json.IsArray ? (PhotoProblem.None, json) : (PhotoProblem.Odd, default);
    }

    private async Task<(PhotoProblem, byte[]?)> Picture(string url, double timeout, int limit)
    {
        if (!IsPicture(url)) return (PhotoProblem.Odd, null);
        // No key here. Naming a header also keeps redirects on the same server.
        var r = await _send(url, new() { ["Accept"] = "image/jpeg" }, timeout, limit);
        if (r == null) return (PhotoProblem.Offline, null);
        if (r.Status is 404 or 410) return (PhotoProblem.Gone, null);
        if (!r.Ok || !IsWholeJpeg(r.Data) || r.Headers.GetValueOrDefault("content-length") is { } said && long.TryParse(said, out var n) && n != r.Data.Length) return (PhotoProblem.Odd, null);
        return (PhotoProblem.None, r.Data);
    }

    /// <summary>A jpg by what's in it, not by what it's called, with its end still on.</summary>
    public static bool IsWholeJpeg(ReadOnlySpan<byte> d) => d.Length > 100 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF && d[^Math.Min(d.Length, 64)..].IndexOf(End) >= 0;
    private static ReadOnlySpan<byte> End => [0xFF, 0xD9];

    // ---- Addresses

    private static Uri? Theirs(string? url) =>
        url is { Length: > 0 and <= 2000 } && !url.Any(c => c <= ' ' || c == '\\' || c > '~') && Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo.Length == 0
            && (u.Host == "unsplash.com" || u.Host.EndsWith(".unsplash.com", StringComparison.Ordinal)) ? u : null;

    /// <summary>A web page of theirs.</summary>
    public static bool IsPage(string? url) => Theirs(url) is { Host: "unsplash.com" or "www.unsplash.com" };
    public static bool IsPicture(string? url) => Theirs(url) is { Host: "images.unsplash.com" };
    /// <summary>The key is sent along to this one, so it must be exactly the address for counting uses.</summary>
    public static bool IsUsed(string? url) => Theirs(url) is { Host: "api.unsplash.com" } u && u.AbsolutePath.StartsWith("/photos/", StringComparison.Ordinal) && u.AbsolutePath.EndsWith("/download", StringComparison.Ordinal);

    /// <summary>A page with where the visitor comes from.</summary>
    public static string Link(string page)
    {
        var u = new UriBuilder(page) { Fragment = "", Port = -1 };
        var rest = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Where(q => !q.StartsWith("utm_", StringComparison.OrdinalIgnoreCase));
        u.Query = string.Join("&", rest.Append(From));
        return u.Uri.AbsoluteUri;
    }

    /// <summary>How wide the picture has to be to cover a desktop of this size without being enlarged, as far as the original goes.</summary>
    public static int WidthFor(int photoWidth, int photoHeight, int width, int height) =>
        (int)Math.Clamp(Math.Ceiling(Math.Max(width, (double)height * photoWidth / photoHeight)), 640, Math.Min(Biggest, Math.Max(640, photoWidth)));

    /// <summary>The original's address, asking for a good jpg of the right size. What Unsplash itself put in it stays.</summary>
    public static string Sized(UnsplashPhoto p, int width, int height)
    {
        var u = new UriBuilder(p.Raw) { Fragment = "", Port = -1 };
        var rest = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Where(q => q.Split('=')[0].ToLowerInvariant() is not ("w" or "h" or "q" or "fm" or "fit" or "crop" or "dpr" or "auto"));
        u.Query = string.Join("&", rest.Concat([$"w={WidthFor(p.Width, p.Height, width, height)}", "q=88", "fm=jpg", "fit=max"]));
        return u.Uri.AbsoluteUri;
    }

    // ---- Reading

    private static string Query(string words) { var s = Clean(words, 100); return s.Length == 0 ? Topics[0] : s; }

    /// <summary>One line of ordinary text: no control characters, and none that turn the reading direction around.</summary>
    public static string Clean(string? text, int most)
    {
        var b = new StringBuilder();
        foreach (var r in (text ?? "").EnumerateRunes())
        {
            var kind = Rune.GetUnicodeCategory(r);
            if (kind is UnicodeCategory.Format && r.Value != 0x200D || kind is UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned || r == Rune.ReplacementChar) continue;
            var space = Rune.IsWhiteSpace(r) || kind is UnicodeCategory.Control;
            if (space && (b.Length == 0 || b[^1] == ' ')) continue;
            if (b.Length + r.Utf16SequenceLength > most) break;
            if (space) b.Append(' '); else b.Append(r.ToString());
        }
        return b.ToString().Trim();
    }

    private static UnsplashPhoto? Read(JsonElement e)
    {
        var id = e.Get("id").Words;
        if (id is not { Length: > 0 and <= 64 } || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) return null;
        // Unsplash+ photos have a watermark and another licence.
        if (e.Get("premium").Bool == true || e.Get("plus").Bool == true) return null;
        string? raw = e.Get("urls", "raw").Words, small = e.Get("urls", "small").Words, page = e.Get("links", "html").Words, used = e.Get("links", "download_location").Words, artistPage = e.Get("user", "links", "html").Words;
        if (!IsPicture(raw) || !IsPicture(small) || !IsPage(page) || !IsUsed(used) || !IsPage(artistPage)) return null;
        var artist = Clean(e.Get("user", "name").Words, 60);
        // Without a name there can be no credit, and every photo needs one.
        if (artist.Length == 0) return null;
        if (e.Get("width").Int is not (>= 200 and <= 100_000) || e.Get("height").Int is not (>= 200 and <= 100_000)) return null;
        var title = Clean(e.Get("description").Words, 120);
        if (title.Length == 0) title = Clean(e.Get("alt_description").Words, 120);
        var color = e.Get("color").Words is { Length: 7 } c && c[0] == '#' && c.Skip(1).All(char.IsAsciiHexDigit) ? c : "#3A3A3E";
        return new(id, title, color, (int)e.Get("width").Int!, (int)e.Get("height").Int!, raw!, small!, page!, artist, artistPage!, used!);
    }
}

/// <summary>What moves in a photo. Only the choice is kept here, in the look's theme.json as "effect".</summary>
public static class PhotoEffects
{
    public static readonly (string Id, string Title)[] All =
        [("auto", "Choose for me"), ("none", "None"), ("leaves", "Swaying leaves"), ("water", "Moving water"), ("snow", "Falling snow"), ("fog", "Drifting fog"), ("stars", "Twinkling stars"), ("embers", "Glowing embers"), ("traffic", "City traffic")];
    public static string Checked(string? id) => All.Any(e => e.Id == id) ? id! : "auto";
}

/// <summary>What was last chosen on the Unsplash page, and whether a new photo comes every day.</summary>
public sealed class PhotoWishes
{
    public string Topic { get; set; } = UnsplashApi.Topics[0];
    public string Effect { get; set; } = "auto";
    public bool Rain { get; set; }
    public bool Daily { get; set; }
    /// <summary>The day the last daily photo came, as "2026-01-31".</summary>
    public string Last { get; set; } = "";

    private static string FilePath => Path.Combine(AppPaths.Shared, "unsplash.json");

    public static PhotoWishes Load() { try { return Parse(File.ReadAllText(FilePath)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(); } }

    public static PhotoWishes Parse(string text)
    {
        var j = J.Parse(text);
        var topic = UnsplashApi.Clean(j.Get("topic").Words, 100);
        return new() { Topic = topic.Length == 0 ? UnsplashApi.Topics[0] : topic, Effect = PhotoEffects.Checked(j.Get("effect").Words), Rain = j.Get("rain").Bool == true, Daily = j.Get("daily").Bool == true, Last = j.Get("last").Words ?? "" };
    }

    public string Text() => JsonSerializer.Serialize(new { topic = Topic, effect = Effect, rain = Rain, daily = Daily, last = Last });
    public bool Save() => AppPaths.WriteSafely(FilePath, Encoding.UTF8.GetBytes(Text()));

    private static string Day(DateTime now) => now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    /// <summary>Time for a new photo: once a day by the PC's own calendar.</summary>
    public bool Due(DateTime now) => Daily && Last != Day(now);
    public void Came(DateTime now) => Last = Day(now);
}
