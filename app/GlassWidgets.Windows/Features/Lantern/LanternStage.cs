using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Forms = System.Windows.Forms;

namespace GlassWidgets.Windows.Features.Lantern;

/// <summary>
/// The room itself, drawn by the Edge engine of Windows. A widget's window is a picture that WPF hands to Windows, and a
/// web page can't draw in that. So the page has a window of its own right under the widget's, in the same place and with
/// see-through corners; the widget on top is clear there, and keeps the mouse, the menu and the dragging. UI thread.
/// </summary>
internal sealed class LanternStage
{
    private static Task<CoreWebView2Environment>? _environment;

    private readonly Window _over;
    private readonly Under _under;
    private readonly HwndSource _source;
    private CoreWebView2Controller? _control;
    private bool _closed, _asleep;
    private System.Drawing.Size _size;
    private Rectangle _at;

    public event Action<LanternPage.Word>? Said;
    /// <summary>It stopped by itself.</summary>
    public event Action? Failed;
    public bool Ready { get; private set; }
    public bool Drawn { get; private set; }
    public bool Asleep => _asleep;
    public IntPtr Handle => _under.Handle;

    private LanternStage(Window over)
    {
        _over = over;
        _source = (HwndSource)PresentationSource.FromVisual(over);
        _under = new Under();
        Native.Companions.Add(_under.Handle);
        _source.AddHook(OnWidget);
        over.Closed += OnClosed;
        over.IsVisibleChanged += OnVisible;
        Place();
    }

    public static LanternStage Open(Window over) => new(over);

    /// <summary>Throws when the engine doesn't start.</summary>
    public async Task Start()
    {
        try
        {
            var engine = await Environment();
            if (_closed) return;
            var options = engine.CreateCoreWebView2ControllerOptions();
            // Nothing to remember: no history, no cache.
            (options.ProfileName, options.IsInPrivateModeEnabled) = ("room", true);
            options.DefaultBackgroundColor = Color.Transparent;
            var control = await engine.CreateCoreWebView2ControllerAsync(_under.Handle, options);
            if (_closed) { control.Close(); return; }
            _control = control;
            control.DefaultBackgroundColor = Color.Transparent;
            control.AllowExternalDrop = false;
            Restrict(control.CoreWebView2, engine);
            control.Bounds = new Rectangle(System.Drawing.Point.Empty, _size);
            control.IsVisible = !_asleep;
            control.CoreWebView2.Navigate(LanternPage.Home);
        }
        catch when (_closed) { }
        catch { Close(); throw; }
    }

    /// <summary>Nothing happens before it's ready; it's told everything then.</summary>
    public void Send(string json) { if (!_closed && Ready) Quietly(() => _control!.CoreWebView2.PostWebMessageAsJson(json)); }

    private static async Task<CoreWebView2Environment> Environment()
    {
        var starting = _environment ??= Start();
        try { return await starting; }
        catch { if (_environment == starting) _environment = null; throw; }

        static async Task<CoreWebView2Environment> Start()
        {
            var e = await CoreWebView2Environment.CreateAsync(null, AppPaths.File("LanternRoom"), new CoreWebView2EnvironmentOptions
            {
                AllowSingleSignOnUsingOSPrimaryAccount = false,
                IsCustomCrashReportingEnabled = true,
                // No address leads anywhere, so neither the page nor the engine itself uses the network.
                AdditionalBrowserArguments = "--host-resolver-rules=\"MAP * ~NOTFOUND\" --disable-background-networking --disable-component-update --renderer-process-limit=1 --disable-features=CalculateNativeWinOcclusion,msSmartScreenProtection,SpareRendererForSitePerProcess,AudioServiceOutOfProcess,Translate",
            });
            e.BrowserProcessExited += (_, _) => _environment = null;
            return e;
        }
    }

    private void Restrict(CoreWebView2 core, CoreWebView2Environment engine)
    {
        var s = core.Settings;
        (s.AreDevToolsEnabled, s.IsStatusBarEnabled, s.IsPasswordAutosaveEnabled, s.IsGeneralAutofillEnabled, s.AreHostObjectsAllowed) = (false, false, false, false, false);
        (s.AreDefaultContextMenusEnabled, s.IsZoomControlEnabled, s.AreBrowserAcceleratorKeysEnabled, s.IsReputationCheckingRequired, s.AreDefaultScriptDialogsEnabled, s.IsBuiltInErrorPageEnabled) = (false, false, false, false, false, false);
        core.IsMuted = true;
        core.NavigationStarting += (_, e) => { if (e.Uri != LanternPage.Home) e.Cancel = true; };
        core.FrameNavigationStarting += (_, e) => e.Cancel = true;
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.PermissionRequested += (_, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; };
        core.DownloadStarting += (_, e) => { e.Cancel = true; e.Handled = true; };
        core.LaunchingExternalUriScheme += (_, e) => e.Cancel = true;
        // The page's files come from inside this program, and nothing else comes at all.
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
        core.WebResourceRequested += (_, e) =>
        {
            var file = e.Request.Method == "GET" ? LanternPage.Open(e.Request.Uri) : null;
            e.Response = file is { } f ? engine.CreateWebResourceResponse(f.Data, 200, "OK", $"Content-Type: {f.Type}\nX-Content-Type-Options: nosniff\nCache-Control: no-store") : engine.CreateWebResourceResponse(null, 404, "Not here", "");
        };
        core.WebMessageReceived += (_, e) =>
        {
            string? text = null;
            try { text = e.TryGetWebMessageAsString(); } catch (ArgumentException) { }      // something that isn't text
            if (LanternPage.Heard(e.Source, text) is not { } word) return;
            if (word == LanternPage.Word.Ready) Ready = true;
            if (word == LanternPage.Word.Drawn) Drawn = true;
            Said?.Invoke(word);
        };
        core.ProcessFailed += (_, e) =>
        {
            // The engine replaces its smaller helpers by itself.
            if (e.ProcessFailedKind is not (CoreWebView2ProcessFailedKind.BrowserProcessExited or CoreWebView2ProcessFailedKind.RenderProcessExited or CoreWebView2ProcessFailedKind.RenderProcessUnresponsive or CoreWebView2ProcessFailedKind.GpuProcessExited)) return;
            if (_closed) return;
            Close();
            Failed?.Invoke();
        };
    }

    // ---- Resting

    /// <summary>Out of sight the page stops, and its processes give back most of their memory.</summary>
    public void Sleep()
    {
        if (_asleep || _closed) return;
        _asleep = true;
        Place();
        if (_control is not { } c) return;
        Quietly(() => c.IsVisible = false);
        _ = Suspend();
        async Task Suspend()
        {
            await Task.Delay(300);
            if (!_closed && _asleep) try { await c.CoreWebView2.TrySuspendAsync(); } catch (Exception e) when (e is COMException or InvalidOperationException or ObjectDisposedException) { }
        }
    }

    public void Wake()
    {
        if (!_asleep || _closed) return;
        _asleep = false;
        Place();
        Quietly(() => { if (_control is { } c) c.IsVisible = true; });
    }

    /// <summary>What it shows now, as a picture.</summary>
    public async Task<BitmapSource?> Picture()
    {
        if (_closed || _asleep || !Drawn || _control is not { } c) return null;
        try
        {
            using var s = new MemoryStream();
            await c.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s).WaitAsync(TimeSpan.FromSeconds(3));
            s.Position = 0;
            return Desk.DeskImages.Read(s, 0);
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or TimeoutException or ObjectDisposedException) { return null; }
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        _source.RemoveHook(OnWidget);
        _over.Closed -= OnClosed;
        _over.IsVisibleChanged -= OnVisible;
        Quietly(() => _control?.Close());
        Native.Companions.Remove(_under.Handle);
        _under.DestroyHandle();
    }

    private static void Quietly(Action work) { try { work(); } catch (Exception e) when (e is COMException or InvalidOperationException or ObjectDisposedException) { } }

    // ---- Right under the widget

    private void OnClosed(object? sender, EventArgs e) => Close();
    private void OnVisible(object sender, DependencyPropertyChangedEventArgs e) => Place();

    private IntPtr OnWidget(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0047) Place();         // WM_WINDOWPOSCHANGED: moved, resized, or somewhere else in the stack
        return IntPtr.Zero;
    }

    /// <summary>Where the widget is, without its soft edge, and directly below it in the stack.</summary>
    public void Place()
    {
        var over = _source.Handle;
        if (_closed || over == IntPtr.Zero || _over.Width is not > GlassPanel.Edge * 2 || !Native.GetWindowRect(over, out var r)) return;
        var k = (r.Right - r.Left) / _over.Width;
        int Px(double v) => (int)Math.Round(v * k);
        int x = r.Left + Px(GlassPanel.Edge), y = r.Top + Px(GlassPanel.Edge), w = r.Right - Px(GlassPanel.Edge) - x, h = r.Bottom - Px(GlassPanel.Edge) - y;
        if (w < 8 || h < 8) return;
        const long topmost = 8;
        bool Top(IntPtr window) => (Native.GetWindowLongPtr(window, Native.GWL_EXSTYLE).ToInt64() & topmost) != 0;
        var flags = Native.SWP_NOACTIVATE | 0x0200;      // SWP_NOOWNERZORDER
        if (Top(over) != Top(_under.Handle)) Native.SetWindowPos(_under.Handle, Top(over) ? Native.HWND_TOPMOST : Native.HWND_NOTOPMOST, 0, 0, 0, 0, flags | Native.SWP_NOMOVE | Native.SWP_NOSIZE);
        if (GetWindow(over, 2) == _under.Handle) flags |= Native.SWP_NOZORDER;
        Native.SetWindowPos(_under.Handle, over, x, y, w, h, flags | (_over.IsVisible && !_asleep ? 0x0040u : 0x0080u));      // show or hide
        var size = new System.Drawing.Size(w, h);
        if (size != _size) { _size = size; Quietly(() => { if (_control is { } c) c.Bounds = new Rectangle(System.Drawing.Point.Empty, size); }); }
        else if (_at.X != x || _at.Y != y) Quietly(() => _control?.NotifyParentWindowPositionChanged());
        _at = new Rectangle(x, y, w, h);
    }

    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint which);

    /// <summary>A window with nothing of its own: where the page is clear, the desktop shows. It never takes the mouse or the keyboard.</summary>
    private sealed class Under : Forms.NativeWindow
    {
        public Under() => CreateHandle(new Forms.CreateParams
        {
            Caption = "", Style = unchecked((int)0x80000000) | 0x08000000 | 0x02000000,                 // WS_POPUP, WS_DISABLED, WS_CLIPCHILDREN
            ExStyle = Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | 0x00200000,                   // WS_EX_NOREDIRECTIONBITMAP
            X = -30000, Y = -30000, Width = 100, Height = 100,
        });

        protected override void WndProc(ref Forms.Message m)
        {
            if (m.Msg == 0x0010) return;                                    // WM_CLOSE: only the widget closes it
            if (m.Msg == 0x0021) { m.Result = new IntPtr(3); return; }      // WM_MOUSEACTIVATE: MA_NOACTIVATE
            if (m.Msg == 0x0014) { m.Result = new IntPtr(1); return; }      // WM_ERASEBKGND
            base.WndProc(ref m);
        }
    }
}
