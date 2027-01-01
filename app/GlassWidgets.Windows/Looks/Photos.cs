using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GlassWidgets.Features.Photos;
using GlassWidgets.Windows.Looks;

namespace GlassWidgets.Windows;

/// <summary>Turns a photo from Unsplash into a look, and gets a new one every day for who wants that.</summary>
internal static class Photos
{
    /// <summary>Drawings and tests put a made-up Unsplash here.</summary>
    public static Func<string, UnsplashApi>? ApiForTest;

    /// <summary>Unsplash with the saved key, or null when there's none yet.</summary>
    public static UnsplashApi? Api() => Secrets.Get(ServiceKey.Unsplash)?.GetValueOrDefault("key") is { Length: > 0 } key ? With(key) : null;
    public static UnsplashApi With(string key) => ApiForTest?.Invoke(key) ?? new UnsplashApi(key);

    /// <summary>What a look keeps about its photo, in the same fields as the looks that come with BlockDeck.</summary>
    public static Dictionary<string, object> About(UnsplashPhoto p, string effect, bool daily)
    {
        var more = new Dictionary<string, object>
        {
            ["category"] = "Photos", ["effect"] = PhotoEffects.Checked(effect),
            ["photo"] = new Dictionary<string, object>
            {
                ["source"] = "unsplash", ["id"] = p.Id, ["title"] = p.Name, ["artist"] = p.Artist, ["artistPage"] = p.ArtistPage, ["license"] = "Unsplash License", ["page"] = p.Page, ["w"] = p.Width, ["h"] = p.Height,
            },
            ["credit"] = $"{p.Credit}, {p.Page}",
        };
        if (daily) more["daily"] = true;
        return more;
    }

    /// <summary>Gets the photo in the size of the whole desktop, adds it as a look and switches to it. Returns what went wrong, in words for the person, or null.</summary>
    public static async Task<string?> Use(UnsplashApi api, UnsplashPhoto p, string effect, bool rain, bool daily = false)
    {
        effect = PhotoEffects.Checked(effect);
        try
        {
            // Picked before: it's here already.
            if (Core.OfPhoto(p.Id) is { } had) return await Work(() => Core.Apply(daily ? had : Core.Renew(had, effect, rain)));
            System.Drawing.Rectangle desk = default;
            if (await Work(() => desk = Core.Desk()) is { } none) return none;
            var (problem, data) = await api.Download(p, desk.Width, desk.Height);
            if (data == null) return UnsplashApi.Words(problem);
            return await Work(() =>
            {
                // A file of its own until it's complete; the look is made from that in one go.
                var file = Path.Combine(Path.GetTempPath(), $"BlockDeck-{Guid.NewGuid():N}.jpg");
                try
                {
                    File.WriteAllBytes(file, data);
                    Core.Apply(Core.Add(file, p.Name, "span", rain, About(p, effect, daily)));
                }
                finally { try { File.Delete(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            });
        }
        catch (Exception e) { Log.Error("Unsplash", e); return "Couldn't do that: " + e.Message; }
    }

    private static Task<string?> Work(Action work)
    {
        var done = new TaskCompletionSource<string?>();
        LooksPage.Run(work, problem => done.SetResult(problem == null ? null : "Couldn't do that: " + problem));
        return done.Task;
    }

    // ---- A new photo every day

    private static bool _busy;
    private static DateTime _next = DateTime.MinValue;

    /// <summary>Called every half minute on the UI thread. After something went wrong it waits an hour: the key has few requests.</summary>
    public static async void Daily()
    {
        if (_busy || DateTime.UtcNow < _next) return;
        try
        {
            if (!Core.Writable || !PhotoWishes.Load().Due(DateTime.Now) || Api() is not { } api) return;
            _next = DateTime.UtcNow.AddHours(1);
            if (await NewDaily(api) == null) _next = DateTime.MinValue;
        }
        catch (Exception e) { Log.Error("Unsplash", e); }
    }

    /// <summary>Another photo of the chosen topic in the place of yesterday's.</summary>
    public static async Task<string?> NewDaily(UnsplashApi api)
    {
        // The timer and the switch on the page can both ask for it.
        if (_busy) return "Today's photo is already on its way.";
        _busy = true;
        try
        {
            var w = PhotoWishes.Load();
            var (problem, photo) = await api.Random(w.Topic);
            if (photo == null) return UnsplashApi.Words(problem);
            if (await Use(api, photo, w.Effect, w.Rain, daily: true) is { } wrong) return wrong;
            // Read again: something may have been changed on the page in the meantime.
            w = PhotoWishes.Load();
            w.Came(DateTime.Now);
            w.Save();
            return await Work(Core.DropDaily);
        }
        finally { _busy = false; }
    }
}
