// A deep gorge in autumn: stepped cliffs, a tall fall at its end, a rope bridge across.
{
  const { T, P, fb, pn, leaves, sc, ss, add } = HDK;
  add('orangeLeaf', leaves(P('8f3a0e c8581a e87a24 f8a648'), 80, .105, .5, 701, .75)); mat('orangeLeaf', 'orangeLeaf', { type: 1 }); MATS[M.orangeLeaf].vary = 1;
  const warm = (f, k) => (u, v) => { const g = f(u, v); return [g[0] * k[0], g[1] * k[1], g[2] * k[2], g[3], g[4]]; };
  add('dryTop', warm(T.grassTop, [1.12, .82, .62])); add('drySide', HDK.over(T.dryTop, T.dirt, .24, .26, 91)); mat('dry', 'drySide', { top: 'dryTop', bot: 'dirt' }); MATS[M.dry].vary = 2;
  const rock = (a, b, d, s) => (u, v) => { const n = fb(u, v, 4, s, 5), l = fb(u, v, 2, s + 3, 4, 14), c = Math.abs(fb(u, v, 3, s + 7, 4) - .5), k = ss(.025, 0, c); const q = HDK.ramp(P([d, a, b].join(' ')), n * .6 + l * .6 - .1); return [...sc(q, 1 - k * .4), 255, n * .7 + l * .9 - k * .8]; };
  add('rockA', rock('675c54', '8d8076', '3f3833', 711)); add('rockB', rock('5a5350', '7b726c', '37322f', 721)); add('rockC', rock('94765a', 'bd9c78', '644c38', 731)); for (const n of ['rockA', 'rockB', 'rockC']) { mat(n, n); MATS[M[n]].vary = 1; }
  for (const [n, c] of [['litR', 'b82c17 dc4f22 f08a3c'], ['litG', 'd5801f eba03a f6c55e']]) { const f = leaves(P(c), 40, .058, .62, 741, .5); add(n, (u, v) => { const r = f(u, v); return r[4] === 0 ? [r[0] * 1.6, r[1] * 1.6, r[2] * 1.6, 0, 0] : r; }); mat(n, n, { type: 1, shape: SHAPES.findIndex(s => s.length === 1 && s[0][4] === .5) }); }
  mat('chain', 'spruceLog', { shape: shape([[7, 0, 7, 9, 16, 9]]) });
  add('rope', (u, v) => [...sc([176, 142, 92], .65 + .5 * Math.abs(Math.sin((u + v) * 40))), 255, 1]);
  for (const [n, o] of [['L', 0], ['H', 8]]) { mat('plank' + n, 'oak', { shape: shape([[1, o, 0, 15, o + 5, 16]]) }); mat('rope' + n, 'rope', { shape: shape(o ? [[0, 8, 7, 16, 11, 9], [7, 0, 7, 9, 8, 9]] : [[0, 0, 7, 16, 3, 9]]) }); }
  // hand rope with its uprights, sitting on planks that are half a block lower or not
  for (const [n, o] of [['L', 0], ['H', 8]]) { mat('edge' + n, 'oak', { shape: shape([[1, o, 0, 15, o + 5, 16], [6, o + 5, 6, 10, 16, 10]].filter(b => b[1] < b[4])) }); const r = [0, o + 3, 6, 16, o + 7, 10], p = [6, 0, 6, 10, o + 3, 10]; mat('rail' + n, 'rope', { shape: shape([r, p]) }); mat('rail' + n + '0', 'rope', { shape: shape([r, p, [0, 3, 6, 3, 15, 10]]) }); mat('rail' + n + '1', 'rope', { shape: shape([r, p, [13, 3, 6, 16, 15, 10]]) }); }

  SCENES['autumn-gorge'] = function () {
    SEED = 19; const FZ = 104, RY = 17, TOP = 84, BZ = 191, BY = 57;
    const gx = z => 132 + 36 * sstep(200, 110, z) + 4 * Math.sin(z * .06), open = z => 1 + .15 * Math.sin(z * .05 + 1) + sstep(200, 250, z) * .3;
    const ht = (x, z) => {
      const q = h3(Math.floor((x + (z >> 2)) / 3), Math.floor(z / 4), 5) * 1.3, n = (fbm(x * .045, z * .045, 3) - .5) * 15 + q; let d = Math.abs(x - gx(z)) / open(z) + n;
      const back = sstep(FZ + 1, FZ - 2, z + (Math.abs(x - gx(FZ)) > 9 ? n * .8 - 3 : 0)); // the wall the fall comes over
      const ter = fbm(x * .03, z * .03, 9) * 8; let h = RY - 3 + 7 * sstep(9, 13, d) + 15 * sstep(15, 17.5, d) + (17 + ter * .5) * sstep(21, 24, d) + (14 + ter * .8) * sstep(30, 34, d) + 12 * sstep(44, 90, d) * ridge(x * .02, z * .02, 21);
      if (back > 0) { const ch = Math.abs(x - gx(FZ) - 5 * Math.sin((z - FZ) * .06)), up = ch < 10.5 ? TOP - 3 : TOP + 1 + Math.min(ch - 10, 30) * .22 + fbm(x * .05, z * .05, 31) * 5; h = lerp(h, Math.max(up, ch < 10.5 ? 0 : h), back); }
      if (z < 60) h += sstep(60, 15, z) * 26 * ridge(x * .016 + 2, z * .02, 41) * sstep(5, 30, Math.abs(x - gx(FZ)));
      return clamp(h, 4, H - 6) | 0; };
    const hm = new Uint8Array(W * D); for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) hm[x + z * W] = ht(x, z);
    // the ledge we stand on
    for (let z = 196; z < D; z++) for (let x = 60; x < 142; x++) { const e = (x - 80) / 38, f = (z - 236) / 30, r = e * e + f * f + (fbm(x * .09, z * .09, 61) - .5) * .5; if (r < 1) hm[x + z * W] = Math.max(hm[x + z * W] > 62 ? 55 : 0, 55 + (r < .3 ? 1 : 0)); }
    for (let k = 0; k < 4; k++) { const o = hm.slice(); for (let z = 198; z < D - 1; z++) for (let x = 62; x < 128; x++) { const i = x + z * W; if (o[i] < 54 && [o[i - 1], o[i + 1], o[i - W], o[i + W]].filter(v => v > 53 && v < 58).length > 2) hm[i] = 55; } }
    const gh = (x, z) => hm[clamp(x | 0, 0, W - 1) + clamp(z | 0, 0, D - 1) * W];
    for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = gh(x, z), st = Math.max(Math.abs(gh(x + 1, z) - h), Math.abs(gh(x - 1, z) - h), Math.abs(gh(x, z + 1) - h), Math.abs(gh(x, z - 1) - h)), wl = z < FZ && h < TOP && h > TOP - 6 ? TOP : RY;
      for (let y = 0; y <= h; y++) { const b = (y + fbm(x * .04, z * .04, 71) * 7 + h3(x >> 1, z >> 1, 72) * 1.2) % 17; set(x, y, z, y === h ? (h < wl ? M.rockB : st > 5 && (st > 9 || h3(x, z, 73) > .5) && ![[2, 0], [-2, 0], [0, 2], [0, -2]].every(([a, b]) => gh(x + a, z + b) >= h - 1) && gh(x + 2, z) !== h && gh(x - 2, z) !== h ? M.rockA : M.dry) : y > h - 2 && st < 5 ? M.dirt : b < 2.4 ? M.rockC : b < 9 ? M.rockA : b < 11 ? M.rockB : b < 12.5 ? M.rockC : M.rockB); }
      for (let y = h + 1; y <= wl; y++) set(x, y, z, y === wl ? M.water : M.waterFull); }
    // the fall: a curtain in three uneven strips, over the lip and down
    const fx = gx(FZ) | 0; for (let x = fx - 10; x <= fx + 10; x++) { const o = [0, 0, 1, 1, 1, 2, 2, 2, 1, 1, 0, 0, 1, 2, 2, 2, 2, 1, 1, 0, 0][x - fx + 10]; for (let z = FZ - 4; z <= FZ + o; z++) { for (let y = RY + 1; y < TOP; y++) set(x, y, z, z < FZ + o ? M.c_white : M.waterFull); set(x, TOP, z, M.water); } }

    for (let i = 0; i < 40; i++) { const z = FZ + 3 + rnd() * 100 | 0, x = gx(z) + (rnd() - .5) * 22 | 0, r = 1 + (rnd() * 2 | 0); for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) for (let c = -2; c <= r - 1; c++) if (a * a + b * b + c * c <= r * r + .5) set(x + a, RY + c, z + b, M.rockB); }
    const top = (x, z) => { let y = H - 1; while (y > 0 && !get(x, y, z)) y--; return y; };
    const isG = (x, z) => get(x, gh(x, z), z) === M.dry && !get(x, gh(x, z) + 1, z);
    // ---- trees: a bent trunk, a few limbs, leaves in flat clouds
    const LV = [M.redLeaf, M.orangeLeaf, M.goldLeaf, M.limeLeaf];
    const maple = (x, y, z, h, r, leaf, big) => { let X = x, Z = z; const bx = (rnd() - .5) * .35, bz = (rnd() - .5) * .35; for (let i = -2; i < h; i++) { const s = big ? (i < 2 ? 2 : 1) : 0; for (let a = -s; a <= s; a++) for (let b = -s; b <= s; b++) if (Math.abs(a) + Math.abs(b) <= s + (big && i > 1 ? 0 : .5)) set(Math.round(X + a), y + i, Math.round(Z + b), M.spruceLog); if (i > h * .3) { X += bx; Z += bz; } }
      const n = big ? 7 : 4, cl = []; for (let i = 0; i < n; i++) { const a = i / n * 6.283 + rnd(), l = r * (.45 + .3 * rnd()), yy = y + h * (.72 + .3 * (i % 2)); const e = branch(X, y + h * .6, Z, Math.cos(a) * .8, (yy - y - h * .6) / l, Math.sin(a) * .8, l | 0, M.spruceLog); cl.push(e); } cl.push([X | 0, y + h + 1, Z | 0]);
      for (const e of cl) { const q = Math.max(2, Math.round(r * (.5 + .16 * rnd()))); blob(e[0], e[1] + 1, e[2], q, Math.max(1, Math.round(q * .5)), q, leaf); hang(e[0], e[1] + 1, e[2], q, leaf); } };
    const colour = (x, z) => { const n = fbm(x * .035, z * .035, 81) + (rnd() - .5) * .28; return LV[n < .40 ? 0 : n < .51 ? 1 : n < .64 ? 2 : 3]; };
    const placed = []; const room = (x, z, r) => placed.every(p => Math.hypot(p[0] - x, p[1] - z) > (r + p[2]) * .8);
    const put = (x, z, h, r, c, big) => { maple(x, gh(x, z) + 1, z, h, r, c, big); placed.push([x, z, r]); };
    put(92, 211, 17, 13, M.redLeaf, true); // ours, on the ledge
    put(178, 212, 11, 8, M.goldLeaf, true); put(192, 196, 12, 9, M.orangeLeaf, true); put(171, 172, 8, 6, M.redLeaf, true); put(66, 192, 13, 9, M.goldLeaf, true); put(fx - 16, FZ - 6, 10, 7, M.redLeaf, true); put(fx + 15, FZ - 5, 9, 7, M.goldLeaf, true);
    for (let i = 0; i < 2600; i++) { const x = 5 + rnd() * 246 | 0, z = 8 + rnd() * 212 | 0, h = gh(x, z); if (!isG(x, z) || h < RY + 2 || (Math.abs(z - BZ) < 8 && Math.abs(x - gx(z)) < 60)) continue; if (z > 190 && x > 84 && x < 160) continue; const edge = Math.max(Math.abs(gh(x + 3, z) - h), Math.abs(gh(x - 3, z) - h)) > 9, r = h < 60 && edge ? 3 : 4 + rnd() * 3.5; if (!room(x, z, r)) continue; if (rnd() < .07) spruce(x, h + 1, z, 11 + rnd() * 7 | 0, false), placed.push([x, z, 4]); else put(x, z, r + 1 + rnd() * 3 | 0, r, colour(x, z), false); }
    // ---- bridge
    const ends = z => { const c = gx(z) | 0; let a = c, b = c; while (gh(a, z) < BY - 1 && a > 40) a--; while (gh(b, z) < BY - 1 && b < 230) b++; return [a, b]; }; const [ba, bb] = ends(BZ);
    for (const [e, s] of [[ba, -1], [bb, 1]]) for (let k = 0; k < 7; k++) for (let z = BZ - 3; z <= BZ + 3; z++) { const x = e + s * k; for (let y = BY - 1; y < BY + 9; y++) set(x, y, z, 0); for (let y = BY - 6; y < BY; y++) set(x, y, z, y === BY - 1 ? M.dry : M.rockA); }
    const L = bb - ba; for (let x = ba; x <= bb; x++) { const yy = X => { const t = clamp((X - ba) / L, 0, 1); return Math.round((BY - 6 * 4 * t * (1 - t)) * 2); }, y2 = yy(x), y = y2 >> 1, hi = y2 & 1, K = hi ? 'H' : 'L'; for (let z = BZ - 2; z <= BZ + 2; z++) set(x, y, z, M['plank' + K]); for (const z of [BZ - 2, BZ + 2]) { set(x, y, z, M['edge' + K]); const j = !hi ? (yy(x - 1) === y2 + 1 ? '0' : yy(x + 1) === y2 + 1 ? '1' : '') : ''; set(x, y + 1, z, M['rail' + K + j]); if (hi) for (const [q, s] of [[x - 1, '0'], [x + 1, '1']]) if (yy(q) === y2 + 1) set(x, y + 1, z, M['railH' + s]); } }
    for (const x of [ba - 1, bb + 1]) for (const z of [BZ - 2, BZ + 2]) { for (let y = BY; y < BY + 4; y++) set(x, y, z, M.spruceLog); set(x, BY + 4, z, M.darkSlab); } for (const [x, s] of [[ba - 1, 1], [bb + 1, -1]]) { set(x + s, BY + 3, BZ + 2, M.beamX); set(x + s, BY + 2, BZ + 2, M.lantern); }
    // ---- fallen leaves, grass, bushes
    for (let z = 4; z < D; z++) for (let x = 4; x < W - 4; x++) { if (!isG(x, z)) continue; const q = rnd(), y = gh(x, z) + 1, f = fbm(x * .12, z * .12, 95); const nt = z > 185 && x < 142 ? 1.1 - Math.hypot(x - 92, z - 211) / 34 : .25; if (q < .16 + nt * .85) set(x, y, z, rnd() < .25 + nt * .6 ? M.litR : M.litG); else if (q < .36 && f > .45) set(x, y, z, M.tallgrass); else if (q > .97 && z > 190 && x < 142) set(x, y, z, M.fern); }
    for (const [x, z, l] of [[101, 236, M.orangeLeaf], [103, 236, M.orangeLeaf], [102, 237, M.orangeLeaf], [102, 235, M.goldLeaf]]) set(x, gh(x, z) + 1, z, l); set(102, gh(102, 236) + 1, 236, M.orangeLeaf); set(102, gh(102, 236) + 2, 236, M.orangeLeaf);
    // ---- lanterns in the red tree, a rail along the drop
    for (const [x, z, l] of [[99, 214, 4], [88, 217, 6], [104, 206, 5], [83, 212, 4]]) { let y = 92; while (y > 58 && get(x, y, z) !== M.redLeaf) y--; while (get(x, y, z) === M.redLeaf) y--; if (y > 60) { for (let k = 0; k < l && y - k > 61; k++) set(x, y - k, z, M.chain); set(x, Math.max(61, y - l), z, M.lantern); } }
    for (let z = 200; z < 232; z++) for (let x = 126; x > 90; x--) if (gh(x, z) > 50 && gh(x + 1, z) < 50 && gh(x, z) < 60) { const y = gh(x, z) + 1; if (gh(x, z + 1) > 50 && gh(x + 1, z + 1) < 50 || z % 3 === 0) set(x, y, z, M.fenceZ); else set(x, y, z, M.fenceX); break; }
    for (let z = 226; z < 250; z++) for (let x = 110; x < 130; x++) for (let y = 57; y < 75; y++) set(x, y, z, 0);
    const c = [121.5, 62.5, 240.5];
    return { cams: { span: { p: c, t: [121.5, 62.5, 100], f: 47, foc: 62, ap: .012, cx: 1500, cy: 840 } }, sun: { d: [-.72, .50, .30], c: [6.0, 3.7, 1.9], r: .025 }, sky: 2, fog: [.0030, .58, .46, .46], exp: 1.0, lamp: [1, .62, .25] };
  };
}
