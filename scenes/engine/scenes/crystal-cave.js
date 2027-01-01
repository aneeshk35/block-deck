// A geode as big as a cathedral: one giant cluster on an island, a shaft of daylight, a black mirror lake.
{
  const { fb, wor, ss, sc, ramp, add, P } = HDK;
  // only 255 kinds of block fit and the shared list nearly fills that, so borrow places of blocks this world doesn't use
  const spare = Object.keys(M).filter(n => /^(roof|sandstone|cherry|stone|white|n[A-Z][a-z]+[XYZ]|road|stripe|lit|t_)/.test(n) && !/^(stone|cherryLog|cherryLeaf)$/.test(n));
  const mat = (n, t, o) => { globalThis.eval('mat')(n, t, o); const k = M[spare.pop()]; MATS[k] = MATS.pop(); M[n] = k; };
  const gem = (cols, s) => (u, v) => { // cut facets inside each block, with a bright bevel so blocks read as blocks
    const e = Math.min(u, 1 - u, v, 1 - v), w = wor(u, v, 3, s), d = Math.abs(((u + v * .6 + w[2] * .5) * 2.0 % 1) - .5) * 2, k = w[2] * .55 + d * .35 + fb(u, v, 3, s + 9) * .2;
    const c = sc(ramp(P(cols), k), e < .035 ? 1.35 : e < .07 ? .8 : 1); return [...c, 255, k * 1.2 + (e < .05 ? -1 : 0)]; };
  const H3 = { v: ['1c0a48 361478 5226a4', '3a1786 5c28bc 7a3cdc', '5a28b8 8446e6 a264fa', '7a44dc a266f8 c492ff', '8a4cf0 b07cff d8b4ff'], b: ['07204e 0e3c80 1658a4', '0c4690 1668b8 2486d4', '1566c0 2b98ee 52b8ff', '2c88dc 50b6fc 8cdcff', '38a4f0 70d0ff b8f0ff'], p: ['420a36 741858 962a70', '82185c ae2e7e cc4496', 'b02a80 e6509e fa72b4', 'd24c98 f878b6 ffa2d0', 'ee5ea8 ff8cc6 ffc0e2'] };
  for (const [k, l] of Object.entries(H3)) l.forEach((c, i) => { add('gem' + k + i, gem(c, 601 + i * 3)); mat('gem' + k + i, 'gem' + k + i, { em: [.12, .24, .45, .7, 1.7][i], area: 3 }); });
  add('seedT', () => [150, 110, 230, 255, 0]); mat('seedS', 'seedT', { em: 110, shape: shape([[7, 7, 7, 9, 9, 9]]) }); mat('seedL', 'seedT', { em: 420, shape: shape([[7, 7, 7, 9, 9, 9]]) });
  add('rock', (u, v) => { const n = fb(u, v, 4, 621, 5), s = fb(u, v, 2, 623, 3, 10), w = wor(u, v, 3, 625), cr = ss(.05, 0, w[1] - w[0]); return [...sc(ramp(P('3a3850 5c5876 8580a0'), n * .7 + s * .5 - .1), 1 - cr * .35), 255, n + s * .8 - cr]; }); mat('rock', 'rock'); MATS[M.rock].vary = 1;
  add('calc', (u, v) => { const n = fb(u, v, 5, 631, 4); return [...sc([196, 192, 210], .8 + n * .25), 255, n * .6]; }); mat('calc', 'calc'); MATS[M.calc].vary = 1;

  SCENES['crystal-cave'] = () => {
    SEED = 11; const wl = 20, IX = 158, IZ = 138;
    const isl = (x, z) => 15 - Math.hypot((x - IX) * .8, (z - IZ) * 1.05) + (fbm(x * .11, z * .11, 5) - .5) * 14;
    const shore = (x, z) => Math.hypot((x - 130) / 88, (z - 128) / 112) * 100 - 78 + (fbm(x * .045, z * .045, 3) - .5) * 46;
    const fl = (x, z) => { const a = shore(x, z), i = isl(x, z); let h = wl - 7 + sstep(-8, 5, a) * 9 + Math.max(0, a) * .9 * fbm(x * .06, z * .06, 8); h = Math.max(h, wl - 7 + sstep(-6, 5, i) * 9 + Math.max(0, i) * .22); const near = sstep(165, 190, z) * sstep(46, 30, Math.abs(x - 128) + (fbm(x * .09, z * .09, 12) - .5) * 26); return lerp(h, Math.min(h, wl + (z > 226 ? 2 : -4)), near) | 0; };
    const open = (x, z) => Math.hypot(x - IX + 8, (z - IZ + 26) * 1.1) + (fbm(x * .1, z * .1, 33) - .5) * 16 < 17;
    const rf = (x, z) => Math.min(106, 103 - Math.pow(Math.hypot((x - 130) / 104, (z - 120) / 128), 3) * 66 - Math.pow(fbm(x * .05, z * .05, 21), 1.7) * 34 + sstep(175, 210, z) * sstep(70, 30, Math.abs(x - 128)) * 40) | 0;
    const wallM = (x, y, z) => { const b = y + fbm(x * .03, z * .03, 71) * 26 + fbm(x * .1, z * .1 + y * .05, 72) * 5; const q = ((b % 34) + 34) % 34; return q < 2 ? M.calc : q < 3.2 ? M.gemv0 : fbm(x * .1 + y * .07, z * .1, 51) > .56 ? M.deep : M.rock; };
    for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const h = fl(x, z), r = Math.max(rf(x, z), 5), o = open(x, z); for (let y = 0; y < H; y++) { let m = 0; if (y <= h) m = wallM(x, y, z); else if (y <= wl) m = y === wl ? M.water : M.waterFull; if (y >= r && !o) m = wallM(x, y, z); if (m) set(x, y, z, m); } }
    // pillars that hold the roof
    const pillar = (x, z, R) => { for (let y = 4; y < H; y++) { const t = Math.abs(y - 48) / 48, q = R * (.62 + t * t * 1.5); for (let a = -20; a <= 20; a++) for (let b = -20; b <= 20; b++) if (Math.hypot(a, b) + (fbm((x + a) * .18 + y * .07, (z + b) * .18, 7) - .5) * 5 < q) set(x + a, y, z + b, wallM(x + a, y, z + b)); } };
    pillar(72, 150, 9); pillar(224, 128, 9); pillar(104, 78, 6); pillar(206, 66, 7);
    // a crystal: a leaning prism with a pointed end. hue v b p
    const gemAt = (x, y, z, dx, dy, dz, len, r, hue) => { const l = Math.hypot(dx, dy, dz), A = [dx / l, dy / l, dz / l]; let U = Math.abs(A[1]) > .9 ? [1, 0, 0] : [A[2], 0, -A[0]]; { const k = U[0] * A[0] + U[1] * A[1] + U[2] * A[2]; U = U.map((v, i) => v - k * A[i]); const q = Math.hypot(...U); U = U.map(v => v / q); } const V = [A[1] * U[2] - A[2] * U[1], A[2] * U[0] - A[0] * U[2], A[0] * U[1] - A[1] * U[0]];
      const tip = Math.min(len * .45, r * 3.2), R = Math.ceil(len + r + 2), ex = A.map(v => v * len); const lo = i => Math.floor([x, y, z][i] + Math.min(0, ex[i]) - r - 2), hi = i => Math.ceil([x, y, z][i] + Math.max(0, ex[i]) + r + 2);
      for (let c = lo(2); c <= hi(2); c++) for (let b = lo(1); b <= hi(1); b++) for (let a = lo(0); a <= hi(0); a++) { const p = [a + .5 - x, b + .5 - y, c + .5 - z], t = p[0] * A[0] + p[1] * A[1] + p[2] * A[2]; if (t < -2 || t > len) continue; const u = Math.abs(p[0] * U[0] + p[1] * U[1] + p[2] * U[2]), v = Math.abs(p[0] * V[0] + p[1] * V[1] + p[2] * V[2]), q = t > len - tip ? r * (len - t) / tip : r; const f8 = Math.floor((Math.atan2(p[0] * V[0] + p[1] * V[1] + p[2] * V[2], p[0] * U[0] + p[1] * U[1] + p[2] * U[2]) / 6.2832 + 1.0625) * 8) & 7; if (Math.max(u, v, (u + v) * .74) > q + .15) continue; const k = t / len + (h3(a * 3 + b, c * 5 + b * 7, 9) - .5) * .16; set(a, b, c, M['gem' + hue + (k < .22 ? 0 : k > .86 ? 4 : [1, 3, 2, 3, 1, 2, 3, 2][f8])]); } };
    const seed = (x, y, z, big) => { if (!get(x, y, z)) set(x, y, z, big ? M.seedL : M.seedS); };
    const cluster = (x, y, z, s, n, hues, up = 1) => { for (let i = 0; i < n; i++) { const a = i / n * 6.283 + rnd() * .9, sp = (.35 + rnd() * .75) * (up < 0 ? .42 : 1), L = s * (.45 + .4 * rnd()); gemAt(x + Math.cos(a) * s * (up < 0 ? .2 : .13), y, z + Math.sin(a) * s * (up < 0 ? .2 : .13), Math.cos(a) * sp, up, Math.sin(a) * sp, L, Math.max(.9, s * .066 * (.7 + .6 * rnd())), hues[i % hues.length]); } gemAt(x, y, z, .06, up, .04, s, Math.max(1.1, s * .088), hues[0]); };
    // the heart
    gemAt(IX, 20, IZ, .05, 1, 0, 64, 5.6, 'v'); gemAt(IX - 7, 20, IZ + 3, -.42, 1, .12, 48, 4.2, 'b'); gemAt(IX + 8, 20, IZ + 2, .5, 1, .1, 47, 4.2, 'p'); gemAt(IX + 4, 20, IZ + 8, .18, 1, .30, 30, 3.8, 'v'); gemAt(IX - 5, 20, IZ + 9, -.16, 1, .34, 24, 3.2, 'p'); gemAt(IX - 11, 20, IZ + 2, -.95, 1, .2, 27, 3, 'v'); gemAt(IX + 13, 20, IZ + 3, 1.05, 1, .2, 27, 3, 'b'); gemAt(IX + 1, 20, IZ - 8, .2, 1, -.4, 46, 4, 'b'); gemAt(IX + 9, 20, IZ + 9, .7, 1, .55, 17, 2.2, 'p'); gemAt(IX - 11, 20, IZ + 9, -.7, 1, .5, 16, 2.1, 'b');
    for (const [x, y, z] of [[IX - 14, 46, IZ + 14], [IX + 18, 44, IZ + 14], [IX + 2, 36, IZ + 24], [IX, 66, IZ + 12], [IX - 30, 30, IZ + 4], [IX + 32, 32, IZ + 4]]) seed(x, y, z, 1);
    // on the big left pillar, hanging over it, and on the shores
    const top = (x, z, y = 50) => { while (y > 0 && !get(x, y, z)) y--; return y; };
    cluster(84, 20, 160, 36, 9, ['b', 'v', 'b']); seed(94, 40, 180, 1); cluster(92, 19, 182, 13, 6, ['p', 'v']); seed(98, 30, 190, 1);
    // rocks by our feet, left and right, with little crystals
    for (const [x, z, r, h] of [[101, 205, 6, 23], [157, 208, 7, 24], [110, 216, 4, 22], [143, 205, 3, 21]]) { for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) { const q = Math.hypot(a, b) + (fbm((x + a) * .25, (z + b) * .25, 14) - .5) * 4; if (q < r) fill(x + a, 10, z + b, x + a, h - q * q / r * .5 | 0, z + b, M.rock); } }
    gemAt(103, 22, 203, .25, 1, -.1, 12, 1.5, 'v'); gemAt(99, 22, 206, -.3, 1, .1, 8, 1.3, 'b'); gemAt(104, 22, 207, .6, 1, .2, 6, 1, 'p'); cluster(159, 23, 207, 13, 6, ['p', 'v']); gemAt(111, 20, 214, .3, 1, -.2, 5, .9, 'v'); gemAt(143, 20, 205, .1, 1, 0, 8, 1.2, 'b'); gemAt(145, 20, 205, .6, 1, .1, 5, .9, 'v'); seed(108, 31, 212, 0); seed(152, 32, 214, 0);
    const hangC = (x, z, s, n, h) => { let y = 50; while (y < H - 1 && !get(x, y, z)) y++; cluster(x, y + 1, z, s, n, h, -1); seed(x, Math.max(wl + 6, y - s - 3), z + 3, s > 16); };
    hangC(98, 158, 26, 6, ['p', 'v', 'p']); hangC(60, 176, 18, 5, ['v', 'b']); hangC(196, 158, 18, 6, ['b', 'v']); hangC(120, 110, 18, 5, ['v', 'p']); hangC(226, 160, 15, 5, ['p', 'v']); hangC(178, 92, 14, 5, ['b']); hangC(128, 180, 12, 5, ['v', 'b']);
    for (const [x, z, s, h] of [[46, 128, 20, ['v', 'p']], [214, 160, 22, ['p', 'v', 'b']], [110, 56, 22, ['b', 'v']], [176, 50, 26, ['p', 'v']], [60, 92, 20, ['p', 'b']], [214, 100, 20, ['b', 'v']], [140, 32, 24, ['v', 'b']], [84, 40, 18, ['v']]]) { const y = top(x, z); cluster(x, y, z, s, 7, h); seed(x + (x < 130 ? 5 : -5), y + s * .7 | 0, z + 8, 1); }
    for (const [x, y, z] of [[100, 62, 128], [150, 70, 84], [196, 60, 100], [60, 60, 120], [40, 50, 170], [220, 62, 166], [128, 50, 60], [170, 78, 170], [84, 74, 184]]) seed(x, y, z, 1);
    // small ones everywhere the rock meets the lake
    for (let i = 0; i < 1500; i++) { const x = 20 + rnd() * 216 | 0, z = 20 + rnd() * 196 | 0, y = top(x, z); if (y < wl - 1 || y > wl + 12 || Math.hypot(x - 128, z - 236) < 24) continue; const m = get(x, y, z); if (m !== M.rock && m !== M.deep && m !== M.calc) continue; const hue = fbm(x * .03, z * .03, 88), k = hue < .44 ? 'b' : hue < .54 ? 'v' : 'p'; if (rnd() < .2) { gemAt(x, y, z, (rnd() - .5) * .9, 1, (rnd() - .5) * .9, 3 + rnd() * 7, .8 + rnd() * .7, k); } else if (fbm(x * .09, z * .09, 90) > .5) set(x, y + 1, z, k === 'b' ? M.shardBlue : M.shardPurple); }
    return { cams: { span: { p: [126.4, 28.6, 232.4], t: [158, 40, 138], f: 47, foc: 92, ap: .012, cx: 2080, cy: 900 } }, sun: { d: [-.10, 1, -.30], c: [9, 16, 27], r: .02 }, sky: 4, fog: [.0042, .040, .022, .085], exp: 1.5, lamp: [.62, .42, 1.15] };
  };
}
