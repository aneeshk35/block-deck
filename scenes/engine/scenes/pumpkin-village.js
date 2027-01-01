const MAT0 = mat;
// An autumn village square at dusk: a giant carved pumpkin, market stalls, crooked timber houses, a harvest moon behind the clock tower.
{
  const { T, P, fb, pn, ramp, sc, mod, add } = HDK;
  // the engine holds 255 materials: put these in the places of neon tubes this world doesn't use
  const spare = Object.keys(M).filter(k => /^n(Pink|Blue|Cyan|Green|Red|Purple|Orange|White|Yellow)[XYZ]?$/.test(k)), mat = (n, side, o) => { const k = M[spare.pop()]; MAT0(n, side, o); MATS[k] = MATS.pop(); M[n] = k; };
  add('pv_wall', (u, v) => { const n = fb(u, v, 5, 2511, 4), c = Math.abs(fb(u, v, 3, 2513, 3) - .5) < .009 ? .8 : 1; return [...sc([226, 204, 168], (.78 + n * .3) * c), 255, n * .8]; });
  for (const [n, c] of [['pvCream', [1, 1, 1]], ['pvOchre', [1.02, .78, .5]], ['pvRose', [.95, .68, .6]], ['pvSage', [.72, .8, .68]]]) { add(n, (u, v) => { const a = T.pv_wall(u, v); return [a[0] * c[0], a[1] * c[1], a[2] * c[2], 255, a[4]]; }); mat(n, n); MATS[M[n]].vary = 1; }
  add('pv_jack', (u, v) => { const b = T.pumpkin(u, v), U = Math.abs(u - .5), eye = v > .24 && v < .46 && Math.abs(U - .21) < (v - .22) * .62, nose = v > .46 && v < .58 && U < (v - .46) * .6, mo = U < .36 && v > .62 + .16 * (.36 - U) * 0 - .1 * (U > .26 ? 1 : 0) && v < .82 - U * .25 && !(v < .69 && Math.abs(U - .1) < .05) && !(v > .75 && U < .06); return eye || nose || mo ? [255, 208 - 30 * U, 96, 255, 0] : [Math.min(184, b[0] * .84), b[1] * .78, b[2] * .6, 255, b[4]]; });
  mat('pvJack', 'pv_jack', { top: 'pumpkin', bot: 'pumpkin', em: 11, shape: shape([[1, 0, 1, 15, 13, 15], [7, 13, 7, 9, 15, 9]]) });
  mat('pvPump', 'pumpkin', { shape: shape([[1, 0, 1, 15, 12, 15], [7, 12, 7, 9, 15, 9]]) }); mat('pvSmall', 'pumpkin', { shape: shape([[4, 0, 4, 12, 7, 12], [7, 7, 7, 9, 10, 9]]) });
  add('pv_litter', (u, v) => { for (let i = 0; i < 16; i++) { const x = h3(i, 1, 2521), y = h3(i, 2, 2521), a = h3(i, 3, 2521) * 6.28, dx = u - x, dy = v - y, l = dx * Math.cos(a) + dy * Math.sin(a), w = -dx * Math.sin(a) + dy * Math.cos(a); if (Math.abs(l) < .085 && Math.abs(w) < .05 * (1 - (l / .085) ** 2)) return [...sc(ramp(P('a8321a dd6a22 f0a63a'), h3(i, 4, 2521)), .8 + .3 * h3(i, 5, 2521)), 255, 1]; } return [0, 0, 0, 0]; });
  mat('pvLitter', 'pv_litter', { type: 1, shape: S_THIN }); MATS[M.pvLitter].vary = 0;
  add('pv_wet', (u, v) => { const a = T.cobble(u, v); return [a[0] * .52, a[1] * .53, a[2] * .6, 255, a[4] * .5]; }); mat('pvWet', 'pv_wet', { type: 3 });
  add('pv_sett', (u, v) => { const a = T.cobble(u, v); return [a[0] * .86, a[1] * .78, a[2] * .74, 255, a[4]]; }); mat('pvSett', 'pv_sett'); MATS[M.pvSett].vary = 1;
  add('pv_bulb', () => [255, 206, 128, 255, 0]); mat('pvBulb', 'pv_bulb', { em: 7, shape: shape([[6, 7, 6, 10, 12, 10]]) }); mat('pvCord', 'darkPlank', { shape: shape([[0, 12, 7, 16, 13, 9]]) });
  add('pv_aw', (u, v) => [...sc([226, 84, 20], .8 + .3 * fb(u, v, 7, 2533)), 255, 0]); mat('pvAw', 'pv_aw', { shape: S_SLAB }); mat('pvAwF', 'pv_aw', { em: .45, area: 3 }); mat('pvAwC', 'c_cream', { em: .32, area: 3 }); add('pv_glow', (u, v) => [255, 176 + 30 * fb(u, v, 2, 2551, 2), 66 + 30 * fb(u, v, 2, 2553, 2), 255, 0]); mat('pvGlow', 'pv_glow', { em: 9 }); mat('pvAwW', 'c_cream', { shape: S_SLAB });
  add('pv_face', (u, v) => { const n = fb(u, v, 3, 2541, 3); return [255, 214 + n * 20, 132 + n * 30, 255, 0]; }); mat('pvClock', 'pv_face', { em: 4 });
}
SCENES['pumpkin-village'] = function () {
  SEED = 31; const G = 24;
  const ht = (x, z) => { const s = Math.max(sstep(84, 20, x), sstep(178, 240, x)), b = sstep(96, 20, z); return G + s * (10 + 22 * fbm(x * .03, z * .03, 9)) + b * (8 + 50 * ridge(x * .012 + .7, z * .014, 43)) + 3 * fbm(x * .06, z * .06, 4) * Math.max(s, b); };
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = clamp(ht(x, z) | 0, 4, H - 20); fill(x, 0, z, x, h - 4, z, M.stone); fill(x, Math.max(0, h - 3), z, x, h - 1, z, M.dirt); set(x, h, z, M.grass);
    if (x > 84 && x < 178 && z > 96) { const w = fbm(x * .075, z * .1, 61) + (h3(x, z, 5) - .5) * .05, r = h3(x, z, 6); set(x, G, z, w > .60 ? M.pvWet : r < .12 ? M.brick : r < .3 ? M.cobble : M.pvSett); if (rnd() < .10 + .25 * sstep(.45, .7, fbm(x * .09, z * .09, 71))) set(x, G + 1, z, M.pvLitter); } else if (rnd() < .1) set(x, h + 1, z, M.tallgrass); }
  const top = (x, z) => { let y = H - 1; while (y > 0 && (!get(x, y, z) || MATS[get(x, y, z)].type === 1)) y--; return y; };
  // timber house with its gable to the square. face: 'z' looks to +z, 'x' to +x, 'n' to -x. (x,z) = front corner, w across, d deep
  const house = (x, z, w, d, fl, wall, roof, face, o = {}) => {
    const y0 = G + 1, put = (s, y, l, m) => face === 'z' ? set(x + s, y, z - l, m) : face === 'x' ? set(x - l, y, z + s, m) : set(x + l, y, z + s, m);
    const stL = face === 'z' ? 2 : 0, stR = face === 'z' ? 3 : 1, FH = 5, top_ = y0 + fl * FH, beam = M.spruceLog;
    for (let l = -3; l < d + 2; l++) for (let s = -2; s < w + 2; s++) for (let y = y0; y < y0 + 30; y++) if (l >= 0) put(s, y, l, 0);
    for (let f = 0; f < fl; f++) { const j = f > 0 ? 1 : 0, yb = y0 + f * FH; for (let l = -j; l < d; l++) for (let s = 0; s < w; s++) { const ed = s === 0 || s === w - 1 || l === -j || l === d - 1; for (let y = 0; y < FH; y++) { if (!ed) { if (y === 0) put(s, yb, l, M.dark); continue; } const post = (s === 0 || s === w - 1) && (l === -j || l === d - 1 || l % 4 === 0) || (l === -j && s % 4 === 0); let m = y === 0 ? (f ? M.spruceLog : M.cobble) : post ? beam : f === 0 && !o.plain ? M.brick : wall;
        const col = l === -j ? s % 4 : l % 4, inn = l === -j ? s > 0 && s < w - 1 : l > 0 && l < d - 1; if (inn && y >= 2 && y <= 3 && (col === 2 || (col === 1 && w > 9)) && h3(x + s - (col === 1 ? 0 : 1) + (l > 0 ? l : 0) * 3, z + f * 7, 14) > .22) m = M.window; put(s, yb + y, l, m); } } }
    const ds = o.door ?? 2; for (let y = 1; y <= 3; y++) for (let s = ds - 1; s <= ds + 1; s++) put(s, y0 + y - 1, 0, y === 3 || s !== ds ? beam : M.door); put(ds, y0 + 1, 0, M.door); put(ds + 2, y0 + 2, -1, M.lantern); put(ds + 2, y0 + 3, -1, M.post);
    // steep roof, two blocks up for each step in
    const half = Math.ceil((w + 2) / 2); for (let i = 0; i < half; i++) { const a = -1 + i, b = w - i, yy = top_ + i * 2 - 1; for (let l = -2; l <= d; l++) { if (a > b) break; for (const [s, st] of a === b ? [[a, stL]] : [[a, stL], [b, stR]]) { put(s, yy, l, M[roof]); put(s, yy + 1, l, M[roof + 'St' + st]); } } for (const l of [-1, d - 1]) for (let s = a + 1; s < b; s++) for (const k of [0, 1]) put(s, yy + k, l, s === (w - 1) / 2 || (k === 0 && i % 2 === 1) ? beam : wall); }
    const mid = (w - 1) / 2 | 0; for (const s of [mid, mid + 1 - (w & 1)]) for (const y of [1, 2]) put(s, top_ + y, -1, M.window);
    if (o.ch) { const [cs, cl] = o.ch; for (let a = 0; a < 2; a++) for (let b = 0; b < 2; b++) for (let y = top_; y < top_ + half * 2 + 2; y++) put(cs + a, y, cl + b, M.brick); }
  };
  // back row, left row, right row
  house(96, 122, 9, 12, 2, M.pvOchre, 'roofRed', 'z', { ch: [1, 6] }); house(126, 118, 11, 12, 2, M.pvCream, 'roofGrey', 'z', { door: 3, ch: [7, 4] }); house(139, 124, 9, 14, 3, M.pvRose, 'roofRed', 'z', { door: 6 }); house(150, 120, 11, 12, 2, M.pvSage, 'roofBlue', 'z', { ch: [2, 5] });
  house(164, 128, 9, 12, 2, M.pvCream, 'roofRed', 'n', { ch: [1, 4] }); house(166, 139, 11, 12, 3, M.pvOchre, 'roofGrey', 'n', { door: 5 }); house(163, 152, 9, 13, 2, M.pvRose, 'roofRed', 'n', { ch: [6, 3] }); house(165, 163, 11, 13, 2, M.pvCream, 'roofBlue', 'n', {});
  house(90, 128, 11, 12, 2, M.pvCream, 'roofBlue', 'x', {}); house(88, 141, 9, 12, 3, M.pvSage, 'roofRed', 'x', { ch: [5, 3] }); house(90, 152, 11, 12, 2, M.pvOchre, 'roofGrey', 'x', { door: 5 });
  // clock tower behind the gap
  { const tx = 111, tz = 96, h = 33; for (let y = 0; y < h; y++) for (let x = 0; x < 9; x++) for (let z = 0; z < 9; z++) { const c = (x === 0 || x === 8) && (z === 0 || z === 8), e = x === 0 || x === 8 || z === 0 || z === 8; if (e) set(tx + x, G + 1 + y, tz + z, c ? M.cobble : y % 11 === 10 ? M.spruceLog : M.brick); }
    for (let x = -1; x <= 9; x++) for (let z = -1; z <= 9; z++) if (x < 0 || x > 8 || z < 0 || z > 8) set(tx + x, G + h, tz + z, M.dark);
    for (let i = 0; i < 6; i++) for (let k = 0; k < 3; k++) { const a = -1 + i, b = 9 - i; for (let x = a; x <= b; x++) for (let z = a; z <= b; z++) if (x === a || x === b || z === a || z === b) set(tx + x, G + 1 + h + i * 3 + k, tz + z, M.roofGrey); } fill(tx + 4, G + h + 18, tz + 4, tx + 4, G + h + 22, tz + 4, M.post);
    for (let x = -3; x <= 3; x++) for (let y = -3; y <= 3; y++) if (Math.hypot(x, y) < 3.4) set(tx + 4 + x, G + 27 + y, tz + 9, Math.hypot(x, y) > 2.9 ? M.spruceLog : M.pvClock); for (const [x, y] of [[0, 0], [0, 1], [0, 2], [1, 0]]) set(tx + 4 + x, G + 27 + y, tz + 9, M.dark);
    for (const y of [6, 16]) for (const x of [3, 5]) fill(tx + x, G + y, tz + 8, tx + x, G + y + 3, tz + 8, M.window); }
  // the giant pumpkin
  { const cx = 134, cy = G + 7, cz = 166, rx = 7.6, ry = 5.6, rz = 6.4; fill(cx - 8, G + 1, cz - 7, cx + 8, G + 1, cz + 7, M.spruce); for (const s of [-8, 8]) fill(cx + s, G + 1, cz - 7, cx + s, G + 1, cz + 7, M.spruceLog); fill(cx - 8, G + 1, cz + 7, cx + 8, G + 1, cz + 7, M.dark);
    const IN = (x, y, z, k = 1) => { const a = Math.atan2(x / rx, z / rz), rib = 1 - .07 * Math.pow(Math.abs(Math.cos(a * 5)), 6); return (Math.abs(x) / rx) ** 2.4 + (Math.abs(y) / ry) ** 2.5 + (Math.abs(z) / rz) ** 2.4 < (k * rib) ** 2.4; };
    const FACE = ['...............', '...............', '...#.......#...', '..###.....###..', '..####...####..', '.......#.......', '......###......', '..#.........#..', '..###.#.#.###..', '...#########...', '.....##.##.....'];
    for (let x = -8; x <= 8; x++) for (let y = -6; y <= 6; y++) { let f = 9; while (f > 0 && !IN(x, y, f)) f--; for (let z = -8; z <= f; z++) if (IN(x, y, z)) set(cx + x, cy + y, cz + z, M.pumpkin); const row = FACE[5 - y]; if (row && row[x + 7] === '#' && f > 0) { set(cx + x, cy + y, cz + f, 0); set(cx + x, cy + y, cz + f - 1, M.pvGlow); if (!IN(x, y, f - 1)) set(cx + x, cy + y, cz + f - 1, M.pvGlow); } }
    for (let i = 0; i < 4; i++) fill(cx + (i > 1 ? 1 : 0), cy + 5 + i, cz - 1, cx + 1 + (i > 2 ? 1 : 0), cy + 5 + i, cz, M.jungleLog || M.oakLog); blob(cx - 3, cy + 6, cz + 1, 2, 1, 2, M.oakLeaf); }
  const pk = (x, z, m = M.pvJack, y = G + 1) => set(x, y, z, m);
  for (const [x, z, k] of [[124, 173, 1], [123, 171, 0], [125, 175, 2], [144, 173, 1], [145, 171, 0], [143, 175, 2], [131, 176, 1], [137, 177, 1], [139, 176, 2], [129, 177, 2]]) pk(x, z, [M.pvPump, M.pvJack, M.pvSmall][k]);
  // market stalls
  const stall = (x, z, w, a) => { for (const px of [x, x + w]) { fill(px, G + 1, z, px, G + 6, z, M.post); fill(px, G + 1, z - 4, px, G + 6, z - 4, M.post); } for (let i = 0; i <= w; i++) { set(x + i, G + 2, z, M.darkSlab); set(x + i, G + 1, z, M.spruce); for (let k = -5; k <= 1; k++) set(x + i, G + 6 + (k < -1 ? 1 : 0) + (k < -3 ? 1 : 0), z + k, (i + a) % 2 ? M.pvAw : M.pvAwW); set(x + i, G + 6, z + 2, (i + a) % 2 ? M.pvAwF : M.pvAwC); const r = rnd(); if (i && i < w) set(x + i, G + 3, z - 1 + 0, 0), set(x + i, G + 2, z - 1, r < .35 ? M.pvPump : r < .6 ? M.pvSmall : r < .8 ? M.hay : M.c_red), set(x + i, G + 1, z - 1, M.spruce); } for (const px of [x + 1, x + w - 1]) set(px, G + 5, z, M.lantern); };
  stall(104, 156, 7, 0); stall(113, 143, 7, 1); stall(146, 138, 7, 0); stall(145, 171, 8, 1);
  for (const [x, z] of [[101, 150], [112, 143], [155, 141], [150, 181]]) { set(x, G + 1, z, M.hay); set(x, G + 2, z, M.pvJack); set(x + 1, G + 1, z + 1, M.pvPump); }
  // the old tree on the left, lanterns in it, pumpkins round it
  for (let x = 92; x <= 108; x++) for (let z = 168; z <= 184; z++) if (Math.hypot(x - 100, z - 176) < 6.3) { set(x, G + 1, z, Math.hypot(x - 100, z - 176) > 5.3 ? M.cobble : M.grass); if (rnd() < .5 && Math.hypot(x - 100, z - 176) < 5.3) set(x, G + 2, z, M.pvLitter); }
  bigTree(99, G + 2, 175, 17, 1.35, M.spruceLog, M.redLeaf); bigTree(70, top(70, 190) + 1, 190, 14, 1.3, M.spruceLog, M.goldLeaf);
  for (const [x, z, n] of [[104, 180, 5], [108, 176, 4], [96, 182, 6], [105, 171, 3], [110, 182, 4]]) { let y = H - 1; while (y > G && get(x, y, z) !== M.redLeaf) y--; while (get(x, y, z) && y > G) y--; if (y < G + 6) continue; for (let i = 0; i < n && y - i > G + 6; i++) set(x, y - i, z, M.post); set(x, y - Math.min(n, y - G - 7), z, M.lantern); }
  for (const [x, z, m] of [[103, 180, 'pvJack'], [101, 181, 'pvPump'], [105, 178, 'pvPump'], [98, 181, 'pvJack'], [106, 176, 'pvJack']]) pk(x, z, M[m], G + 2); for (const [x, z, m] of [[108, 184, 'pvJack'], [110, 185, 'pvSmall'], [107, 187, 'pvPump'], [111, 187, 'pvJack'], [104, 187, 'pvSmall'], [103, 186, 'pvPump']]) pk(x, z, M[m]);
  fill(112, G + 1, 182, 113, G + 2, 183, M.hay); pk(112, 183, M.pvJack, G + 3);
  // right front: barrels of hay and pumpkins
  fill(147, G + 1, 186, 149, G + 1, 187, M.hay); set(149, G + 2, 187, M.hay); pk(148, 187, M.pvJack, G + 2); pk(146, 188, M.pvPump); pk(145, 187, M.pvSmall); pk(149, 187, M.pvPump, G + 3);
  // lamp posts and strings of lights
  for (const [x, z, d] of [[120, 158, 1], [149, 158, -1], [117, 171, 1]]) lampPost(x, G + 1, z, 5, d, 0);
  for (let z = 126; z < 176; z += 9) { for (const [x, d] of [[92, 1], [160, -1]]) if (!get(x, G + 1, z) && !get(x + d, G + 1, z)) lampPost(x, G + 1, z, 4, d, 0); }
  for (const [x, z, m] of [[101, 190, 'pvPump'], [102, 191, 'pvJack'], [99, 192, 'pvSmall'], [110, 191, 'pvPump'], [113, 189, 'pvJack'], [115, 191, 'pvSmall'], [141, 179, 'pvJack'], [126, 180, 'pvSmall'], [122, 177, 'pvPump'], [120, 176, 'pvJack']]) pk(x, z, M[m]);
  const str = (x0, x1, y, sag, z) => { for (let x = x0; x <= x1; x++) { const k = (x - x0) / (x1 - x0), yy = Math.round(y - sag * 4 * k * (1 - k)); if (!get(x, yy, z)) set(x, yy, z, M.pvCord); if ((x - x0) % 3 === 1 && !get(x, yy - 1, z)) set(x, yy - 1, z, M.pvBulb); } };
  str(91, 163, G + 15, 4, 155); str(90, 165, G + 14, 3, 143); str(90, 164, G + 13, 3, 131);
  // trees beyond the roofs
  for (let i = 0; i < 1500; i++) { const x = 3 + rnd() * 250 | 0, z = 3 + rnd() * 215 | 0; if (x > 74 && x < 182 && z > 90) continue; const y = top(x, z); if (get(x, y, z) !== M.grass || fbm(x * .05, z * .05, 88) < .42) continue; let ok = true; for (let a = -3; a <= 3 && ok; a += 1) for (let b = -3; b <= 3; b++) if (get(x + a, y + 3, z + b)) { ok = false; break; } if (!ok) continue; if (rnd() < .6) spruce(x, y + 1, z, 8 + rnd() * 9 | 0, false); else { const n = 4 + rnd() * 3 | 0; fill(x, y + 1, z, x, y + n, z, M.oakLog); blob(x, y + n + 2, z, 4, 3, 4, rnd() < .5 ? M.goldLeaf : M.redLeaf); } }
  return { cams: { span: { p: [126.4, G + 5.2, 199.5], t: [127.5, G + 19, 99], f: 50, foc: 34, ap: .012, cx: 1700, cy: 980 } }, sun: { d: [-.30, .36, -1], c: [1.5, .78, .46], r: .03 }, sky: 1, fog: [.0035, .22, .13, .26], exp: 1.12, lamp: [1, .56, .2] };
};
