// A forest of enormous old trees. One of them stands on its roots over a stream, with the light behind it.
{
  const { T, P, fb, pn, ramp, sc, ss, add } = HDK;
  const bark2 = (a, b, d, s) => (u, v) => { const w = fb(u, v, 3, s, 3, 2) * .2, r = Math.abs(2 * pn((u + w) * 6, v * 1.0, 6, 1, s + 3) - 1), f = fb(u + w, v, 16, s + 5, 4, 4), h = Math.pow(1 - r, .7) * .8 + f * .4; return [...ramp(P([d, a, b].join(' ')), h), 255, h * 2.3]; };
  add('redbark', bark2('6a3d28', 'a96d4a', '22100a', 611)); mat('redbark', 'redbark'); MATS[M.redbark].vary = 2;
  // bark with moss growing over it
  add('mossbark', (u, v) => { const b = T.redbark(u, v), m = T.moss(u, v), k = fb(u, v, 4, 621, 4); return k > .47 ? [m[0], m[1], m[2], 255, 2.2 + m[4]] : [b[0] * .8, b[1] * .85, b[2] * .8, 255, b[4]]; }); mat('mossbark', 'mossbark', { top: 'moss' }); MATS[M.moss].vary = 1;
  add('mosscob', (u, v) => { const b = T.cobble(u, v), m = T.moss(u, v), k = fb(u, v, 3, 631, 4); return k > .5 ? [m[0], m[1], m[2], 255, 2.2 + m[4]] : [b[0] * .95, b[1] * .92, b[2] * .82, 255, b[4]]; }); mat('mosscob', 'mosscob'); MATS[M.mosscob].vary = 1;
  mat('bloom', 'flowerB', { type: 1, shape: 1 });

  SCENES['giant-woods'] = function () {
    SEED = 41; const CX = 128;
    const sx = z => 149 + 5 * Math.sin((z - 176) * .03) * sstep(176, 120, z) - sstep(184, 212, z) * 8 + sstep(150, 40, z) * -10, hw = z => 5.5 + 2.5 * sstep(150, 172, z) * sstep(204, 190, z) + sstep(184, 204, z) * 6 + 1.5 * Math.sin(z * .09);
    const lvl = (x, z) => { const q = z + (h3(x >> 1, 3, 5) - .5) * 3; return q > 199 ? 22 : q > 184 ? 25 : q > 120 ? 30 : 32; };
    const ht = (x, z) => { const l = lvl(x, z), c = sx(z), d = Math.abs(x - c) - hw(z) + (fbm(x * .11, z * .11, 3) - .5) * 5; let h = l - 3 + sstep(-4, 1.5, d) * 5; if (d > 0) h += Math.min(d, 60) * .10 + (fbm(x * .05, z * .05, 7) - .4) * 9 * sstep(2, 20, d); if (z > 200) h += sstep(1, 9, d) * 2.5; h += sstep(70, 128, Math.abs(x - CX)) * 16 + sstep(60, 4, z) * 26; return [h | 0, l, d]; };
    for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) { const [h, l, d] = ht(x, z); const g = fbm(x * .09, z * .09, 17), t = h < l ? (g > .5 ? M.cobble : M.dirt) : d < 2.2 && g > .48 ? M.mosscob : g > .5 ? M.moss : M.grass; for (let y = 0; y <= h; y++) set(x, y, z, y === h ? t : y > h - 2 ? M.dirt : g > .42 ? M.mosscob : M.dirt); if (h < l) for (let y = h + 1; y <= l; y++) set(x, y, z, y === l ? M.water : M.waterFull); }
    const top = (x, z) => { let y = H - 1; while (y > 0 && !get(x, y, z)) y--; return y; }, gnd = (x, z) => ht(x, z)[0];
    const bk = (x, y, z, up) => fbm(x * .16 + y * .05, z * .16 + y * .11, 23) + up > .62 ? (up > .2 ? M.moss : M.mossbark) : M.redbark;
    // a thick crooked limb: points with radius
    const tube = (pts, mossy = .1) => { for (let i = 0; i + 1 < pts.length; i++) { const a = pts[i], b = pts[i + 1], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) * 1.5); for (let k = 0; k <= n; k++) { const t = k / n, X = lerp(a[0], b[0], t), Y = lerp(a[1], b[1], t), Z = lerp(a[2], b[2], t), r = lerp(a[3], b[3], t), R = Math.ceil(r); for (let p = -R; p <= R; p++) for (let q = -R; q <= R; q++) for (let s = -R; s <= R; s++) if (p * p + q * q + s * s <= r * r + .3) { const x = Math.round(X + p), y = Math.round(Y + q), z = Math.round(Z + s); set(x, y, z, bk(x, y, z, q > r * .45 ? mossy * 2 : mossy * .5)); } } } };
    const trunk = (x, z, y0, y1, R, fl, s) => { for (let y = y0; y <= y1; y++) { const k = y - y0, r0 = R * (1 - .28 * k / 90) + fl * R * Math.exp(-k / 5.5), Q = Math.ceil(r0 * 1.3); for (let a = -Q; a <= Q; a++) for (let b = -Q; b <= Q; b++) { const an = Math.atan2(b, a), e = r0 * (1 + .11 * Math.sin(an * 5 + s) + .07 * Math.sin(an * 9 + s * 2.3 + y * .03)); if (a * a + b * b <= e * e) set(x + a, y, z + b, bk(x + a, y, z + b, .17 * Math.exp(-k / 16) - .02)); } } };
    const LEAF = [M.oakLeaf, M.jungleLeaf, M.oakLeaf, M.limeLeaf];
    const crown = (x, y, z, r, m) => { blob(x | 0, y | 0, z | 0, Math.round(r), Math.max(2, Math.round(r * .42)), Math.round(r), m); hang(x | 0, y | 0, z | 0, Math.round(r), m); };
    const limb = (x, y, z, an, len, r, lm, up = .35) => { const c = Math.cos(an), s = Math.sin(an), P2 = [[x, y, z, r], [x + c * len * .5, y + len * up * .35, z + s * len * .5, r * .75], [x + c * len, y + len * up, z + s * len, r * .45]]; tube(P2, .16); crown(x + c * len, y + len * up + 1, z + s * len, len * .42 + 3, lm); crown(x + c * len * .7 + 3, y + len * up + 3, z + s * len * .7 - 2, len * .3 + 3, lm); for (let i = 2; i < len; i += 3) if (rnd() < .55) { const X = x + c * i | 0, Z = z + s * i | 0; let Y = y + len * up * .6 | 0; while (Y > y - 6 && get(X, Y, Z)) Y--; const n = 2 + rnd() * 6 | 0; for (let k = 0; k < n; k++) if (!get(X, Y - k, Z)) set(X, Y - k, Z, M.vine); } };
    const roots = (x, z, R, n, L, s) => { for (let i = 0; i < n; i++) { const an = i / n * 6.283 + s + rnd() * .5, l = L * (.7 + .6 * rnd()), c = Math.cos(an), q = Math.sin(an), b = rnd() - .5, p = []; for (let k = 0; k <= 4; k++) { const t = k / 4, X = x + c * (R * .8 + l * t) - q * b * l * t * t, Z = z + q * (R * .8 + l * t) + c * b * l * t * t; p.push([X, gnd(X | 0, Z | 0) + (1 - t) ** 2 * R * .9 + .3, Z, lerp(R * .36, 1, t)]); } tube(p, .22); } };
    const giant = (x, z, R, o = {}) => { const y = gnd(x, z) - 2, hh = o.h || 62 + rnd() * 14; trunk(x, z, y, y + hh, R, o.fl ?? .5, rnd() * 6); roots(x, z, R, o.n || 6, R * 1.7, rnd() * 6); if (o.bare) return; const n = o.k || 4, lm = o.leaf || LEAF[rnd() * 3 | 0]; for (let i = 0; i < n; i++) limb(x, y + hh * (.66 + .34 * i / n), z, i * 2.4 + rnd(), 9 + R * 1.3 + rnd() * 6, R * .3, lm, .3); crown(x, y + hh + 3, z, R * 1.6 + 5, lm); };

    // ---- the one on its roots
    const mx = 149, mz = 172, by = 46;
    trunk(mx, mz, by - 2, 111, 8.2, .32, 1.3);
    const leg = (dx, dz, b = 0, r = 3.1) => { const X = mx + dx, Z = mz + dz, g = gnd(X | 0, Z | 0), l = Math.hypot(dx, dz), ux = dx / l, uz = dz / l; tube([[mx + ux * 4.5, by + 4, mz + uz * 4.5, r + 1.3], [mx + ux * l * .48 - uz * b, by - 2, mz + uz * l * .48 + ux * b, r + .5], [mx + ux * l * .8 - uz * b, lerp(g, by, .45), mz + uz * l * .8 + ux * b, r], [X, g, Z, r * .8], [X + ux * 7, g - 1, Z + uz * 7, r * .5]], .2); };
    leg(-15, 7, 2); leg(15, 9, -2); leg(-19, -5, -2); leg(19, -4, 2, 3.4); leg(-11, 17, 1, 2.3); leg(12, 18, 0, 2.2); leg(-19, -15, 0); leg(21, -15, 0);
    for (const [a, y, l, u] of [[2.7, 76, 27, .18], [.35, 80, 27, .2], [3.9, 84, 24, .3], [5.3, 86, 24, .3], [1.5, 92, 20, .25], [2.2, 72, 17, .3]]) limb(mx, y, mz, a, l, 2.9, a === 2.2 ? M.limeLeaf : M.oakLeaf, u);

    // ---- the near one on the left, and the one that closes the right side
    giant(103, 189, 7.2, { h: 84, leaf: M.jungleLeaf, n: 7, k: 5 });
    limb(103, 64, 189, .3, 15, 2.6, M.oakLeaf, .25); limb(103, 58, 189, 2.6, 14, 2.4, M.limeLeaf, .3);
    // ---- the crowd behind, thinning towards the light
    const G = [[103, 189], [mx, mz]];
    for (const [x, z, R] of [[74, 168, 5.5], [112, 150, 5], [60, 205, 6], [188, 146, 6], [216, 150, 6.5], [92, 122, 5.5], [214, 118, 6], [120, 104, 5], [58, 132, 6], [84, 84, 5], [196, 76, 5.5], [236, 90, 6], [34, 168, 6], [26, 110, 6], [110, 62, 5], [158, 58, 4.5], [56, 62, 6], [220, 46, 6], [134, 24, 5], [90, 26, 6], [180, 26, 5], [28, 40, 6], [236, 190, 7], [30, 218, 7]]) { if (Math.abs(x - sx(z)) < hw(z) + R + 2) continue; giant(x, z, R); G.push([x, z]); }

    // ---- leaves that close the view to the sides, leaving the light a door in the middle
    for (const [x, y, z, r, m] of [[226, 66, 132, 17, 0], [238, 54, 142, 14, 1], [214, 84, 138, 17, 0], [244, 78, 150, 16, 0], [206, 56, 104, 14, 0], [226, 40, 110, 14, 1], [40, 62, 130, 16, 0], [50, 44, 120, 14, 1], [66, 84, 140, 15, 0], [96, 52, 84, 13, 1], [76, 66, 70, 16, 0], [180, 50, 60, 14, 0], [204, 74, 60, 16, 1], [120, 44, 30, 14, 0]]) crown(x, y, z, r, m ? M.limeLeaf : M.oakLeaf);
    // ---- young trees, ferns, grass, mushrooms, stones
    const free = (x, z) => { const y = top(x, z), m = get(x, y, z); return m === M.grass || m === M.moss ? y : -1; }, open = (x, z) => { const g = gnd(x, z), m = get(x, g, z); return (m === M.grass || m === M.moss) && !get(x, g + 1, z) ? g : -1; };
    for (let i = 0; i < 90; i++) { const x = 8 + rnd() * 240 | 0, z = 8 + rnd() * 185 | 0, g = open(x, z); if (g < 0 || Math.abs(x - sx(z)) < hw(z) + 5 || Math.hypot(x - mx, z - mz) < 30 || G.some(q => Math.hypot(x - q[0], z - q[1]) < 11)) continue; const h = 5 + rnd() * 7 | 0; for (let k = 1; k < h; k++) set(x, g + k, z, M.oakLog); crown(x, g + h, z, 3 + rnd() * 2, rnd() < .4 ? M.limeLeaf : M.oakLeaf); }
    const mush = (x, z, h, r, c) => { const g = gnd(x, z); for (let k = 1; k <= h; k++) set(x, g + k, z, M.capStem); for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) { const q = Math.max(Math.abs(a), Math.abs(b)); if (Math.abs(a) === r && Math.abs(b) === r) continue; if (q < r) set(x + a, g + h + 1, z + b, c); else { set(x + a, g + h, z + b, c); } } };
    mush(119, 208, 3, 2, M.capRed); for (const [x, z] of [[124, 205], [114, 213], [119, 212], [178, 196], [107, 210]]) { const g = gnd(x, z); set(x, g + 1, z, M.capStem); set(x, g + 2, z, M.capRed); } mush(90, 207, 4, 2, M.capRed); mush(170, 203, 3, 2, M.capRed); mush(127, 187, 3, 2, M.capRed); mush(176, 178, 3, 2, M.capRed);
    for (let i = 0; i < 26; i++) { const z = i < 10 ? 186 + rnd() * 30 | 0 : 130 + rnd() * 100 | 0, x = sx(z) + (rnd() < .5 ? -1 : 1) * (hw(z) - 1 + rnd() * 3) | 0, g = gnd(x, z), r = 1 + rnd() * 1.4; for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) for (let c = 0; c <= 2; c++) if (a * a + b * b + c * c < r * r + .4) { const m = get(x + a, g + c, z + b); if (!m || m === M.water || m === M.waterFull) set(x + a, g + c, z + b, c === (r | 0) ? M.moss : M.cobble); } }
    for (let z = 4; z < D; z++) for (let x = 4; x < W - 4; x++) { const g = open(x, z); if (g < 0) continue; const f = fbm(x * .1, z * .1, 51), q = rnd(); if (q < (f > .5 ? .34 : .07)) set(x, g + 1, z, M.fern); else if (q < .42 && f > .36) set(x, g + 1, z, M.tallgrass); else if (q > .985) set(x, g + 1, z, rnd() < .6 ? M.bloom : M.flowerY); }
    for (let z = 214; z < 236; z++) for (let x = 128; x < 141; x++) for (let y = Math.max(23, gnd(x, z) + 1); y < 40; y++) set(x, y, z, 0);
    for (let i = 0; i < 40; i++) { const x = 126 + rnd() * 34 | 0, z = 200 + rnd() * 18 | 0; if (get(x, 22, z) === M.water && !get(x, 23, z)) set(x, 23, z, M.lily); }
    fill(133, 20, 197, 136, 25, 200, M.mosscob);
    // ---- holes in the leaves, straight towards the sun, so the light comes down in beams
    const SD = [.34, .52, -.74], soft = new Set(['oakLeaf', 'jungleLeaf', 'limeLeaf', 'vine'].map(n => M[n]));
    const clearWay = (x, z) => { const y = gnd(x, z); let n = 0; for (let t = 4; t < 190; t += .5) { const Y = y + SD[1] * t; if (Y > H) break; for (const [a, b] of [[0, 0], [1.5, 0], [-1.5, 0], [0, 1.5]]) { const m = get(x + SD[0] * t + a, Y + b, z + SD[2] * t); if (m && !soft.has(m)) n++; } } return n < 3; };
    const holes = []; for (const [x, z] of [[146, 207], [158, 205], [166, 207], [176, 196], [190, 196], [180, 182], [136, 205], [170, 201], [184, 203], [128, 192], [122, 200], [112, 205]]) for (let q = 0; q < 60; q++) { const X = x + (rnd() - .5) * q * .25 | 0, Z = z + (rnd() - .5) * q * .25 | 0; if (clearWay(X, Z) && holes.every(h => Math.hypot(h[0] - X, h[1] - Z) > 7)) { holes.push([X, Z, 2.6 + rnd()]); break; } }
    for (let i = 0; i < 3000 && holes.length < 34; i++) { const X = 84 + rnd() * 126 | 0, Z = 96 + rnd() * 112 | 0; if (clearWay(X, Z) && holes.every(h => Math.hypot(h[0] - X, h[1] - Z) > 11)) holes.push([X, Z, 2.6 + rnd() * 1.6]); }
    if (typeof process !== 'undefined') console.log(holes.map(h => h.slice(0, 2).join()).join(' '));
    for (const [x, z, r] of holes) { const y = gnd(x, z); for (let t = 3; t < 190; t += .5) { const X = x + SD[0] * t, Y = y + SD[1] * t, Z = z + SD[2] * t, R = Math.ceil(r); if (Y > H) break; for (let a = -R; a <= R; a++) for (let b = -R; b <= R; b++) for (let c = -R; c <= R; c++) if (a * a + b * b + c * c <= r * r && Y + b > y + 4 && soft.has(get(X + a, Y + b, Z + c))) set(X + a, Y + b, Z + c, 0); } }
    const c = [134.5, 31.4, 227.5];
    return { cams: { span: { p: c, t: [134.5, 31.4, 100], f: 47, foc: 52, ap: .012, cx: 1500, cy: 1130 } }, sun: { d: [.34, .52, -.74], c: [10, 7.2, 3.6], r: .02 }, sky: 5, fog: [.0042, .32, .46, .25], exp: 1.35, lamp: [1, .7, .3] };
  };
}
