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
// A climb of vermilion gates through tall bamboo to a small shrine.
{
  const { plain, block, mat } = JP, { T, fb, sc, P, leaves, mixc } = HDK;
  block('verm', (u, v) => { const g = fb(u, v, 3, 601, 4, 26), n = fb(u, v, 6, 603, 4); return [...sc([206, 52, 22], .74 + g * .30 + n * .08), 255, g * .8]; });
  S_ST.forEach((s, i) => mat('vermSt' + i, 'verm', { shape: s })); mat('vermSlab', 'verm', { shape: S_SLAB });
  // thick stalks with pale rings; cut-out type so they count as leaves and sway
  const stalk = (a, b) => (u, v) => { const k = v % 1, x = Math.abs(u - .5) * 2, n = fb(u, v, 5, 515, 3, 22), ring = k < .05 ? 1 : 0; return [...sc(ring ? [206, 206, 138] : mixc(hex(a), hex(b), .25 + .5 * n + (k < .16 ? .3 : 0)), (.62 + .45 * (1 - x * x)) * (k > .05 && k < .075 ? .6 : 1)), 255, ring ? 2 : 1 - x]; };
  HDK.add('bamA', stalk('4f8434', '86b24a')); HDK.add('bamB', stalk('7c8f38', 'b9ba5c'));
  mat('bamA', 'bamA', { type: 1, shape: shape([[3, 0, 3, 13, 16, 13]]) }); mat('bamB', 'bamB', { type: 1, shape: shape([[4, 0, 4, 12, 16, 12]]) });
  HDK.add('bamLeaf', leaves(P('3f7326 5f9a30 8cc046 c0dc70'), 70, .17, .2, 617, .7)); mat('bamLeaf', 'bamLeaf', { type: 1 }); MATS[M.bamLeaf].vary = 1;
  HDK.add('litter', (u, v) => { const l = leaves(P('8a7a38 b09a48 cdbb68'), 16, .13, .22, 619, .7)(u, v); return l[4] > .05 ? l : [90, 90, 40, 0, 0]; }); mat('litter', 'litter', { type: 1, shape: S_THIN });
  block('sLamp', (u, v) => { const X = Math.abs(u - .5), Y = Math.abs(v - .5); if (X > .34 || Y > .34 || X < .035 || Y < .035) return [...sc([112, 116, 112], .75 + .4 * fb(u, v, 8, 621)), 255, 2]; return [255, 205, 128, 255, 0]; }, { em: 10 });
  mat('cobPost', 'cobble', { shape: S_POST });
}
SCENES['bamboo-shrine'] = function () {
  SEED = 11; const Y0 = 20, cz = 226, pcx = z => 128 + 13 * sstep(28, 58, cz - z) - 27 * sstep(62, 97, cz - z), rise = z => clamp(197 - z, 0, 60) * .2;
  const sx = z => 97 + (z - 200) * .1 + 2 * Math.sin(z * .15), FZ = 186;                       // stream left of the path, waterfall at FZ
  const g = (x, z) => { const d = x - pcx(z), a = Math.abs(d), p = Y0 + rise(z); let h = p + (d > 0 ? Math.max(0, a - 9) * .30 : Math.max(0, a - 44) * .5) + (fbm(x * .07, z * .07, 5) - .5) * 7 * sstep(7, 16, a) * (d < 0 && a < 46 && z > 188 ? .25 : 1); h -= sstep(7, 9, a) * 0;
    if (d < 0) { const s = Math.abs(x - sx(z)) - (z > FZ ? 8.5 + 2 * vn(z * .2, 3) : 3.2); if (z > FZ) h = lerp(s < 5 ? Math.max(h, 20) : h, 14, sstep(3, -1, s)); else { h = lerp(h, 33, sstep(16, 6, s) * sstep(FZ - 26, FZ, z)); h = lerp(h, Math.min(h, 31), sstep(1, -1, s)); } }
    return h; };
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = clamp(Math.floor(g(x, z)), 4, 80), st = Math.max(Math.abs(g(x + 1, z) - h), Math.abs(g(x, z + 1) - h), Math.abs(g(x - 1, z) - h)); const q = fbm(x * .1, z * .1, 8);
    for (let y = 0; y <= h; y++) set(x, y, z, y === h ? (st > 2.2 ? (q > .5 ? M.moss : M.cobble) : q > .36 ? M.moss : M.grass) : y > h - 2 && st < 2 ? M.dirt : vn(x * .4, y * .4 + z * .3, 4) > .62 ? M.moss : M.stone); }
  // water
  for (let z = FZ - 40; z < D; z++) for (let x = 70; x < 122; x++) { const s = Math.abs(x - sx(z)); if (z > FZ) { if (s < 13) for (let y = 19; y > 8; y--) if (!get(x, y, z)) set(x, y, z, y === 19 ? M.water : M.waterFull); } else if (s < 2.6) { for (let y = 32; y < 36; y++) set(x, y, z, 0); set(x, 32, z, M.water); set(x, 31, z, M.waterFull); } }
  for (let x = 70; x < 122; x++) if (Math.abs(x - sx(FZ)) < 2.6) { for (let y = 12; y <= 32; y++) { set(x, y, FZ + 1, M.waterFull); } }
  for (let i = 0; i < 60; i++) { const z = FZ + 2 + rnd() * 60 | 0, x = sx(z) + (rnd() < .5 ? -1 : 1) * (5 + rnd() * 6) | 0; blob(x, 18, z, 1 + rnd() * 2 | 0, 1 + rnd() * 2 | 0, 1 + rnd() * 2 | 0, rnd() < .4 ? M.moss : M.cobble); }
  for (let i = 0; i < 900; i++) { const z = FZ + 5 + rnd() * 50 | 0, x = sx(z) - 13 + rnd() * 26 | 0; if (get(x, 19, z) !== M.water || get(x, 20, z)) continue; const r = fbm(x * .14, z * .14, 31); if (r > .5) set(x, 20, z, rnd() < .8 ? M.lily : M.blossom); }
  for (const [x, z, r] of [[95, 210, 2], [101, 202, 1], [90, 199, 2], [104, 193, 2], [88, 191, 3], [98, 215, 1]]) { blob(x, 18, z, r, r, r, M.cobble); blob(x, 19, z, r, r, r, M.moss); if (r > 1) set(x, 20 + r, z, M.fern); }
  const top = (x, z, y = 75) => { while (y > 0 && !get(x, y, z)) y--; return y; };
  // the path: half-block steps
  for (let z = 126; z < D; z++) { const c = pcx(z), hh = Y0 + rise(z), y = Math.floor(hh), half = hh - y >= .5; for (let x = Math.ceil(c - 7); x <= c + 7; x++) { const a = Math.abs(x - c); fill(x, y + 1, z, x, y + 20, z, 0); const edge = a > 5.4; fill(x, y - 4, z, x, y, z, M.cobble); const r = h3(x, z, 5); const b = edge ? (r < .45 ? M.moss : M.brick) : r < .2 ? M.cobble : r < .3 ? M.moss : M.tile; set(x, y, z, b); if (edge) { set(x, y + 1, z, half ? b : M.stoneSlab); } else if (half) set(x, y + 1, z, r < .25 ? M.stoneSlab : M.brickSlab || M.stoneSlab); } }
  // gates
  const gate = (z, w, h, t) => { const c = Math.round(pcx(z)), y = Math.floor(Y0 + rise(z)) + 1; for (const s of [-1, 1]) { const x = c + s * w, xs = s > 0 ? [x, x + t - 1] : [x - t + 1, x]; fill(xs[0], y - 4, z - t + 1, xs[1], y + 1, z, M.c_black); fill(xs[0] - 1, y - 4, z - t, xs[1] + 1, y - 1 + (t > 2 ? 1 : 0), z + 1, M.cobble); fill(xs[0], y + 1 + (t > 2 ? 1 : 0), z - t + 1, xs[1], y + h, z, M.verm); }
    const W2 = w + t; fill(c - W2 - 2, y + h - 4, z - t + 1 + (t > 2 ? 1 : 0), c + W2 + 2, y + h - 3, z - (t > 2 ? 1 : 0), M.verm); fill(c - 1, y + h - 2, z - 1, c + 1, y + h, z - 1, M.c_black); fill(c, y + h - 2, z - (t > 2 ? 0 : 0), c, y + h, z, M.gold);
    for (let x = c - W2 - 4; x <= c + W2 + 4; x++) { const e = Math.abs(x - c) - (W2 + 1), up = e > 2 ? 1 : 0; fill(x, y + h + 1 + up, z - t + 1, x, y + h + 1 + up, z, M.verm); fill(x, y + h + 2 + up, z - t, x, y + h + 2 + up, z + 1, M.c_black); for (let q = z - t; q <= z + 1; q++) set(x, y + h + 3 + up, q, M.roofGreySlab); if (e > 0 && e <= 2) for (let q = z - t; q <= z + 1; q++) set(x, y + h + 3, q, M.roofGrey); } };
  gate(196, 12, 17, 3); gate(181, 7, 8, 2); gate(167, 7, 8, 2); gate(153, 7, 8, 2);
  // stone lanterns
  const lan = (x, y, z, big) => { if (big) { fill(x - 1, y - 3, z - 1, x + 1, y, z + 1, M.cobble); fill(x, y + 1, z, x, y + 2, z, M.brick); fill(x - 1, y + 3, z - 1, x + 1, y + 3, z + 1, M.brick); set(x, y + 4, z, M.sLamp); for (const [a, b] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) set(x + a, y + 4, z + b, M.cobPost); fill(x - 1, y + 5, z - 1, x + 1, y + 5, z + 1, M.brick); for (let a = -2; a <= 2; a++) for (const b of [-2, 2]) { set(x + a, y + 5, z + b, M.stoneSlab); set(x + b, y + 5, z + a, M.stoneSlab); } set(x, y + 6, z, M.moss); } else { fill(x, y - 3, z, x, y, z, M.cobble); set(x, y + 1, z, M.brick); set(x, y + 2, z, M.sLamp); set(x, y + 3, z, M.stoneSlab); } };
   for (let z = 213, i = 0; z > 136; z -= 7, i++) for (const s of [-1, 1]) { const x = Math.round(pcx(z) + s * 7); if (z < 201 && z > 190) continue; lan(x, Math.floor(Y0 + rise(z)) + 1, z, false); }
  lan(110, top(110, 207), 207, true);
  // shrine on its stone terrace
  { const c = Math.round(pcx(122)), y = Math.floor(Y0 + rise(140)), z0 = 108, z1 = 126; fill(c - 24, y - 12, z0 - 6, c + 24, y, z1 + 12, M.cobble); fill(c - 24, y + 1, z0 - 6, c + 24, 90, z1 + 12, 0); fill(c - 24, y, z0 - 6, c + 24, y, z1 + 12, M.tile);
    fill(c - 14, y + 1, z0 - 1, c + 14, y + 2, z1, M.brick); fill(c - 13, y + 3, z0, c + 13, y + 3, z1 - 1, M.dark); for (let k = 0; k < 3; k++) fill(c - 4, y + 1, z1 + k, c + 4, y + 2 - k, z1 + k, M.brick);
    set(c, y, z1 + 9, M.tile); fill(c - 10, y + 4, z0 + 3, c + 10, y + 11, z1 - 6, M.c_cream); for (let x = c - 10; x <= c + 10; x += 5) fill(x, y + 4, z1 - 6, x, y + 11, z1 - 6, M.verm); fill(c - 10, y + 9, z1 - 6, c + 10, y + 9, z1 - 6, M.verm);
    for (const a of [-9, 6]) fill(c + a, y + 5, z1 - 6, c + a + 3, y + 8, z1 - 6, M.shoji || M.window); fill(c - 4, y + 4, z1 - 6, c + 4, y + 8, z1 - 6, M.window); fill(c, y + 4, z1 - 6, c, y + 8, z1 - 6, M.verm);
    for (let x = c - 13; x <= c + 13; x += 13 / 2) { const q = Math.round(x); if (Math.abs(q - c) < 3) continue; fill(q, y + 4, z1 - 1, q, y + 11, z1 - 1, M.verm); } fill(c - 14, y + 11, z1 - 1, c + 14, y + 11, z1 - 1, M.verm);
    for (let x = c - 13; x <= c + 13; x++) if (Math.abs(x - c) > 5) set(x, y + 4, z1 - 1, M.fenceX); for (const a of [-7, 7]) set(c + a, y + 10, z1, M.lantern);
    for (let x = c - 6; x <= c + 6; x++) set(x, y + 10 - (Math.abs(x - c) % 4 < 2 ? 0 : 0), z1, M.hay); for (let x = c - 5; x <= c + 5; x += 2) set(x, y + 9, z1, M.c_white);
    JP.roof(c - 19, z0 - 5, c + 19, z1 + 4, y + 12, 14, { st: 'roofTeal', full: 'roofTeal', trim: 'verm', gable: 4, flat: 3, gab: 'c_cream' });
    const ry = y + 12; let t = top(c, (z0 + z1) >> 1, 90); const zm = Math.round((z0 - 5 + z1 + 4) / 2); fill(c - 13, t + 1, zm, c + 13, t + 1, zm, M.gold); for (const s of [-13, 13]) for (let k = 0; k < 4; k++) { set(c + s, t + 1 + k, zm - k, M.verm); set(c + s, t + 1 + k, zm + k, M.verm); } }
  // bamboo
  const free = (x, z) => { const d = Math.abs(x - pcx(z)); if (d < 11) return false; if (z < 142 && z > 96 && Math.abs(x - 128) < 27) return false; if (x < pcx(z) && x > 60) { const s = Math.abs(x - sx(z)); if (z > FZ ? s < 12 : s < 5) return false; } return true; };
  const view = (x, z) => { const Z = cz - z, q = (x - 127.6) / Math.max(Z, 1); if (Z < 92 && q > -.43 && q < .43) return true; return Z < 31 && q > -1.3 && q < .8; };
  const lane = (x, z) => { const u = x + .55 * (z - 200); return (u > 121 && u < 141) || (u > 88 && u < 101) || (u > 158 && u < 165) || (u > 60 && u < 66); };
  const occ = new Uint8Array(W * D); let n = 0;
  const stalk = (x, z, h, big) => { const y = top(x, z) + 1, m = rnd() < .8 ? M.bamA : M.bamB; let dp = x - pcx(z), lx = Math.abs(dp) < 32 && z > 130 ? -Math.sign(dp) * (3 + rnd() * 6) : (rnd() - .5) * 6, lz = (rnd() - .5) * 5; if (big) lx = lz = 0; let px = x, pz = z; for (let i = -1; i < h; i++) { const f = i / h, qx = Math.round(x + lx * f * f), qz = Math.round(z + lz * f * f); set(qx, y + i, qz, m); if (qx !== px) set(px, y + i, pz, m); if (qz !== pz) set(qx, y + i, pz, m); px = qx; pz = qz; if (f > .42 && rnd() < .40) { const a = rnd() * 6.283, L = (1 + 2.6 * Math.sin((f - .38) * 4.2)) ; for (let k = 1; k <= L + 1; k++) { const bx = qx + Math.cos(a) * k, bz = qz + Math.sin(a) * k, by = y + i + (k > 2 ? -1 : 0) + (k === 1 ? 0 : 0); if (!get(bx, by, bz)) set(bx, by, bz, k === 1 && rnd() < .5 ? M.bambooLeaf : M.bamLeaf); if (k > 1 && rnd() < .5 && !get(bx, by - 1, bz)) set(bx, by - 1, bz, rnd() < .5 ? M.bamLeaf : M.bambooLeaf); } } } blob(px, y + h, pz, 1, 2, 1, M.bamLeaf); };
  for (let i = 0; i < 14000; i++) { const x = 3 + rnd() * 250 | 0, z = 20 + rnd() * 232 | 0; if (!free(x, z) || view(x, z) || lane(x, z)) continue; const d = Math.abs(x - pcx(z)); if (fbm(x * .06, z * .06, 77) < .36 && d > 16) continue; if (z > 214 && d < 20) continue; let ok = true; const r = z > 150 ? 3 : 2; for (let a = -r; a <= r && ok; a++) for (let b = -r; b <= r; b++) if (occ[x + a + W * (z + b)]) { ok = false; break; } if (!ok) continue; occ[x + W * z] = 1; stalk(x, z, 30 + rnd() * 24 | 0); n++; }
  for (const [x, z, h] of [[112, 215, 60], [105, 211, 62], [108, 221, 58], [141, 214, 60], [144, 209, 58], [150, 212, 60], [146, 217, 60]]) stalk(x, z, h, true);
  // undergrowth and fallen leaves
  for (let i = 0; i < 15000; i++) { const x = rnd() * W | 0, z = 90 + rnd() * 160 | 0, y = top(x, z, 60); const m = get(x, y, z); if (get(x, y + 1, z)) continue; const r = rnd(); if (m === M.moss || m === M.grass) { if (Math.abs(x - pcx(z)) < 7) continue; if (r < .16) set(x, y + 1, z, M.fern); else if (r < .30) set(x, y + 1, z, M.tallgrass); else if (r < .55) set(x, y + 1, z, M.litter); } else if ((m === M.tile || m === M.cobble) && r < .12) set(x, y + 1, z, M.litter); }
  return { cams: { span: { p: [127.6, Y0 + 5.7, cz + .4], t: [127.6, Y0 + 5.7, 130], f: 50, foc: 40, ap: .012, cx: 1930, cy: 1040 } }, sun: { d: [.45, .46, -.82], c: [13, 9.6, 5.6], r: .02 }, sky: 5, fog: [.0041, .46, .49, .35], exp: 1.05, lamp: [1.7, .9, .34] };
};
