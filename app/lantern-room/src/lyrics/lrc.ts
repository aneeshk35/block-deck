import type { TimedLine, TimedWord } from '../shared/types';

const STAMP = /\[(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?\]/g;
const WORD_STAMP = /<(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?>/g;

const seconds = (m: string, s: string, f?: string) => Number(m) * 60 + Number(s) + (f ? Number(`0.${f}`) : 0);

interface Raw { start: number; text: string; words?: TimedWord[]; closed?: number }

/** Parses standard and word-level ("enhanced") LRC. Blank lines become gaps. */
export function parseLrc(source: string, trackDuration = 0): TimedLine[] {
  const raws: Raw[] = [];
  let offset = 0;
  for (const row of source.replace(/^\uFEFF/, '').split(/\r?\n/)) {
    const tag = /^\s*\[offset:\s*([+-]?\d+)\s*\]/i.exec(row);
    if (tag) { offset = Number(tag[1]) / 1000; continue; }
    const stamps = [...row.matchAll(STAMP)];
    if (!stamps.length) continue;
    const body = row.replace(STAMP, '').trim();
    const starts = stamps.map((m) => seconds(m[1], m[2], m[3]));
    const { text, words, closed } = parseWords(body);
    for (const start of starts) {
      const shift = start - starts[0];
      raws.push({
        start: start - offset,
        text,
        words: words?.map((w) => ({ text: w.text, start: w.start + shift - offset, end: w.end + shift - offset })),
        closed: closed === undefined ? undefined : closed + shift - offset,
      });
    }
  }
  return finish(raws, trackDuration);
}

function parseWords(body: string): { text: string; words?: TimedWord[]; closed?: number } {
  const marks = [...body.matchAll(WORD_STAMP)];
  if (!marks.length) return { text: body };
  const words: TimedWord[] = [];
  let closed: number | undefined;
  marks.forEach((m, i) => {
    const start = seconds(m[1], m[2], m[3]);
    const next = marks[i + 1];
    const text = body.slice(m.index + m[0].length, next ? next.index : undefined).trim();
    if (!text) { closed = start; return; }
    const end = next ? seconds(next[1], next[2], next[3]) : NaN;
    // One stamp may cover several words; share its time between them.
    words.push(...shareTime(text, start, end));
  });
  return { text: words.map((w) => w.text).join(' '), words, closed };
}

/** Splits a line's time across its words in proportion to their length. */
export function shareTime(text: string, start: number, end: number): TimedWord[] {
  const parts = text.split(/\s+/).filter(Boolean);
  const weight = (w: string) => w.length + 1;
  const total = parts.reduce((sum, w) => sum + weight(w), 0);
  let at = start;
  return parts.map((w) => {
    const from = at;
    at += ((end - start) * weight(w)) / total;
    return { text: w, start: from, end: at };
  });
}

function finish(raws: Raw[], trackDuration: number): TimedLine[] {
  raws.sort((a, b) => a.start - b.start);
  return raws.map((raw, i) => {
    if (!raw.text) return { text: '', start: raw.start, end: raw.start, words: [] };
    const next = raws[i + 1]?.start ?? Math.max(trackDuration, raw.start + 1);
    // A line followed by a long break is not sung for the whole break.
    const natural = Math.max(2, raw.text.length * 0.14 + 1);
    const gap = next - raw.start;
    const end = raw.closed ?? raw.start + (gap > natural * 1.6 ? natural : Math.max(0.2, gap));
    let words = raw.words;
    if (words) {
      words = words.map((w) => (Number.isNaN(w.end) ? { ...w, end: Math.max(w.start + 0.15, end) } : w));
    } else words = shareTime(raw.text, raw.start, end);
    return { text: raw.text, start: raw.start, end: Math.max(end, words.at(-1)!.end), words };
  });
}

export interface Phrase { start: number; end: number; showAt: number; hideAt: number; lines: TimedLine[] }

/** Groups lines into phrases of up to `max` lines and decides when each is on the wall. */
export function buildPhrases(lines: TimedLine[], max = 3): Phrase[] {
  const runs: TimedLine[][] = [];
  let run: TimedLine[] = [];
  const flush = () => { if (run.length) runs.push(run); run = []; };
  for (const line of lines) {
    if (!line.text) { flush(); continue; }
    const prev = run.at(-1);
    if (prev && line.start - prev.end > 3) flush();
    run.push(line);
  }
  flush();

  const phrases: Phrase[] = [];
  for (const r of runs) {
    // Split evenly, so four lines read as 2 + 2 instead of 3 + 1.
    const count = Math.ceil(r.length / max);
    for (let i = 0, from = 0; i < count; i++) {
      const size = Math.ceil((r.length - from) / (count - i));
      const group = r.slice(from, from + size);
      from += size;
      phrases.push({ start: group[0].start, end: group.at(-1)!.end, showAt: 0, hideAt: 0, lines: group });
    }
  }
  phrases.forEach((p, i) => {
    const before = phrases[i - 1]?.end ?? -Infinity;
    p.showAt = Math.min(p.start, Math.max(before, p.start - 0.8));
  });
  phrases.forEach((p, i) => {
    const next = phrases[i + 1]?.showAt ?? Infinity;
    p.hideAt = next - p.end > 2.5 ? p.end + 0.9 : next;
  });
  return phrases;
}

export function phraseIndexAt(phrases: Phrase[], t: number): number {
  let lo = 0, hi = phrases.length - 1, found = -1;
  while (lo <= hi) {
    const mid = (lo + hi) >> 1;
    if (phrases[mid].showAt <= t) { found = mid; lo = mid + 1; } else hi = mid - 1;
  }
  return found >= 0 && t < phrases[found].hideAt ? found : -1;
}
