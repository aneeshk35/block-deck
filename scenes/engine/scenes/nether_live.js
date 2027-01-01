// Nether fortress over a lava sea, composed for the two-screen canvas. Written for live layers:
// no baked fog (the look adds moving fog from depth) and lava marked in the leaf channel (t3.a).
// bash tools/gpu.sh python engine/render.py nether_live span 3000 1920 400 nether layers
SCENES.nether_live = function () {
  const ll = 18, CX = 142.37, CY = 37.6, CZ = 231.41;
  MATS[M.lava].type = 1;                       // -> t3.a = lava coverage
  mat('ironPost', 'basalt', { shape: S_POST });
  const canvas = (x, y, z) => [1700 + 1272 * (x - CX) / (CZ - z), 960 - 1272 * (y - CY) / (CZ - z)];
  // islands: x, z, rx, rz, height above the lava
  const isl = [[208, 131, 27, 24, 9], [16, 158, 25, 34, 15], [198, 174, 9, 7, 3], [77, 131, 13, 12, 5], [250, 150, 20, 40, 14], [120, 52, 50, 16, 10], [40, 60, 44, 24, 16], [226, 56, 44, 26, 20], [104, 158, 5, 4, 2]];
  const ht = (x, z) => { let h = ll - 6; for (const [a, b, rx, rz, k] of isl) { const d = 1 - Math.hypot((x - a) / rx, (z - b) / rz) + (fbm(x * .09, z * .09, 3) - .5) * .7; h = Math.max(h, ll - 6 + sstep(-.12, .12, d) * 7 + Math.max(0, Math.min(d, .6)) / .6 * k); } h += sstep(34, 6, z) * 44 * ridge(x * .021 + 3, z * .02, 41); return h | 0; };
  // the roof rises over the towers so their spires stand against the glow, and hangs low between them
  const MOUTH = [[17, 121, 12, 84], [93, 106, 13, 86], [172, 58, 5, 78], [66, 62, 4, 80], [136, 36, 4, 82]];
  const roof = (x, z) => { for (const [a, b, w, y] of MOUTH) { const u = Math.max(a - x, x - a - w + 1), v = z - b; if (u < 4 && v > -6 && v < 5) return y + (u > 0 ? -1 - Math.round(h3(x, z, 3) * 2) : 0) | 0; if (u < 10 && v >= 5 && v < 60) return 101 - fbm(x * .11, z * .11, 77) * 12 | 0; } const clear = Math.max(Math.exp(-(((x - 76) / 26) ** 2)), Math.exp(-(((x - 208) / 40) ** 2))) * sstep(70, 100, z); let r = 106 - Math.pow(fbm(x * .05 + 9, z * .05, 21), 2.4) * 60 * (1 - clear) - sstep(70, 135, Math.abs(x - 135)) * 10 * (1 - clear); const c = fbm(x * .16, z * .16, 77); if (c > .60) r -= (c - .60) * 130 * (1 - clear * .6); return r | 0; };
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) {
    const h = clamp(ht(x, z), 3, H - 4), r = roof(x, z), crim = fbm(x * .05, z * .05, 60) > .43, dk = fbm(x * .06, z * .06, 88);
    for (let y = 0; y <= h; y++) set(x, y, z, y === h && h > ll ? (crim ? M.nylium : h3(x >> 1, z >> 1, 5) > .93 ? M.magma : M.netherrack) : fbm(x * .09 + y * .05, z * .09 + y * .11, 91) > .5 ? M.basalt : M.netherrack);
    for (let y = h + 1; y <= ll; y++) set(x, y, z, M.lava);
    if (z > 26 && z < 206) for (let y = Math.max(r, h + 1); y < H; y++) set(x, y, z, dk + (h3(x, y, z) - .5) * .06 > .455 ? M.deep : M.netherrack);
  }
  const top = (x, z, y = 70) => { while (y > 0 && !get(x, y, z)) y--; return y; };
  // glowing crystal clusters in the roof, kept away from the clock
  let ng = 0; for (let i = 0; i < 400 && ng < 15; i++) { const x = 6 + rnd() * 244 | 0, z = 44 + rnd() * 140 | 0, r = roof(x, z), [px, py] = canvas(x, r, z); if (r < 62 || px < -50 || px > 3050 || py < -40 || (px > 1380 && px < 2700 && py > 430)) continue; blob(x, r - 1, z, 1 + rnd() * 2 | 0, 1 + rnd() * 2 | 0, 1 + rnd() * 2 | 0, M.glow); ng++; }
  // basalt columns standing in the lava
  const col = (x, z, R, hh) => { const n = Math.ceil(R); for (let a = -n; a <= n; a++) for (let b = -n; b <= n; b++) if (Math.hypot(a, b) < R) fill(x + a, 4, z + b, x + a, hh - Math.hypot(a, b) * 3.2 + h3(x + a, z + b, 9) * 5 | 0, z + b, M.basalt); };
  for (const c of [[34, 178, 3.4, 37], [29, 172, 2.6, 46], [41, 171, 2.2, 28], [110, 160, 2.6, 27], [106, 155, 3.2, 34], [190, 176, 2.4, 27], [206, 171, 2.2, 25], [128, 96, 4.4, 40], [122, 90, 3.4, 52], [168, 104, 3.4, 33], [174, 98, 3, 42], [52, 104, 4, 44], [186, 78, 4, 46], [90, 74, 4, 38], [234, 160, 3.4, 44], [240, 154, 3, 52], [160, 60, 4, 36]]) col(...c);
  // lava pouring from the roof
  const fall = (x, z, w, d = 1) => { for (let a = 0; a < w; a++) for (let b = 0; b < d; b++) for (let y = ll; y < H; y++) set(x + a, y, z + b + (h3(a, x, 7) > .6 ? 1 : 0), M.lava); };
  fall(17, 121, 12, 2); fall(93, 106, 13, 2); fall(172, 58, 5, 1); fall(66, 62, 4, 1); fall(136, 36, 4, 1);
  // ---- fortress
  const N = M.netherBrick, fy = 44, bz = 129;
  const bridge = (bz, x0, x1, fy, per, lamps) => { for (let x = x0; x <= x1; x++) { for (let y = fy + 2; y < fy + 9; y++) fill(x, y, bz, x, y, bz + 7, 0); fill(x, fy, bz, x, fy + 1, bz + 7, N); if (x & 1) for (const z of [bz - 1, bz + 8]) set(x, fy, z, N); for (const z of [bz, bz + 7]) { set(x, fy + 2, z, N); set(x, fy + 3, z, x % 5 === 0 ? N : M.nbFence); } const k = (x + 4) % per, half = (per - 6) / 2, a = (k - 5.5 - half) / half; if (k < 6) { fill(x, 2, bz + 1, x, fy, bz + 6, N); if (k > 0 && k < 5) { fill(x, 2, bz, x, fy - 5, bz + 7, N); fill(x, 2, bz - 1, x, fy - 14, bz + 8, N); } } else fill(x, fy - 15 + Math.round(13 * Math.sqrt(Math.max(0, 1 - a * a))), bz + 1, x, fy, bz + 6, N); if (lamps && x % 15 === 9) for (const z of [bz, bz + 7]) { set(x, fy + 4, z, M.nbFence); set(x, fy + 5, z, M.lantern); } } };
  const crown = (x0, z0, x1, z1, y) => { fill(x0 - 1, y, z0 - 1, x1 + 1, y + 1, z1 + 1, N); fill(x0, y + 2, z0, x1, y + 3, z1, 0); for (let x = x0 - 1; x <= x1 + 1; x++) for (const z of [z0 - 1, z1 + 1]) { set(x, y + 2, z, N); if ((x - x0 + 1) % 3 < 2) set(x, y + 3, z, N); if ((x - x0) % 2 === 0) set(x, y - 1, z, N); } for (let z = z0 - 1; z <= z1 + 1; z++) for (const x of [x0 - 1, x1 + 1]) { set(x, y + 2, z, N); if ((z - z0 + 1) % 3 < 2) set(x, y + 3, z, N); if ((z - z0) % 2 === 0) set(x, y - 1, z, N); } };
  const slit = (x, y, z, h) => fill(x, y, z, x, y + h - 1, z, M.window);
  const tower = (x, z, w, h, y0, spire, st = 7, dens = 1) => { const x1 = x + w - 1, z1 = z + w - 1; fill(x, 2, z, x1, h, z1, N); fill(x - 1, 2, z - 1, x1 + 1, y0 - 4, z1 + 1, N); for (const [a, b] of [[x - 1, z - 1], [x1 + 1, z - 1], [x - 1, z1 + 1], [x1 + 1, z1 + 1]]) fill(a, 2, b, a, h, b, N); crown(x, z, x1, z1, h); for (let y = y0; y < h - 5; y += st) { fill(x - 1, y + 5, z - 1, x1 + 1, y + 5, z1 + 1, N); for (let i = 2; i < w - 2; i += 3) { if (h3(i, y, x) < dens) slit(x + i, y, z1, 3); if (h3(i, y, x + 9) < dens) slit(x, y, z + i, 3); if (h3(i, y, x + 5) < dens) slit(x1, y, z + i, 3); } } if (spire) { for (let k = 0; k < spire; k++) { const q = Math.floor((w / 2 + .5) * (1 - k / spire)); const cx = x + (w >> 1), cz = z + (w >> 1); fill(cx - q, h + 2 + k, cz - q, cx + q - (w & 1 ? 0 : 1), h + 2 + k, cz + q - (w & 1 ? 0 : 1), M.basalt); } } };
  bridge(bz, 0, 196, fy, 32, true);
  // the keep: wide body, four turrets, a tall tower behind
  fill(194, 2, 118, 222, 58, 143, N); fill(192, 2, 116, 224, 28, 145, N); crown(194, 118, 222, 143, 58);
  for (let x = 199; x < 219; x += 5) { fill(x - 2, 2, 144, x - 2, 55, 144, N); }
  fill(214 + 2, 2, 144, 216, 55, 144, N);
  for (const y of [33, 48]) for (let x = 199; x < 218; x += 5) { slit(x, y, 143, 5); slit(x + 1, y, 143, 5); }
  for (let z = 122; z < 142; z += 5) for (const y of [48]) { slit(194, y, z, 5); slit(194, y, z + 1, 5); }
  fill(194, 42, 143, 222, 43, 144, N); for (const x of [200, 208, 216]) set(x, 44, 144, M.lantern);
  tower(190, 139, 7, 62, 33, 8); tower(219, 139, 7, 64, 33, 8); tower(190, 116, 7, 64, 33, 8, 7, .6); tower(219, 116, 7, 62, 33, 8, 7, .6);
  tower(203, 120, 11, 76, 62, 13, 7);
  // a spout in the keep wall: lava runs down into a channel
  fill(200, 19, 146, 207, 40, 166, 0); fill(200, 4, 146, 207, 18, 166, M.lava); fill(202, 40, 144, 205, 44, 147, N); fill(203, 18, 148, 204, 42, 148, M.lava);
  // gate where the bridge meets the keep
  fill(192, 46, 131, 194, 52, 134, M.window); fill(190, 53, 130, 193, 54, 135, N);
  // gate tower on the portrait screen, and a small one near the great lava fall
  tower(68, 124, 15, 70, 30, 14, 8, .42); fill(66, 46, 131, 85, 51, 134, 0); fill(67, 2, 123, 83, 26, 139, N);
  tower(121, 127, 9, 53, 30, 9, 8, .7); fill(119, 46, 131, 131, 50, 134, 0);
  // a second, distant fortress
  bridge(52, 84, 200, 40, 24, true); tower(100, 48, 13, 66, 32, 12, 8, .5); tower(140, 49, 10, 58, 32, 10, 8, .5); tower(84, 50, 8, 54, 32, 8, 8, .5);
  // hanging lanterns on chains
  for (const [x, z, y] of [[70, 158, 62], [88, 168, 58], [176, 150, 66], [232, 132, 66], [120, 144, 71]]) { let q = y + 1; while (q < H && !get(x, q, z)) set(x, q++, z, M.ironPost); set(x, y, z, M.lantern); }
  // crimson growth
  const fungus = (x, y, z, h) => { for (let i = 0; i < h; i++) set(x, y + i, z, M.stem); const r = h > 9 ? 4 : 3; for (let k = 0; k < 4; k++) { const q = r - Math.max(0, k - 1); for (let a = -q; a <= q; a++) for (let b = -q; b <= q; b++) { if (Math.abs(a) === q && Math.abs(b) === q) continue; if (!get(x + a, y + h - 1 + k, z + b)) set(x + a, y + h - 1 + k, z + b, rnd() < .045 ? M.glow : M.crimson); } } for (let i = 0; i < 9; i++) { const a = rnd() < .5 ? -r : r, b = (rnd() * 2 - 1) * (r - 1) | 0, n = 1 + rnd() * 3; for (let k = 1; k < n; k++) rnd() < .5 ? set(x + a, y + h - 1 - k, z + b, M.crimson) : set(x + b, y + h - 1 - k, z + a, M.crimson); } };
  for (let i = 0; i < 900; i++) { const x = 4 + rnd() * 246 | 0, z = 26 + rnd() * 158 | 0, y = top(x, z, 60); if (get(x, y, z) !== M.nylium || y > 52 || (z > 164 && x > 100) || (z > 140 && x > 178 && x < 228)) continue; let ok = true; for (let a = -4; a <= 4 && ok; a++) for (let b = -4; b <= 4; b++) if (get(x + a, y + 5, z + b)) { ok = false; break; } if (ok) fungus(x, y + 1, z, 6 + rnd() * 8 | 0); }
  return { cams: { span: { p: [CX, CY, CZ], t: [CX, CY, 110], f: 46, foc: 88, ap: .006 } }, sun: { d: [.1, 1, .1], c: [0, 0, 0], r: .02 }, sky: 3, fog: [0, 0, 0, 0], exp: 1.35, lamp: [1.5, .85, .38] };
};
