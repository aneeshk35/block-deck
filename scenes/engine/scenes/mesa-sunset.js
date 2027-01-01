// Banded canyon country at sunset: a stone arch, a river bending through it, one great butte.
SCENES['mesa-sunset'] = function () {
  SEED = 11; const wl = 30;
  HDK.add('dryBush', (u, v) => { for (let i = 0; i < 16; i++) { const a = (i / 15 - .5) * 2.3, H = .55 + .4 * h3(i, 1, 801), x = u - .5, y = 1 - v, l = y * Math.cos(a) + x * Math.sin(a), w = Math.abs(x * Math.cos(a) - y * Math.sin(a) + .03 * Math.sin(l * 14 + i)); if (l > 0 && l < H) { if (w < .012 || (l > .35 && Math.abs((l * 9 + i * .37) % 1 - .5) < .2 && w < .045)) { const k = .7 + .5 * l; return [172 * k, 138 * k, 74 * k, 255, 1]; } } } return [150, 120, 60, 0, 0]; }); mat('dryBush', 'dryBush', { type: 1, shape: 1 });
  const { fb, sc } = HDK, strat = (n, c, k = 1) => { HDK.add(n, (u, v) => { const l = k < 1 ? fb(u, v, 3, 445, 4) : fb(u, v, 2, 445, 4, 14), g = fb(u, v, 7, 447, 4), e = k < 1 ? 1 : Math.min(u, 1 - u, v, 1 - v) < .018 ? .9 : 1; return [...sc(hex(c), (.76 + l * .3 * k + g * .16) * e), 255, l * .9 + g * .3]; }); mat(n, n); };
  strat('b_red', '94503c'); strat('b_orange', 'b9774f'); strat('b_gold', 'c99a62'); strat('b_white', 'd8c4ac'); strat('b_brown', '66402f'); strat('b_pink', 'a8665a'); strat('b_sand', 'bd8a62', .3); strat('b_beach', 'd3b48c', .4);
  const river = z => z > 130 ? 131 + 15 * Math.sin((238 - z) * .0581 - .5) : 131 + 15 * Math.sin(108 * .0581 - .5) - 30 * Math.sin((130 - z) * .03), hw = z => 11 + sstep(190, 225, z) * 8 + 2.5 * Math.sin(z * .06) + sstep(150, 60, z) * 3;
  const BAND = [], seq = ['b_red', 'b_orange', 'b_orange', 'b_gold', 'b_orange', 'b_white', 'b_red', 'b_red', 'b_orange', 'b_brown', 'b_orange', 'b_gold', 'b_white', 'b_orange', 'b_red', 'b_pink', 'b_orange', 'b_brown', 'b_red', 'b_orange', 'b_white', 'b_gold'];
  for (let i = 0, k = 0; i < 160; k++) { const n = 1 + (h3(k, 3, 21) * 3.2 | 0); for (let q = 0; q < n; q++) BAND[i++] = M[seq[k % seq.length]]; }
  const rock = (x, y, z) => BAND[clamp(y + (fbm(x * .016, z * .016, 5) - .5) * 9 + (h3(x, z, 8) > .9 ? 1 : 0) | 0, 0, 159)];
  // mesas: [x, z, rx, rz, top, step]
  const MES = [[166, 120, 23, 20, 97, .60], [141, 112, 8, 8, 72, .8], [193, 108, 10, 10, 66, .7],
    [2, 196, 20, 26, 84, .62], [22, 88, 20, 16, 66, .6], [232, 182, 34, 48, 80, .55], [246, 112, 26, 34, 92, .62],
    [74, 62, 20, 15, 76, .6], [104, 34, 9, 9, 70, .75], [36, 40, 24, 18, 84, .6], [126, 14, 24, 10, 68, .6], [186, 40, 26, 17, 82, .6], [228, 44, 20, 20, 74, .6], [84, 12, 14, 8, 80, .6], [6, 66, 16, 20, 72, .6], [160, 8, 10, 7, 76, .6]];
  const hgt = (x, z) => {
    const tz = clamp((x - 50) / 80, 0, 1.2), rd = Math.min(Math.abs(x - river(z)) - hw(z), x < 146 ? Math.abs(z - (176 + 34 * tz * tz)) - 9 : 99) + (fbm(x * .07, z * .07, 3) - .5) * 9; let h = wl - 5 + sstep(-8, 5, rd) * 7 + sstep(6, 50, rd) * 5 * fbm(x * .03, z * .03, 9);
    const f = (fbm(x * .055, z * .055, 31) - .5) * 15 + (ridge(x * .13, z * .13, 37) - .5) * 6;
    for (const [cx, cz, rx, rz, t, s] of MES) { const q = Math.hypot((x - cx) / rx, (z - cz) / rz); if (q > 2.4) continue; const d = (1 - q) * Math.min(rx, rz) + f, b = wl + 3, T = t - b; let m = b + T * (.30 * Math.pow(sstep(-15, 1, d), 1.5)); if (d > 0) m = b + T * lerp(.30, s, sstep(0, 2.5, d)); if (d > 5) m = b + T * lerp(s, s + .05, sstep(5, 6, d)); if (d > 7) m = b + T * lerp(s + .05, .98, sstep(7, 9, d)) + fbm(x * .1, z * .1, 4) * 3; h = Math.max(h, Math.min(m, lerp(wl + 1, 200, sstep(0, 9, rd)))); }
    return h;
  };
  const HT = new Float32Array(W * D); for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) HT[x + z * W] = clamp(hgt(x, z), 4, H - 4) | 0;
  const hh = (x, z) => HT[clamp(x, 0, W - 1) + clamp(z, 0, D - 1) * W];
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = hh(x, z), st = Math.max(Math.abs(hh(x + 1, z) - h), Math.abs(hh(x, z + 1) - h), Math.abs(hh(x - 1, z) - h), Math.abs(hh(x, z - 1) - h));
    for (let y = 0; y <= h; y++) set(x, y, z, h < wl ? M.b_beach : h <= wl + 1 ? M.b_beach : y < wl + 2 ? M.b_sand : rock(x, y, z)); if (h >= wl && h < wl + 9 && st < 3) { set(x, h, z, h <= wl + 1 ? M.b_beach : M.b_sand); } for (let y = h + 1; y <= wl; y++) set(x, y, z, y === wl ? M.water : M.waterFull); }
  const top = (x, z, y = H - 1) => { while (y > 0 && !get(x, y, z)) y--; return y; };
  // the arch
  for (let z = 160; z < 197; z++) for (let x = 42; x < 118; x++) for (let y = 20; y < 92; y++) { const n = (fbm(x * .09 + z * .05, y * .07, 51) - .5), X = x - 80 + n * 7, Y = y - 29, out = (X / 27) ** 2 + (Y / 46) ** 2 + n * .5, hol = ((X + 1) / 16.5) ** 2 + ((Y + n * 7) / 32) ** 2, th = 6.5 + n * 7 + Math.max(0, 14 - Y) * .22 - sstep(20, 46, Y) * 1.5; if (out < 1 && hol > 1 && Math.abs(z - 178 - X * .12) < th) set(x, y, z, rock(x, y, z)); }
  // homes built into the foot of the butte, with lights on
  { const front = (x, y) => { let z = 175; while (z > 90 && !get(x, y, z)) z--; return z; };
    const home = (x, y, w, h, out, win, lad) => { let zf = 0; for (let i = 0; i < w; i++) zf = Math.max(zf, front(x + i, y + 1)); const z1 = zf + out; for (let i = 0; i < w; i++) for (let z = 100; z <= z1; z++) { for (let q = y; q <= y + h; q++) if (z > zf - 7) set(x + i, q, z, M.c_tan); set(x + i, y + h + 1, z, (i === 0 || i === w - 1 || z === z1) && z > zf - 1 ? M.c_tan : get(x + i, y + h + 1, z)); if (z > zf - 7) for (let q = y - 1; q > y - 9 && !get(x + i, q, z); q--) set(x + i, q, z, rock(x + i, q, z)); } for (let i = 1; i < w - 1; i += 2) set(x + i, y + h - 1, z1 + 1, M.beamZ); for (const [a, b] of win) set(x + a, y + b, z1, M.window); if (lad) { set(x + lad, y, z1, M.door); set(x + lad, y + 1, z1, M.door); set(x + lad + 1, y + 2, z1 + 1, M.lantern); } };
    home(152, 46, 8, 5, 3, [[2, 2], [5, 2]], 0); home(160, 49, 9, 6, 2, [[2, 3], [6, 3], [2, 1]], 4); home(169, 46, 8, 5, 3, [[2, 2], [5, 2]], 0); home(163, 56, 7, 4, 1, [[1, 2], [5, 2]], 3); }
  // plank bridge
  { const z0 = 158, y = wl + 3; for (let x = 96; x < 143; x++) { const g = hh(x, z0); if (g >= y + 1) continue; for (let k = 0; k < 4; k++) set(x, y, z0 + k, M.spruce); for (const k of [0, 3]) { set(x, y + 1, z0 + k, M.fenceX); if (x % 9 === 0) { for (let q = y - 1; q > 20 && !(get(x, q, z0 + k) && get(x, q, z0 + k) !== M.water && get(x, q, z0 + k) !== M.waterFull); q--) set(x, q, z0 + k, M.spruceLog); set(x, y + 1, z0 + k, M.post); set(x, y + 2, z0 + k, M.lantern); } } } }
  // fallen blocks, plants
  for (const [x, z, r] of [[166, 214, 3], [172, 210, 2], [163, 190, 4], [170, 178, 3], [146, 158, 3]]) { const y = top(x, z); for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) for (let c = -1; c <= r; c++) if (Math.abs(a) + Math.abs(b) * .9 + c * .8 < r * 1.5 + h3(x + a, z + b, 4)) set(x + a, y + c, z + b, rock(x + a, y + c + 6, z + b)); }
  const flatSand = (x, z) => { const y = top(x, z, wl + 12), m = get(x, y, z); return (m === M.b_sand || m === M.b_beach) && y > wl && !get(x, y + 1, z) ? y : 0; };
  const cactus = (x, z, h, arms) => { const y = top(x, z, 60) + 1; for (let i = 0; i < h; i++) set(x, y + i, z, M.cactus); for (const [s, a, l] of arms) { set(x + s, y + a, z, M.cactus); set(x + 2 * s, y + a, z, M.cactus); for (let i = 1; i < l; i++) set(x + 2 * s, y + a + i, z, M.cactus); } };
  for (const [x, z, h, s, l] of [[64, 92, 7, .9, 0], [112, 140, 7, .85, 0], [106, 128, 8, .95, 1], [121, 92, 7, .9, 0], [146, 88, 8, .9, 1], [152, 150, 7, .8, 0], [118, 166, 8, .9, 1]]) { const y = top(x, z, wl + 14); if (y > wl) bigTree(x, y + 1, z, h, s, M.oakLog, l ? M.goldLeaf : M.oakLeaf); }
  cactus(172, 216, 8, [[1, 3, 4], [-1, 4, 3]]); cactus(171, 197, 11, [[1, 4, 4], [-1, 3, 4]]); cactus(158, 176, 7, [[1, 3, 3]]); 
  for (let i = 0; i < 46; i++) { const x = 20 + rnd() * 216 | 0, z = 50 + rnd() * 150 | 0, y = flatSand(x, z); if (y && !get(x + 2, y + 2, z) && !get(x - 2, y + 2, z)) cactus(x, z, 4 + rnd() * 4 | 0, rnd() < .6 ? [[rnd() < .5 ? 1 : -1, 2, 3]] : []); }
  for (let i = 0; i < 7000; i++) { const x = rnd() * W | 0, z = 20 + rnd() * 222 | 0, y = flatSand(x, z); if (!y) continue; const d = Math.abs(x - river(z)) - hw(z); if (d < 9 ? rnd() < .45 * fbm(x * .1, z * .1, 77) * 2 - .2 : 0) set(x, y + 1, z, M.tallgrass); else if (rnd() < .07) set(x, y + 1, z, M.dryBush); }
  return { cams: { span: { p: [136.4, 47.6, 238.4], t: [139, 52, 120], f: 46, foc: 75, ap: .012, cx: 1700, cy: 960 } }, sun: { d: [-.82, .27, .16], c: [6.4, 3.0, 1.5], r: .03 }, sky: 1, fog: [.0026, .60, .30, .36], exp: .91, lamp: [1, .7, .3] };
};
