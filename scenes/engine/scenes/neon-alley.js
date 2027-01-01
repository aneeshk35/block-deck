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
SCENES['neon-alley'] = function () {
  SEED = 11; const G = 20, { rmat, neon, block, arc } = CITY, { fb, sc, add, ss } = HDK;
  // ---- own blocks
  const gl = (c, k = .3) => (u, v) => { const n = fb(u, v, 5, 412, 4), g = h3(u * 128 | 0, v * 128 | 0, 411); return [...sc(c, .75 + n * k + g * .1), 255, n * .25 + g * .12]; };
  add('wet', gl([30, 32, 40])); add('wetW', gl([176, 178, 186])); add('wetY', gl([190, 140, 40]));
  add('wtile', (u, v) => { const x = Math.abs(u * 2 % 1 - .5), y = Math.abs(v * 2 % 1 - .5), e = Math.max(x, y), n = fb(u, v, 7, 416, 4); return [...sc([64, 66, 78], (e > .465 ? .5 : .85) + n * .25), 255, e > .465 ? 0 : 1 + n * .2]; });
  for (const n of ['wet', 'wetW', 'wetY', 'wtile']) rmat(n, n, { type: 3 });
  // shop fronts: a counter row, glass with a few things in it, plain glowing glass
  const fr = (u, v) => Math.min(u, 1 - u) < .045 || v < .05 || v > .95, FR = [24, 21, 24, 255, 2];
  const shop = (bg, dots, kind) => (u, v) => { if (fr(u, v)) return FR; const c = sc(bg, (1 - .4 * v) * (.85 + .25 * fb(u, v, 2, 61, 2))); if (!kind) return [...c, 255, 0]; const k = Math.floor(u * 3.99), x = Math.abs(u * 4 - k - .5), H = .22 + .3 * h3(k, kind, 71); if (v > .86) return [...sc(dots[0], .5), 255, 0]; if (v > .86 - H && x < .2 + .14 * h3(k, kind, 72)) return [...sc(dots[1 + Math.floor(h3(k, kind, 73) * (dots.length - 1))], .8), 255, 0]; return [...c, 255, 0]; };
  for (const [n, bg, d, em] of [['A', [255, 160, 70], [[70, 32, 14], [150, 54, 24], [96, 52, 26], [190, 110, 50]], 1.2], ['P', [255, 80, 165], [[80, 20, 70], [110, 30, 120], [70, 110, 190], [170, 30, 90]], 1.3], ['T', [110, 255, 226], [[16, 60, 60], [30, 110, 110], [200, 230, 230], [30, 80, 140]], 1.0]]) { add('shop' + n, shop(bg, d, 0)); rmat('shop' + n, 'shop' + n, { em, vary: 3 }); add('shop' + n + '1', shop(bg, d, 1)); rmat('shop' + n + '1', 'shop' + n + '1', { em, vary: 3 }); }
  const room = (c, lo) => (u, v) => { if (fr(u, v)) return [34, 36, 44, 255, 1.4]; let b = .55 + .35 * Math.exp(-((u - .5) ** 2 + (v - (lo ? -.2 : .5)) ** 2) * 3); if (lo) { const H = u < .4 ? .42 : u < .62 ? .12 : .3; if (v > 1 - H) b *= .22; } else if (u < .2 || u > .8) b *= .62 + .25 * Math.abs(Math.sin(u * 60)); return [...sc(c, b), 255, 0]; };
  const ROOM = [[255, 178, 92], [255, 206, 140], [255, 128, 66], [150, 200, 255]].map((c, i) => [1, 0].map(lo => { const n = 'room' + i + lo; add(n, room(c, lo)); return rmat(n, n, { em: [1.7, 1.6, 1.7, 1.3][i], area: 3 }); }));
  const stripe = (a, b) => (u, v) => { const k = (u * 2 % 1) < .5; return [...sc(k ? a : b, .85 + .2 * fb(u, v, 6, 77)), 255, .3]; };
  add('awR', stripe([176, 30, 34], [226, 214, 200])); add('awG', stripe([20, 110, 104], [226, 220, 206])); add('awB', stripe([60, 36, 130], [230, 150, 70]));
  for (const c of ['R', 'G', 'B']) { rmat('aw' + c + 'l', 'aw' + c, { shape: shape([[0, 9, 0, 6, 15, 16], [5, 6, 0, 11, 12, 16], [10, 3, 0, 16, 9, 16]]) }); rmat('aw' + c + 'r', 'aw' + c, { shape: shape([[10, 9, 0, 16, 15, 16], [5, 6, 0, 11, 12, 16], [0, 3, 0, 6, 9, 16]]) }); }
  rmat('ac', 'c_pale', { shape: shape([[2, 1, 1, 14, 12, 15]]) }); rmat('pipe', 'iron', { shape: shape([[5, 0, 5, 11, 16, 11]]) }); rmat('rod', 'c_dark2', { shape: shape([[0, 7, 7, 16, 9, 9]]) }); rmat('cable', 'c_black', { shape: shape([[7.3, 0, 7.3, 8.7, 16, 8.7]]) });
  const S_PAP = shape([[3, 2, 3, 13, 13, 13], [5, 13, 5, 11, 14.5, 11], [7, 14, 7, 9, 16, 9]]);
  add('carS', (u, v) => { const d = Math.hypot(u - .5, v - .82); return d < .3 ? [...sc(d < .13 ? [150, 150, 158] : [16, 16, 18], 1), 255, 1] : v > .84 ? [18, 18, 20, 255, 0] : [226, 160, 24, 255, .5]; });
  add('carP', (u, v) => v > .84 ? [18, 18, 20, 255, 0] : v < .22 && v > .1 ? [30, 30, 34, 255, .5] : [226, 160, 24, 255, .5]); add('carT', () => [226, 160, 24, 255, .5]);
  rmat('carS', 'carS', { top: 'carT', shape: shape([[0, 1, 0, 16, 15, 16]]) }); rmat('carP', 'carP', { top: 'carT', shape: shape([[0, 1, 0, 16, 15, 16]]) }); rmat('carG', 'glassDark', { top: 'carT', type: 3, shape: shape([[1.5, -1, 0, 14.5, 10, 16]]) });
  // ---- street
  const xl = 115, xr = 140, r0 = 121, r1 = 134;
  for (let z = 0; z < D; z++) for (let x = 60; x < 196; x++) { const road = x >= r0 && x <= r1; fill(x, G - 3, z, x, G - 1, z, road ? M.wet : M.wtile); if (road && x === 127 && z % 6 < 3) set(x, G - 1, z, M.wetY); if (x === r0 - 1 || x === r1 + 1) set(x, G - 1, z, M.c_pale); }
  for (const [a, b] of [[214, 219], [120, 124]]) for (let z = a; z <= b; z++) for (let x = r0 + 1; x < r1; x++) set(x, G - 1, z, (x - r0) % 4 < 2 ? M.wetW : M.wet);
  // ---- fronts. F(s) writes at depth 'o' out from the front (0 = wall, 1 = over the pavement)
  const at = s => (o, y, z, m) => set(s < 0 ? xl + o : xr - o, y, z, m);
  const lits = [0, 1, 2, 0, 3];
  const building = (s, z0, z1, h, o) => {
    const P = at(s), wall = o.wall, trim = o.trim || M.c_dark2, fh = o.fh || 4, bay = o.bay || 4, W_ = z1 - z0;
    for (let d = 0; d < 22; d++) for (let z = z0; z <= z1; z++) for (let y = G; y < G + h; y++) P(-d, y, z, wall);
    for (let y = G + 6; y < G + h - 1; y++) { const f = Math.floor((y - G - 6) / fh), q = (y - G - 6) % fh; for (let z = z0 + 1; z < z1; z++) { const b = Math.floor((z - z0 - 1) / bay), k = (z - z0 - 1) % bay; if (q === 0) continue; if (k === bay - 1) continue; const r = h3(b + z0, f, 5 + s), on = r < (o.lit || .36); P(0, y, z, on ? ROOM[lits[Math.floor(h3(b, f + z0, 9) * 5)]][q === 1 ? 0 : 1] : M.glassDark); } 
      for (let d = 1; d < 20; d++) { const b = Math.floor((d - 1) / bay), k = (d - 1) % bay; if (q === 0 || k === bay - 1) continue; const on = h3(b + z1, f, 15 + s) < (o.lit || .36); set(s < 0 ? xl - d : xr + d, y, z1, on ? ROOM[lits[Math.floor(h3(b, f + z1, 19) * 5)]][q === 1 ? 0 : 1] : M.glassDark); } }
    // piers and ledges stand out
    if (o.pier) for (let z = z0; z <= z1; z += bay * (o.pier > 1 ? 2 : 1)) for (let y = G + 6; y < G + h + 1; y++) P(1, y, z, trim);
    if (o.ledge) for (let y = G + 6; y < G + h; y += fh * o.ledge) for (let z = z0; z <= z1; z++) P(1, y, z, trim);
    if (o.balc) for (let f = 1; G + 6 + f * fh < G + h - 4; f++) for (let b = 0; b < W_ / bay - 1; b++) if (h3(b, f, z0) < .6) { const y = G + 6 + f * fh, z = z0 + 1 + b * bay; for (let k = 0; k < bay - 1; k++) { P(1, y, z + k, trim); P(1, y + 1, z + k, M.fenceZ); if (h3(k, f, z) < .3) P(1, y + 2, z + k, M.fern); } }
    for (let z = z0; z <= z1; z++) { P(0, G + h, z, trim); P(1, G + h - 1, z, trim); }
    for (let i = 0; i < W_ / 3; i++) { const f = 1 + rnd() * (h / fh - 3) | 0, b = rnd() * (W_ / bay) | 0; const y = G + 6 + f * fh, z = z0 + 1 + b * bay + 1; if (!o.balc && z < z1) P(1, y, z, M.ac); }
    if (o.pipe) fill(s < 0 ? xl + 1 : xr - 1, G, z0 + o.pipe, s < 0 ? xl + 1 : xr - 1, G + h - 3, z0 + o.pipe, M.pipe);
    // shops
    const sh = o.shop || 'A', aw = o.aw || 'R'; for (let z = z0; z <= z1; z++) { const e = z === z0 || z === z1 || (z - z0) % 7 === 0; for (let y = G; y < G + 4; y++) P(0, y, z, e || y === G ? trim : M['shop' + sh + (y === G + 1 ? '1' : '')]); P(0, G + 4, z, trim); P(0, G + 5, z, trim); P(1, G + 5, z, trim); if (o.aw && !e || o.aw && z !== z0 && z !== z1) { P(1, G + 4, z, M['aw' + aw + (s < 0 ? 'l' : 'r')]); P(2, G + 3, z, M['aw' + aw + (s < 0 ? 'l' : 'r')]); } }
    if (o.door) for (let y = G; y < G + 3; y++) P(0, y, z0 + o.door, M.door);
    if (o.top) { for (let d = 4; d < 16; d++) for (let z = z0 + 3; z <= z1 - 3; z++) for (let y = G + h; y < G + h + o.top; y++) P(-d, y, z, (y - G) % 4 && (z + d) % 3 && h3(z >> 2, y >> 2, 3) < .4 ? M.litA : wall); }
  };
  // left side, near to far
  building(-1, 214, 236, 30, { wall: M.brick, trim: M.dark, bay: 4, ledge: 2, shop: 'A', aw: 'R', door: 3, balc: 1, lit: .3 });
  building(-1, 196, 213, 52, { wall: M.c_purple, trim: M.c_dark2, pier: 1, shop: 'P', aw: 'B', pipe: 2, lit: .4 });
  building(-1, 174, 195, 40, { wall: M.c_cyan, trim: M.c_black, bay: 5, ledge: 1, shop: 'T', lit: .34 });
  building(-1, 150, 173, 68, { wall: M.c_dark2, trim: M.c_grey, pier: 1, shop: 'A', aw: 'G', lit: .45 });
  building(-1, 126, 149, 48, { wall: M.c_red, trim: M.c_dark2, balc: 1, shop: 'P', lit: .4 });
  building(-1, 70, 119, 82, { wall: M.c_blue, trim: M.c_grey, pier: 2, bay: 5, shop: 'T', lit: .45 });
  // right side
  building(1, 222, 238, 34, { wall: M.c_dark2, trim: M.c_black, bay: 4, ledge: 1, shop: 'T', lit: .25 });
  building(1, 203, 221, 44, { wall: M.brick, trim: M.dark, balc: 1, shop: 'A', aw: 'G', door: 5, lit: .4 });
  building(1, 180, 202, 62, { wall: M.c_blue, trim: M.c_dark2, pier: 1, shop: 'P', lit: .42 });
  building(1, 158, 179, 42, { wall: M.c_red, trim: M.c_black, bay: 5, ledge: 1, shop: 'A', aw: 'R', lit: .4 });
  building(1, 126, 157, 76, { wall: M.c_purple, trim: M.c_grey, pier: 1, shop: 'T', lit: .45 });
  building(1, 70, 119, 58, { wall: M.c_dark2, trim: M.c_grey, ledge: 2, shop: 'A', lit: .45 });
  // tower that closes the street
  const tower = (x0, x1, z, h, wall, lit, n) => { fill(x0, G - 3, z - 16, x1, G + h, z, wall); for (let y = G + 5; y < G + h - 2; y++) for (let x = x0 + 1; x < x1; x++) if ((y - G) % 4 && (x - x0) % 3) set(x, y, z, h3((x - x0) / 3 | 0, (y - G) / 4 | 0, n) < lit ? ROOM[lits[Math.floor(h3((x - x0) / 3 | 0, (y - G) / 4 | 0, n + 1) * 5)]][1] : M.glassDark); };
  tower(60, 196, 30, 50, M.c_dark2, .4, 31); tower(112, 143, 52, 74, M.c_dark2, .5, 33); tower(119, 136, 50, 86, M.c_grey, .5, 35); fill(127, G + 86, 42, 127, G + 91, 42, M.pipe);
  // footbridge over the street
  for (let x = xl; x <= xr; x++) { fill(x, G + 8, 104, x, G + 8, 108, M.c_dark2); set(x, G + 9, 108, M.glassBlue); set(x, G + 10, 108, M.glassBlue); set(x, G + 11, 108, M.c_grey); fill(x, G + 12, 104, x, G + 12, 108, M.c_dark2); fill(x, G + 9, 105, x, G + 11, 105, M.shopA); set(x, G + 7, 108, CITY.tube && CITY.neon ? 0 : 0); }
  neon(xl, G + 7, 109, [['cyan', [0, 0, 25, 0]]]);
  // ---- signs that stick out over the pavement: panel with a picture of tubes
  const sign = (s, z, y, w, h, back, lines, rim) => { const x0 = s < 0 ? xl + 2 : xr - 1 - w; fill(x0, G + y, z, x0 + w - 1, G + y + h - 1, z, back); for (const yy of [1, h - 2]) { set(s < 0 ? xl + 1 : xr - 1, G + y + yy, z, M.rod); } const L = [...lines]; if (rim) L.unshift([rim, [0, 0, w - 1, 0, w - 1, h - 1, 0, h - 1], 1]); neon(x0, G + y, z + 1, L); };
  const K = M.c_black, bowl = [['yellow', [1, 4, 7, 4, 7, 3, 6, 2, 5, 1, 3, 1, 2, 2, 1, 3], 1], ['white', [2, 6, 2, 7, 3, 8, 3, 9]], ['white', [5, 6, 5, 7, 6, 8, 6, 9]]];
  const glass = [['cyan', [1, 9, 7, 9, 4, 5, 1, 9]], ['cyan', [4, 5, 4, 2]], ['cyan', [2, 2, 6, 2]], ['pink', [6, 10, 7, 11]], ['green', [4, 7, 4, 7]]];
  const moon = [['yellow', arc(4, 5, 3.4, 4, 50, 310)], ['yellow', arc(5.6, 5, 2, 3, 70, 290)], ['white', [7, 5, 7, 5]]];
  const arrow = [['pink', [3, 11, 3, 4]], ['pink', [5, 11, 5, 4]], ['pink', [3, 11, 5, 11]], ['yellow', [1, 4, 4, 1, 7, 4, 1, 4]]];
  const brella = [['purple', [0, 5, 1, 7, 3, 8, 5, 8, 7, 7, 8, 5, 0, 5]], ['white', [4, 5, 4, 1, 3, 1, 2, 1, 2, 2]]];
  const shroom = [['red', [0, 5, 1, 7, 3, 8, 5, 8, 7, 7, 8, 5, 0, 5]], ['white', [3, 4, 3, 1, 5, 1, 5, 4]]];
  const heart = [['pink', [4, 1, 0, 5, 0, 7, 1, 8, 3, 8, 4, 6, 5, 8, 7, 8, 8, 7, 8, 5, 4, 1]]];
  const bolt = [['yellow', [5, 11, 1, 5, 4, 5, 2, 0, 7, 7, 4, 7, 6, 11, 5, 11]]];
  sign(-1, 226, 5, 6, 10, M.dark, [['teal', [0, 4, 5, 4, 5, 3, 4, 3, 4, 2, 1, 2, 1, 3, 0, 3], 1], ['teal', [1, 1, 4, 1]], ['orange', [1, 5, 4, 5]], ['white', [1, 6, 1, 7, 2, 7, 2, 8]], ['white', [3, 6, 3, 7, 4, 7, 4, 8]]]);
  sign(1, 184, 2, 9, 10, K, moon); sign(-1, 176, 2, 9, 9, K, brella); sign(1, 162, 5, 9, 10, K, heart);
  sign(-1, 152, 4, 9, 13, K, arrow); sign(-1, 132, 14, 9, 12, K, bolt); sign(1, 138, 9, 9, 9, K, shroom, 'green'); sign(-1, 112, 10, 9, 13, K, arrow); sign(1, 112, 15, 9, 10, K, moon, 'pink');
  // tall light strips on the corners
  for (const [s, z, a, b, c] of [[-1, 214, 7, 29, 'pink'], [-1, 196, 20, 50, 'blue'], [1, 203, 24, 42, 'orange'], [1, 180, 24, 60, 'purple'], [-1, 150, 24, 66, 'cyan'], [1, 126, 30, 74, 'pink'], [-1, 174, 24, 38, 'teal']]) for (let y = a; y < b; y++) set(s < 0 ? xl + 2 : xr - 2, G + y, z, CITY.neon && CITY.tubeOf(c));
  // ---- the koi, hung over the street
  const kz = 209; {
    const plate = shape([[0, 0, 5, 16, 16, 8]]), F = {};
    const scale = q => (u, v) => { const r = Math.floor(v * 2), x = (u * 2 + (r & 1) * .5) % 1 - .5, y = v * 2 - r, d = Math.hypot(x, y * .9); return [...sc(q, d > .62 ? .5 : 1 - .35 * y * (d > .45 ? 1.3 : .5)), 255, 0]; };
    for (const [n, c, em] of [['o', [255, 84, 18], .62], ['w', [255, 226, 196], .5], ['r', [255, 30, 26], .5]]) { add('koi' + n, scale(c)); F[n] = rmat('koi' + n, 'koi' + n, { em, vary: 3, shape: plate }); }
    const art = [ // what it is made of: o orange, w white, r red, e eye; a tube goes round it
      '...........oo.........',
      'rr........wwoo........',
      'rrr.....oowwwoooo.....',
      '.rrr..wooooowwwooow...',
      '.rrrrwwwoooooowwoooww.',
      '..rrrrwwwooooowwoooeww',
      '..rrrrwwwwoooowwwooowo',
      '.rrrrwwwwwwoowwwwwwww.',
      '.rrr..wwwwwwwwwwwwww..',
      'rrr.....wwwwwwwwww....',
      'rr........rr..oo......',
      '.........rrr.ooo......'];
    const h = art.length, full = (i, j) => j >= 0 && j < h && i >= 0 && i < 22 && art[j][i] !== '.', edge = (i, j) => { if (full(i, j)) return false; for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) if (full(i + a, j + b)) return true; return false; }, y0 = G + 9;
    for (let j = -1; j <= h; j++) for (let i = -1; i <= 22; i++) { const x = 117 + i, y = y0 + h - 1 - j; if (full(i, j)) { const c = art[j][i]; set(x, y, kz, c === 'e' ? CITY.tubeM('cyan', 15) : F[c]); } else if (edge(i, j)) set(x, y, kz, CITY.tubeM('orange', (edge(i - 1, j) ? 1 : 0) | (edge(i + 1, j) ? 2 : 0) | (edge(i, j - 1) ? 4 : 0) | (edge(i, j + 1) ? 8 : 0))); }
    for (const [x, y] of [[117, 20], [129, 22], [136, 20]]) fill(x, G + y, kz, x, G + 27, kz, M.cable); for (let x = xl; x <= xr; x++) set(x, G + 28, kz, M.rod);
  }
  // ---- lanterns along the noodle shop, lamps, taxi, clutter
  rmat('paper', CITY.neonTex('red'), { em: 1.5, vary: 3, shape: S_PAP }); rmat('paperA', CITY.neonTex('amber'), { em: 1.5, vary: 3, shape: S_PAP });
  for (let z = 215; z < 236; z += 2) set(xl + 3, G + 3, z, z % 4 === 3 ? M.paper : M.paperA); for (let z = 204; z < 221; z += 3) set(xr - 3, G + 3, z, M.paperA);
  for (let z = 215; z < 236; z++) set(xl + 3, G + 4, z, M.beamZ); for (let z = 204; z < 221; z++) set(xr - 3, G + 4, z, M.beamZ);
  const taxi = (x, z) => { for (let i = 0; i < 5; i++) for (const a of [0, 1]) set(x + a, G, z - i, i === 0 || i === 4 ? M.carP : M.carS); for (const q of [1, 3]) for (const a of [0, 1]) set(x + a, G, z - q, M.carS); for (const a of [0, 1]) { for (const i of [1, 2, 3]) set(x + a, G + 1, z - i, M.carG); } set(x, G, z + 1, CITY.tail); set(x + 1, G, z + 1, CITY.tail); };
  CITY.tail = rmat('tail', CITY.neonTex('red'), { em: 1.6, vary: 3, shape: shape([[3, 7, 0, 13, 10, 1]]) }); taxi(132, 217);
  for (const [x, z, n] of [[117, 224, 2], [117, 223, 1], [118, 228, 1], [138, 223, 1], [117, 205, 2], [138, 200, 2], [138, 199, 1]]) for (let y = 0; y < n; y++) set(x, G + y, z, M.oak);
  for (const [x, z] of [[117, 218], [117, 232], [138, 206], [138, 216], [117, 200]]) { set(x, G, z, M.c_dark2); set(x, G + 1, z, M.oakLeaf); set(x, G + 2, z, M.fern); }
  for (const z of [194, 160, 132]) for (const s of [-1, 1]) { const x = s < 0 ? r0 - 1 : r1 + 1; if (s > 0 && z === 222) continue; fill(x, G, z, x, G + 6, z, M.pipe); set(x - s, G + 6, z, M.rod); set(x - s, G + 5, z, M.lantern); }
  CITY.patch({ haze: 1.1, soft: 10, picks: 32, bright: 1.5, gloss: '.16+.84', rough: .035, more: [['return mix(vec3(.40,.45,.50),vec3(.15,.18,.23),smoothstep(0.,.5,y)*.7+.5*smoothstep(.35,.7,n*.7+q*.3)-.1)', 'return mix(vec3(.16,.07,.17),vec3(.022,.028,.07),clamp(smoothstep(0.,.7,y)*.8+.5*smoothstep(.35,.7,n*.7+q*.3)-.1,0.,1.))']] });
  return { cams: { span: { p: [131, G + 4.2, 237], t: [131, G + 4.2, 100], f: 50, foc: 48, ap: .012, cx: 1900, cy: 1130 } }, sun: { d: [.3, .8, .5], c: [.03, .035, .07], r: .5 }, sky: 7, fog: [.0045, .10, .05, .13], exp: 1.35, lamp: [1, .62, .3] };
};
