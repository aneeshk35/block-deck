/**
 * The widget's page: the room, and what BlockDeck tells it is playing. It asks the network for nothing; the song, its
 * cover and its words all come in as messages, and only three short words go back:
 *   "ready"   send me what's playing
 *   "drawn"   the first picture is on the screen
 *   "still"   nothing moves any more
 *   "broken"  this PC's graphics can't draw it
 */
import { WebGLRenderer } from 'three';
import { CONFIG, isShape, type Shape } from './config';
import { buildPhrases, parseLrc, phraseIndexAt, type Phrase } from './lyrics/lrc';
import { drawCover, squared } from './scene/covers';
import { LAYOUTS } from './scene/layouts';
import { Room, type AlbumVisual, type RoomFrame } from './scene/room';
import { clamp } from './shared/ease';
import type { TimedLine } from './shared/types';
import './page.css';

interface Song { key: string; title: string; artist: string; album: string; cover: string; duration: number; position: number; playing: boolean }

interface Host { postMessage(m: string): void; addEventListener(type: 'message', cb: (e: { data: unknown }) => void): void }
const host = (window as unknown as { chrome?: { webview?: Host } }).chrome?.webview;
const tell = (word: 'ready' | 'drawn' | 'still' | 'broken') => host?.postMessage(word);

const canvas = document.getElementById('room') as HTMLCanvasElement;
/** How long a player gets to send the picture before one is drawn here. */
const COVER_PATIENCE = 2.5;
const now = () => performance.now() / 1000;

// ── What comes in, checked ──

const text = (v: unknown, most = 300) => (typeof v === 'string' ? v.slice(0, most) : '');
const number = (v: unknown, most: number) => (typeof v === 'number' && Number.isFinite(v) ? clamp(v, 0, most) : 0);

function readSong(v: Record<string, unknown>): Song | null {
  const title = text(v.title), key = text(v.key, 1000);
  if (!title || !key) return null;
  const cover = typeof v.cover === 'string' && /^data:image\/(jpeg|png);base64,[A-Za-z0-9+/=]+$/.test(v.cover) ? v.cover : '';
  return { key, title, artist: text(v.artist), album: text(v.album), cover, duration: number(v.duration, 172800), position: number(v.position, 172800), playing: v.playing === true };
}

// ── What's playing, as the room sees it ──

let song: Song | null = null;
let songSince = 0;
/** Where the song was, and when. What is shown slides over to it, and jumps when it's far off. */
let base = 0, baseAt = 0, shown = 0, shownAt = 0;
let lines: TimedLine[] = [], phrases: Phrase[] = [], phrasesFor = '';

function position() {
  if (!song) return 0;
  const t = now(), step = song.playing ? t - shownAt : 0;
  const target = base + (song.playing ? t - baseAt : 0);
  shown += step;
  shown += (target - shown) * Math.min(1, (t - shownAt) * 2.5);
  shownAt = t;
  return song.duration ? clamp(shown, 0, song.duration) : Math.max(0, shown);
}

function play(next: Song | null) {
  const t = now(), before = position(), fresh = !next || !song || next.key !== song.key;
  if (fresh) songSince = t;
  if (next && (fresh || !next.playing || !song?.playing || Math.abs(next.position - before) > 0.9)) shown = next.position;
  song = next;
  base = next?.position ?? 0;
  baseAt = shownAt = t;
}

// ── Covers ──

const covers = new Map<string, AlbumVisual | null>();
/** The same album is the same sleeve, so the next song on it doesn't change the record. */
const albumOf = (s: Song) => `${(s.album || s.title).toLowerCase()}|${s.artist.split(/,|;| feat\.? | ft\.? /i)[0].trim().toLowerCase()}|${s.cover.length}${s.cover.slice(-60)}`;

function visual(s: Song): AlbumVisual | undefined {
  const key = albumOf(s), known = covers.get(key);
  if (known) return known;
  if (known === null || (!s.cover && now() - songSince < COVER_PATIENCE)) return undefined;
  const keep = (image: HTMLCanvasElement) => {
    covers.set(key, { key, image });
    if (covers.size > 6) covers.delete(covers.keys().next().value!);
    wake();
  };
  const draw = () => keep(drawCover(s.album || s.title, s.artist));
  if (!s.cover) { draw(); return covers.get(key)!; }
  covers.set(key, null);
  const img = new Image();
  img.onload = () => keep(squared(img, img.naturalWidth, img.naturalHeight));
  img.onerror = draw;
  img.src = s.cover;
  return undefined;
}

// ── The room ──

let room: Room | null = null, renderer: WebGLRenderer;
let shape: Shape = 'medium', words = true;

function wallText(s: Song, at: number) {
  const waiting = !s.playing && at < 0.05;
  if (!words || phrasesFor !== s.key || !phrases.length || waiting) return { id: `title|${s.key}`, title: s.title, artist: s.artist };
  const i = phraseIndexAt(phrases, at);
  return i < 0 ? null : { id: `${s.key}#${i}`, phrase: phrases[i] };
}

/** Moves everything on by `dt` seconds. `instant` skips to where it's all going. */
function step(dt: number, instant = false) {
  const r = room!, at = position();
  const f: RoomFrame = { hasTrack: !!song, isPlaying: !!song?.playing, position: at, sideProgress: song?.duration ? at / song.duration : 0, lyricTime: at };
  if (!song) { r.setAlbum(null, instant); r.showText(null); }
  else {
    const v = visual(song);
    if (v) r.setAlbum(v, instant);
    r.showText(wallText(song, at));
  }
  if (instant) r.settle(f);
  r.update(dt, f);
}

function draw() {
  const w = Math.max(2, Math.round(canvas.clientWidth * devicePixelRatio)), h = Math.max(2, Math.round(canvas.clientHeight * devicePixelRatio));
  if (canvas.width !== w || canvas.height !== h) renderer.setSize(w, h, false);
  room!.render(w, h);
}

let timer = 0, last = 0, asleep = true, first = true;

/** Something changed: draw until it has settled. */
function wake() {
  if (!room || !asleep || document.hidden) return;
  asleep = false;
  last = performance.now();
  frame();
}

function frame() {
  const t = performance.now(), dt = clamp((t - last) / 1000, 0, 0.1);
  last = t;
  if (document.hidden) { asleep = true; return; }
  // The first time, everything is where it belongs at once. Its cover may take a moment to be read.
  const coverPending = !!song && !visual(song);
  if (first && coverPending && now() - songSince < COVER_PATIENCE + 1) { timer = window.setTimeout(frame, 30); return; }
  if (first) for (let i = 0; i < 3; i++) { step(0, true); draw(); }
  step(dt);
  draw();
  if (first) { first = false; requestAnimationFrame(() => requestAnimationFrame(() => tell('drawn'))); }
  if (song?.playing || room!.busy || coverPending) {
    // Waiting for the screen only when a picture is due keeps fast screens from waking this up five times as often.
    timer = window.setTimeout(() => requestAnimationFrame(frame), Math.max(0, 1000 / CONFIG.fps - 6 - (performance.now() - t)));
  } else { asleep = true; tell('still'); }
}

/** As many lines of the song at once as the wall has room for. */
function group() { phrases = lines.some((l) => l.text) ? buildPhrases(lines, LAYOUTS[shape].lyrics?.together ?? 2) : []; }

function receive(data: unknown) {
  if (typeof data !== 'object' || data === null) return;
  const m = data as Record<string, unknown>;
  switch (m.type) {
    case 'song': play(m.song && typeof m.song === 'object' ? readSong(m.song as Record<string, unknown>) : null); start(); break;
    case 'lyrics': {
      const key = text(m.key, 1000), lrc = text(m.text, 200000);
      if (!song || key !== song.key) return;
      phrasesFor = key;
      lines = lrc ? parseLrc(lrc, song.duration) : [];
      group();
      break;
    }
    case 'look':
      if (isShape(m.shape) && m.shape !== shape) { shape = m.shape; group(); room?.setShape(shape); }
      words = m.words !== false;
      room?.setLamp(m.dim === true ? 0.42 : 1);
      break;
    default: return;
  }
  wake();
}

/** Built once the first song (or silence) is known, so the room never changes in front of anyone. */
function start() {
  if (room) return;
  try {
    renderer = new WebGLRenderer({ canvas, antialias: false, powerPreference: 'low-power' });
    renderer.setPixelRatio(1);
    room = new Room(renderer, shape);
  } catch { tell('broken'); }
  canvas.addEventListener('webglcontextlost', () => tell('broken'));
}

document.addEventListener('visibilitychange', () => { clearTimeout(timer); asleep = true; wake(); });
window.addEventListener('resize', () => { if (room && asleep) draw(); });
host?.addEventListener('message', (e) => receive(e.data));
void Promise.all(['400 60px Newsreader', '400 36px Inter', '600 62px Inter'].map((f) => document.fonts.load(f))).finally(() => tell('ready'));
