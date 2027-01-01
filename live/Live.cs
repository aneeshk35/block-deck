// BlockDeckLive: draws the living wallpaper behind the desktop icons, across every monitor.
// A look is a folder with look.hlsl + layers t0..t7 (.bdl/.png/.jpg), or a video.mp4, or nothing (plain picture, used with rain on glass).
// Draws only screens you can see. Freezes when a full-screen game or app is running, and after 20 s hidden it frees everything.
// Args: none = run what cache\live.txt says, --stop, --shot <look folder> <out.png> [seconds...] [rain] [cost] (offscreen, safe to run any time)
// Only for --shot: BLOCKDECK_SCREENS="L,T,R,B;L,T,R,B" pretends the PC has these monitors, BLOCKDECK_GPU=warp draws without a graphics card, BLOCKDECK_LEAN=0..3 picks a step of the lighter drawing used on slow graphics.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

[ComVisible(true), Guid("fee7c112-e776-42b5-9bbf-0048524e2bd5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface INotify { [PreserveSig] int EventNotify(uint e, UIntPtr a, uint b); }
[ComVisible(true), ClassInterface(ClassInterfaceType.None)] public class Notify : INotify { public volatile uint error; public int EventNotify(uint e, UIntPtr a, uint b) { if (e == 5) error = (uint)a | 0x100; return 0; } }

static partial class Live {
    static readonly string TEST = Environment.GetEnvironmentVariable("BLOCKDECK_TEST") == null ? "" : "Test", STOP = "BlockDeckLiveStop" + TEST, RUN = "BlockDeckLiveRunning" + TEST; const int FPS = 30;
    delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l); delegate bool EnumWin(IntPtr h, IntPtr l); delegate bool EnumMon(IntPtr m, IntPtr dc, ref RECT r, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WNDCLASS { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icon, cursor, brush; public string menu, name; }
    [DllImport("user32")] static extern bool SetProcessDPIAware();
    [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32")] static extern int GetSystemMetrics(int i);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex, string c, string n, uint st, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr z);
    [DllImport("user32")] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string n);
    [DllImport("user32")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("user32")] static extern IntPtr SetParent(IntPtr c, IntPtr p);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint k, byte a, uint f);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32")] static extern void PostQuitMessage(int c);
    [DllImport("user32")] static extern int GetMessageW(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] static extern int SetWindowLongW(IntPtr h, int i, int v);
    [DllImport("user32")] static extern int GetWindowLongW(IntPtr h, int i);
    [DllImport("user32")] static extern bool EnumWindows(EnumWin e, IntPtr l);
    [DllImport("user32")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr c, EnumMon e, IntPtr l);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32")] static extern IntPtr DispatchMessageW(ref MSG m);
    [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32")] static extern bool MapWindowPoints(IntPtr a, IntPtr b, ref RECT r, int n);
    [DllImport("user32")] static extern IntPtr OpenInputDesktop(uint f, bool i, uint a);
    [DllImport("user32")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT v, int s);
    [DllImport("winmm")] static extern int timeBeginPeriod(int p);
    [DllImport("winmm")] static extern int timeEndPeriod(int p);
    [DllImport("psapi")] static extern bool EmptyWorkingSet(IntPtr p);
    // --- just enough Direct3D 11, called straight through the COM tables
    [StructLayout(LayoutKind.Sequential)] struct SCD { public uint w, h, rn, rd, fmt, so, sc, count, qual, usage, buffers; public IntPtr wnd; public int windowed; public uint effect, flags; }
    [StructLayout(LayoutKind.Sequential)] struct T2D { public uint w, h, mips, arr, fmt, count, qual, usage, bind, cpu, misc; }
    [StructLayout(LayoutKind.Sequential)] struct SUB { public IntPtr p; public uint pitch, slice; }
    [StructLayout(LayoutKind.Sequential)] struct BUF { public uint size, usage, bind, cpu, misc, stride; }
    [StructLayout(LayoutKind.Sequential)] struct RAS { public int fill, cull, ccw, bias; public float bc, sb; public int clip, scissor, ms, aa; }
    [StructLayout(LayoutKind.Sequential)] unsafe struct BLD { public int a2c, indep; public int on, src, dst, op, srcA, dstA, opA; public int mask; public fixed int rest[56]; }
    delegate int FBld(IntPtr t, ref BLD d, out IntPtr o); delegate void VMix(IntPtr t, IntPtr s, float[] f, uint m);
    [StructLayout(LayoutKind.Sequential)] struct VP { public float x, y, w, h, a, b; }
    [DllImport("d3d11")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr ad, int type, IntPtr sw, uint flags, IntPtr lv, uint n, uint sdk, ref SCD d, out IntPtr sc, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3dcompiler_47", CharSet = CharSet.Ansi)] static extern int D3DCompile(string s, IntPtr n, string f, IntPtr d, IntPtr i, string e, string t, uint f1, uint f2, out IntPtr code, out IntPtr err);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    [DllImport("kernel32")] static extern bool FreeLibrary(IntPtr h);
    delegate int F2(IntPtr t, IntPtr a, IntPtr b, out IntPtr o); delegate int FTex(IntPtr t, ref T2D d, IntPtr sub, out IntPtr o); delegate int FBuf(IntPtr t, ref BUF d, IntPtr i, out IntPtr o); delegate int FRas(IntPtr t, ref RAS d, out IntPtr o); delegate int FSh(IntPtr t, IntPtr c, UIntPtr n, IntPtr l, out IntPtr o);
    delegate void VSet(IntPtr t, uint s, uint n, IntPtr[] p); delegate void VShader(IntPtr t, IntPtr s, IntPtr a, uint n); delegate void VU(IntPtr t, uint a); delegate void VUU(IntPtr t, uint a, uint b); delegate void VRT(IntPtr t, uint n, IntPtr[] p, IntPtr d); delegate void VP1(IntPtr t, IntPtr p); delegate void VPP(IntPtr t, IntPtr a, IntPtr b); delegate void VVp(IntPtr t, uint n, ref VP v); delegate void VSc(IntPtr t, uint n, ref RECT r); delegate void VUpd(IntPtr t, IntPtr r, uint s, IntPtr b, float[] d, uint p, uint q);
    delegate int FGetB(IntPtr t, uint i, ref Guid g, out IntPtr o); delegate int FPres(IntPtr t, uint i, uint f); delegate int FMap(IntPtr t, IntPtr r, uint s, uint ty, uint f, out SUB m); delegate IntPtr FPtr(IntPtr t); delegate uint FRel(IntPtr t);
    static T M<T>(IntPtr o, int i) where T : class { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T; }
    static void Ok(int hr, string what) { if (hr < 0) throw new Exception(what + " failed: 0x" + hr.ToString("X8")); }
    static void Rel(IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); }
    static bool bench; static string fake, gpu; static List<RECT> mons = new List<RECT>(); static RECT U;
    static WndProc keep = (h, m, w, l) => { if (m == 2) PostQuitMessage(0); if (m == 0x2E0) return IntPtr.Zero; return DefWindowProcW(h, m, w, l); };
    // True if the layout is another one than last time. With every monitor gone (asleep, unplugged) the last layout stays.
    static bool Screens() {
        var now = new List<RECT>(); if (fake != null) foreach (var s in fake.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { var v = s.Split(',').Select(int.Parse).ToArray(); now.Add(new RECT { L = v[0], T = v[1], R = v[2], B = v[3] }); }
        else EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr m, IntPtr d, ref RECT r, IntPtr l) => { if (r.R > r.L && r.B > r.T) now.Add(r); return true; }, IntPtr.Zero);
        if (now.Count == 0 || (now.Count == mons.Count && now.Zip(mons, Same).All(x => x))) return false;
        mons = now; if (!bench) lean = 0; U = mons[0]; foreach (var r in mons) { U.L = Math.Min(U.L, r.L); U.T = Math.Min(U.T, r.T); U.R = Math.Max(U.R, r.R); U.B = Math.Max(U.B, r.B); } return true;
    }
    static bool Same(RECT a, RECT b) { return a.L == b.L && a.T == b.T && a.R == b.R && a.B == b.B; }

    static bool[] Covered() {
        var c = new bool[mons.Count]; if (bench) return c; var d = OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero || GetSystemMetrics(0x1000) != 0) { for (int i = 0; i < c.Length; i++) c[i] = true; return c; } CloseDesktop(d);
        EnumWindows((h, l) => {
            if (!IsWindowVisible(h) || IsIconic(h)) return true; int ex = GetWindowLongW(h, -20); if ((ex & 0x20) != 0 || (ex & 0x80) != 0) return true; // click-through overlays and tool windows
            int cl; if (DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true; RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0) return true;
            var sb = new StringBuilder(64); GetClassNameW(h, sb, 64); var n = sb.ToString(); if (n == "Progman" || n == "WorkerW") return true;
            for (int i = 0; i < c.Length; i++) { var m = mons[i]; if (r.L <= m.L + 8 && r.T <= m.T + 8 && r.R >= m.R - 8 && r.B >= m.B - 60) c[i] = true; } return true;
        }, IntPtr.Zero); return c;
    }

    // ---- slow graphics: the picture gets lighter in steps, then slower. 0 = as good as it gets, 1 = small screens are no longer drawn at double size, 2 and 3 = drawn smaller and stretched
    static readonly Stopwatch leaned = Stopwatch.StartNew(); static int lean, lost; const int MAXTEX = 16384; const double BUDGET = 16; // ms per frame, half the time at 30 frames a second, so other apps keep their share
    // Screen pixels per drawn pixel. Small screens skip every other canvas pixel, which makes thin lines flicker, so they are drawn at double size and averaged.
    static double Step(int W, int H) { return lean == 3 ? 2 : lean == 2 ? 1.5 : lean == 0 && Math.Max(W / 3000.0, H / 1920.0) < .55 ? .5 : 1; }
    const string FIT = "cbuffer C:register(b0){float4 a[18];float2 b,fit;};Texture2D T:register(t0);SamplerState S:register(s0);float4 vs(uint i:SV_VertexID):SV_Position{return float4(i==1?3.:-1.,i==2?-3.:1.,0,1);}float4 ps(float4 p:SV_Position):SV_Target{return T.SampleLevel(S,p.xy*fit,0);}";
    // Time the graphics card needs for one frame, best of a few: an idle card needs a moment to wake up. Gives up after 2 s.
    static double Time(IntPtr dev, IntPtr ctx, Action draw) {
        var qd = new QRY(); IntPtr q; Ok(M<FQry>(dev, 24)(dev, ref qd, out q), "query"); var end = M<VP1>(ctx, 28); var get = M<FGet>(ctx, 29); double best = 1e9; try {
            var all = Stopwatch.StartNew(); for (int i = 0; i < 4 || (best > BUDGET && all.ElapsedMilliseconds < 400); i++) { var s = Stopwatch.StartNew(); draw(); end(ctx, q); int done = 0, hr; while ((hr = get(ctx, q, out done, 4, 0)) == 1) { if (s.Elapsed.TotalSeconds > 2) return 2000; Thread.Sleep(0); } Ok(hr, "graphics card"); best = Math.Min(best, s.Elapsed.TotalMilliseconds); if (i > 0 && s.ElapsedMilliseconds > 250) break; }
        } finally { Rel(q); } return best;
    }

    // A child of the desktop shares its input queue, so this window gets its own thread that does nothing but answer messages.
    // Loading and drawing happen elsewhere and can never hold up clicks on the desktop.
    static IntPtr MakeWindow(int W, int H) {
        IntPtr w = IntPtr.Zero; using (var ready = new ManualResetEvent(false)) {
            var th = new Thread(() => {
                var wc = new WNDCLASS { style = 0x20, proc = keep, name = "BlockDeckLive" }; RegisterClassW(ref wc);
                w = CreateWindowExW(0x80000 | 0x80 | 0x8000000 | 0x20, "BlockDeckLive", "BlockDeck Live", 0x80000000, U.L, U.T, W, H, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); SetLayeredWindowAttributes(w, 0, 0, 2); SetPropW(w, "NonRudeHWND", (IntPtr)1); ready.Set();
                MSG m; while (GetMessageW(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessageW(ref m);
            }) { IsBackground = true }; th.Start(); ready.WaitOne(); } return w;
    }
    static void Close(IntPtr w) { PostMessageW(w, 0x10, IntPtr.Zero, IntPtr.Zero); }
    static IntPtr under; static bool top;
    [DllImport("user32", EntryPoint = "GetWindow")] static extern IntPtr Near(IntPtr h, int c);
    static bool IconsShown() { var pm = FindWindowExW(IntPtr.Zero, IntPtr.Zero, "Progman", null); var v = FindWindowExW(pm, IntPtr.Zero, "SHELLDLL_DefView", null); if (v == IntPtr.Zero) return true; var l = FindWindowExW(v, IntPtr.Zero, "SysListView32", null); return l != IntPtr.Zero && IsWindowVisible(l); }
    // Right above the desktop and below everything else, widgets included, which also sit at the bottom and may slip under it.
    static void Pin(IntPtr w, IntPtr pm) {
        var n = Near(w, 2); while (n != IntPtr.Zero && n != pm && !IsWindowVisible(n)) n = Near(n, 2); if (n == pm) return;
        var above = Near(pm, 3); if (above == w) return; SetWindowPos(w, above, 0, 0, 0, 0, 0x13);
    }
    static IntPtr Attach(IntPtr w) {
        var pm = FindWindowExW(IntPtr.Zero, IntPtr.Zero, "Progman", null); if (pm == IntPtr.Zero) return IntPtr.Zero; IntPtr x; SendMessageTimeoutW(pm, 0x052C, (IntPtr)0xD, (IntPtr)1, 0, 1000, out x);
        var view = FindWindowExW(pm, IntPtr.Zero, "SHELLDLL_DefView", null); IntPtr host = pm, after = view;
        if (view == IntPtr.Zero) { // older layout: icons live in one WorkerW, the wallpaper in the next one
            IntPtr found = IntPtr.Zero; EnumWindows((h, l) => { if (FindWindowExW(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { found = FindWindowExW(IntPtr.Zero, h, "WorkerW", null); return false; } return true; }, IntPtr.Zero);
            if (found == IntPtr.Zero) return IntPtr.Zero; host = found; after = IntPtr.Zero;
        }
        // Some builds of Windows 11 stop showing other programs' windows inside the desktop. With the icons hidden there is nothing to stay behind, so sit right above it instead.
        top = view != IntPtr.Zero && !IconsShown(); if (top) { SetWindowPos(w, Near(pm, 3), U.L, U.T, U.R - U.L, U.B - U.T, 0x10); return pm; }
        SetWindowLongW(w, -16, unchecked((int)0x44000000)); SetParent(w, host); var r = U; // must become a true child, or it is never composed with the desktop
        MapWindowPoints(IntPtr.Zero, host, ref r, 2); SetWindowPos(w, after, r.L, r.T, U.R - U.L, U.B - U.T, 0x10); under = after; return host;
    }


    [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int s);
    [DllImport("mfplat")] static extern int MFStartup(uint v, uint f);
    [DllImport("kernel32")] static extern bool TerminateProcess(IntPtr h, uint c);
    [DllImport("mfplat")] static extern int MFCreateAttributes(out IntPtr a, uint n);
    [DllImport("mfplat")] static extern int MFCreateDXGIDeviceManager(out uint token, out IntPtr m);
    [DllImport("ole32")] static extern int CoCreateInstance(ref Guid c, IntPtr o, uint ctx, ref Guid i, out IntPtr p);
    [DllImport("ole32")] static extern int CoInitializeEx(IntPtr r, uint f);
    [DllImport("d3dcompiler_47")] static extern int D3DCreateBlob(UIntPtr n, out IntPtr b);
    delegate int FGG(IntPtr t, ref Guid k, IntPtr v); delegate int FGU(IntPtr t, ref Guid k, uint v); delegate int FQI(IntPtr t, ref Guid g, out IntPtr o); delegate int FI(IntPtr t, int v); delegate int F0(IntPtr t); delegate int FStr(IntPtr t, [MarshalAs(UnmanagedType.BStr)] string s); delegate int FCre(IntPtr t, uint f, IntPtr a, out IntPtr o); delegate int FRes(IntPtr t, IntPtr d, uint tok); delegate int FTick(IntPtr t, out long pts); delegate int FSz(IntPtr t, out uint w, out uint h); delegate int FXfer(IntPtr t, IntPtr dst, IntPtr src, ref RECT r, ref uint bg);
    delegate int FSam(IntPtr t, ref SAM d, out IntPtr o); delegate int FQry(IntPtr t, ref QRY d, out IntPtr o); delegate int FGet(IntPtr t, IntPtr q, out int v, uint n, uint f); [StructLayout(LayoutKind.Sequential)] struct QRY { public uint kind, misc; } [StructLayout(LayoutKind.Sequential)] struct SAM { public uint filter, u, v, w; public float bias; public uint aniso, cmp; public float b0, b1, b2, b3, min, max; }

    // ---- shaders: compiled once per look, then kept next to it so later starts are instant
    static byte[] Compile(string src, string entry, string target) { IntPtr c, e; var by = Encoding.ASCII.GetBytes(src); int hr = D3DCompile(src, (IntPtr)by.Length, null, IntPtr.Zero, IntPtr.Zero, entry, target, 0x8000, 0, out c, out e); if (hr < 0) throw new Exception(e == IntPtr.Zero ? "shader 0x" + hr.ToString("X8") : Marshal.PtrToStringAnsi(M<FPtr>(e, 3)(e))); var o = new byte[(int)M<FPtr>(c, 4)(c)]; Marshal.Copy(M<FPtr>(c, 3)(c), o, 0, o.Length); Rel(c); Rel(e); return o; }
    static byte[] Shader(string dir, string src, string entry, string target) {
        ulong h = 14695981039346656037; foreach (char ch in src + entry + target) h = (h ^ ch) * 1099511628211; var f = Path.Combine(dir, "shader-" + entry + "-" + h.ToString("x16") + ".cso"); try { if (File.Exists(f)) { var c = File.ReadAllBytes(f); if (c.Length > 32 && BitConverter.ToUInt32(c, 0) == 0x43425844 && BitConverter.ToInt32(c, 24) == c.Length) return c; File.Delete(f); } } catch (Exception) { } // a damaged one is made again
        var b = Compile(src, entry, target); try { var tmp = f + "." + Process.GetCurrentProcess().Id; File.WriteAllBytes(tmp, b); File.Move(tmp, f); } catch (Exception) { } return b; // never half a file under the real name
    }
    static string Res(string n) { using (var s = typeof(Live).Assembly.GetManifestResourceStream(n)) using (var r = new StreamReader(s)) return r.ReadToEnd(); }

    // ---- textures. .bdl = "BDL1", width, height, DXGI format, then deflated pixels
    static unsafe IntPtr Make(IntPtr dev, int w, int h, uint fmt, void* data, uint pitch, uint bind, out IntPtr tex) { var td = new T2D { w = (uint)w, h = (uint)h, mips = 1, arr = 1, fmt = fmt, count = 1, usage = data != null ? 1u : 0u, bind = bind }; var sub = new SUB { p = (IntPtr)data, pitch = pitch }; IntPtr v; Ok(M<FTex>(dev, 5)(dev, ref td, data != null ? (IntPtr)(&sub) : IntPtr.Zero, out tex), "texture"); Ok(M<F2>(dev, 7)(dev, tex, IntPtr.Zero, out v), "view"); return v; }
    static int Bpp(uint f) { switch (f) { case 2: return 16; case 10: case 11: return 8; case 61: return 1; case 49: case 54: case 56: return 2; default: return 4; } }
    static unsafe IntPtr Layer(IntPtr dev, string f) {
        IntPtr t, v; if (f.EndsWith(".bdl")) { using (var fs = File.OpenRead(f)) { var hd = new byte[16]; fs.Read(hd, 0, 16); int w = BitConverter.ToInt32(hd, 4), h = BitConverter.ToInt32(hd, 8); uint fmt = BitConverter.ToUInt32(hd, 12); var n = w * h * Bpp(fmt); IntPtr mem = Marshal.AllocHGlobal(n); try { using (var z = new DeflateStream(fs, CompressionMode.Decompress)) { var buf = new byte[1 << 16]; int at = 0, k; while (at < n && (k = z.Read(buf, 0, Math.Min(buf.Length, n - at))) > 0) { Marshal.Copy(buf, 0, mem + at, k); at += k; } if (at < n) throw new Exception(f + " is cut short"); } v = Make(dev, w, h, fmt, (void*)mem, (uint)(w * Bpp(fmt)), 8, out t); } finally { Marshal.FreeHGlobal(mem); } } }
        else using (var whole = new Bitmap(f)) using (var b = Math.Max(whole.Width, whole.Height) > MAXTEX ? Smaller(whole) : whole) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); try { v = Make(dev, b.Width, b.Height, 87, (void*)d.Scan0, (uint)d.Stride, 8, out t); } finally { b.UnlockBits(d); } }
        Rel(t); return v;
    }
    static Bitmap Smaller(Bitmap b) { double k = (double)MAXTEX / Math.Max(b.Width, b.Height); return new Bitmap(b, Math.Max(1, (int)(b.Width * k)), Math.Max(1, (int)(b.Height * k))); }
    static unsafe IntPtr Noise(IntPtr dev) {
        const int N = 512, G = 64; var r = new Random(7); var g = new byte[2 * G * G]; r.NextBytes(g); var o = new byte[N * N * 4]; r.NextBytes(o);
        for (int k = 0; k < 2; k++) for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { double fx = (x + .5) / 8, fy = (y + .5) / 8; int i = (int)fx, j = (int)fy; double u = fx - i, v = fy - j; u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10); int q = k * G * G; double a = g[q + (j % G) * G + i % G], b = g[q + (j % G) * G + (i + 1) % G], c = g[q + ((j + 1) % G) * G + i % G], d = g[q + ((j + 1) % G) * G + (i + 1) % G]; o[(y * N + x) * 4 + k] = (byte)(a + (b - a) * u + (c - a + (a - b - c + d) * u) * v + .5); }
        IntPtr t; fixed (byte* p = o) { var vv = Make(dev, N, N, 28, p, N * 4, 8, out t); Rel(t); return vv; }
    }

    // ---- video through Media Foundation, decoded by the graphics card
    static bool mf; // Media Foundation stays up for the life of the process: it keeps calling back for a moment after a video closes
    class Video { public IntPtr eng, tex, mgr; public int w, h; public Notify n; public long pts; }
    static Video Open(IntPtr dev, string file) {
        var v = new Video { n = new Notify() }; if (!mf) { Ok(MFStartup(0x20070, 0), "media"); mf = true; } var mt = new Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0"); IntPtr q; Ok(M<FQI>(dev, 0)(dev, ref mt, out q), "threading"); M<FI>(q, 5)(q, 1); Rel(q);
        uint tok; Ok(MFCreateDXGIDeviceManager(out tok, out v.mgr), "device manager"); Ok(M<FRes>(v.mgr, 7)(v.mgr, dev, tok), "device manager reset"); IntPtr at; Ok(MFCreateAttributes(out at, 3), "attributes");
        Guid kc = new Guid("c60381b8-83a4-41f8-a3d0-de05076849a9"), kd = new Guid("065702da-1094-486d-8617-ee7cc4ee4648"), kf = new Guid("5066893c-8cf9-42bc-8b8a-472212e52726"); IntPtr cb = Marshal.GetComInterfaceForObject(v.n, typeof(INotify));
        Ok(M<FGG>(at, 27)(at, ref kc, cb), "callback"); Rel(cb); Ok(M<FGG>(at, 27)(at, ref kd, v.mgr), "manager"); Ok(M<FGU>(at, 21)(at, ref kf, 87), "format");
        Guid cl = new Guid("B44392DA-499B-446b-A4CB-005FEAD0E6D5"), ii = new Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"); IntPtr fac; Ok(CoCreateInstance(ref cl, IntPtr.Zero, 1, ref ii, out fac), "player"); Ok(M<FCre>(fac, 3)(fac, 16, at, out v.eng), "player create"); Rel(fac); Rel(at); // 16 = muted for good
        M<FI>(v.eng, 31)(v.eng, 1); Ok(M<FStr>(v.eng, 6)(v.eng, new Uri(file).AbsoluteUri), "open video"); Ok(M<F0>(v.eng, 32)(v.eng), "play");
        for (int i = 0; i < 400 && M<F0>(v.eng, 14)(v.eng) < 2; i++) { if (v.n.error != 0) break; Thread.Sleep(20); } if (v.n.error != 0) throw new Exception("this video can't be played (code " + (v.n.error & 0xff) + ")"); uint w, h; Ok(M<FSz>(v.eng, 40)(v.eng, out w, out h), "video size"); v.w = (int)w; v.h = (int)h; return v;
    }
    static bool Frame(Video v) { long p; if (M<FTick>(v.eng, 44)(v.eng, out p) != 0) return false; var r = new RECT { R = v.w, B = v.h }; uint bg = 0xff000000; v.pts = p; return M<FXfer>(v.eng, 43)(v.eng, v.tex, IntPtr.Zero, ref r, ref bg) >= 0; }

    static Dictionary<string, string> Conf(string dir) { var d = new Dictionary<string, string>(); var f = Path.Combine(dir, "live.txt"); if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); } return d; }
    // A plain word out of the look's theme.json
    static string Said(string dir, string k, string z) { try { var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(Path.Combine(dir, "theme.json")), "\"" + k + "\"\\s*:\\s*\"([^\"\\\\]*)\""); return m.Success ? m.Groups[1].Value : z; } catch (IOException) { return z; } }
    static string Get(Dictionary<string, string> d, string k, string z) { string v; return d.TryGetValue(k, out v) ? v : z; }
    // A plain picture is not on the canvas: it covers the desktop by its own shape. scene.png is already painted for this desktop, so it comes out pixel for pixel.
    // What a photo without its own look.hlsl does, by the "effect" in its theme.json. null = nothing.
    static string Effect(string e, string mode) {
        if (mode != "span") return null; string d;
        switch (e) {
            case "auto": d = "#define SWAY 3.5\n#define MOTES .35\n#define MOTECOLOR float3(1.,.95,.85)\n"; break;
            case "leaves": d = "#define SWAY 5.\n#define LEAVES .8\n#define LEAFCOLOR float3(.80,.55,.18)\n#define LEAFCOLOR2 float3(.55,.66,.24)\n"; break;
            case "water": d = "#define PLAINWATER 1.\n#define WATER 1.\n#define SWAY 2.5\n"; break;
            case "snow": d = "#define SNOW .95\n"; break;
            case "fog": d = "#define FOG .8\n#define FOGCOLOR float3(.82,.86,.89)\n#define FOGBAND(y) exp(-pow((y-.5)/.3,2.))\n#define SWAY 2.5\n"; break;
            case "stars": d = "#define STARLIGHT 1.\n"; break;
            case "embers": d = "#define EMBERS 1.\n"; break;
            case "traffic": d = "#define RAINFALL .8\n#define OVER(c,p,m,z) cityOver(c,p)\nfloat3 cityOver(float3 c,float2 p);\n"; break;
            default: return null;
        }
        return "#define PLAIN\n" + d + "#include \"fx.hlsl\"\n" + (e == "traffic" ? CITY : "");
    }
    // Lights of a city: each bright spot goes brighter and dimmer on its own, as when cars and signs pass
    const string CITY = "float3 cityOver(float3 c,float2 p){float l=lum(pic(p).rgb),a=.25*(lum(pic(p+float2(34,0)).rgb)+lum(pic(p-float2(34,0)).rgb)+lum(pic(p+float2(0,34)).rgb)+lum(pic(p-float2(0,34)).rgb));float k=smoothstep(.12,.35,l-a)*smoothstep(.35,.6,l);float n=vn(float2(p.x/70.-t*1.1,p.y/50.+t*.25));return c*(1.+k*(n-.45)*1.3);}\n";
    const string STILL = "float3 scene(float2 p){float2 z;T0.GetDimensions(z.x,z.y);return T0.SampleLevel(S,(toPx(p)-R*.5)/(z*max(R.x/z.x,R.y/z.y))+.5,0).rgb;}";
    // span: one picture over all screens. main: shown at its own shape on the landscape screen; other screens get their own crop centred on 'focus'
    const string VIDEO = @"float3 scene(float2 p){float2 px=toPx(p);float4 m=vid.z>.5?screenAt(px):float4(0,0,R);
 float2 s=m.zw-m.xy;float k=max(s.x/vid.x,s.y/vid.y);float2 v=vid.xy*k;float2 o=(v-s)*.5;if(vid.z>.5&&s.y>s.x)o.x=clamp(v.x*vid.w-s.x*.5,0.,v.x-s.x);return T0.SampleLevel(S,(px-m.xy+o)/v,0).rgb;}";
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool SetPropW(IntPtr h, string n, IntPtr v);
    // A game, or a full-screen app in front: it fills a whole screen and has no title bar. (Windows' own "busy" flag can stay on after the app is gone, which kept the picture frozen.)
    static bool Gaming() {
        int s; if (bench) return false; if (SHQueryUserNotificationState(out s) == 0 && s == 3) return true;
        var h = GetForegroundWindow(); RECT r; if (h == IntPtr.Zero || IsIconic(h) || (GetWindowLongW(h, -16) & 0xC00000) == 0xC00000 || (GetWindowLongW(h, -20) & 0xA0) != 0 || DwmGetWindowAttribute(h, 9, out r, 16) != 0) return false;
        var sb = new StringBuilder(64); GetClassNameW(h, sb, 64); var n = sb.ToString(); if (n == "Progman" || n == "WorkerW" || n == "BlockDeckLive") return false;
        return mons.Any(m => r.L <= m.L && r.T <= m.T && r.R >= m.R && r.B >= m.B);
    }

    // ---- the widgets' glass. BlockDeck.exe says where its widgets are through a small piece of shared memory; the glass is drawn here, because only this program has the moving picture.
    // 64 numbers of 4 bytes: 0 = 'BDG1', 1 = goes up before and after every change (odd = in the middle of one), 2 = how many, 3 = this program's id while it draws glass, 4 = the app's id. Then 8 floats for each: left, top, right, bottom on the desktop, corner, tint, how visible, scale.
    class Glass : IDisposable {
        public const int Most = 96, Head = 256, Bytes = Head + Most * 32; public float[][] now = new float[0][]; readonly MemoryMappedFile f; readonly MemoryMappedViewAccessor v; int seen = -1, app;
        public Glass(string fixedOnes) {
            if (fixedOnes != null) { now = fixedOnes.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Where(x => x.Length == 8).Take(Most).ToArray(); return; }
            if (bench) return; try { f = MemoryMappedFile.CreateOrOpen("BlockDeckGlass" + TEST, Bytes); v = f.CreateViewAccessor(); } catch (Exception) { f = null; v = null; } // without it: no glass, and the widgets draw their own
        }
        public bool Read() {
            if (v == null) return false; int s = v.ReadInt32(4); if (s == seen || (s & 1) != 0 || v.ReadInt32(0) != 0x31474442) return false; int n = Math.Max(0, Math.Min(Most, v.ReadInt32(8))); var list = new List<float[]>();
            for (int i = 0; i < n; i++) { var x = new float[8]; v.ReadArray(Head + i * 32, x, 0, 8); if (x.All(y => !float.IsNaN(y) && !float.IsInfinity(y)) && x[2] - x[0] > 8 && x[3] - x[1] > 8 && x[2] - x[0] < 9000 && x[3] - x[1] < 9000) list.Add(x); }
            if (v.ReadInt32(4) != s) return false; seen = s; app = v.ReadInt32(16); now = list.ToArray(); return true;
        }
        // Widgets of an app that is gone leave no glass behind.
        public void Check() { if (v == null || now.Length == 0) return; try { using (var p = Process.GetProcessById(app)) if (!p.HasExited) return; } catch (ArgumentException) { } catch (Exception) { return; } now = new float[0][]; }
        public void Say(bool on) { if (v != null) { int me = Process.GetCurrentProcess().Id; if (on) v.Write(12, me); else if (v.ReadInt32(12) == me) v.Write(12, 0); } }
        public void Dispose() { Say(false); if (v != null) v.Dispose(); if (f != null) f.Dispose(); }
    }

    // Leaves at once, so a late callback from the video player can never land in a half-closed .NET
    [MTAThread] static int Main(string[] a) { int r = Work(a); Console.Out.Flush(); Console.Error.Flush(); TerminateProcess(Process.GetCurrentProcess().Handle, (uint)r); return r; }
    static bool Running() { Mutex m; if (!Mutex.TryOpenExisting(RUN, out m)) return false; m.Dispose(); return true; }
    static int Work(string[] a) {
        var root = AppDomain.CurrentDomain.BaseDirectory; string log = Path.Combine(root, "live-error.log");
        try {
            CoInitializeEx(IntPtr.Zero, 0); if (a.Length >= 3 && a[0] == "--shot") { fake = Environment.GetEnvironmentVariable("BLOCKDECK_SCREENS"); gpu = Environment.GetEnvironmentVariable("BLOCKDECK_GPU"); int.TryParse(Environment.GetEnvironmentVariable("BLOCKDECK_LEAN"), out lean); }
            if (a.Length >= 3 && a[0] == "--shot") { log = a[2] + ".error.txt"; if (File.Exists(log)) File.Delete(log); bench = true; return Run(a[1], a.Contains("rain"), null, a[2], a.Skip(3).Where(x => x != "rain" && x != "cost").Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(), a.Contains("cost")); }
            if (a.Length >= 4 && a[0] == "--cycle") { log = a[2] + ".error.txt"; bench = true; for (int i = 0; i < int.Parse(a[3]); i++) { int q = Run(a[1], false, null, a[2], new[] { 0.0 }, false); if (q != 0) return q; Tidy(); } File.WriteAllText(a[2] + ".cycle.txt", a[3] + " ok, " + Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB"); return 0; }
            using (var stop = new EventWaitHandle(false, EventResetMode.AutoReset, STOP)) {
                bool own; bench = a.Contains("--bench"); if (!(a.Length > 0 && a[0] == "--stop") && !Running()) stop.Reset(); var mx = new Mutex(true, RUN, out own); if (a.Length > 0 && a[0] == "--stop") { if (!own) stop.Set(); return 0; } if (!own) return 0; if (File.Exists(log)) File.Delete(log);
                var c = Conf(Path.Combine(root, "cache")); string dir = Get(c, "dir", ""); if (dir == "") return 0;
                for (int tries = 0; tries < 400; tries++) { var ran = Stopwatch.StartNew(); int r = Run(dir, Get(c, "rain", "0") == "1", stop, null, null, false); if (r == 0) break; if (r == 3) continue; if (ran.Elapsed.TotalSeconds > 60) tries = lost = 0; if (r == 2 && leaned.Elapsed.TotalMinutes > 10) { lean = 0; leaned.Restart(); } if (r == 2) { Tidy(); bool quit = false; while (!quit && Idle()) quit = stop.WaitOne(700); if (quit) break; continue; } if (stop.WaitOne(3000)) break; } // 1 = Explorer or the screens changed: attach again. 2 = hidden for a while: everything was freed. 3 = too slow: again, lighter
                GC.KeepAlive(mx); return 0;
            }
        } catch (Exception e) { try { File.WriteAllText(log, DateTime.Now + "\r\n" + e); } catch (Exception) { } Console.Error.WriteLine(e.Message); return 1; }
    }
    static void Tidy() { GC.Collect(); GC.WaitForPendingFinalizers(); EmptyWorkingSet(Process.GetCurrentProcess().Handle); }
    static bool Idle() { Screens(); return Gaming() || Covered().All(x => x); }

    static unsafe int Run(string dir, bool rain, EventWaitHandle stop, string shot, double[] times, bool cost) {
        try { if (!SetProcessDpiAwarenessContext((IntPtr)(-4))) SetProcessDPIAware(); } catch (EntryPointNotFoundException) { SetProcessDPIAware(); } // real pixels on every monitor, also when they have different scaling
        Screens(); if (mons.Count == 0) return 1; int W = U.R - U.L, H = U.B - U.T;
        // D = what is drawn, B = what is shown: the same, or D is fitted into B. Only a desktop too big for one texture (five 4K screens in a row) has a smaller B, which Windows stretches.
        double q = Step(W, H), big = Math.Max(1, Math.Max(W, H) / (double)MAXTEX), step = q * big; int BW = (int)Math.Ceiling(W / big), BH = (int)Math.Ceiling(H / big), DW = (int)Math.Ceiling(BW / q), DH = (int)Math.Ceiling(BH / q); var cf = Conf(dir); var hold = new List<IntPtr>(); Video vid = null; IntPtr w = IntPtr.Zero, ctx = IntPtr.Zero; int result = 0; var glass = new Glass(shot != null ? Environment.GetEnvironmentVariable("BLOCKDECK_GLASS") : null);
        try {
            w = MakeWindow(W, H); IntPtr host = IntPtr.Zero; if (shot == null) { host = Attach(w); if (host == IntPtr.Zero) return 1; }
            var vf = Path.Combine(dir, Get(cf, "video", "video.mp4")); bool isVid = File.Exists(vf);
            var sd = new SCD { w = (uint)BW, h = (uint)BH, rd = 1, fmt = 87, count = 1, usage = 0x20, buffers = 1, wnd = w, windowed = 1, effect = 1 }; IntPtr sc, dev; int lv; Ok(D3D11CreateDeviceAndSwapChain(IntPtr.Zero, gpu == "warp" ? 5 : 1, IntPtr.Zero, isVid ? 0x820u : 1 | 8, IntPtr.Zero, 0, 7, ref sd, out sc, out dev, out lv, out ctx), "Direct3D"); hold.Add(dev); hold.Add(sc); if (lv < 0xb000) throw new Exception("moving pictures need a graphics card with DirectX 11");
            var look = Path.Combine(dir, "look.hlsl"); string src = isVid ? VIDEO : File.Exists(look) ? File.ReadAllText(look) : Effect(Said(dir, "effect", ""), Said(dir, "mode", "span")) ?? STILL; bool plain = !File.Exists(look) && src != STILL; src = System.Text.RegularExpressions.Regex.Replace(src, "#include \"([^\"]+)\"", m => { var inc = Path.Combine(dir, m.Groups[1].Value); return m.Groups[1].Value == "fx.hlsl" && !File.Exists(inc) ? Res("fx.hlsl") : File.ReadAllText(inc); }); int low = 0; { var m = System.Text.RegularExpressions.Regex.Match(src, @"#define\s+LOW\s+(\d+)"); if (m.Success) low = int.Parse(m.Groups[1].Value); }
            src = new string(((rain ? "#define RAIN\n" : "") + Res("kit.hlsl") + "\n#line 1 \"look\"\n" + src + "\n#line 1 \"tail\"\n" + Res("tail.hlsl")).Select(ch => ch < 128 ? ch : '?').ToArray());
            var cdir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cache", "shaders"); Directory.CreateDirectory(cdir); IntPtr vsh, psh, plo = IntPtr.Zero; byte[] bv = Shader(cdir, src, "vs", "vs_5_0"), bp = Shader(cdir, src, "ps", "ps_5_0"), bl = low > 0 ? Shader(cdir, src, "psLow", "ps_5_0") : null;
            fixed (byte* p = bv) Ok(M<FSh>(dev, 12)(dev, (IntPtr)p, (UIntPtr)bv.Length, IntPtr.Zero, out vsh), "vs"); fixed (byte* p = bp) Ok(M<FSh>(dev, 15)(dev, (IntPtr)p, (UIntPtr)bp.Length, IntPtr.Zero, out psh), "ps"); hold.Add(vsh); hold.Add(psh); if (bl != null) { fixed (byte* p = bl) Ok(M<FSh>(dev, 15)(dev, (IntPtr)p, (UIntPtr)bl.Length, IntPtr.Zero, out plo), "ps low"); hold.Add(plo); }
            var views = new IntPtr[10]; if (isVid) { vid = Open(dev, vf); views[0] = Make(dev, vid.w, vid.h, 87, null, 0, 0x28, out vid.tex); }
            else for (int i = 0; i < 8; i++) foreach (var x in new[] { ".bdl", ".png", ".jpg" }) { var f = Path.Combine(dir, "t" + i + x); if (i == 0 && plain) f = Path.Combine(dir, Path.GetFileName(Said(dir, "image", "wallpaper.jpg"))); else if (i == 0 && !File.Exists(look) && x == ".png") { f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cache", "scene.png"); if (!File.Exists(f)) f = Path.Combine(dir, "wallpaper.jpg"); } if (File.Exists(f)) { views[i] = Layer(dev, f); break; } } if (!isVid && views[0] == IntPtr.Zero) { var f = Path.Combine(dir, "wallpaper.jpg"); if (File.Exists(f)) views[0] = Layer(dev, f); }
            views[8] = Noise(dev); IntPtr ltex = IntPtr.Zero, lrt = IntPtr.Zero; int lw = 0, lh = 0; if (low > 0) { lw = (3000 + low - 1) / low; lh = (1920 + low - 1) / low; views[9] = Make(dev, lw, lh, 10, null, 0, 0x28, out ltex); Ok(M<F2>(dev, 9)(dev, ltex, IntPtr.Zero, out lrt), "low target"); hold.Add(ltex); hold.Add(lrt); } hold.AddRange(views.Where(x => x != IntPtr.Zero));
            IntPtr back, rtv, cb, rs; var iid = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); Ok(M<FGetB>(sc, 9)(sc, 0, ref iid, out back), "back buffer"); Ok(M<F2>(dev, 9)(dev, back, IntPtr.Zero, out rtv), "target"); hold.Add(back); hold.Add(rtv);
            IntPtr mid = IntPtr.Zero, midRt = IntPtr.Zero, midTex, pfit = IntPtr.Zero; if (q != 1) { mid = Make(dev, DW, DH, 87, null, 0, 0x28, out midTex); Ok(M<F2>(dev, 9)(dev, midTex, IntPtr.Zero, out midRt), "picture target"); hold.Add(mid); hold.Add(midTex); hold.Add(midRt); var bf = Shader(cdir, FIT, "ps", "ps_5_0"); fixed (byte* p = bf) Ok(M<FSh>(dev, 15)(dev, (IntPtr)p, (UIntPtr)bf.Length, IntPtr.Zero, out pfit), "ps fit"); hold.Add(pfit); }
            var bd = new BUF { size = 304, bind = 4 }; Ok(M<FBuf>(dev, 3)(dev, ref bd, IntPtr.Zero, out cb), "constants"); var rd = new RAS { fill = 3, cull = 1, clip = 1, scissor = 1 }; Ok(M<FRas>(dev, 22)(dev, ref rd, out rs), "raster"); hold.Add(cb); hold.Add(rs);
            var sam = new IntPtr[3]; for (int i = 0; i < 3; i++) { uint ad = i == 1 ? 1u : 3u; var s = new SAM { filter = i == 2 ? 0u : 0x15u, u = ad, v = ad, w = ad, aniso = 1, cmp = 1, max = float.MaxValue }; Ok(M<FSam>(dev, 23)(dev, ref s, out sam[i]), "sampler"); hold.Add(sam[i]); }
            var setS = M<VSet>(ctx, 8); var setP = M<VShader>(ctx, 9); M<VShader>(ctx, 11)(ctx, vsh, IntPtr.Zero, 0); M<VSet>(ctx, 10)(ctx, 0, 3, sam); M<VSet>(ctx, 16)(ctx, 0, 1, new[] { cb }); M<VU>(ctx, 24)(ctx, 4); M<VP1>(ctx, 43)(ctx, rs);
            var target = new[] { q != 1 ? midRt : rtv }; var shown = new[] { rtv }; var midV = new[] { mid }; var lt = new[] { lrt }; var setRT = M<VRT>(ctx, 33); var scis = M<VSc>(ctx, 45); var setV = M<VVp>(ctx, 44); var draw = M<VUU>(ctx, 13); var upd = M<VUpd>(ctx, 48); var present = M<FPres>(sc, 8); var cd = new float[76]; var none = new IntPtr[10];
            cd[0] = W; cd[1] = H; if (vid != null) { cd[4] = vid.w; cd[5] = vid.h; cd[6] = Get(cf, "fit", "span") == "main" ? 1 : 0; cd[7] = float.Parse(Get(cf, "focus", ".5"), System.Globalization.CultureInfo.InvariantCulture); } for (int i = 0; i < Math.Min(16, mons.Count); i++) { cd[8 + i * 4] = mons[i].L - U.L; cd[9 + i * 4] = mons[i].T - U.T; cd[10 + i * 4] = mons[i].R - U.L; cd[11 + i * 4] = mons[i].B - U.T; } cd[72] = Math.Min(16, mons.Count); cd[73] = (float)step; cd[74] = (float)(1 / (q * DW)); cd[75] = (float)(1 / (q * DH));
            // made when the first widget shows up
            IntPtr full = IntPtr.Zero, fullV = IntPtr.Zero, gcb = IntPtr.Zero; var gp = new IntPtr[3]; var gt = new IntPtr[2]; var gv = new IntPtr[2]; var gr = new IntPtr[2]; IntPtr over = IntPtr.Zero; int QW = (BW + 3) / 4, QH = (BH + 3) / 4; var gd = new float[16]; var copyAll = M<VPP>(ctx, 47); var mix = M<VMix>(ctx, 35);
            Action<bool[]> glaze = cov => {
                if (glass.now.Length == 0) return;
                if (full == IntPtr.Zero) {
                    var gs = Res("glass.hlsl"); int gi = 0; foreach (var en in new[] { "down", "blur", "ps" }) { var by = Shader(cdir, gs, en, "ps_5_0"); fixed (byte* p = by) Ok(M<FSh>(dev, 15)(dev, (IntPtr)p, (UIntPtr)by.Length, IntPtr.Zero, out gp[gi]), "glass " + en); hold.Add(gp[gi++]); }
                    var bd2 = new BUF { size = 64, bind = 4 }; Ok(M<FBuf>(dev, 3)(dev, ref bd2, IntPtr.Zero, out gcb), "glass constants"); hold.Add(gcb); var bl2 = new BLD { on = 1, src = 5, dst = 6, op = 1, srcA = 2, dstA = 1, opA = 1, mask = 15 }; Ok(M<FBld>(dev, 20)(dev, ref bl2, out over), "glass blend"); hold.Add(over);
                    for (int i = 0; i < 2; i++) { gv[i] = Make(dev, QW, QH, 87, null, 0, 0x28, out gt[i]); Ok(M<F2>(dev, 9)(dev, gt[i], IntPtr.Zero, out gr[i]), "glass target"); hold.Add(gv[i]); hold.Add(gt[i]); hold.Add(gr[i]); }
                    fullV = Make(dev, BW, BH, 87, null, 0, 8, out full); hold.Add(fullV); hold.Add(full); M<VSet>(ctx, 16)(ctx, 1, 1, new[] { gcb });
                }
                setRT(ctx, 1, shown, IntPtr.Zero); setS(ctx, 0, 2, none); copyAll(ctx, full, back); var small = new VP { w = QW, h = QH, b = 1 }; var whole = new VP { w = BW, h = BH, b = 1 };
                for (int mi = 0; mi < mons.Count; mi++) { if (cov != null && cov[mi]) continue; var m = mons[mi]; float ml = (float)((m.L - U.L) / big), mt = (float)((m.T - U.T) / big), mr = (float)((m.R - U.L) / big), mb = (float)((m.B - U.T) / big);
                    foreach (var g in glass.now) {
                        float k = (float)(Math.Max(.5, Math.Min(4, g[7])) / big), l = (float)((g[0] - U.L) / big), t = (float)((g[1] - U.T) / big), r = (float)((g[2] - U.L) / big), b = (float)((g[3] - U.T) / big); if (r <= ml || l >= mr || b <= mt || t >= mb) continue;
                        gd[0] = l; gd[1] = t; gd[2] = r; gd[3] = b; gd[4] = (float)(g[4] / big); gd[5] = g[5]; gd[6] = Math.Max(0, Math.Min(1, g[6])); gd[7] = k; gd[8] = BW; gd[9] = BH; gd[12] = ml; gd[13] = mt; gd[14] = mr; gd[15] = mb;
                        for (int step3 = 0; step3 < 3; step3++) {
                            float grow = step3 == 0 ? 70 * k : 8; var sr = new RECT { L = (int)(Math.Max(ml, l - grow) / 4), T = (int)(Math.Max(mt, t - grow) / 4), R = (int)Math.Ceiling(Math.Min(mr, r + grow) / 4), B = (int)Math.Ceiling(Math.Min(mb, b + grow) / 4) }; if (step3 == 1) { sr.T = (int)(Math.Max(mt, t - 70 * k) / 4); sr.B = (int)Math.Ceiling(Math.Min(mb, b + 70 * k) / 4); }
                            gd[10] = step3 == 1 ? 1 : 0; gd[11] = step3 == 2 ? 1 : 0; upd(ctx, gcb, 0, IntPtr.Zero, gd, 0, 0); setS(ctx, 0, 2, none); setRT(ctx, 1, new[] { gr[step3 == 1 ? 1 : 0] }, IntPtr.Zero); setS(ctx, 0, 1, new[] { step3 == 0 ? fullV : gv[step3 == 1 ? 0 : 1] }); setV(ctx, 1, ref small); scis(ctx, 1, ref sr); setP(ctx, gp[step3 == 0 ? 0 : 1], IntPtr.Zero, 0); draw(ctx, 3, 0);
                        }
                        setS(ctx, 0, 2, none); setRT(ctx, 1, shown, IntPtr.Zero); setS(ctx, 0, 2, new[] { fullV, gv[0] }); var so = new RECT { L = (int)Math.Max(ml, l - 48 * k), T = (int)Math.Max(mt, t - 48 * k), R = (int)Math.Ceiling(Math.Min(mr, r + 48 * k)), B = (int)Math.Ceiling(Math.Min(mb, b + 56 * k)) };
                        setV(ctx, 1, ref whole); scis(ctx, 1, ref so); mix(ctx, over, null, 0xffffffff); setP(ctx, gp[2], IntPtr.Zero, 0); draw(ctx, 3, 0); mix(ctx, IntPtr.Zero, null, 0xffffffff);
                    } }
                setS(ctx, 0, 2, none);
            };
            Action<bool[], int, int, double> pass = (cov, w1, h1, k) => {
                var v1 = new VP { w = w1, h = h1, b = 1 }; setV(ctx, 1, ref v1); if (cov == null) { var fr = new RECT { R = w1, B = h1 }; scis(ctx, 1, ref fr); draw(ctx, 3, 0); return; }
                for (int i = 0; i < mons.Count; i++) if (!cov[i]) { var m = mons[i]; var sr = new RECT { L = (int)((m.L - U.L) / k), T = (int)((m.T - U.T) / k), R = (int)Math.Ceiling((m.R - U.L) / k), B = (int)Math.Ceiling((m.B - U.T) / k) }; scis(ctx, 1, ref sr); draw(ctx, 3, 0); }
            };
            Action<double, bool[]> render = (time, cov) => {
                cd[2] = (float)time; upd(ctx, cb, 0, IntPtr.Zero, cd, 0, 0); if (low > 0) { setS(ctx, 0, 10, none); setRT(ctx, 1, lt, IntPtr.Zero); var v0 = new VP { w = lw, h = lh, b = 1 }; setV(ctx, 1, ref v0); var r0 = new RECT { R = lw, B = lh }; scis(ctx, 1, ref r0); setS(ctx, 0, 9, views); setP(ctx, plo, IntPtr.Zero, 0); draw(ctx, 3, 0); }
                setRT(ctx, 1, target, IntPtr.Zero); setS(ctx, 0, 10, views); setP(ctx, psh, IntPtr.Zero, 0); pass(cov, DW, DH, step);
                if (q != 1) { setRT(ctx, 1, shown, IntPtr.Zero); setS(ctx, 0, 1, midV); setP(ctx, pfit, IntPtr.Zero, 0); pass(cov, BW, BH, big); setS(ctx, 0, 1, none); }
                glaze(cov);
            };
            if (shot != null) {
                var td = new T2D { w = (uint)BW, h = (uint)BH, mips = 1, arr = 1, fmt = 87, count = 1, usage = 3, cpu = 0x20000 }; IntPtr st; Ok(M<FTex>(dev, 5)(dev, ref td, IntPtr.Zero, out st), "staging"); hold.Add(st); SUB mp; var map = M<FMap>(ctx, 14); var copy = M<VPP>(ctx, 47); Action sync = () => { copy(ctx, st, back); Ok(map(ctx, st, 0, 1, 0, out mp), "map"); M<VPP>(ctx, 15)(ctx, st, IntPtr.Zero); }; if (times.Length == 0) times = new[] { 30.0 };
                for (int k = 0; k < times.Length; k++) {
                    if (vid != null) { for (int i = 0; i < 300 && !Frame(vid); i++) Thread.Sleep(5); if (k > 0) { var z = Stopwatch.StartNew(); while (z.Elapsed.TotalSeconds < times[k] - times[k - 1]) { Frame(vid); Thread.Sleep(5); } } }
                    render(times[k], null); copy(ctx, st, back); Ok(map(ctx, st, 0, 1, 0, out mp), "map"); var name = times.Length == 1 ? shot : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(shot)), Path.GetFileNameWithoutExtension(shot) + "_" + k + ".png"); using (var o = new Bitmap(BW, BH, (int)mp.pitch, PixelFormat.Format32bppRgb, mp.p)) o.Save(name, ImageFormat.Png); M<VPP>(ctx, 15)(ctx, st, IntPtr.Zero);
                }
                if (cost) { sync(); var s1 = Stopwatch.StartNew(); sync(); double b0 = s1.Elapsed.TotalMilliseconds; s1.Restart(); for (int i = 0; i < 60; i++) render(40 + i / 30.0, null); sync(); File.WriteAllText(shot + ".cost.txt", ((s1.Elapsed.TotalMilliseconds - b0) / 60).ToString("0.00") + " ms per frame, all screens, " + Time(dev, ctx, () => render(50, null)).ToString("0.00") + " ms timed alone\r\n"); }
                return 0;
            }
            double fps = FPS; { double ms = Time(dev, ctx, () => render(30, null)); if (ms * q * q / 4 > 100) throw new Exception("the graphics of this PC are too slow for moving pictures: " + (int)ms + " ms for one"); if (ms > BUDGET && lean < 3) { lean = q < 1 ? 1 : lean < 2 ? 2 : 3; leaned.Restart(); return 3; } fps = Math.Min(FPS, FPS * BUDGET / ms); }
            Tidy(); timeBeginPeriod(1); var sw = Stopwatch.StartNew(); bool faded = false; int beat = 0; double next = 0, clock = 30, last = 0, hid = -1, born = -1; long chk = -9999; bool[] cv = null; bool game = false, playing = true;
            while (true) {
                if (stop.WaitOne(0)) break; double now = sw.Elapsed.TotalSeconds;
                if (sw.ElapsedMilliseconds - chk > 400) { chk = sw.ElapsedMilliseconds; if (Screens() || !IsWindow(w) || !IsWindow(host) || (top && IconsShown())) { result = 1; break; } cv = Covered(); game = Gaming(); glass.Check(); }
                if (game || cv.All(x => x)) { last = now; if (vid != null && playing) { M<F0>(vid.eng, 33)(vid.eng); playing = false; } if (hid < 0) hid = now; if (now - hid > 20) { result = 2; break; } if (stop.WaitOne(300)) break; continue; }
                hid = -1; if (vid != null && !playing) { M<F0>(vid.eng, 32)(vid.eng); playing = true; } bool fresh = vid == null || Frame(vid) || rain; if (glass.Read()) fresh = true; if (vid != null && vid.n.error != 0) throw new Exception("video stopped, code " + (vid.n.error & 0xff));
                clock += Math.Min(now - last, .3); last = now; if (fresh || born < 0) { if (vid != null && vid.pts == 0 && born < 0 && !fresh) { Thread.Sleep(5); continue; } render(clock % 7200, cv); if (present(sc, 0, 0) < 0) { if (++lost > 5) throw new Exception("the graphics driver keeps stopping"); result = 1; break; } }
                if (born < 0) { born = now; glass.Say(true); ShowWindow(w, 8); if (top) Pin(w, host); else SetWindowPos(w, under, 0, 0, 0, 0, 0x13); } else if (top && ++beat % 3 == 0) Pin(w, host); if (!faded) { double f = (now - born) * 300; faded = f >= 255; SetLayeredWindowAttributes(w, 0, faded ? (byte)255 : (byte)f, 2); }
                next = Math.Max(next + 1.0 / fps, now); int ms = (int)((next - sw.Elapsed.TotalSeconds) * 1000); if (ms > 0) Thread.Sleep(ms);
            }
            timeEndPeriod(1); return result;
        } finally { glass.Dispose(); if (vid != null) { M<F0>(vid.eng, 42)(vid.eng); Thread.Sleep(120); Rel(vid.eng); Rel(vid.tex); Rel(vid.mgr); } hold.Reverse(); foreach (var p in hold) Rel(p); Rel(ctx); if (w != IntPtr.Zero) Close(w); }
    }
}
