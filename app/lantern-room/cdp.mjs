/** A hidden Edge that shows the built page, with a stand-in for BlockDeck. For pictures and for trying things out. */
import { spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import path from 'node:path';

const EDGE = process.env.EDGE ?? 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.woff2': 'font/woff2' };
export const wait = (ms) => new Promise((r) => setTimeout(r, ms));

export async function open({ width, height, scale = 2 }) {
  const server = createServer((q, s) => {
    try { const f = path.basename(q.url) || 'index.html'; const d = readFileSync(path.join('built', f)); s.setHeader('content-type', TYPES[path.extname(f)]); s.end(d); }
    catch { s.statusCode = 404; s.end(); }
  }).listen(0, '127.0.0.1');
  await new Promise((r) => server.once('listening', r));
  const profile = mkdtempSync(path.join(tmpdir(), 'lantern-'));
  const edge = spawn(EDGE, ['--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--no-first-run', '--hide-scrollbars', '--force-color-profile=srgb', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
  const address = await new Promise((r) => { let t = ''; edge.stderr.on('data', (d) => { t += d; const m = /ws:\/\/\S+/.exec(t); if (m) r(m[0]); }); });
  const list = await (await fetch(`http://${new URL(address).host}/json`)).json();
  const ws = new WebSocket(list.find((p) => p.type === 'page').webSocketDebuggerUrl);
  await new Promise((r) => { ws.onopen = r; });
  let id = 0;
  const waiting = new Map(), logs = [];
  ws.onmessage = (e) => {
    const m = JSON.parse(e.data);
    if (m.id) { const w = waiting.get(m.id); waiting.delete(m.id); if (m.error) w[1](new Error(m.error.message)); else w[0](m.result); }
    else if (m.method === 'Runtime.exceptionThrown') logs.push(m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text);
    else if (m.method === 'Runtime.consoleAPICalled') logs.push(m.params.args.map((a) => a.value).join(' '));
    else if (m.method === 'Log.entryAdded') logs.push(m.params.entry.text);
  };
  const call = (method, params = {}) => new Promise((...w) => { waiting.set(++id, w); ws.send(JSON.stringify({ id, method, params })); });
  const run = async (expression) => { const r = await call('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description); return r.result.value; };
  await call('Runtime.enable'); await call('Log.enable'); await call('Page.enable');
  await call('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: scale, mobile: false });
  await call('Emulation.setDefaultBackgroundColorOverride', { color: { r: 0, g: 0, b: 0, a: 0 } });
  await call('Page.addScriptToEvaluateOnNewDocument', { source: 'window.said = []; window.chrome = { webview: { postMessage: (m) => said.push(m), addEventListener: (_, cb) => { window.send = (data) => cb({ data }); } } };' });
  const go = async () => { await call('Page.navigate', { url: `http://127.0.0.1:${server.address().port}/index.html` }); await said('ready'); };
  const said = async (word, ms = 15000) => { for (let t = 0; t < ms; t += 50) { if (await run(`typeof said !== 'undefined' && said.includes('${word}')`).catch(() => false)) return; await wait(50); } throw new Error(`never said ${word}: ${logs.join('\n')}`); };
  const send = (m) => run(`send(${JSON.stringify(m)})`);
  const shot = async (o = {}) => Buffer.from((await call('Page.captureScreenshot', { format: 'png', ...o })).data, 'base64');
  const resize = (w, h) => call('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: scale, mobile: false });
  const close = async () => {
    await call('Browser.close').catch(() => {});
    await new Promise((r) => { edge.once('exit', r); setTimeout(r, 3000); });
    server.close(); ws.close();
    try { rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 }); } catch { /* Windows clears it */ }
  };
  return { go, said, send, run, shot, resize, close, logs };
}
