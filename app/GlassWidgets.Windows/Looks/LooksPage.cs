using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassWidgets.Windows.Looks;

namespace GlassWidgets.Windows;

/// <summary>Every look with its picture: click one to switch. Rain, the dock and adding your own are on top.</summary>
internal sealed class LooksPage : StackPanel
{
    private const string Still = "Still pictures";
    private readonly TextBlock _status = Ui.Text("", 12, Ui.Secondary);
    private readonly ContentControl _notice = new() { Focusable = false }, _tools = new() { Focusable = false }, _tabs = new() { Focusable = false };
    private readonly WidgetsPage.CardGrid _grid = new();
    private string _tab = "All", _shown = "";
    private bool _busy;
    private CheckBox? _rain;
    private readonly UIElement _page;

    public LooksPage()
    {
        _page = MainWindow.Framed("Looks", "Click one to switch. Moving looks pause while windows cover your screens or a full-screen game runs.", _notice, _tools, _tabs, _status, _grid);
        Children.Add(_page);
        Fill();
        // Another copy, the dock or a shortcut can switch looks too.
        Loaded += (_, _) => { if (Window.GetWindow(this) is { } w) w.Activated += Again; };
        Unloaded += (_, _) => { foreach (var w in Application.Current.Windows.OfType<MainWindow>()) w.Activated -= Again; };
    }

    /// <summary>Unsplash takes this page's place until the way back is clicked.</summary>
    private void Unsplash()
    {
        if (_busy) return;
        Children.Clear();
        Children.Add(new UnsplashPage(() => { Children.Clear(); Children.Add(_page); Fill(); }));
        BringIntoView();
    }

    private void Again(object? sender, EventArgs e) { if (!_busy && State() != _shown) Fill(); }
    private static string State() { try { return Core.Current() + string.Join("|", Core.Themes().Select(t => t.id + t.rain + t.widgets)); } catch (Exception) { return ""; } }

    /// <summary>Switching takes a moment, and asks Windows things that only work on a thread like this one.</summary>
    public static void Run(Action work, Action<string?> done)
    {
        var t = new Thread(() =>
        {
            string? problem = null;
            try { work(); } catch (Exception e) { Log.Error("Looks", e); problem = e.Message; }
            AppHost.Post(() => done(problem));
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    private void Do(string what, Action work)
    {
        if (_busy) return;
        _busy = true;
        _status.Text = what;
        _status.Visibility = Visibility.Visible;
        _grid.IsEnabled = _tools.IsEnabled = false;
        _grid.Opacity = 0.6;
        Run(work, problem =>
        {
            _busy = false;
            _grid.IsEnabled = _tools.IsEnabled = Core.Writable;
            _grid.Opacity = 1;
            Fill();
            if (problem != null) (_status.Text, _status.Visibility) = ("Couldn't do that: " + problem, Visibility.Visible);
        });
    }

    private void Fill()
    {
        _shown = State();
        var all = Core.Themes();
        var now = all.FirstOrDefault(t => t.id == Core.Current());
        var mine = now != null && now.mode != "restore";
        var wrong = Core.Problem(all.Count);
        _notice.Content = wrong == null ? null : O.CardOf(O.Stack(O.Title(all.Count == 0 ? "There are no looks yet" : "Looks can't be switched here"), O.Text(wrong),
            W.Line(6, O.Button("Look again", Fill, enabled: Core.Writable), all.Count == 0 && Core.Writable && !Core.InZip ? O.Button("Add a picture or video…", Add) : null, O.Button("Open BlockDeck's folder", () => OpenIn.Folder(Core.Root)))));
        _notice.Visibility = wrong == null ? Visibility.Collapsed : Visibility.Visible;
        _tools.Visibility = _tabs.Visibility = _status.Visibility = all.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        _grid.Children.Clear();
        _drops.Clear();
        if (all.Count == 0) { _shown = State(); return; }
        // Their own wallpaper from before BlockDeck, and that it's kept: nobody should fear the first click.
        var old = all.FirstOrDefault(t => t.mode == "restore");
        _status.Text = now == null ? old == null ? $"No look chosen yet. Your own wallpaper is saved as “{Core.OwnName}” before the first switch, so you can always go back." : "No look chosen yet" : $"{now.name} is on";

        // Unsplash asks for the credit wherever a photo of theirs is shown.
        if (now is { Unsplash: true } && now.Photo("artist") is { } artist) { _status.Inlines.Add(". "); foreach (var i in UnsplashPage.Credit(artist, now.Photo("artistPage"), now.Photo("page")).Inlines.ToList()) _status.Inlines.Add(i); }

        var rain = _rain = O.Switch(now?.rain == true, on => { if (now != null) Rain(now, on); }, "Rain on glass");
        rain.IsEnabled = mine;
        var wet = all.Where(t => t.mode != "restore").ToList();
        var every = O.Button("Rain on all", () => Do("Letting it rain on every look…", () => Core.SetRainOnAll(true)), enabled: wet.Any(t => !t.rain));
        var nowhere = O.Button("Rain off on all", () => Do("Stopping the rain on every look…", () => Core.SetRainOnAll(false)), enabled: wet.Any(t => t.rain));
        var dock = O.Choice([("clean", "Clean"), ("blockdeck", "Blocks"), ("none", "None")], now?.widgets is "clean" or "blockdeck" ? now.widgets : "none", k => Do("Changing the dock…", () => Core.SetWidgets(k)), "Dock");
        dock.IsEnabled = mine;
        var skins = Core.Skins;
        var back = old != null && old != now ? O.Button("Back to my old setup", () => Do("Bringing your own wallpaper back…", () => Core.Apply(old))) : null;
        _tools.Content = O.CardOf(W.Stack(12,
            W.Split(Row(W.Line(10, Ui.Text("Rain on glass", 13), rain), new Border { Width = 2 }, every, nowhere, skins ? new Border { Width = 8 } : null, skins ? W.Line(10, Ui.Text("Dock", 13), dock) : null),
                O.Button("Previous", () => Do("Switching…", () => Core.Step(-1))), O.Button("Next", () => Do("Switching…", () => Core.Step(1)))),
            Row(O.Button("Find a photo on Unsplash…", Unsplash), O.Button("Add a picture or video…", Add), skins ? O.Button("Fix the dock's place", () => Do("Moving the dock…", Core.Snap)) : null, O.Button("Open the looks folder", () => OpenIn.Folder(Path.Combine(Core.Root, "themes"))), back)));
        if (!Core.Writable) _tools.IsEnabled = _grid.IsEnabled = false;

        var tabs = new List<string> { "All" };
        tabs.AddRange(all.Where(t => !t.still).Select(t => t.category).Distinct());
        if (all.Any(t => t.still)) tabs.Add(Still);
        if (!tabs.Contains(_tab)) _tab = "All";
        var row = new WrapPanel();
        foreach (var tab in tabs)
        {
            var on = tab == _tab;
            var b = W.Flat(Ui.Text(tab, 11.5, on ? Ui.Ink : Ui.White(0.8), FontWeights.SemiBold), () => { _tab = tab; if (!_busy) Fill(); }, tab);
            (b.Background, b.Padding, b.Height, b.Margin) = (on ? Ui.White(0.92) : Ui.White(0.09), new Thickness(11, 0, 11, 1), 24, new Thickness(0, 0, 6, 0));
            row.Children.Add(b);
        }
        _tabs.Content = row;

        foreach (var t in all.Where(t => _tab == Still ? t.still : !t.still && (_tab == "All" || t.category == _tab))) _grid.Children.Add(Card(t, t.id == now?.id));
    }

    /// <summary>Beside each other, and on the next line when there's no room.</summary>
    private static WrapPanel Row(params UIElement?[] children)
    {
        var w = new WrapPanel { Margin = new Thickness(0, 0, 0, -6), VerticalAlignment = VerticalAlignment.Center };
        foreach (var c in children.OfType<FrameworkElement>()) { c.Margin = new Thickness(0, 0, 6, 6); w.Children.Add(c); }
        return w;
    }

    // ---- Rain

    private readonly Dictionary<string, bool> _wishes = [];
    private readonly Dictionary<string, RainDrop> _drops = [];
    private bool _raining;

    /// <summary>One look at a time, in the background. The page isn't made again for it, so the keyboard stays where it was and the next drop can be clicked right away.</summary>
    private void Rain(Theme t, bool on)
    {
        _wishes[t.id] = on;
        Lit(t.id, on);
        if (!_raining) NextRain();
    }

    private void NextRain()
    {
        _raining = _wishes.Count > 0;
        if (!_raining) { if (!_busy) _shown = State(); return; }
        var (id, on) = _wishes.First();
        Run(() => Core.SetRain(id, on), problem =>
        {
            // Unless it was clicked again in the meantime.
            if (_wishes.TryGetValue(id, out var want) && want == on || problem != null) _wishes.Remove(id);
            if (problem != null) { Lit(id, !on); (_status.Text, _status.Visibility) = ("Couldn't do that: " + problem, Visibility.Visible); }
            NextRain();
        });
    }

    /// <summary>The drop on the card, and the switch on top when it's the look that's on.</summary>
    private void Lit(string id, bool on)
    {
        if (_drops.TryGetValue(id, out var d)) d.IsChecked = on;
        if (_rain != null && id == Core.Current()) _rain.IsChecked = on;
    }

    /// <summary>A round button with a drop, lit while it rains. Tells only when the person flips it, like O.Switch.</summary>
    internal sealed class RainDrop : ToggleButton
    {
        private static readonly ControlTemplate Round = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
            <ControlTemplate TargetType="ToggleButton" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Grid Background="Transparent">
                <Ellipse x:Name="disc" Margin="2" Fill="#B3101318" Stroke="#40FFFFFF" StrokeThickness="1"/>
                <Path x:Name="drop" Width="16" Height="16" HorizontalAlignment="Center" VerticalAlignment="Center" Stroke="#E6FFFFFF" StrokeThickness="1.3" StrokeLineJoin="Round" Data="M8,1.8 C8,1.8 3.4,7 3.4,10 A4.6,4.6 0 0 0 12.6,10 C12.6,7 8,1.8 8,1.8 Z"/>
              </Grid>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="disc" Property="Fill" Value="#E62A2F38"/></Trigger>
                <Trigger Property="IsChecked" Value="True"><Setter TargetName="disc" Property="Fill" Value="#F2FFFFFF"/><Setter TargetName="drop" Property="Fill" Value="#2F86E8"/><Setter TargetName="drop" Property="Stroke" Value="#2F86E8"/></Trigger>
                <Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value="0.7"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
        private readonly Action<bool> _set;

        public RainDrop(string look, bool on, Action<bool> set)
        {
            _set = set;
            (Template, IsChecked, Width, Height, Cursor, FocusVisualStyle) = (Round, on, 32, 32, System.Windows.Input.Cursors.Hand, (Style)O.Theme["Focus"]);
            AutomationProperties.SetName(this, $"Rain on {look}");
            Tip();
            Checked += (_, _) => Tip();
            Unchecked += (_, _) => Tip();
        }
        private void Tip() => ToolTip = IsChecked == true ? "Rain is on. Click to stop it" : "Let it rain on this look";
        protected override void OnToggle() { base.OnToggle(); _set(IsChecked == true); }
    }

    /// <summary>The look, and beside it rather than in it, its drop: two buttons of their own, for the mouse, the keyboard and a screen reader.</summary>
    private Grid Card(Theme t, bool on)
    {
        var g = new Grid();
        // The frame is as tall as the row; the picture stays at its top.
        g.Children.Add(new Border { Child = Switcher(t, on), Background = O.Card, CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1.5), BorderBrush = on ? Ui.White(0.85) : Ui.White(0.07) });
        if (t.mode == "restore") return g;
        var drop = new RainDrop(t.name, _wishes.GetValueOrDefault(t.id, t.rain), rain => Rain(t, rain)) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 7, 7, 0) };
        _drops[t.id] = drop;
        g.Children.Add(drop);
        return g;
    }

    private Button Switcher(Theme t, bool on)
    {
        var picture = new Border { Height = 154, CornerRadius = new CornerRadius(12, 12, 0, 0), Background = Ui.White(0.06) };
        Picture(picture, t);
        if (on)
        {
            var mark = Mark("On now", true);
            (mark.HorizontalAlignment, mark.VerticalAlignment, mark.Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(10, 11, 0, 0));
            picture.Child = mark;
        }
        var name = W.Stack(1, Ui.Text(t.name, 13, null, on ? FontWeights.SemiBold : null), t.Unsplash ? Ui.Text($"Photo by {t.Photo("artist")} on Unsplash", 11, Ui.White(0.55)) : null);
        var b = W.Flat(W.Stack(0, picture, new Border { Child = name, Padding = new Thickness(13, 10, 13, 12) }), () => Do($"Switching to {t.name}…", () => Core.Apply(t)), t.name);
        (b.VerticalAlignment, b.HorizontalContentAlignment, b.ToolTip, b.Padding) = (VerticalAlignment.Top, HorizontalAlignment.Stretch, on ? "This look is on" : $"Switch to {t.name}", new Thickness(0));
        b.FocusVisualStyle = (Style)O.Theme["Focus"];
        if (on) AutomationProperties.SetItemStatus(b, "On now");
        return b;
    }

    /// <summary>The small picture, or, when there's none yet, made in the background from the big one.</summary>
    private static void Picture(Border to, Theme t)
    {
        void Show(string file)
        {
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                // The file may have been made again since it was last shown.
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.DecodePixelWidth = 560;
                image.UriSource = new Uri(file);
                image.EndInit();
                image.Freeze();
                to.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            }
            catch (Exception e) { Log.Error("Look picture", e); }
        }
        if (Core.HasThumb(t)) { Show(Path.Combine(t.dir, "thumb.jpg")); return; }
        System.Threading.Tasks.Task.Run(() => { lock (Making) return Core.AnyThumb(t); }).ContinueWith(f => AppHost.Post(() => { if (f.Result != "") Show(f.Result); }));
    }
    // One at a time: the big ones take a lot of memory.
    private static readonly object Making = new();

    private static Border Mark(string text, bool lit) => new() { Child = Ui.Text(text, 11, lit ? Ui.Ink : Ui.Primary, FontWeights.SemiBold), Background = lit ? Ui.White(0.94) : Ui.Hex("#C0101318"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 2, 8, 3) };

    private void Add()
    {
        if (_busy) return;
        var pick = new Microsoft.Win32.OpenFileDialog { Title = "Pick a picture or video", Filter = "Pictures and videos|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.tif;*.tiff;*.mp4;*.m4v;*.mov;*.wmv" };
        if (pick.ShowDialog(Window.GetWindow(this)) != true) return;
        var file = pick.FileName;
        var video = System.IO.Path.GetExtension(file).ToLowerInvariant() is ".mp4" or ".m4v" or ".mov" or ".wmv";
        string? soft = null;
        if (!video)
        {
            try
            {
                var i = Pictures.Probe(file);
                var desk = Core.Desk();
                if (i.Width < desk.Width || i.Height < desk.Height) soft = $"This picture is {i.Width} x {i.Height}. Your screens together are {desk.Width} x {desk.Height}, so it may look a little soft.";
            }
            catch (Exception e) { Log.Error("Looks", e); _status.Visibility = Visibility.Visible; _status.Text = "That picture couldn't be opened."; return; }
        }
        var name = O.Field("Name", System.IO.Path.GetFileNameWithoutExtension(file));
        name.Width = 260;
        var each = false;
        var rain = false;
        Window? w = null;
        var panel = O.Stack(
            O.Setting("Name", null, name),
            O.Pick("Where", [(false, video ? "One video across all screens" : "One picture across all screens"), (true, video ? "The whole video on each screen" : "The same picture on each screen")], false, v => each = v),
            O.Toggle("Rain on glass", false, v => rain = v),
            soft != null ? O.Note(soft) : null,
            O.Button("Add and switch to it", () => w!.DialogResult = true, primary: true));
        w = OptionsWindow.Make("New look", new Border { Child = panel, Padding = new Thickness(20), Width = 470 });
        w.Owner = Window.GetWindow(this);
        if (w.ShowDialog() != true) return;
        var title = name.Text.Trim().Length == 0 ? "New look" : name.Text.Trim();
        Do($"Adding {title}…", () => Core.Apply(video ? Core.AddVideo(file, title, each, rain) : Core.Add(file, title, each ? "each" : "span", rain)));
    }
}
