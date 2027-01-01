// Golden hour: a windmill over wheat fields, a pond with the low sun in it. The sails are drawn by the live look.
{
  const { T, P, fb, pn, ramp, sc, mod, add } = HDK;
  add('wg_wheat', (u, v) => { let c = null; for (let i = 0; i < 26; i++) { const b = .03 + .94 * h3(i, 1, 1495), HH = .68 + .31 * h3(i, 2, 1495), t = (1 - v) / HH; if (t > 1) continue; const x = b + (h3(i, 3, 1495) - .5) * .22 * t * t, w = t > .6 ? .036 * (1 - Math.abs(t - .8) * 3) * (.75 + .25 * Math.sin(t * 90)) : .010; if (Math.abs(u - x) < w) c = sc(ramp(P('c6a53a ead066 fff6b8'), h3(i, 4, 1495)), .55 + .55 * t); } return c ? [...c, 255, 1] : [200, 160, 60, 0, 0]; });
  mat('wgWheat', 'wg_wheat', { type: 1, shape: 1 });
  add('wg_field', (u, v) => { const n = pn(u * 24, v * 24, 24, 24, 1501), m = fb(u, v, 6, 1503, 4); return [...sc([226, 196, 88], .6 + n * .4 + m * .25), 255, n * 2]; });
  add('wg_path', (u, v) => { const n = fb(u, v, 5, 1521, 4), g = pn(u * 18, v * 18, 18, 18, 1523), p = g > .68 ? 1 : 0; return [...sc(p ? [190, 180, 160] : [176, 146, 100], .72 + n * .45), 255, p * 1.4 + n]; }); mat('wgPath', 'dirt', { top: 'wg_path' }); MATS[M.wgPath].vary = 1;
  mat('wgField', 'dirt', { top: 'wg_field' });
  add('wg_wall', (u, v) => { const n = fb(u, v, 5, 1511, 4), c = Math.abs(fb(u, v, 3, 1513, 3) - .5) < .008 ? .84 : 1; return [...sc([238, 226, 202], (.84 + n * .22) * c), 255, n * .7]; });
  mat('wgWall', 'wg_wall'); MATS[M.wgWall].vary = 1;
}
SCENES['windmill-gold'] = function () {
  SEED = 11; const G = 33, MX = 144, MZ = 152, HX = 184, HZ = 142;
  const seg = (px, pz, a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], t = clamp(((px - a[0]) * dx + (pz - a[1]) * dz) / (dx * dx + dz * dz), 0, 1); return Math.hypot(px - a[0] - t * dx, pz - a[1] - t * dz); };
  const PATH = [[114, 232], [119, 206], [124, 192], [134, 178], [140, 170], [144, 160]], P2 = [[139, 170], [158, 162], [176, 157], [188, 153]], P3 = [[134, 178], [118, 160], [108, 138], [112, 112], [104, 84], [112, 50]];
  const along = (x, z, L) => { let d = 99; for (let i = 0; i < L.length - 1; i++) d = Math.min(d, seg(x, z, L[i], L[i + 1])); return d; };
  const path = (x, z) => Math.min(along(x, z, PATH), along(x, z, P2), along(x, z, P3) + .4) + (vn(x * .4, z * .4, 3) - .5) * 1.1;
  const pond = (x, z) => Math.hypot((x - 89) / 17, (z - 184) / 15) + (fbm(x * .08, z * .08, 31) - .5) * .5;
  const ht = (x, z) => {
    const back = sstep(118, 20, z), side = Math.max(sstep(64, 6, x), sstep(198, 250, x)), q = Math.max(back, side);
    let h = G + 4.2 * sstep(21, 9, Math.hypot(x - MX, z - MZ)) + 2.2 * sstep(20, 11, Math.hypot(x - HX, (z - HZ) * 1.1));
    h += q * (6 + 20 * fbm(x * .016 + 3, z * .02, 9)) + back * back * 20 * ridge(x * .009 + 1.3, z * .008, 41);
    h += 1.6 * (fbm(x * .03, z * .03, 7) - .5) * sstep(.02, .2, q + .05); return h;
  };
  const field = (x, z) => { const a = x * .035 + .3 * vn(x * .02, z * .02, 5) + z * .012, b = z * .045 - x * .01 + .5 * vn(x * .02, z * .02, 6); return [Math.floor(a), Math.floor(b), Math.min(a - Math.floor(a), 1 - a + Math.floor(a)) / .035, Math.min(b - Math.floor(b), 1 - b + Math.floor(b)) / .045]; };
  const hedge = [];
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) {
    const p = pond(x, z); let h = ht(x, z); if (p < 1.12) h = Math.min(h, p < 1 ? G - 1 - 4 * (1 - p) : G); h = clamp(h | 0, 6, H - 10);
    for (let y = 0; y < h; y++) set(x, y, z, y > h - 4 ? M.dirt : M.stone);
    if (p < 1) { set(x, h, z, M.sand); for (let y = h + 1; y <= G - 1; y++) set(x, y, z, y === G - 1 ? M.water : M.waterFull); continue; }
    const d = path(x, z), md = Math.hypot(x - MX, z - MZ), hd = Math.hypot(x - HX, z - HZ - 2), f = field(x, z), e = Math.min(f[2], f[3]), k = h3(f[0], f[1], 77), far = z < 112 || x < 52 || x > 212;
    if (d < 1.9) { set(x, h, z, M.wgPath); continue; }
    const verge = d < 3.6 || p < 1.45 || md < 13 || hd < 16 || e < 1.1;
    if (verge) { set(x, h, z, M.grass); const r = rnd(); if (r < .22) set(x, h + 1, z, M.tallgrass); else if (r < .25) set(x, h + 1, z, M.flowerY); else if (r < .27) set(x, h + 1, z, M.flowerB); if (e < .7 && far && vn(x * .09, z * .09, 15) > .42) hedge.push([x, h, z]); continue; }
    if (far && k > .62) { set(x, h, z, k > .8 ? M.grass : M.soil); if (k > .8 && rnd() < .1) set(x, h + 1, z, M.tallgrass); continue; }
    set(x, h, z, M.wgField); set(x, h + 1, z, M.wgWheat);
  }
  const top = (x, z) => { let y = H - 1; while (y > 0 && (!get(x, y, z) || MATS[get(x, y, z)].shape === 1)) y--; return y; };
  // hedges and field trees on the far hills
  for (const [x, h, z] of hedge) if (rnd() < .5) { const r = rnd(); if (r < .09) { const n = 3 + rnd() * 3 | 0; fill(x, h + 1, z, x, h + n, z, M.oakLog); blob(x, h + n + 1, z, 3, 3, 3, rnd() < .25 ? M.goldLeaf : M.oakLeaf); } else if (r < .5) blob(x, h + 1, z, 1, 1, 1, M.oakLeaf); }
  // windmill
  const my = 38, oct = (x, z, r) => Math.max(Math.abs(x), Math.abs(z), (Math.abs(x) + Math.abs(z)) * .7071) <= r;
  for (let x = -12; x <= 12; x++) for (let z = -12; z <= 12; z++) for (let y = 0; y < 50; y++) set(MX + x, my + y, MZ + z, 0);
  for (let x = -9; x <= 9; x++) for (let z = -9; z <= 9; z++) if (oct(x, z, 9)) { set(MX + x, my - 1, MZ + z, M.grass); fill(MX + x, my - 5, MZ + z, MX + x, my - 2, MZ + z, M.dirt); }
  for (let y = -4; y <= 23; y++) { const r = y < 7 ? 8.2 - Math.max(y, 0) * .07 : 7.3 - (y - 7) * .125; for (let x = -9; x <= 9; x++) for (let z = -9; z <= 9; z++) if (oct(x, z, r)) { const edge = !oct(x - 1, z, r) || !oct(x + 1, z, r) || !oct(x, z - 1, r) || !oct(x, z + 1, r); if (!edge && y > 0) continue; set(MX + x, my + y, MZ + z, y < 7 ? (h3(x + y, z, 8) > .4 ? M.cobble : M.brick) : y === 7 || y === 15 || y === 23 ? M.spruceLog : M.wgWall); } }
  for (let x = -10; x <= 10; x++) for (let z = -10; z <= 10; z++) if (oct(x, z, 9.7) && !oct(x, z, 7.3)) { set(MX + x, my + 8, MZ + z, M.darkSlab); const ed = !oct(x - 1, z, 9.7) || !oct(x + 1, z, 9.7), ez = !oct(x, z - 1, 9.7) || !oct(x, z + 1, 9.7); if (ed || ez) { set(MX + x, my + 8, MZ + z, M.dark); set(MX + x, my + 9, MZ + z, ed && !ez ? M.fenceZ : ez && !ed ? M.fenceX : M.post); } }
  for (const s of [-4, 4]) { fill(MX + s, my, MZ + 9, MX + s, my + 7, MZ + 9, M.post); fill(MX - 9, my, MZ + s, MX - 9, my + 7, MZ + s, M.post); }
  fill(MX - 1, my, MZ + 8, MX + 1, my + 3, MZ + 8, M.spruceLog); fill(MX, my, MZ + 8, MX, my + 2, MZ + 8, M.door); set(MX - 2, my + 3, MZ + 9, M.post); set(MX - 2, my + 2, MZ + 9, M.lantern); set(MX + 2, my + 3, MZ + 9, M.post); set(MX + 2, my + 2, MZ + 9, M.lantern);
  const win = (y, r) => { fill(MX - 1, my + y, MZ + r, MX + 1, my + y + 3, MZ + r, M.dark); fill(MX, my + y + 1, MZ + r, MX, my + y + 2, MZ + r, M.window); fill(MX - r, my + y, MZ - 1, MX - r, my + y + 3, MZ + 1, M.dark); fill(MX - r, my + y + 1, MZ, MX - r, my + y + 2, MZ, M.window); };
  win(9, 7); win(17, 6);
  // cap: a small gabled roof, ridge running front to back
  for (let i = 0; i < 7; i++) { const a = 6 - i; for (let z = -8; z <= 8; z++) { if (a === 0) { set(MX, my + 24 + i, MZ + z, M.roofRed); continue; } for (let x = -a + 1; x < a; x++) set(MX + x, my + 24 + i, MZ + z, Math.abs(z) > 6 ? 0 : M.spruce); set(MX - a, my + 24 + i, MZ + z, M.roofRedSt2); set(MX + a, my + 24 + i, MZ + z, M.roofRedSt3); } }
  fill(MX, my + 26, MZ + 5, MX, my + 26, MZ + 9, M.spruceLog);
  // farmhouse, barn, well
  const hy = (ht(HX, HZ) | 0) + 1; const clear = (x, z, w, d, y) => { for (let i = -2; i < w + 2; i++) for (let k = -2; k < d + 2; k++) { fill(x + i, y, z + k, x + i, y + 22, z + k, 0); for (let q = y - 1; q > y - 6; q--) set(x + i, q, z + k, q === y - 1 ? M.grass : M.dirt); } };
  clear(HX - 8, HZ - 6, 17, 11, hy); cabin(HX - 8, hy, HZ - 6, 17, 11, 'x', { h: 6, wall: M.wgWall, chim: [12, 3], door: [8, 10, 0, 1] });
  // big oak by the pond, a second one further back
  const tree = (x, z, h, s, leaf) => bigTree(x, top(x, z) + 1, z, h, s, M.oakLog, leaf || M.oakLeaf);
  tree(72, 170, 19, 1.55); tree(48, 146, 12, 1.1); tree(60, 126, 10, 1); tree(202, 128, 12, 1.2); tree(168, 118, 9, .9); tree(214, 160, 13, 1.25); tree(122, 104, 9, .9, M.goldLeaf); tree(88, 112, 9, .9);
  // fence and lanterns along the path, hay in front
  for (const [L, s] of []) for (let i = 1; i < 5; i++) { const a = L[i], b = L[i + 1] || L[i]; for (let k = 0; k < 1; k += .06) { const x = lerp(a[0], b[0], k) - 4 | 0, z = lerp(a[1], b[1], k) | 0; if (z > 200 || pond(x, z) < 1.05 || path(x, z) < 1.9) continue; const y = top(x, z) + 1; if (MATS[get(x, y - 1, z)].shape) continue; set(x, y, z, M.fenceZ); } }
  const hay = (x, y, z) => fill(x, y, z, x + 1, y + 1, z + 1, M.hay);
  const hp = (x, z, o) => { const y = top(x + 2, z + 1) + 1; for (let i = -2; i < 8; i++) for (let k = -2; k < 5; k++) { set(x + i, y - 1, z + k, M.grass); fill(x + i, y, z + k, x + i, y + 3, z + k, 0); } for (const [a, b, c] of o) hay(x + a, y + b, z + c); };
  hp(128, 198, [[0, 0, 0], [2, 0, 0], [4, 0, 1], [1, 2, 0], [3, 2, 1], [0, 0, 2]]); hp(160, 178, [[0, 0, 0], [3, 0, 1], [1, 2, 0]]);
  lampPost(125, top(125, 200) + 1, 200, 4, -1, 0); lampPost(138, top(138, 166) + 1, 166, 4, 1, 0); lampPost(110, top(110, 178) + 1, 178, 4, -1, 0);
  // little jetty and a rowing boat
  for (let x = 92; x <= 104; x++) for (const z of [176, 177]) if (pond(x, z) < 1.1) { set(x, G, z, M.slab); for (let y = G + 1; y < G + 4; y++) set(x, y, z, 0); if (x % 4 === 0) { fill(x, G - 4, 178, x, G, 178, M.spruceLog); set(x, G + 1, 178, x === 92 ? M.lantern : 0); } }
  for (let x = 84; x <= 89; x++) for (let z = 182; z <= 184; z++) { const end = x === 84 || x === 89, mid = z === 183; if (end && !mid) continue; set(x, G, z, end ? M.spruce : !mid ? M.darkSlab : x === 86 ? M.slab : 0); }
  for (let i = 0; i < 26; i++) { const x = 72 + rnd() * 34 | 0, z = 168 + rnd() * 32 | 0; if (get(x, G - 1, z) === M.water && !get(x, G, z) && pond(x, z) > .6) set(x, G, z, M.lily); }
  return { cams: { span: { p: [112.3, 39.6, 214.4], t: [129, 53.5, 116], f: 48, foc: 70, ap: .012, cx: 1700, cy: 1010 } }, sun: { d: [-.42, .29, -1], c: [4.2, 2.3, .95], r: .025 }, sky: 2, fog: [.0026, .62, .40, .26], exp: 1.15, lamp: [1, .6, .25] };
};
