using System;
using GlassWidgets.Windows.Looks;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace GlassWidgets.Windows;

/// <summary>
/// One widget on the desktop: a borderless window under all normal windows, hidden from Alt+Tab and the taskbar,
/// and draggable. Position and size are in WPF's units (1/96 inch), including the soft edge.
/// </summary>
internal sealed class GlassWindow : Window
{
    private readonly GlassPanel _glass;
    public Feature Feature { get; }
    public bool Simple { get; }
    public IntPtr Handle { get; private set; }
    public UIElement? Glance => _glass.Holder.Child;

    /// <summary>The widget itself, without the soft edge.</summary>
    public Box Frame => new(Left + GlassPanel.Edge, Top + GlassPanel.Edge, Width - GlassPanel.Edge * 2, Height - GlassPanel.Edge * 2);
    public void MoveTo(double x, double y) { Left = x - GlassPanel.Edge; Top = y - GlassPanel.Edge; }

    /// <summary>How much of the grid it takes.</summary>
    public Span Span { get; private set; }
    /// <summary>Some of it is in view, as far as the last look around could tell. A view that moves all the time rests while it isn't.</summary>
    public bool Seen { get; set; } = true;

    public GlassWindow(Feature feature, bool simple, double tint, Span span)
    {
        Span = span;
        Feature = feature;
        Simple = simple;
        Title = feature.Spec.Title;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        UseLayoutRounding = true;
        var scale = WidgetSizes.Scale(simple, span);
        _glass = new GlassPanel(span.X, span.Y, simple, tint, scale, feature.Spec.Edgeless && !simple, feature.Spec.Bare);
        Width = _glass.Width;
        Height = _glass.Height;
        _glass.Show(simple ? feature.Simple(false) : feature.Detailed(false, WidgetSizes.RoomOf(span)), scale);
        if (_glass.Holder.Child is FeatureView view) view.Fit(span);
        Content = _glass;
        MouseEnter += (_, _) => { if (WidgetManager.Current is { Settings.Locked: false }) _glass.Grip.Visibility = Visibility.Visible; };
        MouseLeave += (_, _) => { if (!_glass.Grip.IsMouseCaptured) _glass.Grip.Visibility = Visibility.Collapsed; };
        FollowGrip();
        SourceInitialized += (_, _) => PinToDesktop();
        LocationChanged += (_, _) => Follow();
        SizeChanged += (_, _) => Follow();
        MouseLeftButtonDown += OnPress;
        PreviewMouseDown += (_, e) => { WidgetManager.Current?.ClosePeek(unlessOf: this); if (FindField(e.OriginalSource) != null) AllowTyping(true); };
        Deactivated += (_, _) => AllowTyping(false);
        ContextMenu = new ContextMenu();
        ContextMenuOpening += (_, _) => WidgetManager.Current?.FillMenu(this);
    }

    public void SetTint(double tint) => _glass.SetTint(tint);

    /// <summary>Where the glass is, in pixels of the whole desktop.</summary>
    public GlassShare.Pane? Pane(double tint)
    {
        if (Feature.Spec.Bare || Handle == IntPtr.Zero || !IsVisible || Pixels is not { Width: > 20 } r) return null;
        var k = r.Width / Width;
        var e = GlassPanel.Edge * k;
        return new(r.Left + e, r.Top + e, r.Right - e, r.Bottom - e, GlassPanel.Corner * k, tint, k);
    }

    private System.Drawing.Rectangle? Pixels => Dpi.Real(() => Native.GetWindowRect(Handle, out var r) ? System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : (System.Drawing.Rectangle?)null);

    /// <summary>`drawn`: the moving wallpaper draws the glass. Otherwise this does, from a blurred copy of the wallpaper.</summary>
    public void Glaze(bool drawn)
    {
        _glass.OwnGlass = !drawn;
        if (drawn || Feature.Spec.Bare || Handle == IntPtr.Zero || Pixels is not { } r) return;
        var e = (int)Math.Round(GlassPanel.Edge * r.Width / Width);
        r.Inflate(-e, -e);
        _glass.SetBehind(StillGlass.Behind(r));
    }

    private void Follow()
    {
        if (Handle == IntPtr.Zero || WidgetManager.Current is not { } m) return;
        m.ShareGlass();
        if (_glass.OwnGlass) Glaze(false);
    }

    // ---- Size

    public void SetSpan(Span span) { Span = span; Shape(span); }

    private void Shape(Span span)
    {
        if (_glass.Holder.Child is FeatureView view) view.Fit(span);
        _glass.Resize(span.X, span.Y, WidgetSizes.Scale(Simple, span));
        (Width, Height) = (_glass.Width, _glass.Height);
    }

    /// <summary>A made-up pointer, so tests can drag without moving the person's.</summary>
    public static System.Drawing.Point? PointerForTest { get; set; }
    public Border GripForTest => _glass.Grip;

    /// <summary>Dragging the corner: the widget takes each of its shapes as the pointer gets there, as on a phone.</summary>
    private void FollowGrip()
    {
        Point from = default;
        Span shape = default;
        var dragging = false;
        var grip = _glass.Grip;
        // Measured on the screen: the window itself changes underneath the pointer.
        Point Pointer() { var p = PointerForTest ?? System.Windows.Forms.Cursor.Position; return PresentationSource.FromVisual(this)?.CompositionTarget is { } t ? t.TransformFromDevice.Transform(new Point(p.X, p.Y)) : new Point(p.X, p.Y); }
        void End(bool keep)
        {
            if (!dragging) return;
            dragging = false;
            var size = keep ? shape : Span;
            grip.ReleaseMouseCapture();
            if (!IsMouseOver) grip.Visibility = Visibility.Collapsed;
            if (WidgetManager.Current is { } m) m.SetSpan(this, size); else SetSpan(size);
        }
        grip.MouseLeftButtonDown += (_, e) => { e.Handled = true; WidgetManager.Current?.ClosePeek(); (from, shape, dragging) = (Pointer(), Span, true); grip.CaptureMouse(); };
        grip.MouseMove += (_, e) =>
        {
            if (!dragging) return;
            e.Handled = true;
            var to = Pointer();
            var next = WidgetSizes.Closest(Feature.Spec, Span.X + to.X - from.X, Span.Y + to.Y - from.Y);
            if (next == shape) return;
            shape = next;
            Shape(shape);
        };
        grip.MouseLeftButtonUp += (_, e) => { e.Handled = true; End(true); };
        // Something else took the mouse in the middle of it: back to the size it had.
        grip.LostMouseCapture += (_, _) => End(false);
    }

    private static TextBox? FindField(object source)
    {
        for (var d = source as DependencyObject; d is Visual; d = VisualTreeHelper.GetParent(d)) if (d is TextBox t) return t;
        return null;
    }

    private void OnPress(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled) return;
        var m = WidgetManager.Current;
        var (left, top) = (Left, Top);
        if (m is { Settings.Locked: false })
        {
            try { DragMove(); } catch (InvalidOperationException) { }
        }
        if (Math.Abs(Left - left) > 2 || Math.Abs(Top - top) > 2) m?.Settle(this);
        else { (Left, Top) = (left, top); if (Simple) m?.TogglePeek(this); else (Glance as FeatureView)?.Clicked(); }
    }

    // ---- Under everything else

    /// <summary>While the desktop itself is in front (Win+D), widgets have to sit on top of it or they'd vanish behind it.</summary>
    public bool OverDesktop
    {
        get => _overDesktop;
        set
        {
            if (_overDesktop == value || Handle == IntPtr.Zero) return;
            _overDesktop = value;
            const uint keep = Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE;
            if (value) Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, keep);
            else
            {
                Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, keep);
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, keep);
            }
        }
    }
    private bool _overDesktop;

    private void PinToDesktop()
    {
        Handle = new WindowInteropHelper(this).Handle;
        AllowTyping(false);
        var source = HwndSource.FromHwnd(Handle);
        source?.AddHook(OnMessage);
        // Drawn by the processor. A full-screen game can take the graphics card's surface away for good, and then a widget
        // goes on counting but never shows it. These are small and change rarely, so it costs next to nothing.
        if (source?.CompositionTarget is { } target) target.RenderMode = RenderMode.SoftwareOnly;
        Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE);
    }

    /// <summary>Widgets never take the keyboard, except while someone types in one of their fields.</summary>
    public void AllowTyping(bool on)
    {
        if (Handle == IntPtr.Zero) return;
        var ex = Native.GetWindowLongPtr(Handle, Native.GWL_EXSTYLE).ToInt64() | Native.WS_EX_TOOLWINDOW;
        ex = on ? ex & ~(long)Native.WS_EX_NOACTIVATE : ex | Native.WS_EX_NOACTIVATE;
        Native.SetWindowLongPtr(Handle, Native.GWL_EXSTYLE, new IntPtr(ex));
        if (on) Activate();
    }

    private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Alt+F4 while typing in a widget: it's part of the desktop, not a window to close.
        if (msg == Native.WM_SYSCOMMAND && ((int)wParam & 0xFFF0) == Native.SC_CLOSE) handled = true;
        // Windows doesn't show a window that never takes the keyboard moving until it's let go, so move it along here.
        if (msg == Native.WM_MOVING && SystemParameters.DragFullWindows)
        {
            var at = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.POINT>(lParam);       // the top left corner starts the rectangle
            Native.SetWindowPos(hwnd, IntPtr.Zero, at.X, at.Y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }
        // Whenever Windows tries to raise the widget, send it back to the bottom of the stack.
        if (msg == Native.WM_WINDOWPOSCHANGING && !_overDesktop)
        {
            var pos = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.WINDOWPOS>(lParam);
            if (pos.hwndInsertAfter != Native.HWND_NOTOPMOST)
            {
                // The moving wallpaper can be a window down there too; widgets go right above it.
                var floor = Native.AboveWallpaper(hwnd);
                pos.hwndInsertAfter = floor ?? Native.HWND_BOTTOM;
                if (floor == hwnd) pos.flags |= Native.SWP_NOZORDER; else pos.flags &= ~Native.SWP_NOZORDER;
                System.Runtime.InteropServices.Marshal.StructureToPtr(pos, lParam, false);
            }
        }
        return IntPtr.Zero;
    }
}
