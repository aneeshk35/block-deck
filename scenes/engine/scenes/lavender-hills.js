const MAT0 = mat;
// Lavender rows running to a stone farmhouse, a cypress avenue, a viaduct in the valley and blue ranges behind. The train is drawn by the live look.
{
  const { T, P, fb, pn, ramp, sc, mod, add, leaves } = HDK;
  // the engine holds 255 materials: put these in the places of neon tubes this world doesn't use
  const spare = Object.keys(M).filter(k => /^n(Pink|Blue|Cyan|Green|Red|Purple|Orange|White|Yellow)[XYZ]?$/.test(k)), mat = (n, side, o) => { const k = M[spare.pop()]; MAT0(n, side, o); MATS[k] = MATS.pop(); M[n] = k; };
  add('lh_lav', (u, v) => { let c = null; for (let i = 0; i < 20; i++) { const b = .04 + .92 * h3(i, 1, 3521), HH = .62 + .36 * h3(i, 2, 3521), t = (1 - v) / HH; if (t > 1) continue; const x = b + (h3(i, 3, 3521) - .5) * .24 * t; if (t > .42 && Math.abs(u - x) < .042 * (.55 + .5 * Math.abs(Math.sin(t * 24))) * (1.15 - .5 * t)) c = sc(ramp(P('6a35a8 9a5fd6 d4a8fa'), h3(i, 4, 3521)), .75 + .4 * t); else if (!c && Math.abs(u - x) < .011) c = [98, 138, 82]; } return c ? [...c, 255, 1] : [110, 90, 190, 0, 0]; });
  mat('lhLav', 'lh_lav', { type: 1, shape: 1 });
  add('lh_bush', leaves(P('582c90 7c45be a872e0 d2a8f8'), 95, .085, .8, 3531, .6)); mat('lhBush', 'lh_bush', { type: 1 }); MATS[M.lhBush].vary = 1;
  add('lh_cyp', leaves(P('16331c 224a26 33632f 4d8038'), 90, .1, .75, 3533, .7)); mat('lhCyp', 'lh_cyp', { type: 1 }); MATS[M.lhCyp].vary = 1;
  add('lh_olive', leaves(P('4c5f38 6f8450 93a672 b9c79a'), 85, .1, .5, 3535, .7)); mat('lhOlive', 'lh_olive', { type: 1 }); MATS[M.lhOlive].vary = 1;
  add('lh_stone', (u, v) => { const a = T.cobble(u, v), l = (a[0] + a[1] + a[2]) / 3 / 125; return [232 * l * .95, 206 * l * .95, 160 * l * .95, 255, a[4]]; }); mat('lhStone', 'lh_stone'); MATS[M.lhStone].vary = 1;
  add('lh_ash', (u, v) => { const b = T.brick(u, v), l = (b[0] + b[1] + b[2]) / 3 / 122; return [226 * l, 206 * l, 170 * l, 255, b[4]]; }); mat('lhAsh', 'lh_ash');
  add('lh_tile', (u, v) => { const r = T.roofRed(u, v), n = fb(u, v, 3, 3541, 3); return [r[0] * 1.25, r[1] * (1.35 + n * .4), r[2] * 1.25, 255, r[4]]; }); mat('lhTile', 'lh_tile'); S_ST.forEach((s, i) => mat('lhTileSt' + i, 'lh_tile', { shape: s })); mat('lhTileSlab', 'lh_tile', { shape: S_SLAB });
  add('lh_shut', (u, v) => { const s = mod(v * 8, 1); return [...sc([112, 124, 200], .7 + .35 * s), 255, s * 2]; }); mat('lhShut', 'lh_shut');
  add('lh_earth', (u, v) => { const n = fb(u, v, 5, 3551, 4), g = pn(u * 20, v * 20, 20, 20, 3553) > .74; return [...sc(g ? [206, 188, 158] : [178, 142, 104], .74 + n * .4), 255, n * 2 + (g ? 1 : 0)]; }); mat('lhEarth', 'dirt', { top: 'lh_earth' }); MATS[M.lhEarth].vary = 1;
  for (const [n, c] of [['A', [244, 238, 222]], ['B', [126, 178, 206]], ['C', [240, 196, 92]]]) { add('lh_hive' + n, (u, v) => { const fr = Math.min(u, 1 - u) < .05 || Math.abs(v - .5) < .02 || v < .03, sl = v > .84 && v < .93 && Math.abs(u - .5) < .28; return sl ? [30, 22, 18, 255, 0] : [...sc(c, (fr ? .72 : .92) + .1 * fb(u, v, 4, 3561, 3, 20)), 255, fr ? 0 : 1]; }); mat('lhHive' + n, 'lh_hive' + n, { top: 'c_cream' }); }
  add('lh_field', (u, v) => { const n = pn(u * 24, v * 24, 24, 24, 3571); return [...sc([236, 196, 84], .6 + n * .45), 255, n * 2]; }); mat('lhHill', 'grassTop'); mat('lhField', 'dirt', { top: 'lh_field' }); mat('lhWheat', 'wheat', { type: 1, shape: 1 });
  add('lh_lavTop', (u, v) => { const n = pn(u * 20, v * 20, 20, 20, 3581); return [...ramp(P('4a2c98 7b52d2 b48cf4'), n), 255, n * 2]; }); mat('lhLavTop', 'dirt', { top: 'lh_lavTop' });
}
SCENES['lavender-hills'] = function () {
  SEED = 5; const G = 24, VZ = 72, VD = 44, V0 = 34, V1 = 172, HX = 138, HZ = 150;
  const LANE = [[127, 236], [127, 214], [131, 196], [140, 180], [150, 168]];
  const lane = (x, z) => { let d = 99; for (let i = 0; i < LANE.length - 1; i++) { const a = LANE[i], b = LANE[i + 1], dx = b[0] - a[0], dz = b[1] - a[1], t = clamp(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz), 0, 1); d = Math.min(d, Math.hypot(x - a[0] - t * dx, z - a[1] - t * dz)); } return d; };
  const yard = (x, z) => Math.hypot((x - 152) / 24, (z - 156) / 15);
  const ht = (x, z) => {
    let h = G + 1.6 * Math.sin(z * .055 + x * .018 + .6) * sstep(214, 180, z) + 1.3 * Math.sin(x * .045 + 2) * sstep(205, 170, z);
    h += 2.2 * sstep(1.5, .75, yard(x, z)) - 5 * sstep(112, 88, z);
    const L = sstep(56, 8, x), R = sstep(176, 236, x), B = sstep(66, 12, z), V = sstep(128, 84, z);
    h += L * (9 + 20 * fbm(x * .02, z * .02, 9)) + R * (7 + 16 * fbm(x * .02, z * .02, 19)) + V * (sstep(66, 34, x) + sstep(140, 172, x)) * 24 * (.7 + .5 * fbm(x * .03, z * .03, 29));
    h += B * (15 + 54 * ridge(x * .0085 + 2.4, z * .013, 47)); return h; };
  const rowU = (x, z) => x - 118 + 7 * Math.sin((222 - z) * .021);
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) {
    const h = clamp(ht(x, z) | 0, 4, H - 14), ln = lane(x, z), yd = yard(x, z); fill(x, 0, z, x, h - 3, z, M.stone); fill(x, Math.max(0, h - 2), z, x, h - 1, z, M.dirt);
    if (ln < 2.3) { set(x, h, z, M.lhEarth); continue; }
    const r = rnd(), side = x < 82 || x > 196, far = z < 104;
    if (yd < 1 || ln < 3.6 || Math.abs(x - 90 - (200 - z) * .06) < 4.2 && z > 100) { set(x, h, z, yd < .8 && vn(x * .2, z * .2, 3) > .55 ? M.lhEarth : M.grass); if (r < .2) set(x, h + 1, z, M.tallgrass); else if (r < .235) set(x, h + 1, z, M.flowerY); continue; }
    if (far || x < 40 || x > 226) { const a = x * .03 + .6 * vn(x * .03, z * .03, 5), b = z * .05 + .6 * vn(x * .03, z * .03, 6), k = h3(Math.floor(a), Math.floor(b), 91), e = Math.min(a - Math.floor(a), b - Math.floor(b)); if (h > 46 || e < .06) { fill(x, h - 4, z, x, h, z, M.lhHill); continue; } set(x, h, z, k < .3 ? (((a * 33 | 0) & 3) < 2 ? M.lhLavTop : M.lhHill) : k < .5 ? M.lhField : M.lhHill); fill(x, h - 4, z, x, h - 1, z, M.lhHill); continue; }
    if (x > 178) { set(x, h, z, M.lhField); set(x, h + 1, z, M.lhWheat); continue; }
    const u = ((rowU(x, z) % 5) + 5) % 5 | 0;
    if (u < 3) { set(x, h, z, M.dirt); if (u === 1) { set(x, h + 1, z, M.lhBush); set(x, h + 2, z, M.lhLav); } else set(x, h + 1, z, r < .5 ? M.lhBush : M.lhLav); if (u !== 1 && get(x, h + 1, z) === M.lhBush && rnd() < .5) set(x, h + 2, z, M.lhLav); }
    else { set(x, h, z, M.lhEarth); if (r < .07) set(x, h + 1, z, M.tallgrass); }
  }
  const SOFT = m => MATS[m].shape === 1, top = (x, z) => { let y = H - 1; while (y > 0 && (!get(x, y, z) || SOFT(get(x, y, z)))) y--; return y; };
  const cyp = (x, z, h, r) => { const y0 = top(x, z) + 1; fill(x, y0 - 1, z, x, y0 + 2, z, M.spruceLog); for (let y = 0; y < h; y++) { const t = y / h, q = r * Math.min(1, .55 + t * 2.2) * Math.pow(1 - t, .62) * 1.12; const R = Math.ceil(q); for (let a = -R; a <= R; a++) for (let b = -R; b <= R; b++) if (Math.hypot(a, b) < q + .18 + .35 * (rnd() - .5)) set(x + a, y0 + 1 + y, z + b, M.lhCyp); } };
  // cypress avenue on the left
  for (const [x, z, h, r] of [[88, 192, 27, 3.1], [91, 179, 24, 2.8], [92, 167, 26, 2.9], [92, 155, 22, 2.6], [93, 143, 24, 2.7], [94, 131, 21, 2.5], [95, 119, 21, 2.4], [74, 184, 23, 2.8], [76, 170, 25, 2.8], [77, 156, 21, 2.6], [79, 142, 22, 2.6]]) cyp(x, z, h, r);
  // farmhouse: main house, tower, low wing
  const B = Math.round(ht(HX + 12, HZ + 4)) + 1;
  for (let x = HX - 3; x < HX + 34; x++) for (let z = HZ - 4; z < HZ + 15; z++) { const inb_ = x >= HX - 1 && x < HX + 31 && z >= HZ - 1 && z < HZ + 12; if (inb_) { fill(x, B, z, x, B + 34, z, 0); fill(x, B - 6, z, x, B - 2, z, M.dirt); set(x, B - 1, z, z > HZ + 9 ? M.lhAsh : M.grass); } }
  const box = (x, z, w, d, h) => { fill(x, B, z, x + w - 1, B + h - 1, z + d - 1, M.lhStone); for (const a of [x, x + w - 1]) for (const b of [z, z + d - 1]) fill(a, B, b, a, B + h - 1, b, M.lhAsh); };
  const gableX = (x, z, w, d, y) => { const half = Math.ceil((d + 2) / 2); for (let i = 0; i < half; i++) { const a = z - 1 + i, b = z + d - i; if (a > b) break; for (let q = x - 1; q <= x + w; q++) { if (a === b) set(q, y + i, a, M.lhTileSlab); else { set(q, y + i, a, M.lhTileSt0); set(q, y + i, b, M.lhTileSt1); } } for (let k = a + 1; k < b; k++) fill(x, y + i, k, x + w - 1, y + i, k, M.lhStone); } };
  const winZ = (x, y, z, s = 1) => { fill(x, y, z, x + 1, y + 1 + (s > 1 ? 1 : 0), z, M.glassDark); fill(x - 1, y, z + (s > 0 ? 0 : 0), x - 1, y + 1 + (s > 1 ? 1 : 0), z, M.lhShut); fill(x + 2, y, z, x + 2, y + 1 + (s > 1 ? 1 : 0), z, M.lhShut); };
  const winX = (x, y, z) => { fill(x, y, z, x, y + 1, z, M.glassDark); fill(x, y, z - 1, x, y + 1, z - 1, M.lhShut); fill(x, y, z + 1, x, y + 1, z + 1, M.lhShut); };
  box(HX + 6, HZ, 17, 10, 10); gableX(HX + 6, HZ, 17, 10, B + 10); for (const q of [3, 8, 13]) winZ(HX + 6 + q - 1, B + 6, HZ + 9, 2); winZ(HX + 8, B + 2, HZ + 9, 2); winZ(HX + 18, B + 2, HZ + 9, 2); fill(HX + 13, B, HZ + 9, HX + 15, B + 3, HZ + 9, M.lhAsh); fill(HX + 14, B, HZ + 9, HX + 14, B + 2, HZ + 9, M.door); winX(HX + 6, B + 7, HZ + 4);
  fill(HX + 18, B + 12, HZ + 3, HX + 19, B + 18, HZ + 4, M.lhAsh);
  box(HX, HZ + 2, 7, 7, 17); winX(HX, B + 13, HZ + 5); winX(HX, B + 5, HZ + 5); winZ(HX + 3, B + 13, HZ + 8); winZ(HX + 3, B + 7, HZ + 8); for (let i = 0; i < 5; i++) for (let a = -1 + i; a <= 7 - i; a++) for (let b = -1 + i; b <= 7 - i; b++) { const e = a === -1 + i ? 2 : a === 7 - i ? 3 : b === -1 + i ? 0 : b === 7 - i ? 1 : -1; set(HX + a, B + 17 + i, HZ + 2 + b, a === 3 && b === 3 && i === 4 ? M.lhTileSlab : e < 0 ? M.lhTile : M['lhTileSt' + e]); }
  box(HX + 23, HZ + 1, 8, 8, 5); gableX(HX + 23, HZ + 1, 8, 8, B + 5); fill(HX + 26, B, HZ + 8, HX + 28, B + 2, HZ + 8, M.dark);
  for (let y = 0; y < 10; y++) for (let q = 20; q <= 22; q++) if (rnd() < (y > 6 ? .95 : q === 22 ? .8 : .25)) set(HX + q, B + y, HZ + 10, M.wistLeaf); for (let q = 9; q <= 22; q++) { if (rnd() < .9) set(HX + q, B + 9, HZ + 10, M.wistLeaf); if (rnd() < .35) set(HX + q, B + 8, HZ + 10, M.wistLeaf); }
  cyp(HX - 5, HZ + 5, 20, 2.3); cyp(HX + 34, HZ + 4, 23, 2.5); cyp(HX + 38, HZ - 2, 19, 2.3); cyp(HX + 3, HZ - 6, 19, 2.3);
  const olive = (x, z, s) => { const y = top(x, z) + 1; fill(x, y, z, x, y + 3, z, M.oakLog); set(x + 1, y + 3, z, M.oakLog); set(x - 1, y + 4, z, M.oakLog); blob(x, y + 5, z, s + 1, s - 1, s, M.lhOlive); };
  olive(166, 176, 4); olive(178, 168, 4); olive(128, 158, 3); olive(186, 182, 4);
  // low dry stone wall along the lane, hives on the right
  for (let i = 0; i < 46; i++) { const z = 205 - i * .8 | 0; for (let x = 120; x < 170; x++) if (lane(x, z) > 3.2 && lane(x, z) < 4.4 && x > 128) { const y = top(x, z); if (get(x, y, z) === M.lhStone || get(x, y, z) === M.stoneSlab) continue; fill(x, y + 1, z, x, y + 1, z, M.lhStone); if (h3(x, z, 3) < .25) set(x, y + 2, z, M.stoneSlab); } }
  for (const [x, z, a, b] of [[133, 207, 'A', 'B'], [136, 206, 'C', 'A'], [139, 205, 'B', 'C']]) { const y = G + 1; for (let p = -1; p < 3; p++) for (let q = -1; q < 2; q++) { fill(x + p, y, z + q, x + p, y + 4, z + q, 0); set(x + p, y - 1, z + q, M.grass); } set(x, y, z, M.spruce); set(x, y + 1, z, M['lhHive' + a]); set(x, y + 2, z, M['lhHive' + b]); set(x, y + 3, z, M.darkSlab); }
  // viaduct
  for (let x = V0; x <= V1; x++) for (let z = VZ - 2; z <= VZ + 2; z++) { const u = ((x - V0) % 12 + 12) % 12 - 5.5, a = Math.abs(u), top_ = VD - 4 - (a < 4.6 ? 4.6 - Math.sqrt(Math.max(0, 21.2 - a * a)) : 0); for (let y = 6; y <= VD; y++) if (a > 4.4 || y > top_ ) { if (get(x, y, z) && y < VD - 3) continue; set(x, y, z, y === VD || a > 4.4 && y % 6 === 0 ? M.lhAsh : M.lhStone); } if (Math.abs(z - VZ) === 2) set(x, VD + 1, z, M.sandstoneSlab); fill(x, VD + 2, z, x, VD + 7, z, 0); }
  // woods
  for (let i = 0; i < 2600; i++) { const x = 3 + rnd() * 250 | 0, z = 3 + rnd() * 190 | 0; if ((x > 40 && x < 226 && z > 100) || (Math.abs(z - VZ) < 7 && x > V0 - 4 && x < V1 + 4) || (z > VZ && z < 100 && x > 50 && x < 160 && rnd() < .8)) continue; const y = top(x, z); if ((get(x, y, z) !== M.grass && get(x, y, z) !== M.lhHill) || fbm(x * .05, z * .05, 88) < .47) continue; if (z > VZ && y > VD - 6 && x > V0 && x < V1) continue; if (rnd() < .22) cyp(x, z, 8 + rnd() * 6 | 0, 1.6); else blob(x, y + 3, z, 3, 3, 3, rnd() < .5 ? M.lhOlive : M.oakLeaf); }
  return { cams: { span: { p: [118.4, G + 7.6, 222.5], t: [125, G - 1.5, 122], f: 48, foc: 60, ap: .012, cx: 1700, cy: 960 } }, sun: { d: [-.80, .34, .22], c: [3.9, 2.65, 1.55], r: .025 }, sky: 5, fog: [.0044, .38, .52, .82], exp: .95, lamp: [1, .7, .35] };
};
