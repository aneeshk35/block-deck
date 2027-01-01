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
// An old canal town in the last sun: tiled roofs, lanterns, wisteria hanging over the water.
{
  const { plain, block, mat } = JP, { T, fb, sc, P, leaves, mixc, mod } = HDK;
  const glass = (slat, w) => (u, v) => { const wood = [[46, 30, 20], [70, 47, 31]][fb(u, v, 6, 701) > .5 ? 1 : 0]; if (v < .05 || v > .95 || u < .04 || u > .96) return [...wood, 255, 2]; const x = mod(u * slat, 1), y = mod(v * (w ? 1 : 4), 1); if (x < (w ? .46 : .07) || (!w && y < .07)) return [...wood, 255, 1.6]; const g = .82 + .18 * fb(u, v, 2, 703, 3); return [255 * g, 196 * g, 116 * g, 255, 0]; };
  block('shoji', glass(4, 0), { em: 2.3 }); block('lattice', glass(9, 1), { em: 2.1 }); mat('shojiD', 'shoji'); mat('latticeD', 'lattice');
  mat('tee', 'spruceLog', { shape: shape([[6, 0, 6, 10, 16, 10], [10, 6, 6, 16, 10, 10]]) });
  const paper = (c) => (u, v) => { const r = mod(v * 10, 1) < .16; if (v < .22 || v > .93) return [34, 24, 20, 255, 1]; return [...sc(hex(c), r ? .84 : 1), 255, r ? 0 : 1]; };
  const LS = shape([[4, 1, 4, 12, 13, 12], [5, 0, 5, 11, 14, 11], [7, 14, 7, 9, 16, 9]]);
  HDK.add('chochin', paper('ffdca0')); mat('chochin', 'chochin', { em: 6, shape: LS, top: 'darkPlank' }); HDK.add('chochinR', paper('ff7a3c')); mat('chochinR', 'chochinR', { em: 8, shape: LS, top: 'darkPlank' });
  HDK.add('wistA', leaves(P('7a4cba a074e0 c6a4f8 ecdcff'), 110, .075, .7, 711, .5)); HDK.add('wistB', leaves(P('9a50b8 c67cdc e6aef4 fbe2ff'), 110, .075, .7, 713, .5)); for (const n of ['wistA', 'wistB']) mat(n, n, { type: 1, vary: 1 });
  HDK.add('wistTip', (u, v) => { for (let i = 0; i < 46; i++) { const y = i / 46, w = .36 * (1 - y) ** .8 + .03, x = .5 + (h3(i, 1, 715) - .5) * 2 * w * .8, d = Math.hypot(u - x, (v - y * .96 - .02)); if (d < .055) return [...sc(HDK.ramp(P('8a5ccb b790ec dcc6fd'), h3(i, 2, 715)), 1), 255, 1]; } return [120, 90, 190, 0, 0]; }); mat('wistTip', 'wistTip', { type: 1, shape: 1 });
  mat('ropeX', 'darkPlank', { shape: shape([[0, 15, 7, 16, 16, 9]]) });
}
SCENES['wisteria-canal'] = function () {
  SEED = 23; const WL = 34, Q = 37, CX = 130, HW = 15, cz = 238;
  const hill = (x, z) => { const a = Math.abs(x - CX); return Q + Math.max(0, a - 46) * .42 + fbm(x * .04, z * .04, 3) * 10 * sstep(44, 70, a) + sstep(44, 12, z) * (3 + 30 * ridge(x * .016 + 1, z * .02, 9) * sstep(18, 60, a) + 3 * fbm(x * .07, z * .07, 6)); };
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const a = Math.abs(x - CX), can = a <= HW && z > 26; if (can) { fill(x, 0, z, x, 27, z, M.deep); fill(x, 28, z, x, WL - 1, z, M.waterFull); set(x, WL, z, M.water); continue; } const h = Math.floor(hill(x, z)); for (let y = 0; y <= h; y++) set(x, y, z, a <= HW + 1 ? (h3(x, y * 7 + z, 2) < .22 ? M.moss : M.cobble) : y === h ? (a < 46 ? (h3(x, z, 4) < .3 ? M.cobble : M.tile) : M.grass) : M.stone); if (a <= HW + 1 && z > 36) set(x, Q, z, M.brick); }
  const top = (x, z, y = 100) => { while (y > 0 && !get(x, y, z)) y--; return y; };
  const roofG = (x0, z0, x1, z1, y, n, o = {}) => JP.roof(x0, z0, x1, z1, y, n, { st: 'roofGrey', full: 'roofGrey', trim: 'dark', gab: 'c_cream', ov: 1, ...o });
  // a town house. s = side the canal is on (+1 right, -1 left); ridge along the canal, or its gable to it
  const house = (x0, z0, x1, z1, s, fl, o = {}) => { const fx = s > 0 ? x1 : x0, y = o.y || Q, h = 6, H = y + fl * h; const wall = o.wall || M.c_cream; fill(x0 - 1, y + 1, z0, x1 + 1, y + 50, z1, 0); fill(x0, y - 4, z0, x1, y, z1, M.cobble);
    fill(x0, y + 1, z0, x1, H, z1, wall); for (let f = 0; f < fl; f++) { const yb = y + f * h; for (const yy of [yb + 1, yb + h]) { fill(x0, yy, z1, x1, yy, z1, M.dark); fill(x0, yy, z0, x1, yy, z0, M.dark); fill(fx, yy, z0, fx, yy, z1, M.dark); }
      for (let x = x0; x <= x1; x += 4) fill(x, yb + 1, z1, x, yb + h, z1, M.spruceLog); for (let z = z0; z <= z1; z += 4) fill(fx, yb + 1, z, fx, yb + h, z, M.spruceLog); fill(fx, yb + 1, z1, fx, yb + h, z1, M.spruceLog);
      for (let z = z0 + 1; z < z1; z++) if ((z - z0) % 4 && h3((z - z0) >> 2, f * 3 + z0, x0) < .74) fill(fx, yb + 2, z, fx, yb + 5 - (f ? 1 : 0), z, h3((z - z0) >> 2, f + x0, 8) < .3 ? (f ? M.shojiD : M.latticeD) : f ? M.shoji : M.lattice); for (let x = x0 + 1; x < x1; x++) if ((x - x0) % 4 && h3((x - x0) >> 2, f * 5 + z1, z0) < .6) fill(x, yb + (f ? 3 : 2), z1, x, yb + 4, z1, h3((x - x0) >> 2, f + z0, 8) < .35 ? (f ? M.shojiD : M.latticeD) : f ? M.shoji : M.lattice); }
    // eaves over the ground floor, balcony above
    if (fl > 1) { const yb = y + h; for (let z = z0 - 1; z <= z1 + 1; z++) { set(fx + s, yb + 1, z, M['roofGreySt' + (s > 0 ? 3 : 2)]); set(fx + 2 * s, yb, z, M['roofGreySt' + (s > 0 ? 3 : 2)]); set(fx + s, yb, z, M.dark); } for (let x = x0; x <= x1; x++) { set(x, yb + 1, z1 + 1, M.roofGreySt1); } }
    const yr = H + 1; if (o.ax === 'x') roofG(x0 - 2, z0 - 1, x1 + 2, z1 + 1, yr, 12, { gable: 0, flat: 1 }); else roofG(x0 - 2, z0 - 1, x1 + 2, z1 + 1, yr, 12, { gable: 0, flat: 1, ax: 'z' });
    for (let z = z0 + 2; z < z1; z += 5) { const lx = fx + 2 * s, ly = y + h - (fl > 1 ? 1 : 0); if (fl > 1) set(lx, ly, z, h3(z, x0, 3) < .5 ? M.chochinR : M.chochin); } };
  // left bank: street along the water. right bank: houses standing in it
  let z1 = 219; for (const [w, fl, ax] of [[17, 2], [13, 1, 'x'], [15, 2], [13, 2, 'x'], [17, 1], [14, 2], [15, 2, 'x'], [13, 1], [16, 2]]) { const x1 = CX - HW - 9; house(x1 - 13 - (w & 3), z1 - w, x1, z1, 1, fl, { ax }); z1 -= w + 3; }
  z1 = 216; for (const [w, fl, ax, wl] of [[15, 2, 'x'], [14, 1], [13, 2], [6, 0], [15, 2, 'x'], [17, 1], [14, 2], [15, 2], [15, 1]]) { if (fl) house(CX + HW + 3, z1 - w, CX + HW + 17, z1, -1, fl, { ax }); z1 -= w + 3; }
  // second rows, higher up, seen over the first
  for (let i = 0; i < 9; i++) for (const s of [-1, 1]) { const z = 214 - i * 21, x = CX + s * (52 + 7 * h3(i, s + 2, 9)) | 0, y = Math.floor(hill(x, z)) + 1; house(x - 8, z - 13, x + 8, z, -s, 1 + (h3(i, s, 4) > .4 ? 1 : 0), { y, ax: h3(i, s, 6) > .5 ? 'x' : undefined }); }
  // arched bridge
  const B0 = 177, B1 = 184; for (let x = CX - 23; x <= CX + 23; x++) { const q = (x - CX) / 23, yd = Q + 8.4 * (1 - q * q), y = Math.floor(yd), a = Math.abs(x - CX) / 13.5, un = a < 1 ? WL + 9.5 * Math.sqrt(1 - a * a) : 0; for (let z = B0; z <= B1; z++) { for (let yy = Math.max(28, Math.floor(un)); yy <= y; yy++) { const rim = a < 1 && yy < un + 1.2; set(x, yy, z, yy > y - 1 ? M.tile : rim && (z === B0 || z === B1) ? M.c_pale : h3(x, yy, z) < .2 ? M.cobble : M.brick); } fill(x, y + 1, z, x, y + 7, z, 0); if (yd - y > .5) set(x, y + 1, z, M.stoneSlab); }
    for (const z of [B0, B1]) { set(x, y + 1, z, M.brick); set(x, y + 2, z, M.fenceX); if ((x - CX + 24) % 8 === 0) { set(x, y + 2, z, M.spruceLog); set(x, y + 3, z, M.post); set(x, y + 4, z, M.chochin); set(x, y + 5, z, M.darkSlab); } } }
  // quay: posts with lanterns, steps to the water, moored boats
  for (let z = 228; z > 60; z -= 9) { if (z > B0 - 4 && z < B1 + 4) continue; const x = CX - HW - 1; fill(x, Q + 1, z, x, Q + 3, z, M.post); set(x, Q + 4, z, M.tee); set(x + 1, Q + 4, z, M.beamX); set(x, Q + 5, z, M.darkSlab); set(x + 1, Q + 3, z, M.chochin); }
  for (let z = 30; z < 236; z++) for (const s of [-1, 1]) if (z % 9 !== 3 && !(z > B0 - 3 && z < B1 + 3) && s < 0 && z < 205) set(CX + s * (HW + 1), Q + 1, z, M.fenceZ);
  const boat = (x, z, n) => { for (let i = 0; i < n; i++) { const e = Math.min(i, n - 1 - i), w = e === 0 ? 0 : e === 1 ? 1 : 2; for (let k = -w; k <= w; k++) { set(x + k, WL, z + i, M.dark); const rim = Math.abs(k) === w; set(x + k, WL + 1, z + i, rim ? (e < 2 ? M.dark : M.darkSlab) : M.slab); } if (e === 0) set(x, WL + 2, z + i, M.darkSlab); }
    const a = z + 3, b = z + n - 5; for (const q of [a, b]) for (const k of [-2, 2]) fill(x + k, WL + 2, q, x + k, WL + 3, q, M.post); for (let q = a - 1; q <= b + 1; q++) { set(x - 3, WL + 4, q, M.roofGreySlab); set(x + 3, WL + 4, q, M.roofGreySlab); fill(x - 2, WL + 4, q, x + 2, WL + 4, q, M.dark); set(x - 1, WL + 5, q, M.roofGreySlab); set(x, WL + 5, q, M.roofGreySlab); set(x + 1, WL + 5, q, M.roofGreySlab); } set(x, WL + 3, b + 1, M.chochinR); set(x, WL + 3, a + 1, M.chochin); };
  boat(CX - 11, 203, 13); boat(CX + 11, 160, 10);
  // wisteria
  const rac = (x, y, z, n, m) => { for (let k = 0; k < n; k++) { const l = n - k; if (get(x, y - k, z) || y - k <= WL + 1) return; if (l === 1) { set(x, y - k, z, M.wistTip); return; } set(x, y - k, z, m); } };
  const canopy = (cx, y, cz, rx, rz, o = {}) => { const L = o.len || 8, s = cx * 3 + cz; for (let x = -rx - 1; x <= rx + 1; x++) for (let z = -rz - 1; z <= rz + 1; z++) { const d = Math.hypot(x / rx, z / rz) + (fbm((cx + x) * .16, (cz + z) * .16, s) - .5) * .7; if (d > 1) continue; const th = Math.round(1 + (1 - d) * (o.t || 4)); for (let k = 0; k < th; k++) if (!get(cx + x, y + k, cz + z)) set(cx + x, y + k, cz + z, k === th - 1 && h3(x, z, s) < .45 ? M.oakLeaf : h3(x >> 1, z >> 1, s) < .6 ? M.wistA : M.wistB); const r = h3(x, z, s + 5); if (r < (o.dens || .5)) rac(cx + x, y - 1, cz + z, 2 + Math.floor(L * r / (o.dens || .5) * (.45 + .55 * vn((cx + x) * .3, (cz + z) * .3, s))), h3(x >> 1, z >> 1, s + 2) < .6 ? M.wistA : M.wistB); } };
  const tree = (x, z, h, R, o = {}) => { const y = (o.y ?? top(x, z)) + 1; let px = x, pz = z; for (let i = -2; i < h; i++) { px = x + 1.6 * Math.sin(i * .35 + x); pz = z + 1.2 * Math.cos(i * .3 + z); for (const [a, b] of i < h * .7 ? [[0, 0], [1, 0], [0, 1], [1, 1]] : [[0, 0], [1, 0]]) set(px + a, y + i, pz + b, M.spruceLog); } for (let i = 0; i < 6; i++) { const a = i * 1.047 + x; branch(px, y + h - 3, pz, Math.cos(a) * .9, .35, Math.sin(a) * .9, R * .7, M.spruceLog); } canopy(Math.round(px), y + h, Math.round(pz), R, R, o); };
  tree(CX - 21, 220, 16, 14, { len: 12, t: 5, dens: .3, y: Q }); tree(CX - 20, 150, 11, 10); tree(CX - 20, 108, 11, 10); tree(CX + 22, 166, 12, 11, { len: 9 }); 
  // trellis over the water, right in front
  { const y = Q + 11; for (let z = 212; z <= 228; z += 4) { for (let x = CX + 9; x <= CX + 24; x++) set(x, y, z, M.spruceLog); fill(CX + 17, WL - 4, z, CX + 17, y, z, M.spruceLog); } for (let x = CX + 10; x <= CX + 24; x += 4) for (let z = 210; z <= 230; z++) if (!get(x, y, z)) set(x, y, z, M.beamZ); canopy(CX + 17, y + 1, 219, 10, 11, { len: 7, t: 3, dens: .34 }); }
  // wisteria spilling from the houses on the right
  for (const [x, z, y, r] of [[CX + 16, 192, Q + 7, 5], [CX + 16, 140, Q + 8, 6], [CX - 22, 196, Q + 8, 4], [CX - 22, 130, Q + 7, 5]]) canopy(x, y, z, r - 1, r + 3, { len: 7, t: 2, dens: .6 });
  // strings of lanterns across the water
  for (const [z, y, n] of [[200, Q + 15, 0], [160, Q + 13, 1]]) for (let i = -24; i <= 20; i++) { const q = i / 22, yy = Math.round(y - 4 * (1 - q * q)); if (!get(CX + i, yy, z)) set(CX + i, yy, z, M.ropeX); if ((i + 24) % 5 === 2 && !get(CX + i, yy - 1, z)) set(CX + i, yy - 1, z, (i + 24) % 10 === 2 ? M.chochinR : M.chochin); }
  // trees on the slopes
  for (let i = 0; i < 900; i++) { const x = 4 + rnd() * 248 | 0, z = 6 + rnd() * 200 | 0, a = Math.abs(x - CX), y = top(x, z); if (get(x, y, z) !== M.grass || (z < 44 && a < 26)) continue; let ok = true; for (let q = -6; q <= 6 && ok; q += 2) for (let w = -6; w <= 6; w += 2) if (get(x + q, y + 5, z + w)) { ok = false; break; } if (!ok) continue; if (rnd() < .4) tree(x, z, 8 + rnd() * 4 | 0, 6 + rnd() * 3 | 0, { len: 5, t: 3 }); else spruce(x, y + 1, z, 12 + rnd() * 10 | 0, false); }
  return { cams: { span: { p: [127.5, 40.4, cz + .4], t: [127.5, 40.4, 100], f: 50, foc: 45, ap: .012, cx: 1850, cy: 1040 } }, sun: { d: [.075, .185, -1], c: [8.5, 3.6, 1.35], r: .025 }, sky: 2, fog: [.0026, .50, .30, .34], exp: 1.3, lamp: [1.9, 1.0, .42] };
};
