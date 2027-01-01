// A rose-violet city on a broken pale island, hanging in nothing. A ring gate burns on the near ledge, one thread of a bridge leads over.
{
  const { fb, wor, ss, sc, ramp, mixc, add, P, brickf, T, mod } = HDK;
  const spare = Object.keys(M).filter(n => /^(roof|sandstone|cherry|white|n[A-Z][a-z]+[XYZ]|road|stripe|lit|t_)/.test(n) && !/^(cherryLog|cherryLeaf)$/.test(n));
  const mat = (n, t, o = {}) => { globalThis.eval('mat')(n, t, o); const k = M[spare.pop()]; MATS[k] = MATS.pop(); M[n] = k; };
  add('pale', (u, v) => { const w = wor(u, v, 4, 701), n = fb(u, v, 5, 703, 5), e = w[1] - w[0]; return [...sc(ramp(P('938a80 b8b09a d6d0b4'), n * .8 + w[2] * .3), e < .05 ? .74 : 1), 255, n + ss(0, .2, e)]; }); mat('pale', 'pale'); MATS[M.pale].vary = 1;
  add('paleBrick', brickf([214, 206, 172], [236, 230, 200], [150, 140, 128], 711)); mat('paleBrick', 'paleBrick');
  add('rose', (u, v) => { const x = Math.abs(mod(u * 2, 1) - .5), y = Math.abs(mod(v * 2, 1) - .5), e = Math.max(x, y), n = fb(u, v, 6, 721, 4); return [...sc(ramp(P('8a4f92 a869ae c48cc6'), n * .9), e > .465 ? .58 : .94), 255, (e > .465 ? 0 : 1.2) + n * .5]; }); mat('rose', 'rose');
  add('rosePil', (u, v) => { const k = Math.abs(mod(u * 4, 1) - .5) * 2, n = fb(u, v, 5, 731, 4); return [...sc([146, 82, 156], (.55 + .5 * k) * (.85 + n * .3) * (v < .05 || v > .95 ? .6 : 1)), 255, k * 1.6]; }); mat('rosePil', 'rosePil', { top: 'rose' });
  add('plum', (u, v) => { const n = fb(u, v, 6, 741, 4); return [...sc(ramp(P('3a1f4c 5a3270 7a4a92'), n), 1), 255, n]; }); mat('plum', 'plum'); mat('plumPost', 'plum', { shape: shape([[4, 0, 4, 12, 16, 12]]) });
  add('tealR', (u, v) => { const r = Math.floor(v * 4), y = v * 4 - r, x = Math.abs(mod(u * 4 + (r & 1) * .5, 1) - .5) * 2; return [...sc([34, 116, 140], (.55 + .5 * y) * (1 - .3 * x * x) + .12 * fb(u, v, 8, 745)), 255, y * 1.6]; }); mat('tealR', 'tealR');
  add('bud', (u, v) => { const e = Math.min(u, 1 - u, v, 1 - v), n = fb(u, v, 4, 751, 3); return [...mixc([196, 44, 150], [255, 130, 214], n * .8 + e), 255, e]; }); mat('bud', 'bud', { em: 1.5, area: 3, shape: shape([[2, 2, 2, 14, 14, 14]]) });
  add('gate', () => [150, 60, 235, 255, 0]); mat('gate', 'gate', { em: 2.6, area: 4, shape: shape([[0, 0, 6, 16, 16, 10]]) });
  add('obs', (u, v) => { const n = fb(u, v, 4, 761, 5), e = Math.min(u, 1 - u, v, 1 - v); return [...sc(ramp(P('120c1e 2a1c48 4f3a86'), n * 1.1), e < .04 ? 1.6 : 1), 255, n * 1.6]; }); mat('obs', 'obs', { type: 3 });
  mat('rod', 'window', { em: 9, shape: shape([[6, 0, 6, 10, 16, 10]]) });

  SCENES['void-city'] = () => {
    SEED = 23;
    const isle = (cx, cy, cz, r, dep, s, ax = 1) => { for (let x = -r * 1.5 | 0; x <= r * 1.5; x++) for (let z = -r * 1.5 | 0; z <= r * 1.5; z++) { const d = Math.hypot(x * ax, z) + (fbm((cx + x) * .07, (cz + z) * .07, s) - .5) * r * .9; if (d > r) continue; const k = 1 - d / r, t = cy + Math.round((fbm((cx + x) * .05, (cz + z) * .05, s + 9) - .5) * 5 * Math.min(1, k * 4)), spike = Math.pow(vn((cx + x) * .16, (cz + z) * .16, s + 4), 2); const b = Math.round(cy - 2 - dep * Math.pow(k, .7) * (.35 + 1.1 * spike)); for (let y = b; y <= t; y++) if (!get(cx + x, y, cz + z)) set(cx + x, y, cz + z, M.pale); } };
    const top = (x, z, y = H - 1) => { while (y > 0 && !get(x, y, z)) y--; return y; };
    isle(156, 50, 138, 42, 44, 2, .8); isle(92, 54, 182, 20, 30, 12, .9); isle(196, 56, 188, 11, 18, 21); isle(70, 56, 142, 13, 24, 23); isle(56, 72, 90, 17, 26, 31); isle(226, 66, 92, 16, 24, 41); isle(112, 44, 60, 18, 26, 51); isle(196, 82, 44, 12, 18, 61); isle(28, 46, 138, 14, 20, 71); isle(150, 66, 26, 10, 15, 81); isle(84, 86, 40, 9, 13, 91); isle(112, 42, 176, 7, 11, 95); isle(244, 48, 150, 12, 18, 99);
    // --- towers: a shaft with ribs and window slits, flaring into a wider crown
    const ring = (x, y, z, r, m) => { for (let a = -r; a <= r; a++) for (const b of [-r, r]) { set(x + a, y, z + b, m); set(x + b, y, z + a, m); } };
    const slab = (x, y, z, r, m) => fill(x - r, y, z - r, x + r, y, z + r, m);
    const shaft = (x, z, r, y0, y1) => { for (let y = y0; y <= y1; y++) { const f = (y - y0) % 9; for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) { const ea = Math.abs(a) === r, eb = Math.abs(b) === r; if (!ea && !eb) { if (y % 4) { if (f !== 0) { set(x + a, y, z + b, 0); continue; } } set(x + a, y, z + b, M.plum); continue; } const u = ea ? b : a; let m = ea && eb ? M.rosePil : f === 0 ? M.paleBrick : M.rose; if (!(ea && eb) && f >= 3 && f <= 6 && (r < 3 ? u === 0 : Math.abs(u) === (r >> 1))) m = h3(x + a * 3, (y / 9 | 0) * 7 + z + b, 3) > .22 ? M.window : M.plum; set(x + a, y, z + b, m); } } };
    const crown = (x, z, r, y, n, hh) => { for (let i = 0; i < n; i++) { slab(x, y + i, z, r + i, i === n - 1 ? M.paleBrick : M.rose); } const R = r + n - 1; shaft(x, z, R - 1, y + n, y + n + hh); slab(x, y + n + hh + 1, z, R, M.paleBrick); for (let a = -R; a <= R; a += 2) for (const b of [-R, R]) { set(x + a, y + n + hh + 2, z + b, M.rosePil); set(x + b, y + n + hh + 2, z + a, M.rosePil); } return y + n + hh + 2; };
    const cap = (x, z, r, y) => { let q = r, yy = y; while (q > 0) { slab(x, yy, z, q, M.tealR); slab(x, yy + 1, z, q, M.tealR); yy += 2; q--; } fill(x, yy, z, x, yy + 4, z, M.rod); return yy + 4; };
    const roost = (x, z, r, y) => { for (let i = 0; i <= r; i++) slab(x, y - r + i, z, i, i === r ? M.paleBrick : M.rose); }; // upside-down stepped foot, for rooms hung in the air
    // the great spire
    const cx = 166, cz = 134; fill(cx - 9, 40, cz - 9, cx + 9, 51, cz + 9, M.paleBrick); fill(cx - 8, 52, cz - 8, cx + 8, 53, cz + 8, M.rose); shaft(cx, cz, 5, 54, 74); let y = crown(cx, cz, 5, 75, 4, 7); shaft(cx, cz, 3, y - 1, y + 9); y = crown(cx, cz, 3, y + 10, 2, 2); cap(cx, cz, 2, y - 0);
    // its companions, lower and lower towards us
    const tw = (x, z, r, h1, n, hh, c) => { const g = top(x, z, 56); fill(x - r - 1, g - 7, z - r - 1, x + r + 1, g + 1, z + r + 1, M.paleBrick); shaft(x, z, r, g + 2, h1); const q = crown(x, z, r, h1 + 1, n, hh); if (c) cap(x, z, r + n - 2, q); return q; };
    tw(142, 128, 3, 72, 3, 6, 1); tw(190, 140, 3, 66, 3, 6, 1); tw(150, 152, 2, 60, 2, 5, 1); tw(128, 146, 3, 58, 2, 5, 1); tw(178, 156, 2, 57, 2, 4, 1); tw(182, 116, 3, 80, 2, 5, 1); tw(154, 112, 2, 84, 2, 4, 1); tw(206, 130, 2, 60, 2, 5, 1);
    // rooms and bridges high up
    const walk = (x0, x1, y, z, w = 1) => { for (let x = Math.min(x0, x1); x <= Math.max(x0, x1); x++) { for (let k = -w; k <= w; k++) if (!get(x, y, z + k)) set(x, y, z + k, Math.abs(k) === w ? M.rosePil : M.paleBrick); for (const k of [-w, w]) { if (!get(x, y + 1, z + k)) set(x, y + 1, z + k, x % 3 ? M.rose : M.rosePil); } if (x % 8 === 4) set(x, y + 2, z + w, M.rod); } };
    walk(145, 161, 66, 130); walk(171, 187, 62, 138); walk(171, 179, 78, 118); roost(118, 132, 4, 76); shaft(118, 132, 3, 77, 83); slab(118, 84, 132, 4, M.paleBrick); cap(118, 132, 3, 85); walk(122, 139, 77, 131);
    // steps and a court before the spire
    for (let i = 0; i < 9; i++) fill(cx - 4, 44, cz + 10 + i, cx + 4, Math.max(50, 53 - (i >> 1)), cz + 10 + i, M.paleBrick); for (let i = 0; i < 4; i++) for (const k of [-6, 6]) { const zz = cz + 12 + i * 6, g = top(cx + k, zz, 60); if (g > 40) { fill(cx + k, g + 1, zz, cx + k, g + 2, zz, M.rosePil); set(cx + k, g + 3, zz, M.rod); } }
    // near ledge: gate of black glass, and a slim watchtower
    const gx = 96, gy = 57, gz = 180; const gr = top(gx, gz, 66); const B = gr + 1; fill(gx - 9, B - 6, gz - 3, gx + 9, B - 1, gz + 4, M.paleBrick); fill(gx - 11, B - 6, gz - 2, gx + 11, B - 2, gz + 7, M.paleBrick);
    for (let a = -9; a <= 9; a++) for (let b = 0; b <= 18; b++) { const d = Math.hypot(a, b - 9); if (d <= 9.4 && d > 6.6) { set(gx + a, B + b, gz, M.obs); if (d > 7.6) { set(gx + a, B + b, gz - 1, M.obs); set(gx + a, B + b, gz + 1, M.obs); } } else if (d <= 6.6) set(gx + a, B + b, gz, M.gate); } for (const k of [-10, 10]) { fill(gx + k, B, gz, gx + k, B + 3, gz, M.rosePil); set(gx + k, B + 4, gz, M.rod); }
    { const x = 70, z = 142; const g = top(x, z, 64); fill(x - 4, g - 8, z - 4, x + 4, g + 1, z + 4, M.paleBrick); shaft(x, z, 3, g + 2, 80); const q = crown(x, z, 3, 81, 3, 6); cap(x, z, 4, q); }
    // the thread of a bridge from the gate to the city
    { const a = [107, B - 1, 182], b = [128, 51, 158], n = 120; for (let i = 0; i <= n; i++) { const t = i / n, x = lerp(a[0], b[0], t) | 0, z = lerp(a[2], b[2], t) | 0, yy = Math.round(lerp(a[1], b[1], t) + Math.sin(t * Math.PI) * 3); for (let k = -1; k <= 2; k++) if (!get(x, yy, z + k)) set(x, yy, z + k, M.paleBrick); for (const k of [-2, 3]) { if (!get(x, yy, z + k)) set(x, yy, z + k, M.rosePil); set(x, yy + 1, z + k, M.rose); } if (i % 24 === 12) for (const k of [-2, 3]) set(x, yy + 2, z + k, M.rod); } }
    // far outposts
    for (const [x, z, r, h1] of [[56, 90, 2, 90], [226, 92, 2, 86], [112, 60, 3, 66], [196, 44, 2, 94], [28, 138, 2, 66], [150, 26, 2, 80], [104, 66, 2, 58]]) { const g = top(x, z, 92); if (g < 20) continue; fill(x - r - 1, g - 4, z - r - 1, x + r + 1, g + 1, z + r + 1, M.paleBrick); shaft(x, z, r, g + 2, h1); const q = crown(x, z, r, h1 + 1, 2, 4); cap(x, z, r, q); }
    // branching plum coral with glowing buds
    const coral = (x, y, z, n, w) => { const go = (x, y, z, n, dep) => { const h = 2 + rnd() * 3 | 0; for (let i = 0; i < h; i++) set(x, y + i, z, w ? M.plum : M.plumPost); y += h; if (n <= 0 || dep > 5) { set(x, y, z, M.bud); return; } const D = [[1, 0], [-1, 0], [0, 1], [0, -1]].sort(() => rnd() - .5); const c = 1 + (rnd() < .75) + (rnd() < .3); set(x, y, z, M.plum); for (let i = 0; i < c; i++) { const l = 1 + rnd() * 2 | 0; let q = x, k = z; for (let j = 0; j < l; j++) { q += D[i][0]; k += D[i][1]; set(q, y, k, M.plum); } go(q, y + 1, k, n - 1, dep + 1); } }; go(x, y, z, n, 0); };
    for (const [x, z, n] of [[197, 190, 4], [192, 184, 3], [201, 184, 3], [84, 190, 3], [110, 180, 1], [66, 150, 2]]) { const g = top(x, z); if (g > 30) coral(x, g + 1, z, n, 1); }
    for (let i = 0; i < 500; i++) { const x = 16 + rnd() * 228 | 0, z = 20 + rnd() * 180 | 0, g = top(x, z); if (get(x, g, z) !== M.pale) continue; let ok = true; for (let a = -3; a <= 3; a++) for (let b = -3; b <= 3; b++) if (get(x + a, g + 3, z + b)) ok = false; if (Math.hypot(x - cx, z - cz) < 30 && z > cz - 6 && rnd() < .8) ok = false; if (ok && rnd() < .4) coral(x, g + 1, z, 1 + rnd() * 2.5 | 0, 0); }
    // the void's clouds have a seam straight towards -z, so turn the whole world round and look the other way
    { const n = vox.slice(); for (let z = 0; z < D; z++) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) vox[W - 1 - x + W * (y + H * (D - 1 - z))] = n[x + W * (y + H * z)]; }
    return { cams: { span: { p: [129.6, 62.6, 23.6], t: [96, 66, 118], f: 47, foc: 88, ap: .01, cx: 2020, cy: 960 } }, sun: { d: [.80, .36, .28], c: [5.2, 4.2, 5.4], r: .03 }, sky: 8, fog: [.0022, .13, .07, .25], exp: 1.55, lamp: [2.0, 1.05, .5] };
  };
}
