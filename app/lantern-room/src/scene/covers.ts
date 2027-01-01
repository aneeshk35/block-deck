/** A drawn cover for a song whose player sends no picture. */
import { hashString, seeded } from '../shared/ease';

const S = 1024;
type G = CanvasRenderingContext2D;

export function drawCover(title: string, artist: string): HTMLCanvasElement {
  const c = document.createElement('canvas');
  c.width = c.height = S;
  const g = c.getContext('2d')!;
  const r = seeded(hashString(`${title}|${artist}`));
  auto(g, r, title, artist);
  grain(g, r);
  return squared(c, S, S);
}

/** Square and small: a sleeve is never more than a few hundred pixels wide here. */
export function squared(image: CanvasImageSource, width: number, height: number): HTMLCanvasElement {
  const s = Math.min(width, height), size = Math.min(512, Math.max(128, s));
  const c = document.createElement('canvas');
  c.width = c.height = size;
  const g = c.getContext('2d')!;
  g.imageSmoothingQuality = 'high';
  g.drawImage(image, (width - s) / 2, (height - s) / 2, s, s, 0, 0, size, size);
  return c;
}

function grain(g: G, r: () => number) {
  for (let i = 0; i < 9000; i++) {
    g.fillStyle = r() < 0.5 ? 'rgba(255,240,220,.035)' : 'rgba(0,0,0,.05)';
    g.fillRect(r() * S, r() * S, 1 + r() * 3, 1 + r() * 3);
  }
  // Worn edges, as if it had been shelved for years.
  g.strokeStyle = 'rgba(255,235,210,.10)';
  g.lineWidth = 5;
  g.strokeRect(2, 2, S - 4, S - 4);
}

function auto(g: G, r: () => number, title: string, artist: string) {
  const palettes = [['#2b1510', '#a4502c', '#e5b27a', '#f0d9b8'], ['#1b2420', '#4f6b58', '#c9b888', '#eee2c4'], ['#241a2a', '#6d4a68', '#d08f78', '#f0d5bc'], ['#14222e', '#4a7385', '#d3a868', '#eadfc8'], ['#2d2210', '#8b6a26', '#d9a441', '#f3e3bf']];
  const p = palettes[Math.floor(r() * palettes.length)];
  g.fillStyle = p[0]; g.fillRect(0, 0, S, S);
  const kind = Math.floor(r() * 3);
  if (kind === 0) for (let i = 9; i > 0; i--) { g.fillStyle = p[1 + (i % 3)]; g.beginPath(); g.arc(S * 0.5, S * 0.86, i * 74, Math.PI, 0); g.fill(); }
  else if (kind === 1) for (let y = 0; y < 5; y++) for (let x = 0; x < 5; x++) { g.fillStyle = p[Math.floor(r() * 4)]; const q = Math.floor(r() * 4) * Math.PI / 2, s = S / 5; g.save(); g.translate(x * s + s / 2, y * s + s / 2); g.rotate(q); g.beginPath(); g.moveTo(-s / 2, -s / 2); g.arc(-s / 2, -s / 2, s, 0, Math.PI / 2); g.fill(); g.restore(); }
  else for (let i = 0; i < 16; i++) { g.strokeStyle = p[1 + Math.floor(r() * 3)]; g.lineWidth = 16; g.beginPath(); for (let x = 0; x <= S; x += 16) { const y = 170 + i * 46 + Math.sin(x / 130 + i * 0.35) * 44 * Math.sin((x / S) * Math.PI); if (x) g.lineTo(x, y); else g.moveTo(x, y); } g.stroke(); }
  g.fillStyle = p[0]; g.fillRect(0, S - 176, S, 176);
  g.fillStyle = p[3]; g.textBaseline = 'alphabetic';
  const fit = (text: string, size: number, weight: number, y: number) => {
    g.font = `${weight} ${size}px Inter`;
    const w = g.measureText(text).width;
    if (w > S - 110) g.font = `${weight} ${Math.max(22, (size * (S - 110)) / w)}px Inter`;
    g.fillText(text, 55, y, S - 110);
  };
  fit(title || 'Untitled', 62, 600, S - 92);
  g.globalAlpha = 0.75; fit(artist, 36, 400, S - 40); g.globalAlpha = 1;
}
