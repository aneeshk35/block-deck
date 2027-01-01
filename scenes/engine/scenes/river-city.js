// ---- shared city kit: coloured neon that lights the street, haze around lights, tower fronts, signs drawn with tubes
const CITY = (() => {
  // block numbers are limited to 255, so slots of blocks a city never uses are taken over
  const pool = Object.keys(M).filter(n => /^(coral|fan|t_|roof|sandstone|cherry|stoneSt|crystal|shard|cap|gill|kelp|wheat|jack|hay|soil|cactus|redSand|sandSmooth|nylium|nether|basalt|lava|magma|stem|crimson|berry|blossom|nbFence|snow|spruceSnow|end|purpur|portal|prism|seaLamp|amethyst|jungle|wist|blueLeaf|birch|pale|n[A-Z]|mushroom|pumpkin|ore|brickSt|oakSt|white[S]|ice|petals)/.test(n) && !/^(snowLeaf)$/.test(n));
  const rmat = (name, side, o = {}) => { if (M[name]) return M[name]; const k = pool.pop(); if (!k) throw new Error('no block slots left'); const i = M[k]; delete M[k]; MATS[i] = { top: TEXID[o.top || side], side: TEXID[side], bot: TEXID[o.bot || o.top || side], shape: o.shape || 0, em: o.em || 0, type: o.type || 0, area: o.area || 0, vary: o.vary || 0 }; M[name] = i; return i; };
  const { fb, sc, cl, ss, mod, add, mixc } = HDK;
  const COL = { pink: 'ff2a90', blue: '2a6cff', cyan: '18dcff', green: '2cff74', red: 'ff2420', purple: '9a38ff', orange: 'ff4a0a', white: 'fff0e0', yellow: 'ffc41e', amber: 'ff8a30', teal: '14ffc0' };
  const neonTex = c => { const n = 'ne_' + c; if (TEXID[n] === undefined) { const q = hex(COL[c]); add(n, () => [...q, 255, 0]); } return n; };
  // vary 3 = a light of its own colour (see the patch below)
  const A = 6.2, B = 9.8, MASK = { 3: [[0, A, A, 16, B, B]], 12: [[A, 0, A, B, 16, B]], 5: [[0, A, A, B, B, B], [A, A, A, B, 16, B]], 6: [[A, A, A, 16, B, B], [A, A, A, B, 16, B]], 9: [[0, A, A, B, B, B], [A, 0, A, B, B, B]], 10: [[A, A, A, 16, B, B], [A, 0, A, B, B, B]], 15: [[0, A, A, 16, B, B], [A, 0, A, B, 16, B]] };
  const swap = b => [b[2], b[1], b[0], b[5], b[4], b[3]], SH = {};
  const tube = (c, mask, zy) => { if (!MASK[mask]) mask = mask & 3 ? (mask & 12 ? 15 : 3) : 12; const k = mask + (zy ? 'z' : 'x'); if (!SH[k]) SH[k] = shape(MASK[mask].map(b => zy ? swap(b) : b)); return rmat('tb_' + c + k, neonTex(c), { em: CITY.tube, vary: 3, shape: SH[k] }); };
  const block = (c, em, sh) => rmat('bl_' + c + em + (sh || 0), neonTex(c), { em, vary: 3, shape: sh || 0 });
  // draw lines of tube: lines = [[colour,[x,y,x,y,...],closed?]...] in cells, y up; (ox,oy,oz) lower left. zy: on a wall facing +x or -x, cells run along dir*z
  const neon = (ox, oy, oz, lines, zy = false, dir = 1) => {
    const cells = new Map();
    const put = (x, y, b, c) => { const k = x + ',' + y, o = cells.get(k); cells.set(k, [(o ? o[0] : 0) | b, o && o[0] ? o[1] : c]); };
    for (const [c, pts, closed] of lines) {
      const P = []; for (let i = 0; i < pts.length; i += 2) P.push([pts[i], pts[i + 1]]); if (closed) P.push(P[0]);
      let px = Math.round(P[0][0]), py = Math.round(P[0][1]); put(px, py, 0, c);
      const go = (x, y) => { const d = x > px ? [2, 1] : x < px ? [1, 2] : y > py ? [4, 8] : [8, 4]; put(px, py, d[0], c); put(x, y, d[1], c); px = x; py = y; };
      for (let i = 1; i < P.length; i++) { const [ax, ay] = P[i - 1], [bx, by] = P[i], n = Math.ceil(Math.hypot(bx - ax, by - ay) * 4) + 1; for (let k = 1; k <= n; k++) { const x = Math.round(lerp(ax, bx, k / n)), y = Math.round(lerp(ay, by, k / n)); while (x !== px || y !== py) { if (x !== px && (Math.abs(x - px) >= Math.abs(y - py))) go(px + Math.sign(x - px), py); else go(px, py + Math.sign(y - py)); } } }
    }
    for (const [k, [b, c]] of cells) { const [x, y] = k.split(',').map(Number); if (zy) set(ox, oy + y, oz + dir * x, tube(c, dir > 0 ? b : (b & 12) | (b & 1) << 1 | (b & 2) >> 1, true)); else set(ox + x, oy + y, oz, tube(c, b, false)); }
  };
  const arc = (cx, cy, rx, ry, a0, a1, n = 24) => { const r = []; for (let i = 0; i <= n; i++) { const a = (a0 + (a1 - a0) * i / n) * Math.PI / 180; r.push(cx + rx * Math.cos(a), cy + ry * Math.sin(a)); } return r; };
  // the renderer, taught a few things
  const patch = (o = {}) => {
    const src = WebGL2RenderingContext.prototype.shaderSource, g1 = v => (+v).toFixed(4);
    WebGL2RenderingContext.prototype.shaderSource = function (sh, s) {
      if (s.includes('uniform usampler3D V,C')) {
        const rep = (a, b) => { if (!s.includes(a)) throw new Error('patch missed: ' + a.slice(0, 60)); s = s.split(a).join(b); };
        rep('vec3 lightAt(vec3 p,vec3 n,bool nw){', `vec3 lcol(vec4 l){int m=int(texelFetch(V,ivec3(l.xyz),0).r);vec4 a=texelFetch(MT,ivec2(m,0),0),b=texelFetch(MT,ivec2(m,1),0);return b.w>2.5?pow(texture(T,vec3(.5,.5,a.y)).rgb,vec3(2.2)):lamp;}
vec3 haze(vec3 p){if(NL<1)return vec3(0);float ws=0.,wc=0.;vec3 lp;vec4 pk;for(int i=0;i<10;i++){vec4 q=r4();int k=min(int(q.x*float(NL)),NL-1);vec4 l=texelFetch(LT,ivec2(k%256,k/256),0);vec3 v=l.xyz+.5-p;float w=l.w/(dot(v,v)+${g1(o.soft || 14)});ws+=w;if(r4().x*ws<w){lp=l.xyz+.5;pk=l;wc=w;}}if(wc<=0.)return vec3(0);vec3 v=lp-p;float ds=length(v);v/=ds;Hit h;bool oc=trace(p,v,ds,true,h);if(oc&&h.c!=ivec3(pk.xyz))return vec3(0);return lcol(pk)*ws/10.*float(NL);}
vec3 lightAt(vec3 p,vec3 n,bool nw){`);
        rep('i<8;i++', `i<${o.picks || 28};i++`); rep('vec3 q=lamp*ws/8.', `vec3 q=lcol(pk)*ws/${o.picks || 28}.`);
        rep('L+=th*(1.-tr)*(fog', `if(b==0&&${g1(o.haze || 0)}>0.)L+=th*haze(o+d*(r4().x*min(dist,${g1(o.reach || 150)})))*min(dist,${g1(o.reach || 150)})*${g1((o.haze || 0) * .001)};L+=th*(1.-tr)*(fog`);
        rep('if(h.b.z>2.5){if(b==0)', `if(h.b.w>2.5){if(b==0)mk.z=1.;if(sp)L+=th*al*h.b.x*${g1(o.bright || 2)};break;}else if(h.b.z>2.5){if(b==0)`);
        rep('float fr=.10+.9*pow(', `float fr=${o.gloss || '.14+.86'}*pow(`); rep('(r4().xyz-.5)*.05)', `(r4().xyz-.5)*${g1(o.rough || .03)})`);
        rep('if(b.w<.5)return q;', 'if(b.w<.5||b.w>2.5)return q;');
        for (const [a, b] of o.more || []) rep(a, b);
      }
      return src.call(this, sh, s);
    };
  };
  return { tube: 1.6, tubeM: (c, b) => tube(c, b), tubeOf: c => tube(c, 12), rmat, neon, block, arc, patch, COL, neonTex };
})();
SCENES['river-city'] = function () {
  SEED = 21; const wl = 10, { rmat, neon, block, arc } = CITY, { fb, sc, add, mixc } = HDK, h = h3;
  // ---- lit rooms: far ones are plain glowing panes, near ones have a frame, curtains and furniture
  const RC = [[255, 172, 84], [255, 204, 136], [255, 126, 62], [176, 212, 255]];
  const far = RC.map((c, i) => { const n = 'far' + i; add(n, (u, v) => [...sc(c, .72 + .28 * fb(u, v, 2, 31 + i, 2)), 255, 0]); return rmat(n, n, { em: [1.5, 1.35, 1.5, 1.1][i], area: 3 }); });
  const fr = (u, v) => Math.min(u, 1 - u) < .05 || v < .05 || v > .95;
  const near = RC.map((c, i) => [1, 0].map(lo => { const n = 'nr' + i + lo; add(n, (u, v) => { if (fr(u, v)) return [30, 32, 42, 255, 1.4]; let b = .55 + .4 * Math.exp(-((u - .5) ** 2 + (v - (lo ? -.2 : .5)) ** 2) * 3); if (lo) { const H = u < .4 ? .42 : u < .62 ? .12 : .3; if (v > 1 - H) b *= .2; } else if (u < .2 || u > .8) b *= .6; return [...sc(c, b), 255, 0]; }); return rmat(n, n, { em: 1.5, area: 3 }); }));
  add('pane', (u, v) => { const g = fb(u, v, 2, 423, 2); return [22 + g * 14, 30 + g * 18, 48 + g * 24, 255, 0]; }); rmat('pane', 'pane', { type: 3 });
  add('steel', (u, v) => { const e = Math.min(u, 1 - u, v, 1 - v), n = fb(u, v, 5, 77); return [...sc([126, 58, 48], (e < .06 ? .6 : .85) + n * .25), 255, e < .06 ? 0 : 1]; }); rmat('steel', 'steel');
  add('quay', (u, v) => { const x = Math.abs(u * 2 % 1 - .5), y = Math.abs(v * 2 % 1 - .5), e = Math.max(x, y), n = fb(u, v, 7, 416, 4); return [...sc([104, 104, 116], (e > .465 ? .5 : .82) + n * .3), 255, e > .465 ? 0 : 1 + n * .3]; }); rmat('quay', 'quay');
  rmat('steelThin', 'steel', { shape: shape([[6, 0, 6, 10, 16, 10]]) }); rmat('cab', 'c_pale', { shape: shape([[7, 0, 7, 9, 16, 9]]) }); rmat('red', CITY.neonTex('red'), { em: 3, vary: 3, shape: shape([[5, 0, 5, 11, 6, 11]]) });
  rmat('pearl', CITY.neonTex('amber'), { em: 1.2, vary: 3, shape: shape([[5, 5, 5, 11, 11, 11]]) }); rmat('lampW', CITY.neonTex('amber'), { em: 20, vary: 3, shape: shape([[4, 0, 4, 12, 9, 12], [6, 9, 6, 10, 12, 10]]) });
  rmat('crown', CITY.neonTex('amber'), { em: .55, vary: 3 }); rmat('crownB', CITY.neonTex('cyan'), { em: .5, vary: 3 }); rmat('railX', 'c_dark2', { shape: shape([[0, 13, 7, 16, 16, 9], [0, 5, 7, 16, 6, 9], [7, 0, 7, 9, 16, 9]]) });
  // ---- river and banks
  for (let z = 0; z < D; z++) for (let x = 0; x < W; x++) {
    const land = z < 122 || x < 46 || x > 216 || z > 234 || (z > 218 && x < 119), q = z > 218; fill(x, 0, z, x, wl - 5, z, M.stone);
    if (land) { const t = wl + (q ? 3 : 2); fill(x, wl - 4, z, x, t, z, M.quay); } else { fill(x, wl - 4, z, x, wl - 1, z, M.waterFull); set(x, wl, z, M.water); }
  }
  // ---- towers
  const TW = CITY.towers = [];
  const tower = (x0, z1, w, d, hh, o = {}) => {
    const y0 = wl + 3, x1 = x0 + w - 1, z0 = z1 - d + 1, wall = o.wall || M.c_dark2, st = o.st || 'grid', lit = o.lit || .4, id = o.id || (x0 * 7 + z1), P = o.near ? near : null;
    fill(x0, y0, z0, x1, y0 + hh - 1, z1, wall);
    const face = (n, put) => { for (let y = 3; y < hh - 2; y++) for (let i = 1; i < n - 1; i++) { let win, f, b; if (st === 'grid') { f = y / 4 | 0; b = (i - 1) / 3 | 0; win = y % 4 > 1 - (o.near ? 1 : 0) && (i - 1) % 3 < 2; } else if (st === 'band') { f = y / 3 | 0; b = (i - 1) / 5 | 0; win = y % 3 > 0; } else { f = y / 5 | 0; b = (i - 1) / 2 | 0; win = (i - 1) % 2 === 0 && y % 5 > 0; } if (!win) continue; const on = h(b + id, f, 5) < lit, c = Math.min(3, h(b, f + id, 9) * 3.5 | 0); put(i, y0 + y, on ? (P ? P[c][y % 4 === 1 ? 0 : 1] : far[c]) : M.pane); } };
    face(w, (i, y, m) => set(x0 + i, y, z1, m)); face(d, (i, y, m) => { set(x0, y, z0 + i, m); set(x1, y, z0 + i, m); });
    const top = y0 + hh; for (let x = x0 - (o.lip ? 1 : 0); x <= x1 + (o.lip ? 1 : 0); x++) { set(x, top - 1, z1 + (o.lip ? 1 : 0), o.trim || wall); }
    if (!o.noroof) { fill(x0 + 1, top, z1 - 1, x0 + 2, top + 1, z1, M.c_grey); } return top;
  };
  const stack = (cx, z1, lv, o) => { let y = 0; lv.forEach(([w, hh], i) => { const x0 = cx - (w >> 1); tower(x0, z1 - i * 2, w, Math.max(4, w - 2), hh, { ...o, id: cx * 5, noroof: 1 }); y = wl + 3 + hh; }); return y; };
  // back rows first: lower detail, hazier
  for (let i = 0; i < 30; i++) { const x = 2 + i * 8.6 | 0, c = Math.abs(x - 140) / 110; tower(x, 22 + (rnd() * 26 | 0), 8 + rnd() * 7 | 0, 10, 24 + (1 - c) * 34 + rnd() * 24 | 0, { st: pick(['grid', 'band', 'vert'], rnd()), lit: .3 + rnd() * .2, wall: pick([M.c_dark2, M.c_grey, M.c_blue], rnd()) }); }
  for (let i = 0; i < 17; i++) { const x = 4 + i * 15 | 0, c = Math.abs(x - 140) / 110; tower(x, 64 + (rnd() * 18 | 0), 11 + rnd() * 6 | 0, 14, 16 + (1 - c) * 24 + rnd() * 22 | 0, { st: pick(['grid', 'band', 'vert'], rnd()), lit: .3 + rnd() * .25, wall: pick([M.c_dark2, M.c_purple, M.c_grey, M.brick], rnd()) }); }
  // heroes by the water
  { const o = { wall: M.c_tan, st: 'vert', lit: .5 }; let t = stack(134, 104, [[26, 34], [20, 56], [14, 70], [8, 79]], o); fill(132, t, 92, 135, t + 2, 95, M.crown); fill(133, t + 3, 93, 134, t + 6, 94, M.c_tan); fill(133, t + 7, 93, 133, t + 12, 93, M.cab); set(133, t + 13 > 110 ? 110 : t + 13, 93, M.red); for (const [y, x0, x1, z] of [[wl + 36, 121, 146, 104], [wl + 58, 124, 143, 102], [wl + 72, 127, 140, 100]]) for (let x = x0; x <= x1; x++) set(x, y, z, M.crown); }
  { const t = tower(160, 108, 17, 16, 62, { wall: M.c_blue, st: 'band', lit: .42 }); for (let k = 0; k < 9; k++) fill(160 + k, t, 94, 168 - 0 + 8 - k, t + k, 107 - 0, M.c_blue); for (let k = 0; k < 9; k++) { set(160 + k, t + k, 108, M.crownB); set(176 - k, t + k, 108, M.crownB); } }
  { const t = tower(96, 110, 18, 16, 48, { wall: M.brick, st: 'grid', lit: .45, trim: M.c_cream, lip: 1 }); for (const [a, b] of [[102, 100], [108, 100]]) { fill(a, t, b, a + 2, t + 2, b + 2, M.dark); } for (let y = 0; y < 5; y++) for (let a = -3; a <= 3; a++) for (let b = -3; b <= 3; b++) if (Math.hypot(a, b) < 3.2) set(105 + a, t + 3 + y, 101 + b, M.spruce); for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) set(105 + a, t + 8, 101 + b, M.dark); set(105, t + 9, 101, M.dark); }
  tower(114, 117, 12, 10, 20, { wall: M.c_cream, st: 'grid', lit: .6, lip: 1 }); tower(146, 116, 13, 10, 26, { wall: M.c_red, st: 'grid', lit: .5, lip: 1 }); tower(76, 114, 18, 14, 34, { wall: M.c_dark2, st: 'vert', lit: .5 }); tower(56, 112, 17, 14, 44, { wall: M.c_purple, st: 'grid', lit: .4 }); tower(180, 112, 12, 14, 40, { wall: M.c_dark2, st: 'grid', lit: .45 });
  // left bank, nearest at the left edge of the picture
  const L = (z1, d, w, hh, o) => tower(44 - w + (o.in || 0), z1, w, d, hh, { near: z1 > 150 ? 1 : 0, ...o });
  L(206, 22, 40, 74, { wall: M.c_dark2, st: 'grid', lit: .34, trim: M.c_grey }); L(181, 20, 34, 46, { wall: M.brick, st: 'grid', lit: .42, in: -2 }); L(158, 18, 34, 84, { wall: M.c_blue, st: 'band', lit: .4, near: 0, in: -4 }); L(137, 16, 36, 52, { wall: M.c_tan, st: 'vert', lit: .45, in: -1 });
  for (let z = 200; z > 126; z -= 1) { const s = 42; if (z % 11 === 0) { fill(s, wl + 3, z, s, wl + 7, z, M.cab); set(s, wl + 8, z, M.lampW); } set(45, wl + 3, z, M.railX); }
  for (let y = 9; y < 70; y += 8) for (let z = 186; z < 206; z++) { set(44, wl + 3 + y, z, M.c_grey); if (h(z >> 2, y, 3) < .5) set(44, wl + 4 + y, z, M.fenceZ); }
  // right bank behind the bridge
  for (const [z, w, hh, wall, st] of [[200, 30, 58, M.c_purple, 'grid'], [176, 34, 40, M.c_dark2, 'band'], [152, 30, 66, M.brick, 'grid'], [130, 34, 46, M.c_blue, 'vert']]) tower(222, z, w, 20, hh, { wall, st, lit: .42, near: z > 180 ? 1 : 0 });
  // lamps along the far water's edge
  for (let x = 50; x < 216; x += 9) { fill(x, wl + 3, 120, x, wl + 6, 120, M.cab); set(x, wl + 7, 120, M.lampW); }
  // ---- the bridge: two portals, cables, a road deck, and rails on our side for the train
  const bx = 178, dk = wl + 15, T1 = 190, T2 = 142, th = 38;
  for (let z = 110; z < 256; z++) { fill(bx, dk, z, bx + 12, dk, z, M.c_dark2); for (const x of [bx, bx + 12]) { set(x, dk + 1, z, M.steel); set(x, dk - 1, z, z % 4 < 2 ? M.steel : 0); set(x, dk - 2, z, M.steel); } for (let x = bx - 5; x < bx; x++) set(x, dk, z, x === bx - 5 ? M.steel : M.c_dark2); if (z % 8 === 0) for (let k = 0; k < 4; k++) set(bx - 1 - k, dk - 4 + k + 1, z, M.steel); if (z % 6 === 0) { set(bx - 5, dk - 1, z, M.pearl); } }
  for (const z of [T1, T2]) { for (const x of [bx + 1, bx + 10]) { fill(x, wl - 4, z - 1, x + 1, dk + th, z + 1, M.steel); } for (const y of [dk + 12, dk + 25, dk + th - 1]) fill(bx + 1, y, z - 1, bx + 11, y + 1, z + 1, M.steel); fill(bx - 3, wl - 4, z - 3, bx + 14, wl + 2, z + 3, M.quay); for (const x of [bx + 1, bx + 11]) set(x, dk + th + 1, z, M.red); }
  const cable = z => { const a = (T1 + T2) / 2, hs = (T1 - T2) / 2; if (z <= T1 && z >= T2) return 4 + (th - 4) * ((z - a) / hs) ** 2; const d = z > T1 ? z - T1 : T2 - z; return Math.max(1, th - d * 1.05); };
  for (const x of [bx + 1, bx + 11]) { let py = null; for (let z = 110; z < 250; z++) { const y = Math.round(cable(z)); const lo = py === null ? y : Math.min(y, py), hi = py === null ? y : Math.max(y, py); for (let q = lo; q <= hi; q++) if (!get(x, dk + q, z)) set(x, dk + q, z, M.steel); if (z % 3 === 0 && !get(x, dk + y + 1, z)) set(x, dk + y + 1, z, M.pearl); if (z % 6 === 0) for (let q = 2; q < y; q++) if (!get(x, dk + q, z)) set(x, dk + q, z, M.cab); py = y; } }
  // ---- our side: quay with railing, lamps, tree, bench; a little boat on the water
  rmat('railZ', 'c_dark2', { shape: shape([[7, 13, 0, 9, 16, 16], [7, 5, 0, 9, 6, 16], [7, 0, 7, 9, 16, 9]]) });
  for (let x = 47; x < 119; x++) set(x, wl + 4, 219, M.railX); for (let z = 220; z < 235; z++) set(118, wl + 4, z, M.railZ); for (let x = 119; x < 216; x++) set(x, wl + 4, 235, M.railX);
  const lamp = (x, z, n = 6) => { set(x, wl + 4, z, M.c_dark2); fill(x, wl + 5, z, x, wl + 3 + n, z, M.cab); set(x, wl + 4 + n, z, M.lampW); }; lamp(117, 220, 7); lamp(97, 221); lamp(104, 231, 4);
  bigTree(109, wl + 4, 224, 12, .8, M.oakLog, M.goldLeaf); for (let a = -3; a <= 4; a++) for (let b = -2; b <= 3; b++) { const e = a < -2 || a > 3 || b < -1 || b > 2; if (e) set(109 + a, wl + 4, 224 + b, M.brick); else if (!get(109 + a, wl + 4, 224 + b)) set(109 + a, wl + 4, 224 + b, M.grass); }
  for (let i = 0; i < 9; i++) { const x = 109 + Math.round(Math.cos(i * 2.4) * (3 + i * .55)), z = 225 + Math.round(Math.sin(i * 2.4) * (2 + i * .4)); let y = wl + 40; while (y > wl + 8 && !get(x, y, z)) y--; while (y > wl + 8 && get(x, y, z)) y--; if (y > wl + 9) { set(x, y, z, M.lantern); } }
  for (const [x, n] of [[112, 1], [113, 2], [114, 1]]) fill(x, wl + 4, 230, x, wl + 3 + n, 230, M.oak); for (const x of [100, 101, 102]) set(x, wl + 4, 221, M.slab);
  for (const [x, z, y] of [[150, 226, 3], [153, 225, 2], [151, 223, 1]]) { fill(x, wl - 4, z, x, wl + y, z, M.oakLog); } set(150, wl + 4, 226, M.lantern);
  { const x = 141, z = 196; for (let i = -4; i <= 5; i++) { const w = i > 3 ? 1 : 2; for (let a = -w; a <= w; a++) { set(x + i, wl, z + a, M.c_white); if (Math.abs(a) === w || i === 5) set(x + i, wl + 1, z + a, M.c_red); else set(x + i, wl + 1, z + a, i < 3 ? M.oak : 0); } } fill(x - 3, wl + 2, z - 1, x, wl + 3, z + 1, M.c_white); for (const i of [-2, -1]) { set(x + i, wl + 3, z + 1, near[0][1]); } set(x, wl + 3, z, near[1][1]); fill(x - 4, wl + 4, z - 2, x + 1, wl + 4, z + 2, M.darkSlab); fill(x - 1, wl + 5, z, x - 1, wl + 8, z, M.cab); set(x - 1, wl + 9, z, M.lampW); set(x + 5, wl + 2, z, M.pearl); }
  CITY.patch({ haze: .55, soft: 18, picks: 40, bright: 1.5, gloss: '.12+.88', rough: .02, reach: 220, more: [
    ['vec3 lo=mix(vec3(.42,.20,.44),vec3(1.35,.46,.26),az*az*az),mi=mix(vec3(.20,.13,.42),vec3(.72,.25,.46),az*az),hi=vec3(.055,.06,.25)', 'vec3 lo=mix(vec3(.16,.22,.44),vec3(1.7,.60,.20),az*az*az),mi=mix(vec3(.05,.10,.30),vec3(.19,.19,.44),az*az),hi=vec3(.012,.030,.12)'],
    ['lit=SKY==1?vec3(1.25,.52,.50)', 'lit=SKY==1?vec3(.62,.30,.40)'], ['shd=SKY==1?vec3(.40,.22,.48)', 'shd=SKY==1?vec3(.07,.10,.24)']] });
  return { cams: { span: { p: [128, wl + 9.2, 243], t: [128, wl + 9.2, 100], f: 50, foc: 60, ap: .008, cx: 1560, cy: 1080 } }, sun: { d: [-.12, -.01, -1], c: [1.6, .7, .35], r: .05 }, sky: 1, fog: [.0026, .10, .12, .24], exp: 1.25, lamp: [1, .6, .3] };
};
