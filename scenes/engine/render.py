"""Render a block world: python render.py scene cam width height spp outname [scene cam ...]
Serves this folder on localhost, drives a headless Chrome with GPU, saves PNGs to ../renders."""
import http.server, os, shutil, subprocess, sys, tempfile, threading, urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('BD_RENDERS') or os.path.join(HERE, '..', 'renders')
os.makedirs(OUT, exist_ok=True)
done = threading.Event()


class H(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=os.path.join(HERE, '..'), **k)

    def log_message(self, *a):
        pass

    def do_POST(self):
        body = self.rfile.read(int(self.headers['Content-Length']))
        u = urllib.parse.urlparse(self.path)
        if u.path == '/save':
            q = urllib.parse.parse_qs(u.query)
            name = os.path.basename(q['name'][0])
            if 'dir' in q:  # layered output goes to looks/<name>/
                d = os.path.join(HERE, '..', 'looks', os.path.basename(q['dir'][0]))
                os.makedirs(d, exist_ok=True)
                open(os.path.join(d, name), 'wb').write(body)
                self.send_response(200)
                self.end_headers()
                return
            with open(os.path.join(OUT, name + ('' if 'raw' in q else '.jpg' if body[:2] == b'\xff\xd8' else '.png')), 'wb') as f:
                f.write(body)
        else:
            m = body.decode()
            print(m, flush=True)
            if m.startswith(('DONE', 'ERROR')):
                done.set()
        self.send_response(200)
        self.end_headers()


srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), H)
threading.Thread(target=srv.serve_forever, daemon=True).start()
chrome = os.environ.get('CHROME') or next(p for p in (os.path.join(os.environ.get(k, ''), q) for k in ('ProgramFiles', 'ProgramFiles(x86)', 'LOCALAPPDATA') for q in (r'Google\Chrome\Application\chrome.exe', r'Microsoft\Edge\Application\msedge.exe')) if os.path.isfile(p))  # or set CHROME to the browser's full path
args = [a for a in sys.argv[1:] if a not in ('layers', 'fx')]  # add the word layers to write looks/<outname>/t0..t4.bdl + cam.hlsl instead of a picture
LAY = '&layers=1' if 'layers' in sys.argv else '&fx=1' if 'fx' in sys.argv else ''  # fx: also save <outname>.map, what is where in the picture
for i in range(0, len(args), 6):
    s, c, w, h, n, o = args[i:i + 6]
    done.clear()
    prof = tempfile.mkdtemp(prefix='bdrender')
    url = f'http://127.0.0.1:{srv.server_port}/engine/render.html?scene={s}&cam={c}&w={w}&h={h}&spp={n}&out={o}{LAY}'
    p = subprocess.Popen([chrome, '--headless=new', '--no-first-run', '--user-data-dir=' + prof, '--use-angle=gl', '--ignore-gpu-blocklist', '--disable-gpu-watchdog', '--enable-logging=stderr', url], stdout=subprocess.DEVNULL, stderr=open(os.path.join(OUT, 'chrome.log'), 'w'))
    if not done.wait(280):
        print('TIMEOUT', o)
    p.terminate()
    p.wait()
    shutil.rmtree(prof, ignore_errors=True)
