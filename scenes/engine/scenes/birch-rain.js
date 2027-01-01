// A birch wood in the rain at dusk, a small cabin with its lights on, a pond and puddles.
{
  const { T, P, fb, pn, leaves, sc, ss, add } = HDK;
  add('birchA', (u, v) => { const n = fb(u, v, 5, 811, 4), m = pn(u * 2, v * 8, 2, 8, 813) * .8 + pn(u * 9, v * 16, 9, 16, 815) * .2, q = fb(u, v, 3, 817, 3, 1), k = m > .745 ? 1 : 0, f = fb(u, v, 2, 819, 3, 30); return [...sc(k ? [46, 43, 41] : [226, 221, 208], (k ? .9 : .74) + n * .2 + f * .14 - (q > .62 ? .12 : 0)), 255, k ? 0 : 1 + f * .5]; }); mat('birchA', 'birchA', { top: 'oakTop' }); MATS[M.birchA].vary = 1;
  add('birchLeaf', leaves(P('4f7a22 7aa032 a3c246 cfe070'), 70, .095, .6, 821, .75)); mat('birchLeaf', 'birchLeaf', { type: 1 }); MATS[M.birchLeaf].vary = 1;
  add('yelLeaf', leaves(P('9a7a14 cda222 e8c63c f7e27a'), 70, .095, .6, 823, .75)); mat('yelLeaf', 'yelLeaf', { type: 1 }); MATS[M.yelLeaf].vary = 1;
  { const f = leaves(P('b98a1a e0b83a f2dc78'), 22, .058, .62, 825, .5); add('fallen', (u, v) => { const r = f(u, v); return r[4] === 0 ? [r[0] * 1.6, r[1] * 1.6, r[2] * 1.6, 0, 0] : r; }); } mat('fallen', 'fallen', { type: 1, shape: S_THIN });
  add('logEnd', HDK.rings(hex('9c7a49'), hex('c7a470'), hex('d8d2c4')));  mat('logs', 'logEnd', { top: 'birchA' });
  const HK = [7, 0, 7, 9, 6, 9]; mat('armR', 'spruceLog', { shape: shape([[6, 0, 6, 10, 16, 10], [10, 6, 6, 16, 10, 10]]) }); mat('armL', 'spruceLog', { shape: shape([[6, 0, 6, 10, 16, 10], [0, 6, 6, 6, 10, 10]]) }); mat('endR', 'spruceLog', { shape: shape([[0, 6, 6, 11, 10, 10], HK]) }); mat('endL', 'spruceLog', { shape: shape([[5, 6, 6, 16, 10, 10], HK]) });

  SCENES['birch-rain'] = function () {
    SEED = 23; const G = 20, CX = 139, CZ = 174;
    const pond = (x, z) => Math.hypot((x - 125) / 17, (z - 200) / 8.5) + (fbm(x * .1, z * .1, 31) - .5) * .7;
    const way = z => 133 + 9 * sstep(206, 190, z) + 3 * Math.sin(z * .2); // the path from us to the door, along the right of the pond
    const pud = (x, z) => fbm(x * .16, z * .22, 41) > (z > 198 ? .57 : .62) || Math.hypot((x - 117.5) / 4.6, (z - 211.5) / 2.2) < 1 || Math.hypot((x - 134) / 2.2, (z - 212) / 1.3) < 1 || Math.hypot((x - 140) / 3.4, (z - 213.5) / 1.5) < 1;
    const ht = (x, z) => { const d = Math.hypot((x - 130) / 1.2, z - 196); return G + Math.round(sstep(26, 60, d) * 5 * fbm(x * .05, z * .05, 7) + sstep(50, 130, d) * 20 * fbm(x * .03, z * .03, 9) + sstep(1.15, 2.1, pond(x, z)) * (fbm(x * .09, z * .09, 51) > .55 ? 1 : 0) * (Math.abs(x - 144) < 12 && z < 192 ? 0 : 1)); };
    for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = ht(x, z), p = pond(x, z); for (let y = 0; y <= h; y++) set(x, y, z, y === h ? (fbm(x * .12, z * .12, 17) > .56 ? M.moss : M.grass) : M.dirt);
      if (p < 1) { const dp = p < .6 ? 3 : 1; for (let q = 0; q < 6; q++) set(x, h - q, z, q === 0 ? M.water : q < dp ? M.waterFull : q === dp ? (p > .8 ? M.sand : M.dirt) : M.dirt); for (let y = h + 1; y < h + 3; y++) set(x, y, z, 0); }
      else if (Math.abs(x - way(z)) < 1.9 + fbm(x * .3, z * .3, 3) && z > CZ + 12 && z < 250 && h === G && !pud(x, z)) set(x, h, z, h3(x, z, 5) < .62 ? M.cobble : h3(x, z, 6) < .5 ? M.stone : M.moss);
      else if (z > 165 && h === G && pud(x, z) && ht(x + 1, z) >= h && ht(x - 1, z) >= h && ht(x, z + 1) >= h && ht(x, z - 1) >= h) { set(x, h, z, M.water); set(x, h - 1, z, M.dirt); } }
    // ---- cabin
    for (let x = CX - 3; x < CX + 15; x++) for (let z = CZ - 3; z < CZ + 18; z++) { for (let y = G + 1; y < G + 24; y++) set(x, y, z, 0); if (z < CZ + 13) for (let y = G - 3; y <= G; y++) set(x, y, z, y === G ? M.grass : M.dirt); }
    const Y = G + 2; fill(CX - 1, G, CZ - 1, CX + 11, G + 1, CZ + 15, M.cobble);
    cabin(CX, Y, CZ, 11, 12, 'z', { h: 5, wall: M.spruce, door: null });
    fill(CX - 1, G + 1, CZ + 12, CX + 11, G + 1, CZ + 15, M.spruce); // porch
    const zf = CZ + 11; fill(CX + 1, Y + 1, zf, CX + 9, Y + 3, zf, M.spruce); for (const i of [2, 7]) fill(CX + i - (i > 5 ? 0 : 1), Y + 1, zf, CX + i + (i > 5 ? 1 : 0), Y + 2, zf, M.window); fill(CX + 5, Y, zf, CX + 5, Y + 1, zf, M.door); fill(CX + 4, Y + 6, zf, CX + 6, Y + 7, zf, M.window);
    for (const x of [CX - 1, CX + 3, CX + 7, CX + 11]) { for (let y = Y; y < Y + 4; y++) set(x, y, CZ + 15, M.post); } for (let x = CX - 1; x <= CX + 11; x++) { set(x, Y + 4, CZ + 15, M.darkSlab); set(x, Y + 4, CZ + 14, M.darkSlab); set(x, Y + 4, CZ + 13, M.darkSt1); set(x, Y + 4, CZ + 12, M.dark); if (x < CX + 4 && x > CX - 1 || x > CX + 7 && x < CX + 11) set(x, Y, CZ + 15, M.fenceX); }
    set(CX + 3, Y + 3, CZ + 14, M.lantern); set(CX + 7, Y + 3, CZ + 14, M.lantern); for (let x = CX + 4; x <= CX + 6; x++) set(x, G + 1, CZ + 16, M.cobbleSlab || M.stoneSlab);
    fill(CX + 8, Y + 4, CZ + 6, CX + 9, Y + 13, CZ + 7, M.brick); fill(CX + 8, Y + 14, CZ + 6, CX + 9, Y + 14, CZ + 7, M.cobble);
    for (let k = 0; k < 3; k++) for (let i = 0; i < 4 - k; i++) for (let q = 0; q < 2; q++) set(CX - 5 + i, G + 1 + k, CZ + 9 + q, M.logs);
    // ---- birches
    const LV = [M.birchLeaf, M.birchLeaf, M.yelLeaf]; const placed = [];
    const birch = (x, z, h, r, big, lf, low = .5) => { const g = ht(x, z); let X = x, Z = z; const bx = (rnd() - .5) * .16, bz = (rnd() - .5) * .16; const s = big ? 1 : 0; for (let i = -2; i < h; i++) { for (let a = 0; a <= s; a++) for (let b = 0; b <= s; b++) set(Math.round(X) + a, g + 1 + i, Math.round(Z) + b, M.birchA); if (i > h * .35) { X += bx; Z += bz; } }
      if (big) for (const [a, b] of [[-1, 0], [2, 1], [1, 2], [0, -1]]) if (rnd() < .7) set(x + a, g + 1, z + b, M.birchA);
      const n = Math.round(h * .42); for (let i = 0; i < n; i++) { const t = i / (n - 1), yy = g + 1 + h * (low + (1.06 - low) * t), a = i * 2.4 + rnd(), l = r * (1.1 - t * .75) * (.55 + .4 * rnd()); const e = [X + Math.cos(a) * l, yy, Z + Math.sin(a) * l]; branch(X, yy - 1, Z, Math.cos(a) * .9, .2, Math.sin(a) * .9, l | 0, big ? M.birchA : M.birchA); const q = Math.max(2, Math.round(r * (.62 - .25 * t))); blob(e[0] | 0, e[1] | 0, e[2] | 0, q, Math.max(1, Math.round(q * .45)), q, lf, .93); hang(e[0] | 0, e[1] | 0, e[2] | 0, q, lf); }
      placed.push([x, z]); };
    birch(111, 206, 27, 6, true, M.birchLeaf, .58); birch(103, 192, 25, 6, true, M.yelLeaf, .5); birch(118, 185, 24, 5, true, M.birchLeaf, .55); birch(146, 207, 26, 6, true, M.birchLeaf, .62); birch(162, 192, 24, 6, true, M.yelLeaf, .5); birch(131, 176, 22, 5, true, M.yelLeaf, .6); birch(156, 172, 25, 5, true, M.birchLeaf, .55); birch(97, 208, 26, 6, true, M.birchLeaf, .5);
    for (let i = 0; i < 5000; i++) { const x = 6 + rnd() * 244 | 0, z = 20 + rnd() * 190 | 0; if (pond(x, z) < 1.35 || Math.abs(x - way(z)) < 5 && z > CZ || x > CX - 8 && x < CX + 17 && z > CZ - 6 && z < 222 || z > 196 && x > 90 && x < 165) continue; const far = z < 130; if (placed.some(p => Math.hypot(p[0] - x, p[1] - z) < (far ? 6.5 : 7.5))) continue; birch(x, z, 16 + rnd() * 10 | 0, 3.5 + rnd() * 1.8, rnd() < .3, LV[rnd() * 3 | 0], .5); }
    // ---- lamps by the path, ferns, grass, leaves on the ground
    for (const [x, z, dx] of [[142, 206, -1], [108, 199, 1], [124, 188, 1]]) { const g = ht(x, z); for (let y = g + 1; y < g + 9; y++) for (let a = -1; a < 3; a++) if (y > g) set(x + a, y, z, 0); for (let y = g + 1; y < g + 5; y++) set(x, y, z, M.post); set(x, g + 5, z, dx > 0 ? M.armR : M.armL); set(x + dx, g + 5, z, dx > 0 ? M.endR : M.endL); set(x + dx, g + 4, z, M.lantern); }
    { const g = ht(126, 211); set(126, g + 1, 211, M.birchA); set(126, g + 2, 211, M.lantern); set(125, g + 1, 211, 0); }
    for (let z = 90; z < 222; z++) for (let x = 40; x < 220; x++) { const h = ht(x, z), m = get(x, h, z); if (get(x, h + 1, z)) continue; if (m === M.water) { if (pond(x, z) < .9 && rnd() < .05) set(x, h + 1, z, M.lily); continue; } if (m !== M.grass && m !== M.moss) { if (rnd() < .2 && m !== M.spruce) set(x, h + 1, z, M.fallen); continue; } const q = rnd(), f = fbm(x * .13, z * .13, 91), e = pond(x, z) < 1.25; if (q < (f > .52 ? .30 : .04)) set(x, h + 1, z, M.fern); else if (q < (e ? .7 : .42)) set(x, h + 1, z, M.tallgrass); else if (q < .62) set(x, h + 1, z, M.fallen); }
    for (let z = 214; z < 236; z++) for (let x = 122; x < 134; x++) for (let y = ht(x, z) + 1; y < 32; y++) set(x, y, z, 0);
    const c = [128.5, 26.2, 223.5];
    return { cams: { span: { p: c, t: [128.5, 26.2, 100], f: 47, foc: 34, ap: .014, cx: 1500, cy: 1060 } }, sun: { d: [-.45, .45, -.77], c: [.55, .66, .80], r: .25 }, sky: 7, fog: [.0085, .20, .285, .36], exp: 1.28, lamp: [1, .56, .2] };
  };
}
