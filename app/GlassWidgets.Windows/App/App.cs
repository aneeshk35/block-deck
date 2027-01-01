using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using GlassLink;
using Forms = System.Windows.Forms;

namespace GlassWidgets.Windows;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Checks and drawings on made-up data, in a folder of their own. None of them needs the running copy to quit.
        if (args.Length > 0 && Offscreen.Handles(args)) return Offscreen.Run(args);

        // What shortcuts and other programs ask for.
        if (Looks.Commands.Handles(args)) return Looks.Commands.Run(args);

        // One copy per user: a second launch asks the first one to show its window.
        using var mine = new OnlyOne("BlockDeck.SingleInstance");
        if (!mine.Yes) { if (!args.Contains("--quiet")) Wake(); return 0; }
        // The widgets and their settings are shared with the Glass Widgets app. Whichever of the two came first has them;
        // without them, BlockDeck does everything else.
        using var widgets = new OnlyOne("GlassWidgets.SingleInstance");
        App.LooksOnly = !widgets.Yes;
        using var wake = new EventWaitHandle(false, EventResetMode.AutoReset, Name("BlockDeck.ShowWindow"));
        using var glass = widgets.Yes ? new EventWaitHandle(false, EventResetMode.AutoReset, Name("GlassWidgets.ShowWindow")) : null;
        // Before anything reads the data folder; inside the mutex so two launches can't race the move.
        if (widgets.Yes) AppSettings.MigrateFromRoaming();
        var app = new App { Quiet = args.Contains("--quiet") };
        void Show(string? page) => app.Dispatcher.BeginInvoke(() => App.ShowMain(page));
        ThreadPool.RegisterWaitForSingleObject(wake, (_, _) => Show(null), null, -1, false);
        // Glass Widgets was started while BlockDeck has its widgets. Just after signing in nobody asked for that: both simply start with Windows.
        var since = Environment.TickCount64;
        if (glass != null) ThreadPool.RegisterWaitForSingleObject(glass, (_, _) => { if (!app.Quiet || Environment.TickCount64 - since > 90_000) Show("widgets"); }, null, -1, false);
        app.Run();
        return 0;
    }

    /// <summary>Test copies have names of their own.</summary>
    public static string Name(string name) => $@"Local\{name}" + (AppPaths.TestFolder == null ? "" : ".test");

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int pid);
    private static bool Wake()
    {
        // The window may only come to the front if the program that was just started lets it.
        try { if (!EventWaitHandle.TryOpenExisting(Name("BlockDeck.ShowWindow"), out var e)) return false; AllowSetForegroundWindow(-1); using (e) e.Set(); return true; }
        catch (UnauthorizedAccessException) { return true; }     // it runs as administrator and can't be asked
    }

    /// <summary>Shows the window of the running copy, or starts one. Doesn't wait for it.</summary>
    public static void Open()
    {
        if (!Wake()) using (Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true })) { }
    }
}

/// <summary>Something only one running program can have. Make and dispose it on the same thread: that's who Windows gives it to.</summary>
internal sealed class OnlyOne : IDisposable
{
    private readonly Mutex? _m;
    public bool Yes { get; }

    public OnlyOne(string name)
    {
        try { _m = new Mutex(true, Program.Name(name), out var made); Yes = made || _m.WaitOne(0); }
        catch (AbandonedMutexException) { Yes = true; }             // whoever had it is gone without giving it back
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException) { }
        // Not even kept open: Glass Widgets takes any that exists for a running copy, and couldn't start again later.
        if (!Yes) _m?.Dispose();
    }

    public void Dispose() { if (!Yes) return; try { _m!.ReleaseMutex(); } catch (ApplicationException) { } _m!.Dispose(); }
}

/// <summary>The tray app: widgets on the desktop, the app window, and the link to other computers.</summary>
internal sealed class App : System.Windows.Application
{
    /// <summary>The link to other computers. Null in tests and drawings.</summary>
    public static LinkService? Link { get; private set; }
    /// <summary>The Glass Widgets app is running and has the widgets: no widgets, no link, and its settings are left alone.</summary>
    public static bool LooksOnly { get; set; }
    /// <summary>Started at login: no window.</summary>
    public bool Quiet { get; init; }

    private Forms.NotifyIcon? _tray;
    private bool _started;

    /// <summary>What every mode needs: dark controls, and stores that know the UI thread.</summary>
    public void Prepare()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Resources.MergedDictionaries.Add(O.Theme);
        AppHost.Post = a => Dispatcher.BeginInvoke(a);
        AppHost.OnUi = Dispatcher.CheckAccess;
        Secrets.Protector = new Native.DpapiProtector();
        // Widgets don't take the keyboard, and a menu opened behind another program's back never hears of clicks elsewhere.
        // It comes to the front itself, for the arrow keys, and is closed from here.
        EventManager.RegisterClassHandler(typeof(System.Windows.Controls.ContextMenu), System.Windows.Controls.ContextMenu.OpenedEvent, new RoutedEventHandler((menu, _) =>
        {
            if (!Windows.OfType<Window>().Any(w => w.IsActive) && PresentationSource.FromVisual((System.Windows.Media.Visual)menu) is System.Windows.Interop.HwndSource s) Native.SetForegroundWindow(s.Handle);
            CloseOnClickElsewhere((System.Windows.Controls.ContextMenu)menu);
        }));
    }

    /// <summary>
    /// Windows only tells a menu about clicks on other programs while its own program is in front, which a widget's isn't
    /// always. So while one is open, this looks at the mouse buttons and Esc a few times a second.
    /// </summary>
    private static void CloseOnClickElsewhere(System.Windows.Controls.ContextMenu menu)
    {
        int[] keys = [1, 2, 4, 0x1B];       // left, right, middle, Esc
        // Forget the click that opened it.
        foreach (var k in keys) _ = Native.GetAsyncKeyState(k);
        var look = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(50) };
        look.Tick += (_, _) =>
        {
            if (!menu.IsOpen) { look.Stop(); return; }
            var pressed = keys.Where(k => (Native.GetAsyncKeyState(k) & 0x8001) != 0).ToList();
            if (pressed.Contains(0x1B) || pressed.Count > 0 && !Native.PointerIsOnThisApp()) menu.IsOpen = false;
        };
        look.Start();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Prepare();
        // Every widget with a date in it needs the new time zone after a trip.
        Features.Day.DayWindows.Watch();
        DispatcherUnhandledException += OnUnhandledException;
        if (!LooksOnly) StartWidgets();
        CreateTray();
        WidgetManager.Current?.ShowEnabled();
        StartLooks();
        _started = true;
        if (!Quiet || _asked) ShowMain(_askedPage);
    }

    private void StartWidgets()
    {
        var settings = AppSettings.Load();
        Link = new LinkService(new LinkOptions
        {
            Os = "windows",
            DeviceName = Environment.MachineName,
            DataDirectory = AppSettings.Directory,
            ReceivedFilesDirectory = Path.Combine(Native.DownloadsFolder(), "Glass Widgets"),
            Status = new WindowsStatus(),
            KeyProtector = new Native.DpapiProtector(),
        });
        Link.PairingRequested += () => Dispatcher.BeginInvoke(ShowDevices);
        Link.ClipReceived += item => Dispatcher.BeginInvoke(() =>
        {
            // Nothing stops a peer from sending an empty clip.
            // Not the text itself: what someone copied may be a password, and Windows keeps notifications.
            var body = !string.IsNullOrWhiteSpace(item.Text) ? "Text is ready to copy" : item.Png != null ? "An image is ready to copy" : null;
            if (body != null) Notify($"From {item.Device}", body);
        });
        var manager = new WidgetManager(settings);
        manager.Changed += FollowLink;
        FollowLink();
        if (settings.Welcomed) return;
        settings.Welcomed = true;
        settings.Save();
    }

    private DispatcherTimer? _looks;

    /// <summary>The moving wallpaper and Ctrl+Alt+B. The wallpaper draws in a program of its own, which is started again should it ever stop.</summary>
    private void StartLooks()
    {
        if (AppPaths.IsTemporary) return;
        Looks.Desk.Listen();
        if (!Looks.Core.Here) return;
        var tries = 0;
        var well = 0;
        var last = "";
        var busy = 0;
        void Look()
        {
            if (Interlocked.Exchange(ref busy, 1) == 1) return;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    // One that can't run on this PC isn't tried forever, but one that ran for a few minutes may stop again.
                    var fine = Looks.Core.Watch(now => { if (now != last) (last, tries) = (now, 0); return tries++ < 4; });
                    well = fine ? well + 1 : 0;
                    if (well >= 4) tries = 0;
                }
                catch (Exception e) { Log.Error("Looks", e); }
                finally { busy = 0; }
            });
        }
        Look();
        _looks = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _looks.Tick += (_, _) => { Look(); Photos.Daily(); };
        _looks.Start();
    }

    private static readonly string[] LinkWidgets = ["clipboard", "dropShelf", "peerStatus"];
    private static bool _linkRunning;

    /// <summary>
    /// The link opens a network port and announces this PC, so it only runs once a widget needs it, a computer is
    /// paired, or the Devices page is open. It then keeps running until the app quits.
    /// </summary>
    private static void FollowLink() { if (LinkWidgets.Any(k => WidgetManager.Current?.IsOn(k) == true) || Link?.Devices.Count > 0) StartLink(); }
    public static void StartLink() { if (_linkRunning || Link == null) return; _linkRunning = true; Link.Start(); }

    /// <summary>A small message from the tray icon. Never put anything private in it: it can show on the lock screen.</summary>
    public static void Notify(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return;
        AppHost.Post(() => (Current as App)?._tray?.ShowBalloonTip(4000, title, body, Forms.ToolTipIcon.None));
    }

    /// <summary>
    /// Last resort: one failing UI callback shouldn't take the app down. Logged so it can still be fixed. During
    /// startup it isn't swallowed, since a half-started app with no tray icon would sit invisible.
    /// </summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error("UI", e.Exception);
        if (_started) e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        WidgetManager.Current?.Dispose();
        Link?.Dispose();
        if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        base.OnExit(e);
    }

    // ---- The app window

    private static MainWindow? _main;
    private static bool _asked;
    private static string? _askedPage;

    /// <summary>Opens the app window, on a page if one is named: "looks", "widgets", "accounts", "devices", "appearance", "general".</summary>
    public static void ShowMain(string? page = null)
    {
        // Asked for while still starting: the window comes once everything is there.
        if (Current is not App { _started: true }) { (_asked, _askedPage) = (true, page); return; }
        if (_main == null)
        {
            var w = _main = new MainWindow(WidgetManager.Current);
            w.Closed += (_, _) => { if (_main == w) _main = null; };
        }
        if (page != null) _main.Go(page);
        if (AppPaths.Unseen) { (_main.WindowStartupLocation, _main.Left, _main.Top, _main.ShowActivated, _main.ShowInTaskbar) = (WindowStartupLocation.Manual, -20000, -20000, false, false); _main.Show(); Looks.Core.Note("window " + _main.Page); return; }
        _main.Show();
        if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal;
        // Windows may refuse focus to a background app; raising it still puts it in view.
        if (!_main.IsActive) { _main.Topmost = true; _main.Topmost = false; }
        _main.Activate();
    }

    public static void ShowDevices() => ShowMain("devices");

    // ---- Tray

    private void CreateTray()
    {
        var light = LightTaskbar;
        _tray = new Forms.NotifyIcon { Icon = MakeIcon(light), Text = "BlockDeck", Visible = !AppPaths.Unseen };
        _tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) ShowMain(); };
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += (_, _) => AppHost.Post(() => { if (light != LightTaskbar && _tray is { } t) t.Icon = MakeIcon(light = !light); });
        var menu = new Forms.ContextMenuStrip();
        menu.Opening += (_, _) => BuildMenu(menu);
        BuildMenu(menu);
        _tray.ContextMenuStrip = menu;
    }

    private void BuildMenu(Forms.ContextMenuStrip menu)
    {
        foreach (var old in menu.Items.Cast<Forms.ToolStripItem>().ToList()) old.Dispose();      // takes it out of the menu too
        Forms.ToolStripMenuItem Item(string title, Action onClick, bool on = false)
        {
            var i = new Forms.ToolStripMenuItem(title) { Checked = on };
            i.Click += (_, _) => onClick();
            return i;
        }
        menu.Items.Add(Item("Open BlockDeck…", () => ShowMain()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Item(Looks.Desk.Any ? "Bring back every window" : "Hide every window", () => Looks.Desk.ToggleSoon()));
        if (Looks.Core.Here) menu.Items.Add(Item("Next look", () => LooksPage.Run(() => Looks.Core.Step(1), problem => { if (problem != null) Notify("Next look", "Couldn't do that: " + problem); })));
        menu.Items.Add(new Forms.ToolStripSeparator());
        if (WidgetManager.Current is { } m) WidgetMenu(menu, m, Item);
        menu.Items.Add(Item("Quit BlockDeck", Shutdown));
    }

    private static void WidgetMenu(Forms.ContextMenuStrip menu, WidgetManager m, Func<string, Action, bool, Forms.ToolStripMenuItem> item)
    {
        foreach (var group in FeatureRegistry.InOrder.GroupBy(f => f.Spec.Category).OrderBy(g => g.Key))
        {
            var sub = new Forms.ToolStripMenuItem(WidgetCatalog.TitleOf(group.Key));
            foreach (var f in group) sub.DropDownItems.Add(item(f.Spec.Title, () => m.SetOn(f.Kind, !m.IsOn(f.Kind)), m.IsOn(f.Kind)));
            menu.Items.Add(sub);
        }
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(item("Simple look", () => m.SetSimpleLook(!m.Settings.SimpleLook), m.Settings.SimpleLook));
        menu.Items.Add(item("Clean Up", () => m.Arrange(Arrangement.Nearest), false));
        if (m.CanUndo) menu.Items.Add(item("Undo Clean Up", m.Undo, false));
        menu.Items.Add(item("Lock positions", () => { m.Settings.Locked = !m.Settings.Locked; m.Settings.Save(); }, m.Settings.Locked));
        menu.Items.Add(new Forms.ToolStripSeparator());
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static bool StartsWithWindows
    {
        get
        {
            // Only this copy counts: after the app was moved, the old path starts nothing. And Task Manager can turn it off (an odd first byte).
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey);
            using var allowed = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ApprovedKey);
            return key?.GetValue("BlockDeck") is string s && s.Contains(Environment.ProcessPath ?? "", StringComparison.OrdinalIgnoreCase)
                && !(allowed?.GetValue("BlockDeck") is byte[] { Length: > 0 } b && b[0] % 2 == 1);
        }
        set
        {
            if (AppPaths.TestFolder != null || AppPaths.IsTemporary) return;
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue("BlockDeck", $"\"{Environment.ProcessPath}\" --quiet");
            else key.DeleteValue("BlockDeck", false);
            if (!value) return;
            using var allowed = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
            allowed?.DeleteValue("BlockDeck", false);
        }
    }

    private static bool LightTaskbar => Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0) is 1;

    /// <summary>The logo in one colour: three blocks and one being moved. White can't be seen on a light taskbar.</summary>
    private static Icon MakeIcon(bool light)
    {
        // At 16 pixels a tilted block only blurs, so there it is just moved out. logo/ has the same shapes as SVG.
        var small = Forms.SystemInformation.SmallIconSize.Width <= 16;
        var (size, block, round, tilt) = small ? (16, 6, 3, 0) : (32, 12, 6, 12);
        (int X, int Y)[] still = small ? [(1, 2), (1, 9), (8, 9)] : [(2, 5), (2, 19), (16, 19)];
        var (movedX, movedY) = small ? (9, 1) : (18, 2);
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.Clear(System.Drawing.Color.Transparent);
            using var brush = new SolidBrush(light ? System.Drawing.Color.FromArgb(32, 32, 34) : System.Drawing.Color.White);
            foreach (var (x, y) in still) Block(x, y);
            g.TranslateTransform(movedX + block / 2f, movedY + block / 2f);
            g.RotateTransform(tilt);
            Block(-block / 2, -block / 2);

            void Block(int x, int y)
            {
                using var path = new System.Drawing.Drawing2D.GraphicsPath();
                path.AddArc(x, y, round, round, 180, 90);
                path.AddArc(x + block - round, y, round, round, 270, 90);
                path.AddArc(x + block - round, y + block - round, round, round, 0, 90);
                path.AddArc(x, y + block - round, round, round, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
