// ---- shared helpers for this scene
// only 255 materials fit, so new ones take the places of the neon tubes this scene does not use
globalThis.JSET = set;
const JP = (() => {
  const spare = Object.keys(M).filter(k => /^n[A-Z][a-z]+[XYZ]?$/.test(k)).map(k => M[k]), bmat = mat;
  const jm = (n, side, o) => { bmat(n, side, o); MATS[M[n]].vary = o && o.vary || 0; if (M[n] < 250) return; const i = spare.shift(); MATS[i] = MATS.pop(); M[n] = i; };
  // sweeping hipped roof. x0..x1,z0..z1 = eaves, ix/iz = how far each layer steps in, m = roof stairs/slab/full block names
  const roof = (x0, z0, x1, z1, y, n, o) => {
    const { st, full, trim, snow } = o, Z = o.ax === 'z', ov = o.ov || 0, set = Z ? (x, y, z, m) => globalThis.JSET(z, y, x, m) : globalThis.JSET, T4 = Z ? [2, 3, 0, 1] : [0, 1, 2, 3]; if (Z) [x0, z0, x1, z1] = [z0, x0, z1, x1]; let yy = y;
    for (let k = 0; k < n; k++) {
      const gable = o.gable !== undefined && k >= o.gable;
      for (let x = x0; x <= x1; x++) for (let z = z0; z <= z1; z++) {
        const l = x === x0, r = x === x1, b = z === z0, f = z === z1; let m = M[full];
        if (f) m = M[st + 'St' + T4[1]]; else if (b) m = M[st + 'St' + T4[0]]; else if (l && !gable) m = M[st + 'St' + T4[2]]; else if (r && !gable) m = M[st + 'St' + T4[3]]; else if (k === 0 && !(x < x0 + 3 || x > x1 - 3 || z < z0 + 3 || z > z1 - 3)) m = M[trim];
        if ((l || r) && (f || b) && !gable) m = M[st + 'Slab'];
        if (gable && ov && !(f || b) && z1 - z0 > 1 && (x < x0 + ov || x > x1 - ov)) continue;
        if (gable && (x === x0 + ov || x === x1 - ov) && !(f || b)) m = M[o.gab || trim];
        if (z1 - z0 < 2 && !(l || r)) m = M[full];
        set(x, yy, z, m); if (snow && (f || b || ((l || r) && !gable))) set(x, yy + 1, z, M.snowLayer);
      }
      if (k === 0 && o.up !== 0) for (const [cx, cz, sx, sz] of [[x0, z0, -1, -1], [x1, z0, 1, -1], [x0, z1, -1, 1], [x1, z1, 1, 1]]) { set(cx, yy, cz, M[full]); set(cx + sx, yy, cz + sz, M[st + 'Slab']); set(cx + sx, yy + 1, cz + sz, M[st + 'Slab']); set(cx - sx, yy + 1, cz, M[st + 'Slab']); set(cx, yy + 1, cz - sz, M[st + 'Slab']); set(cx, yy + 1, cz, M[st + 'Slab']); if (snow) { set(cx, yy + 2, cz, 0); } }
      const s = k < (o.flat ?? 2) ? 2 : 1; if (!gable) { x0 += s; x1 -= s; } z0 += s; z1 -= s; yy++; if (x0 > x1 || z0 > z1) break;
    }
    return yy;
  };
  const plain = (c, k = .14, e = 6) => (u, v) => { const n = HDK.fb(u, v, e, 401, 4); return [...HDK.sc(hex(c), 1 - k / 2 + n * k), 255, n * .35]; };
  const block = (n, f, o = {}) => { HDK.add(n, f); jm(n, n, o); };
  return { roof, plain, block, mat: jm };
})();
// Blue hour: a five-roofed pagoda on a snowy hill, its windows in the half-frozen pond.
{
  const { plain, block, mat } = JP, { T, fb, sc, P, mod } = HDK;
  block('verm', (u, v) => { const g = fb(u, v, 3, 601, 4, 26), n = fb(u, v, 6, 603, 4); return [...sc([188, 46, 24], .74 + g * .30 + n * .08), 255, g * .8]; });
  block('shoji', (u, v) => { const wood = fb(u, v, 6, 701) > .5 ? [70, 40, 28] : [50, 30, 22]; if (v < .05 || v > .95 || u < .05 || u > .95 || mod(u * 3, 1) < .07 || mod(v * 3, 1) < .07) return [...wood, 255, 2]; const g = .84 + .16 * fb(u, v, 2, 703, 3); return [255 * g, 196 * g, 112 * g, 255, 0]; }, { em: 3.2 });
  HDK.add('chochin', (u, v) => { const r = mod(v * 10, 1) < .16; if (v < .22 || v > .93) return [34, 24, 20, 255, 1]; return [...sc([255, 196, 120], r ? .84 : 1), 255, r ? 0 : 1]; });
  mat('chochin', 'chochin', { em: 7, top: 'darkPlank', shape: shape([[4, 1, 4, 12, 13, 12], [5, 0, 5, 11, 14, 11], [7, 14, 7, 9, 16, 9]]) });
  block('sLamp', (u, v) => { const X = Math.abs(u - .5), Y = Math.abs(v - .5); if (X > .34 || Y > .34 || X < .035 || Y < .035) return [...sc([104, 108, 114], .75 + .4 * fb(u, v, 8, 621)), 255, 2]; return [255, 205, 128, 255, 0]; }, { em: 9 });
}
SCENES['winter-pagoda'] = function () {
  SEED = 31; const WL = 20, cz = 240, CX = 127.6, PX = 152, PZ = 142, GY = 31;
  const ht = (x, z) => { const Z = cz - z, X = x - CX; let d = Math.hypot((x - 116) / 40, (z - 196) / 46) - 1 + (fbm(x * .05, z * .05, 3) - .5) * .55; d = Math.min(d, Math.hypot((x - 92) / 26, (z - 168) / 22) - 1 + (fbm(x * .07, z * .07, 4) - .5) * .4);
    let h = WL - 5 + sstep(-.14, .07, d) * 7 + Math.max(0, d) * 9 + fbm(x * .045, z * .045, 7) * 5 * sstep(.05, .5, d); h += sstep(.0, .5, d) * sstep(45, 90, Math.abs(X)) * 12;
    const k = Math.hypot(x - PX, (z - PZ) * 1.05); h = lerp(h, GY, sstep(34, 19, k)); h = lerp(h, WL + 2.4, sstep(17, 9, Math.hypot(x - 90, z - 214))); h += sstep(92, 18, z) * (6 + 76 * Math.pow(ridge(x * .0125 + 4.2, z * .015, 40), 1.9)); return h; };
  const H0 = new Int16Array(W * D); for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) H0[x + W * z] = clamp(Math.floor(ht(x, z)), 4, 104); const hh = (x, z) => H0[clamp(x, 0, W - 1) + W * clamp(z, 0, D - 1)];
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = hh(x, z), st = Math.max(Math.abs(hh(x + 1, z) - h), Math.abs(hh(x - 1, z) - h), Math.abs(hh(x, z + 1) - h), Math.abs(hh(x, z - 1) - h)), rock = st > 3 && h > 36; for (let y = 0; y <= h; y++) set(x, y, z, y === h ? (h < WL ? M.deep : rock && h3(x, z, 3) < .6 ? M.stone : M.snow) : y > h - 3 && !rock ? (h > WL + 1 && st < 2 ? M.snow : M.stone) : M.stone);
    if (h < WL) { for (let y = h + 1; y < WL; y++) set(x, y, z, M.waterFull); const e = fbm(x * .055, z * .055, 12) + .22 * sstep(WL - 4, WL - 1, ht(x, z)) + .10 * sstep(222, 236, z); const ice = e > .575; set(x, WL, z, ice ? M.ice : M.water); if (ice && fbm(x * .12, z * .12, 15) > .47) set(x, WL + 1, z, M.snowLayer); }
    else if (!rock && h3(x, z, 6) < .5) set(x, h + 1, z, M.snowLayer); }
  const top = (x, z, y = H - 1) => { while (y > 0 && (!get(x, y, z) || get(x, y, z) === M.snowLayer)) y--; return y; };
  // ---- the pagoda
  const RO = { st: 'roofGrey', full: 'roofGrey', trim: 'dark', snow: true };
  fill(PX - 17, 14, PZ - 17, PX + 17, GY, PZ + 17, M.cobble); fill(PX - 17, GY, PZ - 17, PX + 17, GY, PZ + 17, M.snow); fill(PX - 17, GY + 1, PZ - 17, PX + 17, GY + 3, PZ + 17, 0); fill(PX - 13, GY + 1, PZ - 13, PX + 13, GY + 2, PZ + 13, M.brick); for (let a = -13; a <= 13; a++) for (const b of [-13, 13]) { set(PX + a, GY + 3, PZ + b, M.snowLayer); set(PX + b, GY + 3, PZ + a, M.snowLayer); }
  let y = GY + 3; const tiers = []; for (let t = 0; t < 5; t++) { const w = 9 - t, H1 = t ? 5 : 7; fill(PX - w, y, PZ - w, PX + w, y + H1 - 1, PZ + w, M.c_cream);
    for (let a = -w; a <= w; a++) for (const [x, z] of [[PX + a, PZ + w], [PX + w, PZ + a], [PX - w, PZ + a], [PX + a, PZ - w]]) { const post = Math.abs(a) === w || Math.abs(a) === Math.round(w / 3); fill(x, y, z, x, y + H1 - 1, z, post ? M.verm : M.c_cream); if (!post) { const mid = Math.abs(a) < w / 3; fill(x, y + 1, z, x, y + H1 - 2 - (mid ? 0 : 1), z, mid || t ? M.shoji : M.shoji); if (!mid) set(x, y + 1, z, M.dark); } set(x, y, z, M.dark); set(x, y + H1 - 1, z, M.verm); }
    if (t) { const r = w + 1; for (let a = -r; a <= r; a++) { set(PX + a, y, PZ + r, M.fenceX); set(PX + a, y, PZ - r, M.fenceX); set(PX + r, y, PZ + a, M.fenceZ); set(PX - r, y, PZ + a, M.fenceZ); } }
    tiers.push([y, y + H1 - 1]); const e = w + 6 - (t > 2 ? 1 : 0), yr = y + H1; fill(PX - w - 2, yr - 1, PZ - w - 2, PX + w + 2, yr - 1, PZ + w + 2, M.dark); fill(PX - w, yr - 1, PZ - w, PX + w, yr - 1, PZ + w, M.verm);
    const n = t === 4 ? 9 : 3; JP.roof(PX - e, PZ - e, PX + e, PZ + e, yr, n, { ...RO, flat: t === 4 ? 2 : 2 }); for (const a of [-e, e]) for (const b of [-e, e]) { set(PX + a, yr - 1, PZ + b, M.chochin); } if (t < 4) fill(PX - w + 1, yr, PZ - w + 1, PX + w - 1, yr + 2, PZ + w - 1, M.dark); y = yr + (t === 4 ? 7 : 3); }
  let fy = top(PX, PZ); for (let i = 1; i <= 9; i++) { set(PX, fy + i, PZ, i % 2 ? M.gold : M.post); if (i % 2 && i < 8) for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) set(PX + a, fy + i, PZ + b, M.gold); }
  // stone lanterns with snow caps
  const lan = (x, z, yy) => { const q = yy ?? top(x, z); fill(x, q - 2, z, x, q + 1, z, M.cobble); set(x, q + 2, z, M.sLamp); set(x, q + 3, z, M.stoneSlab); for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (!get(x + a, q + 3, z + b)) set(x + a, q + 3, z + b, M.snowSlab); set(x, q + 4, z, M.snowLayer); };
  for (const a of [-15, -5, 5, 15]) lan(PX + a, PZ + 15, GY);
  // steps down to the pond
  { let yy = GY; for (let z = PZ + 14; z < 200; z++) { const g = ht(PX - 10 * sstep(PZ + 17, PZ + 44, z), z), c = Math.round(PX - 10 * sstep(PZ + 17, PZ + 44, z)); if (yy <= WL + 1) break; if (z > PZ + 17 && (z & 1)) yy--; for (let k = -3; k <= 3; k++) { fill(c + k, yy - 6, z, c + k, yy, z, Math.abs(k) === 3 ? M.cobble : M.brick); fill(c + k, yy + 1, z, c + k, yy + 12, z, 0); if (Math.abs(k) === 3) set(c + k, yy + 1, z, M.snowSlab); else if (h3(k, z, 4) < .6) set(c + k, yy + 1, z, M.snowLayer); } if ((z - PZ) % 7 === 4 && z > PZ + 17) for (const k of [-4, 4]) { fill(c + k, yy + 1, z, c + k, yy + 9, z, 0); lan(c + k, z, yy); } } }
  // red bridge over the narrow arm of the pond
  { const z0 = 163; for (let x = 92; x <= 134; x++) { const q = (x - 113) / 21, yd = WL + 2 + 6.5 * (1 - q * q), yy = Math.floor(yd); for (let k = 0; k < 5; k++) { set(x, yy, z0 + k, k % 4 ? M.dark : M.verm); for (let c = 1; c < 9; c++) set(x, yy + c, z0 + k, 0); if (k % 4 === 0) { set(x, yy - 1, z0 + k, M.verm); set(x, yy + 1, z0 + k, x % 3 ? 0 : M.verm); set(x, yy + 2, z0 + k, M.verm); set(x, yy + 3, z0 + k, M.snowLayer); if (x % 7 === 1) { set(x, yy + 3, z0 + k, M.verm); set(x, yy + 4, z0 + k, M.sLamp); set(x, yy + 5, z0 + k, M.snowSlab); } } else set(x, yy + 1, z0 + k, M.snowLayer); } if (x === 103 || x === 123) for (const k of [0, 4]) fill(x, 8, z0 + k, x, yy - 1, z0 + k, M.verm); } }
  // tea house on the left shore
  { const x0 = 66, x1 = 84, z0 = 180, z1 = 192, yy = WL + 3; fill(x0 - 5, 10, z0 - 4, x1 + 4, yy - 1, z1 + 4, M.cobble); fill(x0 - 5, yy, z0 - 4, x1 + 4, yy + 26, z1 + 4, 0); fill(x0 - 3, yy, z0 - 2, x1 + 3, yy, z1 + 3, M.dark); fill(x0, yy + 1, z0, x1, yy + 6, z1, M.c_cream); for (let x = x0; x <= x1; x++) { const p = (x - x0) % 6 === 0; fill(x, yy + 1, z1, x, yy + 6, z1, p ? M.spruceLog : M.c_cream); if (!p) fill(x, yy + 1, z1, x, yy + 4, z1, M.shoji); } for (let z = z0; z <= z1; z++) { const p = (z - z0) % 4 === 0; fill(x1, yy + 1, z, x1, yy + 6, z, p ? M.spruceLog : M.c_cream); if (!p) fill(x1, yy + 2, z, x1, yy + 4, z, M.shoji); } fill(x0, yy + 6, z1, x1, yy + 6, z1, M.dark); fill(x1, yy + 6, z0, x1, yy + 6, z1, M.dark); for (let x = x0 - 3; x <= x1 + 3; x += 6) fill(x, yy + 1, z1 + 3, x, yy + 6, z1 + 3, M.post); for (let x = x0; x <= x1; x += 6) set(x, yy + 6, z1 + 3, M.chochin); JP.roof(x0 - 5, z0 - 4, x1 + 5, z1 + 5, yy + 7, 9, { ...RO, gable: 3, ov: 2, gab: 'c_cream' }); }
  // firs: near ones frame the picture, the rest make the forest
  const fir = (x, z, h, R) => { const g = top(x, z); for (let i = -2; i < h; i++) { set(x, g + i, z, M.spruceLog); if (R > 7) for (const [a, b] of [[1, 0], [0, 1], [-1, 0], [0, -1]]) if (i < h * .6) set(x + a, g + i, z + b, M.spruceLog); } const lo = Math.max(3, h * .14 | 0); for (let k = 0; k <= h - lo; k++) { const yy = g + h - k, f = k / (h - lo), per = R > 7 ? 5 : 4, ph = (k % per) / per, r = k < 2 ? .6 * k : R * Math.pow(Math.ceil((k + 1) / per) * per / (h - lo + per), .95) * (.58 + .48 * ph) + .3, q = Math.ceil(r + 1); for (let a = -q; a <= q; a++) for (let b = -q; b <= q; b++) { const d = Math.hypot(a, b), e = r * (1 + .3 * (h3(Math.floor(Math.atan2(b, a) * (2 + r * .4)), k / per | 0, x) - .5)); if (d > e + .2 || get(x + a, yy, z + b)) continue; set(x + a, yy, z + b, !get(x + a, yy + 1, z + b) && h3(x + a, z + b, yy) < .86 ? M.snowSpruce : M.spruceLeaf); } } set(x, g + h + 1, z, M.snowLayer); };
  fir(91, 213, 44, 10); fir(76, 203, 32, 8); fir(160, 221, 40, 9); fir(171, 212, 30, 8);
  for (const [x, z] of [[97, 219], [101, 212], [137, 225], [161, 228]]) { const q = Math.max(WL, hh(x, z)); fill(x - 1, q - 2, z - 1, x + 1, q, z + 1, M.snow); fill(x, q + 1, z, x, q + 9, z, 0); lan(x, z, q); }
  blob(146, WL + 1, 222, 3, 2, 2, M.stone); for (let x = 142; x < 151; x++) for (let z = 218; z < 227; z++) { const q = top(x, z, 30); if (get(x, q, z) === M.stone) set(x, q + 1, z, M.snowLayer); }
  for (let i = 0; i < 260; i++) { const x = 96 + rnd() * 76 | 0, z = 206 + rnd() * 32 | 0, q = top(x, z, 30), m = get(x, q, z); if (m === M.snow && q > WL && rnd() < .5) set(x, q + 1, z, M.tallgrass); }
  for (let i = 0; i < 5000; i++) { const x = 3 + rnd() * 250 | 0, z = 10 + rnd() * 222 | 0, g = hh(x, z); if (g < WL + 2 || g > 62 || get(x, g + 6, z) || get(x, g + 2, z) || Math.hypot(x - PX, z - PZ) < 25 || (Math.abs(x - PX + 5) < 15 && z > PZ && z < 196) || (x > 84 && x < 140 && z > 150 && z < 180) || (x > 55 && x < 96 && z > 172 && z < 205)) continue; if (fbm(x * .045, z * .045, 60) < (z < 100 ? .42 : .48)) continue; let ok = true; for (let a = -4; a <= 4 && ok; a += 2) for (let b = -4; b <= 4; b += 2) if (get(x + a, g + 5, z + b)) { ok = false; break; } if (ok) fir(x, z, 12 + rnd() * 13 | 0, 3.5 + rnd() * 2); }
  return { cams: { span: { p: [CX, 25.7, cz + .4], t: [CX, 25.7, 100], f: 50, foc: 85, ap: .012, cx: 1900, cy: 1130 } }, sun: { d: [-.36, .49, -1], c: [.62, .85, 1.45], r: .05 }, sky: 6, fog: [.0024, .10, .17, .34], exp: 2.0, lamp: [1.7, .85, .32], tiers };
};
