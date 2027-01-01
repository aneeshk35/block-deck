"""Renders the lush cave for the live engine: python engine/scenes/lush.py <width> <height> <spp> [preview]
Uses the shared path tracer with a few patches made in memory (nothing shared is edited):
 pass bg: camera skips swaying plants -> t0 sun+sky, t1 lamplight, t4 distance     pass fg: only swaying plants, premultiplied -> t2, t3 (r distance, g pool, b berry, a coverage)
 t5 small: r sway amplitude, g plant distance      t6: map of sunlight falling through the hole (sun space, 512 x 512 over 96 blocks)"""
import http.server, os, shutil, subprocess, sys, tempfile, threading, urllib.parse
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); LOOK = os.path.join(ROOT, 'looks', 'lush'); os.makedirs(LOOK, exist_ok=True)
SRC = open(os.path.join(ROOT, 'engine', 'render.html'), encoding='utf8').read()
def rep(s, a, b):
    assert s.count(a) >= 1, a; return s.replace(a, b)
def page(fg):
    s = SRC
    s = rep(s, 'const bool LAY=${LAY};', 'const bool LAY=${LAY};bool SK=false;const bool FG=%s;' % ('true' if fg else 'false'))
    s = rep(s, 'if(!(nw&&b.y==2.)){', 'if(!(nw&&b.y==2.)&&!(SK&&b.w>9.)){')
    s = rep(s, 'vec3 vary(vec4 b,vec3 q,ivec3 c){', 'vec3 vary(vec4 b,vec3 q,ivec3 c){b.w=mod(b.w,10.);')
    s = rep(s, 'Hit h;bool ok=trace(o,d,1e4,nw,h);', 'Hit h;SK=!FG&&b==0;bool ok=trace(o,d,1e4,nw,h);SK=false;if(FG&&b==0){if(!ok||h.b.w<9.)break;float wg=floor(h.b.w/10.)-1.;mk=vec4(h.t/256.,wg>8.5?.55*fract(o.y+d.y*h.t):wg/8.,0,1);}')
    s = rep(s, 'float vis=trace(vp,sd,1e4,true,s)?0.:1.;', 'float vis=b==0?0.:trace(vp,sd,1e4,true,s)?0.:1.;')
    s = rep(s, 'if(b==0){mk.w=min(h.t/250.,1.);dep=h.t;', 'if(b==0&&!FG){mk.w=min(h.t/250.,1.);dep=h.t;')
    s = rep(s, 'if(b==0)mk.y=1.;vec3 n=h.n;', 'if(b==0)mk.y=h.n.y>.5?1.:0.;vec3 n=h.n;')
    a = s.index('const k = S.exp / SPP;'); z = s.index("say('DONE ' + OUT", a)
    common = '''const k = S.exp / SPP; const N = RW * RH, putx = async (name, w, h2, fmt, bytes) => { const h = new Uint8Array(16); h.set([66, 68, 76, 49]); const v = new DataView(h.buffer); v.setUint32(4, w, true); v.setUint32(8, h2, true); v.setUint32(12, fmt, true); const z = await new Response(new Blob([bytes]).stream().pipeThrough(new CompressionStream('deflate-raw'))).blob(); await fetch('/save?name=' + name, { method: 'POST', body: new Blob([h, z]) }); };
    const flip = f => { for (let y = 0; y < RH; y++) for (let x = 0; x < RW; x++) f(y * RW + x, ((RH - 1 - y) * RW + x) * 4); };'''
    if not fg:
        body = '''rd(0); await put('t0.bdl', 67, e5(k)); rd(2); const LAx = buf.slice(); { const o = new Uint16Array(N); flip((i, j) => o[i] = hf(buf[j + 3] / SPP)); await put('t4.bdl', 54, new Uint8Array(o.buffer)); } rd(3); for (let i = 0; i < buf.length; i++) buf[i] += LAx[i]; await put('t1.bdl', 67, e5(k));
    rd(1); { const o = new Uint8Array(N); flip((i, j) => o[i] = Math.round(255 * buf[j + 1] / SPP)); await fetch('/keep', { method: 'POST', body: o }); }
    { const n = 512, o = new Uint8Array(n * n), sd = nor(S.sun.d), op = MATS.map(m => m ? (m.shape === 1 ? .35 : m.shape > 1 ? 0 : m.type === 1 ? .6 : 1) : 0); // sunlight map: x,z where the ray meets the water level
      for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { let px = 90 + (i + .5) * 96 / n, pz = 85 + (j + .5) * 96 / n, T = 1, lx = -1, ly = -1, lz = -1; for (let y = 40; y < H && T > .01; y += .25) { const q = (y - 22) / sd[1], X = Math.floor(px + sd[0] * q), Y = Math.floor(y), Z = Math.floor(pz + sd[2] * q); if (X === lx && Y === ly && Z === lz) continue; lx = X; ly = Y; lz = Z; T *= 1 - op[get(X, Y, Z)]; } o[j * n + i] = 255 * T; } await putx('t6.bdl', n, n, 61, o); }'''
    else:
        body = '''rd(0); const Lx = buf.slice(); rd(2); for (let i = 0; i < buf.length; i++) Lx[i] += .40 * buf[i]; rd(3); for (let i = 0; i < buf.length; i++) buf[i] = Lx[i] + .40 * buf[i]; await put('t2.bdl', 67, e5(k));
    rd(1); const wat = new Uint8Array(await (await fetch('/keep')).arrayBuffer()), o = new Uint8Array(N * 4); const w4 = Math.ceil(RW / 4), h4 = Math.ceil(RH / 4); let A = [0, 1, 2, 3].map(() => new Float32Array(w4 * h4));
    flip((i, j) => { const y = i / RW | 0, x = i % RW, q = (y >> 2) * w4 + (x >> 2), c = buf[j + 3] / SPP; o[i * 4] = c > 0 ? Math.min(255, 255 * buf[j] / buf[j + 3]) : 0; o[i * 4 + 1] = wat[i]; o[i * 4 + 2] = Math.min(255, 255 * buf[j + 2] / SPP); o[i * 4 + 3] = Math.round(255 * c); A[0][q] += c; A[3][q] += Math.min(1, buf[j + 2] / SPP) * .8; if (c > 0) { const dd = buf[j] / buf[j + 3] * 256; A[1][q] += c * Math.min(1, buf[j + 1] / buf[j + 3] * 13 / Math.max(dd, 10)); A[2][q] += c * dd / 256; } });
    await put('t3.bdl', 28, o);
    const blur = (a, s) => { const r = Math.ceil(s * 2.5), g = []; for (let i = -r; i <= r; i++) g.push(Math.exp(-i * i / (2 * s * s))); const pass = (a, dx, dy) => { const b = new Float32Array(a.length); for (let y = 0; y < h4; y++) for (let x = 0; x < w4; x++) { let v = 0; for (let i = -r; i <= r; i++) { const X = x + dx * i, Y = y + dy * i; if (X >= 0 && Y >= 0 && X < w4 && Y < h4) v += a[Y * w4 + X] * g[i + r]; } b[y * w4 + x] = v; } return b; }; return pass(pass(a, 1, 0), 0, 1); };
    const s = RW / 3000, B = A.map(a => blur(a, 4 * s)), C2 = A.map(a => blur(a, 22 * s)), o5 = new Uint8Array(w4 * h4 * 4); for (let i = 0; i < w4 * h4; i++) { const e = .02, w = B[0][i] + e * C2[0][i] + 1e-6; o5[i * 4] = 255 * Math.min(1, (B[1][i] + e * C2[1][i]) / w); o5[i * 4 + 1] = 255 * Math.min(1, (B[2][i] + e * C2[2][i]) / w); o5[i * 4 + 2] = Math.min(255, 255 * B[3][i] / 16 / 25 / s / s * 1.0); o5[i * 4 + 3] = 255; } await putx('t5.bdl', w4, h4, 28, o5);'''
    return s[:a] + common + body + s[z:]
done = threading.Event(); keep = [b'']
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k): super().__init__(*a, directory=ROOT, **k)
    def log_message(self, *a): pass
    def out(self, b):
        self.send_response(200); self.send_header('Content-Length', str(len(b))); self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        p = urllib.parse.urlparse(self.path).path
        if p == '/keep': self.out(keep[0])
        elif p in ('/engine/bg.html', '/engine/fg.html'): self.out(page('fg' in p).replace('src=\\"scenes/" + s + ".js\\"', 'src=\\"scenes/lush_world.js\\"').encode())
        else: super().do_GET()
    def do_POST(self):
        b = self.rfile.read(int(self.headers['Content-Length'])); u = urllib.parse.urlparse(self.path)
        if u.path == '/keep': keep[0] = b
        elif u.path == '/log' and b.startswith(b'LOST'): pass
        elif u.path == '/save': open(os.path.join(LOOK, os.path.basename(urllib.parse.parse_qs(u.query)['name'][0])), 'wb').write(b)
        else:
            m = b.decode()
            if m.startswith(('DONE', 'ERROR', 'LOST')) or '00/' in m: print(m, flush=True)
            if m.startswith(('DONE', 'ERROR', 'LOST')): done.set()
        self.out(b'')
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
chrome = os.environ.get('CHROME') or next(p for p in (os.path.join(os.environ.get(k, ''), q) for k in ('ProgramFiles', 'ProgramFiles(x86)', 'LOCALAPPDATA') for q in (r'Google\Chrome\Application\chrome.exe', r'Microsoft\Edge\Application\msedge.exe')) if os.path.isfile(p))  # or set CHROME to the browser's full path
w, h, n = sys.argv[1:4]
for m in ('bg', 'fg'):
    done.clear(); prof = tempfile.mkdtemp(prefix='bdrender')
    p = subprocess.Popen([chrome, '--headless=new', '--no-first-run', '--user-data-dir=' + prof, '--use-angle=gl', '--ignore-gpu-blocklist', '--disable-gpu-watchdog', f'http://127.0.0.1:{srv.server_port}/engine/{m}.html?scene=lush_live&cam=span&w={w}&h={h}&spp={n}&out=lush&layers=1'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    if not done.wait(270): print('TIMEOUT', m)
    p.terminate(); p.wait(); shutil.rmtree(prof, ignore_errors=True)
