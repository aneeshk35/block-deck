// "castle" made ready for the live engine: natural autumn colours, flags left out (the shader flies them), camera framed for both screens.
// cams: span = everything, nosun = same picture with the sun switched off (so cloud shadows can remove exactly the sunlight)
SCENES.castlelive = function () {
  const S = SCENES.castle(), nosun = new URLSearchParams(location.search).get('cam') === 'nosun';
  const cl = v => Math.max(0, Math.min(255, v));
  const tint = (id, f) => { const a = HD[id]; for (let i = 0; i < a.length; i += 4) { const c = f(a[i], a[i + 1], a[i + 2]); a[i] = cl(c[0]); a[i + 1] = cl(c[1]); a[i + 2] = cl(c[2]); } };
  const copy = (name, src, f, m = src) => { const id = TEX.length; TEXID[name] = id; TEX.push(null); HD[id] = HD[TEXID[src]].slice(); HN[id] = HN[TEXID[src]]; tint(id, f); mat(name, name, { type: 1 }); MATS[M[name]].vary = 1; };
  const lum = (r, g, b) => r * .3 + g * .6 + b * .1;
  // leaf cover: many small broad leaves over a darker layer of the same (long thin ones read as worms once they are this close)
  const wrap = d => d - Math.round(d), hexs = s => s.split(' ').map(h => [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16)));
  const paint = (id, cols, n, len, seed, holes) => {
    const N = TS2, c = new Uint8Array(N * N * 4), q = new Uint8Array(N * N * 4), hh = new Float32Array(N * N), L = [];
    for (let i = 0; i < n; i++) L.push([h3(i, 1, seed), h3(i, 2, seed), h3(i, 3, seed) * 6.283, len * (.7 + .6 * h3(i, 4, seed)), h3(i, 5, seed)]);
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const u = (x + .5) / N, v = (y + .5) / N, i = y * N + x; let r = null, ht = 0;
      for (let k = 0; k < n; k++) { const l = L[k], dx = wrap(u - l[0]), dy = wrap(v - l[1]); if (dx * dx + dy * dy > l[3] * l[3]) continue; const cs = Math.cos(l[2]), sn = Math.sin(l[2]), a = (dx * cs + dy * sn) / l[3], b = Math.abs(-dx * sn + dy * cs) / l[3]; const w = .60 * Math.pow(Math.max(0, 1 - a * a), .8) * (1 + .22 * Math.cos(a * 11)); if (b > w) continue; const top = k / n, t = l[4] * (cols.length - 1), j = Math.min(cols.length - 2, t | 0), u1 = h3(k, 6, seed), f = (top < .55 ? .40 + .34 * top : .74 + .36 * u1) * (b < .045 ? .80 : 1) * (1 - .24 * b / w) * (.90 + .14 * a); r = [0, 1, 2].map(m => (cols[j][m] + (cols[j + 1][m] - cols[j][m]) * (t - j)) * f); ht = top * 1.3 + (1 - b / w) * .25; }
      if (!r) r = cols[0].map(m => m * .42);
      for (let m = 0; m < 3; m++) c[i * 4 + m] = cl(r[m]); c[i * 4 + 3] = holes && ht === 0 ? 0 : 255; hh[i] = ht;
    }
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const i = y * N + x, g = (a, b) => hh[((y + b + N) % N) * N + (x + a + N) % N], dx = g(1, 0) - g(-1, 0), dy = g(0, 1) - g(0, -1), l = Math.hypot(dx, dy, 1); q.set([127.5 - dx / l * 127.5, 127.5 - dy / l * 127.5, 127.5 + 127.5 / l, 255], i * 4); }
    HD[id] = c; HN[id] = q;
  };
  paint(TEXID.goldLeaf, hexs('b8681c d98c22 eba632 f3c04e f0b03c'), 150, .128, 411, true);
  paint(TEXID.crimsonLeaf, hexs('7c1216 a01c1e bd2c26 d2482e'), 150, .122, 417, true);
  const fresh = (name, cols, n, len, seed, o) => { TEXID[name] = TEX.length; TEX.push(null); paint(TEXID[name], hexs(cols), n, len, seed, true); mat(name, name, o); };
  fresh('litterA', 'b5541c d98a24 e8b03c a83a1a', 34, .085, 431, { shape: S_THIN });   // fallen leaves lying on the grass
  fresh('litterB', '8c1c18 b33a22 cf6a26 dc9a34', 20, .085, 437, { shape: S_THIN });
  copy('amber', 'goldLeaf', (r, g, b) => [r * .99, g * .74, b * .55 + 8]);          // burnt orange
  copy('honey', 'goldLeaf', (r, g, b) => [r * .98, g * 1.20, b * .80 + 14]);         // yellow going green
  copy('russet', 'crimsonLeaf', (r, g, b) => [r * .84, g * .9 + r * .20, b * .8 + r * .05]); // rust red
  tint(TEXID.crimsonLeaf, (r, g, b) => [r * .84, g * .95 + r * .06, b * .95 + r * .05]);
  tint(TEXID.goldLeaf, (r, g, b) => [r * 1.0, g * 1.06, b * .8 + 10]);
  tint(TEXID.oakLeaf, (r, g, b) => { const l = lum(r, g, b); return [r * .9 + l * .34, g * .86, b * .72]; }); // olive
  const olive = (r, g, b) => { const l = lum(r, g, b); return g > r ? [r * .90 + l * .30, g * .74 + l * .27, b * .60 + l * .16] : [r, g, b]; };
  for (const n of ['grassTop', 'grassSide', 'tallgrass', 'moss']) tint(TEXID[n], olive);
  MATS[M.crimson].type = 1;
  const q = (x, z, s) => fbm(x * .055, z * .055, s);
  for (let z = 0; z < D; z++) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const m = get(x, y, z); if (!m) continue;
    if (m === M.wool) set(x, y, z, 0);
    else if (m === M.dirt && y > 46 && z < 90) set(x, y, z, M.stone);
    else if (m === M.goldLeaf) { const n = q(x, z, 300) + (h3(x, y * 7 + z, 5) - .5) * .16; if (n > .60) set(x, y, z, M.amber); else if (n < .43) set(x, y, z, M.honey); }
    else if (m === M.crimson) { const n = q(x, z, 320) + (h3(x, y * 7 + z, 6) - .5) * .16; if (n > .46) set(x, y, z, M.russet); }
  }
  // a hedge of trees along the left edge of the world, so no gap shows under the canopies
  for (let z = 90; z < 236; z++) for (let x = 0; x < 5; x++) { let y = H - 1; while (y > 0 && ![M.grass, M.stone, M.dirt, M.sand].includes(get(x, y, z))) y--; const h = 8 + 9 * fbm(z * .09, x * .1, 340) + 2 * h3(x, z, 8), k = fbm(z * .05, 3, 350); for (let i = 1; i < h; i++) if (!get(x, y + i, z)) set(x, y + i, z, k > .53 ? M.amber : k > .45 ? M.goldLeaf : k > .38 ? M.oakLeaf : M.russet); }
  // distant and steep ground: green right down the sides, so the terraces do not turn into brown and green stripes
  mat('turf', 'moss', { top: 'grassTop', bot: 'dirt' }); MATS[M.turf].vary = 1;
  const open = (x, y, z) => !get(x + 1, y, z) || !get(x - 1, y, z) || !get(x, y, z + 1) || !get(x, y + 1, z);
  for (let z = 0; z < 146; z++) for (let x = 1; x < W - 1; x++) for (let y = 16; y < H - 1; y++) { const m = get(x, y, z); if ((m === M.grass || m === M.dirt) && open(x, y, z)) set(x, y, z, M.turf); }
  // fallen leaves under and around the trees
  const LV = new Set([M.goldLeaf, M.amber, M.honey, M.crimson, M.russet]);
  for (let z = 100; z < 238; z++) for (let x = 2; x < W - 2; x++) { let y = H - 1, over = 0; while (y > 0) { const m = get(x, y, z); if (LV.has(m)) over = m === M.crimson || m === M.russet ? 2 : 1; else if (m && m !== M.oakLog) break; y--; }
    if (![M.grass, M.turf].includes(get(x, y, z)) || get(x, y + 1, z)) continue; const near = over ? .62 : .05 + .30 * Math.max(0, q(x, z, 360) - .45) * 4; if (h3(x, z, 77) < near) set(x, y + 1, z, over === 2 || (!over && h3(x, z, 78) > .6) ? M.litterB : M.litterA); }
  const topOf = (x, z) => { let y = H - 1; while (y > 0 && !get(x, y, z)) y--; return y + 1; };
  if (typeof say === 'function') for (const [x, z] of [[120, 152], [135, 174], [79, 139], [189, 166]]) say(`chimney ${x + 1},${topOf(x, z)},${z + 1}`);
  const P = [126.37, 38.6, 238.41], cam = (yaw, cx, cy) => ({ p: P, t: [P[0] + 100 * Math.sin(yaw / 57.2958), P[1] + 2.85, P[2] - 100 * Math.cos(yaw / 57.2958)], f: 46, foc: 110, ap: .008, cx, cy });
  S.cams = { span: cam(-7, 1980, 1120), nosun: cam(-7, 1980, 1120), a: cam(-2, 1980, 1120), b: cam(-10, 1850, 1120) };
  S.sun = { d: [-.74, .46, .30], c: nosun ? [0, 0, 0] : [6.3, 4.5, 2.85], r: .04 };
  return S;
};
