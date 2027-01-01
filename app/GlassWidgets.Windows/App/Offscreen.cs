using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlassWidgets.Windows;

/// <summary>
/// Checks and drawings for development, all on made-up data in a temporary folder:
///   --selftest [groups]              every self-test
///   --widget-sheet dir [kinds]       both looks of every widget as pictures
///   --window-preview dir             every page of the app window as a picture
///   --desk-picture dir kind:size:x,y ...   widgets without their glass on a clear 3000 x 1920 desk, and glass.txt with where the engine's --shot draws it
///   --smoke dir [seconds]            the real app with every widget on, for a while, then a picture of the screen
///   --lantern-test dir [shapes]      the Lantern Room's real room for a minute, with what it costs (see LanternTest)
///   --desktop-test dir               widgets between the wallpaper and other windows, with a real mouse (see DesktopTest)
/// Each writes report.txt in dir and ends with 0 when nothing went wrong.
/// </summary>
internal static class Offscreen
{
    private static readonly string[] Modes = ["--selftest", "--widget-sheet", "--desk-picture", "--window-preview", "--smoke", "--desktop-test", "--resize-test", "--lantern-test"];
    public static bool Handles(string[] args) => Modes.Contains(args[0]);

    private static readonly StringBuilder Report = new();
    private static int _problems;
    private static void Say(string line) { Report.AppendLine(line); Console.WriteLine(line); }
    private static void Problem(string line) { _problems++; Say("FAIL " + line); }

    public static int Run(string[] args)
    {
        AppPaths.UseTemporary(args[0].Trim('-'));
        if (args[0] == "--selftest")
        {
            Secrets.Protector = new Native.DpapiProtector();
            // The looks are tried out in a folder of their own too, even when a real one was named.
            Environment.SetEnvironmentVariable("BLOCKDECK_ROOT", Directory.GetParent(Directory.CreateDirectory(AppPaths.File(@"program\themes")).FullName)!.FullName);
            return SelfTests.RunAll([typeof(SelfTests).Assembly, typeof(Offscreen).Assembly], args[1..]).GetAwaiter().GetResult();
        }
        var dir = Directory.CreateDirectory(args.Length > 1 ? args[1] : "out").FullName;
        // The app object without its normal start, except in --smoke.
        var app = new App { Quiet = true };
        app.DispatcherUnhandledException += (_, e) => { Problem($"{e.Exception.GetType().Name}: {e.Exception.Message}\n{e.Exception.StackTrace}"); e.Handled = true; };
        if (args[0] == "--smoke") Smoke(app, dir, args.Length > 2 && int.TryParse(args[2], out var s) ? s : 20);
        else if (args[0] == "--desktop-test") Desktop(app, dir);
        else if (args[0] == "--resize-test") Resizing(app);
        else if (args[0] == "--lantern-test") Lantern(app, dir, args.Skip(2).ToArray());
        else
        {
            app.Prepare();
            var job = args[0] == "--desk-picture" ? () => Desk(dir, args[2..]) : args[0] == "--widget-sheet" ? (Action)(() => Widgets(dir, args.Skip(2).ToHashSet())) : () => MainWindow.Pages(dir, Save, Problem);
            app.Startup += (_, e) => { };
            app.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => { try { job(); } catch (Exception e) { Problem(e.ToString()); } Dispatcher.ExitAllFrames(); });
            Dispatcher.Run();
        }
        foreach (var log in new[] { "error.log" }.Select(AppPaths.File).Where(File.Exists)) Problem("logged:\n" + File.ReadAllText(log));
        Say(_problems == 0 ? "no problems" : $"{_problems} problems");
        File.WriteAllText(Path.Combine(dir, "report.txt"), Report.ToString());
        return _problems == 0 ? 0 : 1;
    }

    // ---- Drawing

    /// <summary>Something like a wallpaper, so the glass has something to sit on.</summary>
    public static Brush Backdrop => new LinearGradientBrush(new GradientStopCollection
        { new(Color.FromRgb(38, 52, 74), 0), new(Color.FromRgb(92, 84, 110), 0.45), new(Color.FromRgb(168, 108, 92), 0.8), new(Color.FromRgb(214, 160, 120), 1) }, new Point(0, 0), new Point(1, 1));

    public static void Save(FrameworkElement e, string path, double scale = 2)
    {
        // Several passes, for content that's made when it's loaded or measured.
        for (var i = 0; i < 3; i++)
        {
            e.Measure(new Size(e.Width > 0 ? e.Width : 4000, e.Height > 0 ? e.Height : 20000));
            e.Arrange(new Rect(e.DesiredSize));
            e.UpdateLayout();
            e.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        }
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(e.ActualWidth * scale), (int)Math.Ceiling(e.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(e);
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(bmp) } };
        using var s = File.Create(path);
        png.Save(s);
    }

    /// <summary>Gives a drawing a window to belong to, far off any screen, so Loaded runs like in the real app. On a canvas, so it can be taller than the screen.</summary>
    public static Window Host(FrameworkElement e)
    {
        var w = new Window { Content = new Canvas { Children = { e } }, Width = 200, Height = 200, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual };
        w.Show();
        return w;
    }

    private static void Desk(string dir, string[] places)
    {
        var desk = new Canvas { Width = 3000, Height = 1920 };
        var glass = new List<string>();
        foreach (var p in places.Select(x => x.Split(':')))
        {
            var f = FeatureRegistry.Find(p[0])!;
            var at = p[2].Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var size = WidgetSizes.For(f.Spec).First(x => x.Name.Equals(p[1], StringComparison.OrdinalIgnoreCase));
            var scale = WidgetSizes.Scale(false, size.Span);
            var panel = new GlassPanel(size.Span.X, size.Span.Y, false, AppSettings.DefaultTint, scale, f.Spec.Edgeless, f.Spec.Bare) { OwnGlass = false };
            var view = f.Detailed(true, size.Room);
            view.Fit(size.Span);
            panel.Show(view, scale);
            Canvas.SetLeft(panel, at[0] - GlassPanel.Edge);
            Canvas.SetTop(panel, at[1] - GlassPanel.Edge);
            desk.Children.Add(panel);
            if (!f.Spec.Bare) glass.Add(FormattableString.Invariant($"{at[0]},{at[1]},{at[0] + size.Span.X},{at[1] + size.Span.Y},{GlassPanel.Corner},{AppSettings.DefaultTint},1,1"));
        }
        var w = Host(desk);
        Save(desk, Path.Combine(dir, "desk.png"), 1);
        w.Close();
        File.WriteAllText(Path.Combine(dir, "glass.txt"), string.Join(';', glass));
    }

    private static void Widgets(string dir, HashSet<string> only)
    {
        var missing = WidgetCatalog.All.Where(s => FeatureRegistry.Find(s.Id) == null).Select(s => s.Id).ToList();
        if (missing.Count > 0) Problem("not built: " + string.Join(", ", missing));
        var features = FeatureRegistry.InOrder.Where(f => only.Count == 0 || only.Contains(f.Kind)).ToList();
        foreach (var f in features)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Background = Backdrop };
            FeatureView detailed = f.Detailed(sample: true);
            var simple = f.Simple(sample: true);
            foreach (var (view, plain) in new (UIElement, bool)[] { (detailed, false), (simple, true) })
            {
                var glass = new GlassPanel((plain ? 1 : f.Spec.Columns) * DesktopGrid.Step - DesktopGrid.Gap, DesktopGrid.Unit, plain, AppSettings.DefaultTint, bare: f.Spec.Edgeless && !plain, clear: f.Spec.Bare);
                glass.Show((FrameworkElement)view);
                row.Children.Add(glass);
            }
            var w = Host(row);
            Save(row, Path.Combine(dir, f.Kind + ".png"));
            if ((detailed.Broken ?? simple.Broken) is { } broken) Problem($"{f.Kind}: {broken}");
            Overflow(f.Kind, detailed);
            w.Close();
            Sizes(f, dir);
            if (f.Options == null) continue;
            var options = OptionsWindow.Content(f);
            var o = Host(options);
            Save(options, Path.Combine(dir, f.Kind + "-options.png"), 1.5);
            o.Close();
        }
        Say($"drew {features.Count} widgets");
        var icons = new WrapPanel { Width = 900, Background = O.Page };
        foreach (var name in Icons.All)
        {
            var cell = W.Stack(4, Icons.Make(name, 22), Ui.Text(name, 9, Ui.Secondary));
            cell.Width = 74; cell.Margin = new Thickness(4, 8, 4, 0);
            ((TextBlock)cell.Children[1]).TextAlignment = TextAlignment.Center;
            icons.Children.Add(cell);
        }
        var i = Host(icons);
        Save(icons, Path.Combine(dir, "_icons.png"), 1.5);
        i.Close();
    }

    /// <summary>Every size of both looks. Nothing may be cut off in any of them.</summary>
    private static void Sizes(Feature f, string dir)
    {
        foreach (var plain in new[] { false, true })
        {
            var row = new WrapPanel { Width = Math.Max(1060, WidgetSizes.For(f.Spec).Max(z => z.Span.X) + GlassPanel.Edge * 2), Background = Backdrop };
            var views = new List<(FrameworkElement View, Span Span)>();
            foreach (var size in WidgetSizes.For(f.Spec))
            {
                var scale = WidgetSizes.Scale(plain, size.Span);
                var glass = new GlassPanel(size.Span.X, size.Span.Y, plain, AppSettings.DefaultTint, scale, f.Spec.Edgeless && !plain, f.Spec.Bare);
                FrameworkElement view = plain ? f.Simple(true) : f.Detailed(true, size.Room);
                if (view is FeatureView shaped) shaped.Fit(size.Span);
                glass.Show(view, scale);
                row.Children.Add(glass);
                views.Add((view, size.Span));
            }
            var w = Host(row);
            Save(row, Path.Combine(dir, $"{f.Kind}-sizes{(plain ? "-simple" : "")}.png"), 1);
            foreach (var (view, span) in views)
            {
                if (view is not FeatureView detailed) continue;
                if (detailed.Broken is { } broken) Problem($"{f.Kind} at {span}: {broken}");
                Overflow($"{f.Kind} at {span.Width}x{span.Height}", detailed);
            }
            w.Close();
        }
    }

    /// <summary>Content that needs more height than a widget has is cut off, so it counts as a problem.</summary>
    private static void Overflow(string kind, FeatureView view) { foreach (var cut in CutOff(view)) Problem($"{kind}: {cut}"); }

    /// <summary>The words that stick out of a view that has been laid out.</summary>
    public static List<string> CutOff(FeatureView view)
    {
        var found = new List<string>();
        if (view.Content is not FrameworkElement content) return found;
        double w = view.ActualWidth, h = view.ActualHeight;
        void Walk(DependencyObject d)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
            {
                var c = VisualTreeHelper.GetChild(d, i);
                if (c is TextBlock { Visibility: Visibility.Visible, ActualHeight: > 0 } t && t.Text.Length > 0)
                {
                    var b = t.TransformToAncestor(view).TransformBounds(new Rect(t.RenderSize));
                    if (b.Bottom > h + 3 || b.Right > w + 3 || b.Left < -3 || b.Top < -3) found.Add($"\"{t.Text}\" is outside the widget ({b.Left:0},{b.Top:0})-({b.Right:0},{b.Bottom:0}) of {w:0}x{h:0}");
                }
                Walk(c);
            }
        }
        Walk(content);
        return found;
    }

    // ---- The real thing

    private static void Smoke(App app, string dir, int seconds)
    {
        new AppSettings { Version = 2, Welcomed = true, Enabled = [.. FeatureRegistry.InOrder.Select(f => f.Kind)] }.Save();
        app.Startup += (_, _) =>
        {
            async void Watch()
            {
                try
                {
                    var m = WidgetManager.Current!;
                    await Task.Delay(TimeSpan.FromSeconds(seconds / 2.0));
                    Shot(Path.Combine(dir, "desktop-detailed.png"));
                    m.SetSimpleLook(true);
                    m.Arrange(Arrangement.Centered);
                    await Task.Delay(TimeSpan.FromSeconds(seconds / 4.0));
                    Shot(Path.Combine(dir, "desktop-simple.png"));
                    foreach (var page in MainWindow.PageIds) { App.ShowMain(page); await Task.Delay(400); }
                    Shot(Path.Combine(dir, "desktop-window.png"));
                    foreach (var f in FeatureRegistry.InOrder.Where(f => f.Options != null)) { OptionsWindow.Show(f); await Task.Delay(60); }
                    m.SetSimpleLook(false);
                    foreach (var f in FeatureRegistry.InOrder) m.SetOn(f.Kind, false);
                    await Task.Delay(TimeSpan.FromSeconds(seconds / 4.0));
                    using var me = System.Diagnostics.Process.GetCurrentProcess();
                    Say($"{FeatureRegistry.InOrder.Count()} widgets ran; {me.WorkingSet64 >> 20} MB, {me.TotalProcessorTime.TotalSeconds:0.0} s of CPU in {seconds} s");
                }
                catch (Exception e) { Problem(e.ToString()); }
                app.Shutdown();
            }
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, Watch);
        };
        app.Run();
    }

    private static void Desktop(App app, string dir)
    {
        new AppSettings { Version = 2, Welcomed = true, Enabled = ["clock", "vitals", "quickCapture"] }.Save();
        app.Startup += (_, _) => Task.Run(async () =>
        {
            try
            {
                await Task.Delay(4000);
                await DesktopTest.Run(app, Say, Problem, name => Shot(Path.Combine(dir, name)));
            }
            catch (Exception e) { Problem(e.ToString()); }
            _ = app.Dispatcher.BeginInvoke(app.Shutdown);
        });
        app.Run();
    }

    private static void Lantern(App app, string dir, string[] shapes)
    {
        // The test makes its own widget, so none of the app's.
        App.LooksOnly = true;
        app.Startup += (_, _) =>
        {
            async void Go()
            {
                try { await Features.Lantern.LanternTest.Run(dir, shapes, Say, Problem); }
                catch (Exception e) { Problem(e.ToString()); }
                app.Shutdown();
            }
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, Go);
        };
        app.Run();
    }

    /// <summary>Real widgets on the real screens through every size, without touching the mouse.</summary>
    private static void Resizing(App app)
    {
        string[] kinds = ["clock", "vitals", "network", "nowPlaying", "lanternRoom", "quickCapture", "aiMonitor", "focusSession"];
        new AppSettings { Version = 2, Welcomed = true, Enabled = [.. kinds] }.Save();
        app.Startup += (_, _) =>
        {
            async void Go()
            {
                try { await Resize(app, WidgetManager.Current!, kinds); }
                catch (Exception e) { Problem(e.ToString()); }
                app.Shutdown();
            }
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, Go);
        };
        app.Run();
    }

    private static async Task Resize(App app, WidgetManager m, string[] kinds)
    {
        var checks = 0;
        var screens = System.Windows.Forms.Screen.AllScreens.Select(s => new Box(s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height)).ToList();
        List<GlassWindow> Shown() => app.Windows.OfType<GlassWindow>().Where(w => w.IsVisible).ToList();
        void Good(string when, bool apart = true)
        {
            var all = Shown();
            void Check(bool ok, string what) { checks++; if (!ok) Problem($"{when}: {what}"); }
            Check(all.Count == kinds.Length, $"{all.Count} widgets shown");
            var saved = AppSettings.Load();
            foreach (var w in all)
            {
                var f = w.Frame;
                Check(Math.Abs(f.Width - w.Span.X) < 1 && Math.Abs(f.Height - w.Span.Y) < 1, $"{w.Feature.Kind} is {f.Width}x{f.Height}, not {w.Span}");
                Check(Math.Abs(w.ActualWidth - w.Width) < 1.5, $"{w.Feature.Kind}'s window is {w.ActualWidth} wide, not {w.Width}");
                Check(screens.Any(s => f.X >= s.X - 1 && f.Y >= s.Y - 1 && f.Right <= s.Right + 1 && f.Bottom <= s.Bottom + 1), $"{w.Feature.Kind} is off the screens ({f})");
                Check(WidgetSizes.Read(w.Feature.Spec, w.Simple, saved.Sizes.GetValueOrDefault((saved.SimpleLook ? "simple." : "") + w.Feature.Kind)) == w.Span, $"{w.Feature.Kind}'s size isn't saved");
                if (w.Glance is FeatureView { Broken: { } broken }) Problem($"{when}: {w.Feature.Kind} {broken.Message}");
            }
            if (apart) for (var a = 0; a < all.Count; a++) for (var b = a + 1; b < all.Count; b++) Check(!all[a].Frame.Meets(all[b].Frame), $"{all[a].Feature.Kind} {all[a].Frame} overlaps {all[b].Feature.Kind} {all[b].Frame}");
        }
        await Task.Delay(1500);
        m.Arrange(Arrangement.Nearest);
        await Task.Delay(700);
        Good("start");
        foreach (var simple in new[] { false, true })
        {
            if (m.Settings.SimpleLook != simple) { m.SetSimpleLook(simple); await Task.Delay(600); m.Arrange(Arrangement.Nearest); await Task.Delay(600); }
            Good($"look {simple}");
            foreach (var k in kinds)
            {
                var w = Shown().First(x => x.Feature.Kind == k);
                foreach (var size in WidgetSizes.For(w.Feature.Spec))
                {
                    m.SetSpan(w, size.Span);
                    await Task.Delay(330);
                    if (w.Span != size.Span) Say($"note: {k} got {w.Span.Width}x{w.Span.Height} instead of {size.Span.Width}x{size.Span.Height}: {m.ArrangeNote}");
                    Good($"{k} at {size.Span.Width}x{size.Span.Height} ({(simple ? "simple" : "detailed")})");
                }
                m.SetSpan(w, WidgetSizes.Usual(w.Feature.Spec, simple));
                await Task.Delay(330);
                Good($"{k} back");
            }
            foreach (var step in new bool?[] { true, true, true, false, null }) { m.ResizeAll(step); await Task.Delay(450); Good($"all {step}"); if (m.ArrangeNote != null) Say($"note after all {step}: {m.ArrangeNote}"); }
        }
        m.SetSimpleLook(false);
        await Task.Delay(600);
        m.Arrange(Arrangement.Nearest);
        await Task.Delay(600);
        var random = new Random(5);
        for (var i = 0; i < 40; i++)
        {
            var w = Shown()[random.Next(kinds.Length)];
            var sizes = WidgetSizes.For(w.Feature.Spec);
            m.SetSpan(w, sizes[random.Next(sizes.Count)].Span);
            if (i % 10 == 9) { await Task.Delay(330); m.Arrange((Arrangement)random.Next(Enum.GetValues<Arrangement>().Length)); if (m.ArrangeNote != null) Say("note: " + m.ArrangeNote); await Task.Delay(400); continue; }
            await Task.Delay(330);
            Good($"random {i}, {w.Feature.Kind} at {w.Span.Width}x{w.Span.Height}");
        }
        m.ResizeAll(null);
        m.Arrange(Arrangement.Nearest);
        await Task.Delay(700);
        Good("usual again");
        // The corner, dragged with a made-up pointer.
        foreach (var (kind, dx, dy) in new[] { ("clock", 90, 90), ("clock", 210, 10), ("nowPlaying", 200, 90), ("lanternRoom", -190, 0), ("lanternRoom", 190, 190), ("clock", -400, -400) })
        {
            var w = Shown().First(x => x.Feature.Kind == kind);
            var (before, grip) = (w.Span, w.GripForTest);
            void Raise(System.Windows.RoutedEvent e, bool button) => grip.RaiseEvent(button ? new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = e } : new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = e });
            GlassWindow.PointerForTest = new(500, 500);
            grip.Visibility = Visibility.Visible;
            Raise(UIElement.MouseLeftButtonDownEvent, true);
            var grew = new List<double>();
            for (var i = 1; i <= 8; i++) { GlassWindow.PointerForTest = new(500 + dx * i / 8, 500 + dy * i / 8); Raise(UIElement.MouseMoveEvent, false); grew.Add(w.Width); await Task.Delay(20); }
            Raise(UIElement.MouseLeftButtonUpEvent, true);
            await Task.Delay(450);
            Say($"corner of {kind} by {dx},{dy}: {before.Width}x{before.Height} -> {w.Span.Width}x{w.Span.Height}, {grew.Distinct().Count()} sizes on the way");
            Good($"dragging {kind}");
        }
        GlassWindow.PointerForTest = null;
        Say($"{checks} checks");
    }

    private static void Shot(string path)
    {
        try
        {
            var b = System.Windows.Forms.SystemInformation.VirtualScreen;
            using var bmp = new System.Drawing.Bitmap(b.Width, b.Height);
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, System.Drawing.Point.Empty, b.Size);
            bmp.Save(path);
        }
        catch (Exception e) { Say("no picture of the screen: " + e.Message); }
    }
}
