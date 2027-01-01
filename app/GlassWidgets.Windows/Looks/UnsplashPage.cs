using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassWidgets.Features.Photos;
using GlassWidgets.Windows.Looks;

namespace GlassWidgets.Windows;

/// <summary>Photos from Unsplash: search, click one, and it's a look. Opened from the Looks page.</summary>
internal sealed class UnsplashPage : StackPanel
{
    // Opening the page again shortly after shows the same photos without spending a request on them.
    private static (string Words, PhotoPage Page, DateTime At)? _last;
    public static void Forget() => _last = null;

    private readonly ContentControl _key = new() { Focusable = false }, _tools = new() { Focusable = false }, _pager = new() { Focusable = false };
    private readonly WrapPanel _chips = new();
    private readonly WidgetsPage.CardGrid _grid = new();
    private readonly TextBlock _status = O.Text("", 12.5, Ui.White(0.8));
    private readonly TextBox _search;
    private readonly SemaphoreSlim _few = new(6);
    private PhotoWishes _wishes = PhotoWishes.Load();
    private bool _asking, _busy;
    private int _turn;

    /// <summary>How much is still on its way. Drawings wait for it.</summary>
    public int Waiting { get; private set; }

    public UnsplashPage(Action back)
    {
        _search = O.Field("Search for anything", _wishes.Topic, onEnter: t => Find(t));
        AutomationProperties.SetName(_search, "Search Unsplash");
        AutomationProperties.SetLiveSetting(_status, AutomationLiveSetting.Polite);
        var home = W.Flat(W.Line(6, Icons.Make("chevronLeft", 10, O.LinkColor), Ui.Text("Looks", 12.5, O.LinkColor)), back, "Back to Looks");
        (home.HorizontalAlignment, home.FocusVisualStyle) = (HorizontalAlignment.Left, (Style)O.Theme["Focus"]);
        Children.Add(W.Stack(12, home, MainWindow.Framed("Photos from Unsplash", "Click a photo and it becomes your wallpaper, across all your screens. It's saved with your looks.", _key, _tools, _status, _grid, _pager)));
        Fill();
        if (Photos.Api() == null) return;
        if (_last is { } l && DateTime.UtcNow - l.At < TimeSpan.FromMinutes(30)) { _search.Text = l.Words; Show(l.Words, l.Page); }
        else Find(_wishes.Topic);
    }

    /// <summary>Changes one choice and saves it, on top of what the photo of the day may have written since.</summary>
    private void Wish(Action<PhotoWishes> change)
    {
        _wishes = PhotoWishes.Load();
        change(_wishes);
        if (!_wishes.Save()) Say("That choice couldn't be saved.");
    }

    private void Say(string text) => (_status.Text, _status.Visibility) = (text, text.Length == 0 ? Visibility.Collapsed : Visibility.Visible);

    private void Fill()
    {
        var has = Photos.Api() != null;
        var ask = !has || _asking;
        _key.Content = ask ? KeyCard(has) : null;
        _tools.Content = ask ? null : Tools();
        _key.Visibility = ask ? Visibility.Visible : Visibility.Collapsed;
        _tools.Visibility = _grid.Visibility = _pager.Visibility = ask ? Visibility.Collapsed : Visibility.Visible;
        if (ask) Say("");
    }

    // ---- The key, once

    private UIElement KeyCard(bool has)
    {
        var box = O.Secret("Access Key");
        box.Width = 330;
        var note = O.Note("");
        note.Visibility = Visibility.Collapsed;
        Button? connect = null;
        async void Connect()
        {
            void Wrong(string text) => (note.Text, note.Foreground, note.Visibility, connect!.IsEnabled) = (text, Ui.Alert, Visibility.Visible, true);
            var key = box.Password.Trim();
            if (!UnsplashApi.LooksLikeKey(key)) { Wrong(key.Length == 0 ? "Paste your Access Key first." : "That doesn't look like an Access Key. It's one long word of letters and digits."); return; }
            (note.Text, note.Foreground, note.Visibility, connect!.IsEnabled) = ("Checking the key…", Ui.Secondary, Visibility.Visible, false);
            try
            {
                // The first search is the check.
                var page = await Photos.With(key).Search(_wishes.Topic, 1);
                // At the limit means that Unsplash knows the key.
                if (page.Problem is not (PhotoProblem.None or PhotoProblem.Limit)) { Wrong(UnsplashApi.Words(page.Problem)); return; }
                if (!Secrets.Set(ServiceKey.Unsplash, new() { ["key"] = key })) { Wrong("The key works, but couldn't be saved. Try again."); return; }
                _asking = false;
                Fill();
                Show(_wishes.Topic, page);
            }
            catch (Exception e) { Log.Error("Unsplash", e); Wrong("That didn't work. Try again."); }
        }
        box.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && connect!.IsEnabled) { e.Handled = true; Connect(); } };
        connect = O.Button("Connect", Connect, primary: true);

        UIElement Step(string n, string text)
        {
            var number = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Ui.White(0.12), Child = Ui.Text(n, 11.5, null, FontWeights.SemiBold), VerticalAlignment = VerticalAlignment.Top };
            (((TextBlock)number.Child).HorizontalAlignment, ((TextBlock)number.Child).VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
            var d = new DockPanel();
            d.Children.Add(number);
            var words = O.Text(text, 13, Ui.White(0.8));
            words.Margin = new Thickness(11, 1, 0, 0);
            d.Children.Add(words);
            return d;
        }
        return O.CardOf(W.Stack(14,
            W.Stack(4, O.Title(has ? "Use another key" : "Connect Unsplash, just once"), O.Text("Unsplash has millions of free photos. To search it from here you need a free key of your own. It takes about two minutes.", 13)),
            W.Stack(9,
                Step("1", "Open Unsplash's page for developers, and sign in or join."),
                Step("2", "Choose “Your apps”, then “New Application”. Read and accept their rules, and name it something like “My wallpapers”."),
                Step("3", "Scroll down to “Keys”, copy the Access Key and paste it here.")),
            Row(O.Button("Open Unsplash's page", () => OpenIn.Url(UnsplashApi.KeyPage))),
            new Border { Height = 1, Background = Ui.White(0.07) },
            Row(Ui.Text("Access Key", 13), box, connect, has ? O.Button("Cancel", () => { _asking = false; Fill(); }) : null, has ? O.Button("Remove the saved key", () => { Secrets.Remove(ServiceKey.Unsplash); Forget(); _turn++; _asking = false; Fill(); }) : null),
            note,
            O.Note("The key is encrypted for your Windows account, stays on this PC and is only ever sent to Unsplash.")), 20);
    }

    /// <summary>Beside each other, and on the next line when there's no room.</summary>
    private static WrapPanel Row(params UIElement?[] children)
    {
        var w = new WrapPanel { Margin = new Thickness(0, 0, 0, -8) };
        foreach (var c in children.OfType<FrameworkElement>()) { if (c is TextBlock) c.VerticalAlignment = VerticalAlignment.Center; c.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(c); }
        return w;
    }

    // ---- Searching

    private UIElement Tools()
    {
        (_search.Parent as Panel)?.Children.Remove(_search);
        (_chips.Parent as Panel)?.Children.Remove(_chips);
        Chips();
        var effect = O.Choice(PhotoEffects.All, _wishes.Effect, v => Wish(w => w.Effect = v), "Moving effect");
        effect.MinWidth = 160;
        var rain = O.Switch(_wishes.Rain, on => Wish(w => w.Rain = on), "Rain on glass");
        var daily = O.Toggle("New photo every day", _wishes.Daily, Daily, "A surprise from the topic above, once a day. It takes the place of yesterday's, unless you keep that one.");
        var today = Core.Themes().FirstOrDefault(t => t.Daily && t.id == Core.Current());
        return O.CardOf(W.Stack(13,
            W.Split(_search, O.Button("Search", () => Find(_search.Text), primary: true), O.Button("Surprise me", Surprise)),
            _chips,
            new Border { Height = 1, Background = Ui.White(0.07) },
            Row(Pair("Moving effect", effect), Pair("Rain on glass", rain)),
            daily,
            Row(today != null ? O.Button("Keep today's photo", () => LooksPage.Run(() => Core.Keep(today.id), problem => { Fill(); Say(problem == null ? $"{today.name} stays with your looks." : "Couldn't do that: " + problem); })) : null,
                O.Link("Change the key", () => { _asking = true; Fill(); }))));
    }

    private static StackPanel Pair(string title, UIElement control) { var p = W.Line(10, Ui.Text(title, 13), control); p.Margin = new Thickness(0, 0, 18, 0); var outer = W.Line(0, p); return outer; }

    private void Chips()
    {
        _chips.Children.Clear();
        foreach (var topic in UnsplashApi.Topics)
        {
            var on = string.Equals(topic, _wishes.Topic, StringComparison.OrdinalIgnoreCase);
            var b = W.Flat(Ui.Text(topic, 11.5, on ? Ui.Ink : Ui.White(0.8), FontWeights.SemiBold), () => { _search.Text = topic; Find(topic); }, topic);
            (b.Background, b.Padding, b.Height, b.Margin, b.FocusVisualStyle) = (on ? Ui.White(0.92) : Ui.White(0.09), new Thickness(11, 0, 11, 1), 24, new Thickness(0, 0, 6, 6), (Style)O.Theme["Focus"]);
            if (on) AutomationProperties.SetItemStatus(b, "Chosen");
            _chips.Children.Add(b);
        }
        _chips.Margin = new Thickness(0, 0, 0, -6);
    }

    private async void Find(string words, int page = 1)
    {
        if (Photos.Api() is not { } api) { Fill(); return; }
        words = UnsplashApi.Clean(words, 100);
        if (words.Length == 0) return;
        if (_wishes.Topic != words) { Wish(w => w.Topic = words); Chips(); }
        var turn = ++_turn;
        Say($"Looking for “{words}”…");
        Waiting++;
        try
        {
            var found = await api.Search(words, page);
            // Another search was started since.
            if (turn == _turn) Show(words, found);
        }
        catch (Exception e) { Log.Error("Unsplash", e); Say(UnsplashApi.Words(PhotoProblem.Odd)); }
        finally { Waiting--; }
    }

    private void Show(string words, PhotoPage page)
    {
        if (page.Problem != PhotoProblem.None)
        {
            // What was found before stays.
            Say(UnsplashApi.Words(page.Problem));
            if (_grid.Children.Count == 0) _pager.Content = Row(page.Problem == PhotoProblem.WrongKey ? O.Button("Enter the key again", () => { _asking = true; Fill(); }) : O.Button("Try again", () => Find(words)));
            return;
        }
        _last = (words, page, DateTime.UtcNow);
        var turn = ++_turn;
        _grid.Children.Clear();
        foreach (var p in page.Photos) _grid.Children.Add(Tile(p, turn));
        Say(page.Photos.Count == 0 ? page.Page > 1 ? "There are no more photos." : $"No photos for “{words}”. Try other words, in English if you can." : "");
        _pager.Content = page.Pages <= 1 && page.Page <= 1 ? null : W.Line(12,
            O.Button("Previous", () => Turn(words, page.Page - 1), enabled: page.Page > 1),
            Ui.Text($"Page {page.Page} of {Math.Max(page.Page, page.Pages)}", 12, Ui.Secondary),
            O.Button("Next", () => Turn(words, page.Page + 1), enabled: page.Page < page.Pages));
    }

    private void Turn(string words, int page) { _tools.BringIntoView(); Find(words, page); }

    private UIElement Tile(UnsplashPhoto p, int turn)
    {
        var picture = new Border { Height = 154, CornerRadius = new CornerRadius(12, 12, 0, 0), Background = Ui.Hex(p.Color) };
        var b = W.Flat(picture, () => Take(p), $"Use {p.Name}, by {p.Artist}");
        (b.HorizontalContentAlignment, b.ToolTip, b.FocusVisualStyle) = (HorizontalAlignment.Stretch, p.Name, (Style)O.Theme["Focus"]);
        Picture(picture, p, turn);
        return new Border { Child = W.Stack(0, b, new Border { Child = Credit(p.Artist, p.ArtistPage, p.Page), Padding = new Thickness(13, 9, 13, 11) }), Background = O.Card, CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1.5), BorderBrush = Ui.White(0.07) };
    }

    /// <summary>"Photo by Ada on Unsplash", with links to both. Unsplash asks for it wherever one of its photos is shown.</summary>
    public static TextBlock Credit(string artist, string artistPage, string? page)
    {
        var t = O.Text("", 11.5, Ui.White(0.55));
        Hyperlink To(string words, string url)
        {
            var h = new Hyperlink(new Run(words)) { Foreground = Ui.White(0.85), TextDecorations = null, FocusVisualStyle = (Style)O.Theme["Focus"] };
            h.Click += (_, _) => OpenIn.Url(url);
            h.MouseEnter += (_, _) => h.TextDecorations = TextDecorations.Underline;
            h.MouseLeave += (_, _) => h.TextDecorations = null;
            return h;
        }
        t.Inlines.Add("Photo by ");
        t.Inlines.Add(UnsplashApi.IsPage(artistPage) ? To(artist, UnsplashApi.Link(artistPage)) : new Run(artist));
        t.Inlines.Add(" on ");
        t.Inlines.Add(To("Unsplash", UnsplashApi.IsPage(page) ? UnsplashApi.Link(page!) : UnsplashApi.Home));
        return t;
    }

    private async void Picture(Border to, UnsplashPhoto p, int turn)
    {
        if (Photos.Api() is not { } api) return;
        Waiting++;
        await _few.WaitAsync();
        try
        {
            if (turn != _turn) return;
            if (await api.Thumb(p) is not { } data || turn != _turn) return;
            var image = await Task.Run(() =>
            {
                var i = new BitmapImage();
                i.BeginInit();
                i.CacheOption = BitmapCacheOption.OnLoad;
                i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                i.DecodePixelWidth = 560;
                i.StreamSource = new MemoryStream(data);
                i.EndInit();
                i.Freeze();
                return i;
            });
            to.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception e) { Log.Error("Unsplash picture", e); }
        finally { _few.Release(); Waiting--; }
    }

    // ---- Taking one

    private async void Busy(string what, Func<UnsplashApi, Task<string?>> work, string done)
    {
        if (_busy || Photos.Api() is not { } api) return;
        if (!Core.Writable) { Say(Core.Problem(1) ?? "BlockDeck can't save looks in its folder."); return; }
        _busy = true;
        Say(what);
        _status.BringIntoView();
        _grid.IsEnabled = _tools.IsEnabled = _pager.IsEnabled = false;
        _grid.Opacity = 0.6;
        string? problem;
        try { problem = await work(api); } catch (Exception e) { Log.Error("Unsplash", e); problem = "That didn't work. Try again."; }
        _busy = false;
        _grid.IsEnabled = _tools.IsEnabled = _pager.IsEnabled = true;
        _grid.Opacity = 1;
        _wishes = PhotoWishes.Load();
        Fill();
        Say(problem ?? done);
        // The credit belongs to it here as well.
        if (problem == null && Core.Themes().FirstOrDefault(t => t.id == Core.Current()) is { Unsplash: true } now)
        {
            _status.Text = "";
            _status.Inlines.Add($"{now.name} is on. ");
            foreach (var i in Credit(now.Photo("artist"), now.Photo("artistPage"), now.Photo("page")).Inlines.ToList()) _status.Inlines.Add(i);
        }
    }

    private void Take(UnsplashPhoto p) => Busy($"Getting {p.Name}…", api => Photos.Use(api, p, _wishes.Effect, _wishes.Rain), "It's on.");

    private void Surprise()
    {
        var words = UnsplashApi.Clean(_search.Text, 100);
        if (words.Length == 0) words = _wishes.Topic;
        if (words != _wishes.Topic) { Wish(w => w.Topic = words); Chips(); }
        Busy($"Picking a photo of “{words}”…", async api =>
        {
            var (problem, photo) = await api.Random(words);
            return photo == null ? UnsplashApi.Words(problem) : await Photos.Use(api, photo, _wishes.Effect, _wishes.Rain);
        }, "It's on.");
    }

    private void Daily(bool on)
    {
        Wish(w => w.Daily = on);
        if (!on) { Say("No more daily photos. The one that's on stays."); LooksPage.Run(() => { foreach (var t in Core.Themes().Where(t => t.Daily && t.id == Core.Current()).ToList()) Core.Keep(t.id); }, _ => { }); return; }
        if (_wishes.Due(DateTime.Now)) Busy("Getting today's photo…", Photos.NewDaily, "It's on.");
        else Say("The next photo comes tomorrow.");
    }
}
