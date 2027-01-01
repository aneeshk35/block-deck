using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GlassWidgets.Features.Photos;

internal sealed class UnsplashSelfTest : SelfTest
{
    private const string Key = "abcdefghij_KLMNOPQRST-0123456789";
    private sealed record Call(string Url, Dictionary<string, string> Headers, int Limit);

    /// <summary>An Unsplash that gives these answers and notes what it was asked.</summary>
    private static (UnsplashApi Api, List<Call> Calls) Fake(Func<string, Net.Reply?> answer, string key = Key)
    {
        var calls = new List<Call>();
        return (new UnsplashApi(key, (url, headers, _, limit) => { calls.Add(new(url, headers, limit)); return Task.FromResult(answer(url)); }), calls);
    }

    private static Net.Reply Json(string text, int status = 200, params (string, string)[] headers) => new(status, Encoding.UTF8.GetBytes(text), headers.ToDictionary(h => h.Item1, h => h.Item2));
    private static byte[] Jpeg(int size = 400) { var d = new byte[size]; (d[0], d[1], d[2], d[^2], d[^1]) = (0xFF, 0xD8, 0xFF, 0xFF, 0xD9); return d; }

    private static JsonObject Photo(string id = "Ab-1_x", Action<JsonObject>? change = null)
    {
        var o = JsonNode.Parse($$"""
            {"id":"{{id}}","width":6000,"height":4000,"color":"#26402f","description":null,"alt_description":"fog over a pine forest",
             "urls":{"raw":"https://images.unsplash.com/photo-1?ixid=M3w1&ixlib=rb-4.0.3","small":"https://images.unsplash.com/photo-1?ixid=M3w1&w=400&fm=jpg"},
             "links":{"html":"https://unsplash.com/photos/fog-{{id}}","download_location":"https://api.unsplash.com/photos/{{id}}/download?ixid=M3w1"},
             "user":{"name":"Ada Example","links":{"html":"https://unsplash.com/@ada"} } }
            """)!.AsObject();
        change?.Invoke(o);
        return o;
    }
    private static string Results(params JsonNode[] photos) => new JsonObject { ["total"] = 99, ["total_pages"] = 5, ["results"] = new JsonArray(photos) }.ToJsonString();

    public override async Task Run()
    {
        await Searching();
        await Hostile();
        await Refused();
        await Taking();
        Addresses();
        Wishes();
    }

    private async Task Searching()
    {
        var (api, calls) = Fake(_ => Json(Results(Photo(), Photo("second"), Photo())));
        var page = await api.Search("  city & night?\r\n#1 ", 2);
        Equal(page.Problem, PhotoProblem.None, "found");
        Equal((page.Page, page.Pages), (2, 5), "pages");
        Equal(page.Photos.Select(p => p.Id).ToList(), ["Ab-1_x", "second"], "each photo once");
        Equal(calls.Single().Url, "https://api.unsplash.com/search/photos?query=city%20%26%20night%3F%20%231&page=2&per_page=24&orientation=landscape&content_filter=high", "the words can't add anything to the address");
        Equal(calls[0].Headers["Authorization"], "Client-ID " + Key, "the key is in the header");
        Equal(calls[0].Headers["Accept-Version"], "v1", "version");
        Check(!calls[0].Url.Contains(Key), "and never in the address");
        var p = page.Photos[0];
        Equal((p.Name, p.Artist, p.Credit, p.Color), ("Fog over a pine forest", "Ada Example", "Photo by Ada Example on Unsplash", "#26402f"), "what's shown");
        await api.Search("", -5);
        Check(calls[1].Url.Contains("query=Mountains&page=1&"), "nothing typed, and a page that can't be");
        await api.Search(new string('é', 5000), 1);
        Check(calls[2].Url.Length < 900, "endless words are cut");
        var none = await Fake(_ => Json("""{"total":0,"total_pages":0,"results":[]}""")).Api.Search("zzz", 1);
        Equal((none.Problem, none.Photos.Count, none.Pages), (PhotoProblem.None, 0, 0), "nothing found isn't a problem");

        var (any, asked) = Fake(_ => Json(new JsonArray(Photo("plus", o => o["premium"] = true), Photo("good")).ToJsonString()));
        Equal((await any.Random("Snow")).Photo?.Id, "good", "a surprise, past one that can't be used");
        Check(asked.Single().Url.StartsWith("https://api.unsplash.com/photos/random?query=Snow&orientation=landscape"), "asked for once");
        Equal((await Fake(_ => Json(Photo("one").ToJsonString())).Api.Random("x")).Photo?.Id, "one", "also when it's a single one");
        Equal((await Fake(_ => Json("[]")).Api.Random("x")).Problem, PhotoProblem.Odd, "none at all");
    }

    private async Task Hostile()
    {
        // Each is one photo with one thing wrong; only the good one next to it may be left.
        var bad = new (string What, Action<JsonObject> Change)[]
        {
            ("an id with a path", o => o["id"] = "../../x"), ("no id", o => o.Remove("id")), ("an id that's a number", o => o["id"] = 5), ("an endless id", o => o["id"] = new string('a', 65)),
            ("http", o => o["urls"]!["raw"] = "http://images.unsplash.com/a"), ("another site", o => o["urls"]!["raw"] = "https://evil.example/a"), ("a name that only ends like theirs", o => o["urls"]!["raw"] = "https://images.unsplash.com.evil.example/a"),
            ("a name that only looks like theirs", o => o["urls"]!["raw"] = "https://notunsplash.com/a"), ("a user in the address", o => o["urls"]!["raw"] = "https://images.unsplash.com@evil.example/a"), ("another port", o => o["urls"]!["raw"] = "https://images.unsplash.com:8443/a"),
            ("a file", o => o["urls"]!["small"] = "file:///C:/Windows/win.ini"), ("a backslash", o => o["urls"]!["small"] = @"https://images.unsplash.com\@evil.example/"), ("a line break", o => o["urls"]!["small"] = "https://images.unsplash.com/\r\nx"),
            ("no addresses", o => o.Remove("urls")), ("addresses that are a list", o => o["urls"] = new JsonArray()), ("a watermarked one", o => o["urls"]!["small"] = "https://plus.unsplash.com/a"), ("premium", o => o["premium"] = true),
            ("a page elsewhere", o => o["links"]!["html"] = "https://evil.example/"), ("a page that's a program", o => o["links"]!["html"] = "javascript:alert(1)"),
            ("the key to another server", o => o["links"]!["download_location"] = "https://evil.example/photos/x/download"), ("the key to another part", o => o["links"]!["download_location"] = "https://api.unsplash.com/me"),
            ("no photographer", o => o.Remove("user")), ("a nameless photographer", o => o["user"]!["name"] = " \u202E \u0000"), ("a photographer elsewhere", o => o["user"]!["links"]!["html"] = "https://evil.example/@ada"),
            ("no size", o => o.Remove("width")), ("a size of zero", o => o["height"] = 0), ("a size below zero", o => o["height"] = -4), ("an endless size", o => o["width"] = 1e15), ("a size in words", o => o["width"] = "6000"),
        };
        foreach (var (what, change) in bad)
        {
            var page = await Fake(_ => Json(Results(Photo("bad", change), Photo("good")))).Api.Search("x", 1);
            Equal(page.Photos.Select(p => p.Id).ToList(), ["good"], what + " is left out");
        }
        var odd = (await Fake(_ => Json(Results(Photo("a", o => { o["description"] = "Evil\u202Egnp.exe\r\n\tline <b>x</b> " + new string('y', 900); o["color"] = "red;"; o["user"]!["name"] = "A\nB"; })))).Api.Search("x", 1)).Photos.Single();
        Check(odd.Title.StartsWith("Evilgnp.exe line <b>x</b>") && odd.Title.Length <= 120, "text on one line, not turned around, not endless");
        Equal((odd.Color, odd.Artist), ("#3A3A3E", "A B"), "a colour that isn't one");
        Check(odd.Name.Length <= 42, "a short name");
        foreach (var (title, name) in new[] { ("", "Photo by Ada"), ("x", "X"), ("a lake, surrounded by mountains, under a very blue sky", "A lake, surrounded by mountains, under a"), (new string('a', 41) + "🌌🌌", "A" + new string('a', 40)) })
            Equal(new UnsplashPhoto("a", title, "", 1, 1, "", "", "", "Ada", "", "").Name, name, $"name for “{title}”");

        foreach (var text in new[] { "", "null", "[]", "5", "<html>", "{", """{"results":{}}""", """{"results":null}""", "\0\0\0", new string('[', 5000) })
            Equal((await Fake(_ => Json(text)).Api.Search("x", 1)).Problem, PhotoProblem.Odd, $"“{text[..Math.Min(12, text.Length)]}”");
        Equal((await Fake(_ => Json("""{"results":[null,5,"x",[],{}],"total_pages":-3}""")).Api.Search("x", 1)) is { Problem: PhotoProblem.None, Photos.Count: 0, Pages: 0 }, true, "a list of nonsense");
        Equal((await Fake(_ => Json("""{"results":[{"id":"\ud800","urls":{"raw":"\ud800"}}]}""")).Api.Search("x", 1)).Photos.Count, 0, "half a character");
        Equal((await Fake(_ => Json(Results([.. Enumerable.Range(0, 500).Select(i => Photo("p" + i))]))).Api.Search("x", 1)).Photos.Count, UnsplashApi.PerPage, "far too many");
    }

    private async Task Refused()
    {
        foreach (var (reply, want) in new (Net.Reply?, PhotoProblem)[]
        {
            (null, PhotoProblem.Offline), (Json("""{"errors":["OAuth error: The access token is invalid"]}""", 401), PhotoProblem.WrongKey), (Json("Rate Limit Exceeded", 403), PhotoProblem.Limit),
            (Json("{}", 403, ("x-ratelimit-remaining", "0")), PhotoProblem.Limit), (Json("{}", 403, ("x-ratelimit-remaining", "12")), PhotoProblem.WrongKey), (Json("", 429), PhotoProblem.Limit),
            (Json("{}", 404), PhotoProblem.Gone), (Json("{}", 500), PhotoProblem.Odd), (Json("{}", 302), PhotoProblem.Odd),
        })
        {
            Equal((await Fake(_ => reply).Api.Search("x", 1)).Problem, want, $"status {reply?.Status}");
            Equal((await Fake(_ => reply).Api.Random("x")).Problem, want, $"random, status {reply?.Status}");
        }
        foreach (var p in Enum.GetValues<PhotoProblem>()) Check((UnsplashApi.Words(p).Length == 0) == (p == PhotoProblem.None), $"words for {p}");
        foreach (var key in new[] { "", "short", "abcdefghijklmnopqrstuvw\r\nX-Evil: 1", "abcdefghij klmnopqrstuvw", new string('a', 129), "abcdefghijklmnopqrstuvwé" })
        {
            var (api, calls) = Fake(_ => Json("{}"), key);
            Equal((await api.Search("x", 1)).Problem, PhotoProblem.WrongKey, "not a key");
            Equal(calls.Count, 0, "and it isn't sent");
        }
        Check(UnsplashApi.LooksLikeKey(Key) && !UnsplashApi.LooksLikeKey(null), "a key");
    }

    private async Task Taking()
    {
        var photo = (await Fake(_ => Json(Results(Photo()))).Api.Search("x", 1)).Photos.Single();
        var (api, calls) = Fake(u => u.StartsWith("https://api.") ? Json("""{"url":"https://evil.example/other.jpg"}""") : new Net.Reply(200, Jpeg(), []));
        var (problem, data) = await api.Download(photo, 3840, 1080);
        Check(problem == PhotoProblem.None && data?.Length == 400, "the picture");
        Equal(calls.Select(c => c.Url).ToList(), ["https://api.unsplash.com/photos/Ab-1_x/download?ixid=M3w1", "https://images.unsplash.com/photo-1?ixid=M3w1&ixlib=rb-4.0.3&w=3840&q=88&fm=jpg&fit=max"], "Unsplash is told first, and what it answers isn't followed");
        Check(calls[0].Headers.ContainsKey("Authorization") && !calls[1].Headers.ContainsKey("Authorization"), "the key goes to the API only");
        Check(calls[1].Headers.Count > 0 && calls[1].Limit == UnsplashApi.MostBytes, "redirects stay on the server, and there's a most it may be");

        calls.Clear();
        Check(await api.Thumb(photo) != null, "the small one");
        Equal(calls.Single().Url, photo.Small, "from exactly the address they gave");

        foreach (var (what, reply, want) in new (string, Net.Reply?, PhotoProblem)[]
        {
            ("no connection", null, PhotoProblem.Offline), ("a web page", Json("<html>" + new string(' ', 200)), PhotoProblem.Odd), ("nothing", new(200, [], []), PhotoProblem.Odd), ("without its end", new(200, Jpeg()[..300], []), PhotoProblem.Odd),
            ("shorter than it said", new(200, Jpeg(), new() { ["content-length"] = "9000" }), PhotoProblem.Odd), ("gone", new(404, [], []), PhotoProblem.Gone), ("sent elsewhere", new(302, [], []), PhotoProblem.Odd),
        })
        {
            var got = await Fake(u => u.StartsWith("https://api.") ? Json("{}") : reply).Api.Download(photo, 1920, 1080);
            Check(got.Problem == want && got.Data == null, $"{what}: {got.Problem}");
        }
        var (limited, asked) = Fake(_ => Json("Rate Limit Exceeded", 403));
        Equal((await limited.Download(photo, 1920, 1080)).Problem, PhotoProblem.Limit, "the limit");
        Equal(asked.Count, 1, "no picture without telling them");
        var (never, none) = Fake(_ => Json("{}"));
        Equal((await never.Download(photo with { Used = "https://evil.example/photos/a/download" }, 1, 1)).Problem, PhotoProblem.Odd, "an address that was changed");
        Equal(none.Count, 0, "gets nothing");
    }

    private void Addresses()
    {
        foreach (var (w, h, dw, dh, want) in new[] { (6000, 4000, 1920, 1080, 1920), (6000, 4000, 3840, 2160, 3840), (6000, 4000, 1080, 1920, 2880), (9000, 6000, 11520, 4320, 6000), (3000, 2000, 7680, 2160, 3000), (300, 200, 1920, 1080, 640), (6000, 4000, 0, 0, 640) })
            Equal(UnsplashApi.WidthFor(w, h, dw, dh), want, $"{w}x{h} for {dw}x{dh}");
        var p = new UnsplashPhoto("a", "", "", 6000, 4000, "https://images.unsplash.com/p?w=1&ixid=A%2BB&Q=5&auto=format&crop=faces&dpr=3", "", "", "", "", "");
        Equal(UnsplashApi.Sized(p, 2560, 1440), "https://images.unsplash.com/p?ixid=A%2BB&w=2560&q=88&fm=jpg&fit=max", "their own code stays, other sizes go");
        Equal(UnsplashApi.Link("https://unsplash.com/@ada"), "https://unsplash.com/@ada?utm_source=blockdeck&utm_medium=referral", "where visitors come from");
        Equal(UnsplashApi.Link("https://unsplash.com/photos/x?a=1&utm_source=other#top"), "https://unsplash.com/photos/x?a=1&utm_source=blockdeck&utm_medium=referral", "once, after what's there");
        Check(UnsplashApi.IsPage(UnsplashApi.Home) && UnsplashApi.IsPage(UnsplashApi.KeyPage) && !UnsplashApi.IsPage("https://images.unsplash.com/x") && !UnsplashApi.IsPage(null), "pages");
        Equal(UnsplashApi.Topics.Distinct().Count(), UnsplashApi.Topics.Length, "topics");
        Equal(PhotoEffects.All.Select(e => e.Id).ToList(), ["auto", "none", "leaves", "water", "snow", "fog", "stars", "embers", "traffic"], "effects");
        Equal(PhotoEffects.Checked("lasers") + PhotoEffects.Checked(null) + PhotoEffects.Checked("fog"), "autoautofog", "only those");
    }

    private void Wishes()
    {
        var w = new PhotoWishes { Topic = "Night \"sky\"", Effect = "stars", Rain = true, Daily = true };
        var day = new DateTime(2026, 3, 1, 23, 59, 0);
        Check(w.Due(day), "due");
        w.Came(day);
        Check(!w.Due(day) && w.Due(day.AddMinutes(2)), "once a day");
        var back = PhotoWishes.Parse(w.Text());
        Equal((back.Topic, back.Effect, back.Rain, back.Daily, back.Last), (w.Topic, w.Effect, true, true, "2026-03-01"), "saved and read");
        foreach (var text in new[] { "", "[]", "{", """{"topic":5,"effect":"lasers","daily":"yes","last":{}}""" })
        {
            var d = PhotoWishes.Parse(text);
            Equal((d.Topic, d.Effect, d.Rain, d.Daily, d.Last), ("Mountains", "auto", false, false, ""), "damaged: " + text);
        }
    }
}
