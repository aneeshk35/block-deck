// ---- shared city kit: coloured neon that lights the street, haze around lights, tower fronts, signs drawn with tubes
const CITY = (() => {
  // block numbers are limited to 255, so slots of blocks a city never uses are taken over
  const pool = Object.keys(M).filter(n => /^(coral|fan|t_|roof|sandstone|cherry|stoneSt|crystal|shard|cap|gill|kelp|wheat|jack|hay|soil|cactus|redSand|sandSmooth|nylium|nether|basalt|lava|magma|stem|crimson|berry|blossom|nbFence|snow|spruceSnow|end|purpur|portal|prism|seaLamp|amethyst|jungle|blueLeaf|birch|pale|n[A-Z]|mushroom|pumpkin|ore|brickSt|oakSt|white[S]|ice|petals)/.test(n) && !/^(snowLeaf)$/.test(n));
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
SCENES['rooftop-garden'] = function () {
  SEED = 33; const R = 52, { rmat } = CITY, { fb, sc, add, leaves, P } = HDK, h = h3;
  // ---- own blocks
  const RC = [[255, 178, 92], [255, 206, 140], [255, 140, 70]];
  const win = RC.map((c, i) => { const n = 'fw' + i; add(n, (u, v) => [...sc(c, .75 + .25 * fb(u, v, 2, 31 + i, 2)), 255, 0]); return rmat(n, n, { em: 1.25, area: 3 }); });
  add('glz', (u, v) => { const e = Math.min(u, 1 - u, v, 1 - v); return e < .045 ? [96, 92, 96, 255, 1] : [...sc([58, 84, 104], .9 + .2 * fb(u, v, 2, 431)), 255, 0]; }); rmat('glz', 'glz', { type: 3 });
  add('deck', (u, v) => { const k = Math.floor(u * 4), x = u * 4 - k, n = fb(u, v, 3, 61 + k, 4, 9); return x < .05 ? [60, 38, 24, 255, 0] : [...sc([138, 108, 84], .66 + n * .4 + .1 * h(k, 1, 3)), 255, 1 + n * .4]; }); rmat('deck', 'deck');
  add('stoneT', (u, v) => { const e = Math.min(u, 1 - u, v, 1 - v), n = fb(u, v, 6, 416, 4); return [...sc([206, 190, 166], (e < .03 ? .62 : .84) + n * .24), 255, e < .03 ? 0 : 1 + n * .2]; }); rmat('stoneT', 'stoneT');
  add('poolT', (u, v) => { const x = Math.abs(u * 4 % 1 - .5), y = Math.abs(v * 4 % 1 - .5), e = Math.max(x, y); return [...sc([84, 196, 204], (e > .44 ? .8 : .9) + .22 * h(u * 4 | 0, v * 4 | 0, 7)), 255, 0]; }); rmat('poolT', 'poolT');
  add('palmL', (u, v) => { const s = Math.abs(Math.sin((u + v) * 22)), n = fb(u, v, 5, 91); return [...sc(n > .5 ? [70, 120, 46] : [48, 92, 38], .6 + .6 * s), (u * 6 | 0) % 3 === 0 && v > .86 && h(u * 6 | 0, 1, 4) > .5 ? 0 : 255, s]; }); rmat('palmL', 'palmL', { type: 1 });
  rmat('palmT', 'palmL', { type: 1, shape: shape([[0, 6, 0, 16, 10, 16]]) }); rmat('bark', 'oakLog', { shape: shape([[2, 0, 2, 14, 16, 14]]) });
  for (let k = 0; k < 4; k++) { const y = k * 4; rmat('bulb' + k, CITY.neonTex('amber'), { em: 2.1, vary: 3, shape: shape([[0, y + 3.2, 7.5, 16, y + 4, 8.5], [4.5, Math.max(0, y - 3), 4.5, 11.5, y + 3, 11.5]]) }); rmat('wire' + k, 'c_black', { shape: shape([[0, y + 3.2, 7.5, 16, y + 4, 8.5]]) }); }
  rmat('uw', CITY.neonTex('teal'), { em: 2.2, vary: 3 }); rmat('fire', CITY.neonTex('orange'), { em: 7, vary: 3, shape: shape([[2, 0, 2, 14, 5, 14], [5, 5, 4, 11, 11, 10]]) });
  rmat('cush', 'c_cream', { shape: shape([[0, 0, 0, 16, 8, 16]]) }); rmat('glassR', 'glassBlue', { type: 3, shape: shape([[0, 0, 7, 16, 14, 9], [0, 14, 6, 16, 16, 10]]) }); rmat('glassRz', 'glassBlue', { type: 3, shape: shape([[7, 0, 0, 9, 14, 16], [6, 14, 0, 10, 16, 16]]) });
  rmat('loungeA', 'c_white', { shape: shape([[1, 4, 0, 15, 7, 16], [2, 0, 2, 4, 4, 4], [12, 0, 2, 14, 4, 4]]) }); rmat('loungeB', 'c_white', { shape: shape([[1, 4, 0, 15, 7, 16], [1, 7, 10, 15, 11, 16], [1, 11, 13, 15, 16, 16]]) });
  rmat('pot', 'c_orange', { shape: shape([[3, 0, 3, 13, 12, 13], [2, 12, 2, 14, 16, 14]]) });
  // ---- towers that stand in the evening clouds
  const tower = (x0, z1, w, d, top, o = {}) => { const wall = o.wall || M.c_tan, st = o.st || 'grid', x1 = x0 + w - 1, z0 = z1 - d + 1, id = x0 * 7 + z1, lit = o.lit || .22; fill(x0, 0, z0, x1, top, z1, wall); const put = (n, f) => { for (let y = 8; y < top - 1; y++) for (let i = 1; i < n - 1; i++) { let w_, a = y / 4 | 0, b = (i - 1) / 3 | 0; if (st === 'glass') w_ = y % 8 > 0; else if (st === 'grid') w_ = y % 4 > 1 && (i - 1) % 3 < 2; else if (st === 'band') w_ = y % 3 > 0; else { w_ = (i - 1) % 2 === 0 && y % 6 > 0; b = i >> 1; a = y / 6 | 0; } if (w_) f(i, y, h(b + id, a, 5) < lit ? win[Math.floor(h(b, a + id, 9) * 3)] : M.glz); } }; put(w, (i, y, m) => set(x0 + i, y, z1, m)); put(d, (i, y, m) => { set(x0, y, z0 + i, m); set(x1, y, z0 + i, m); }); return top; };
  const wl_ = [M.c_tan, M.c_cream, M.brick, M.c_pale, M.sandstone || M.c_tan, M.c_grey], sts = ['grid', 'band', 'vert', 'glass'];
  for (let i = 0; i < 46; i++) { const x = rnd() * 244 | 0, z = 14 + rnd() * 84 | 0; if (Math.abs(x - 133) < 15 && z > 30) continue; const t = 36 + rnd() * 30 + (rnd() < .25 ? 16 : 0) | 0; tower(x, z, 9 + rnd() * 8 | 0, 9 + rnd() * 7 | 0, t, { st: pick(sts, rnd()), wall: pick(wl_, rnd()) }); }
  for (let i = 0; i < 26; i++) { const l = i % 2, x = l ? rnd() * 58 | 0 : 186 + rnd() * 56 | 0, z = 116 + rnd() * 90 | 0; tower(x, z, 11 + rnd() * 8 | 0, 11 + rnd() * 7 | 0, 38 + rnd() * 24 | 0, { st: pick(sts, rnd()), wall: pick(wl_, rnd()), lit: .3 }); }
  for (let i = 0; i < 16; i++) { const x = 84 + rnd() * 86 | 0; if (x > 118 && x < 146) continue; tower(x, 108 + rnd() * 44 | 0, 11, 11, 34 + rnd() * 19 | 0, { st: pick(sts, rnd()), wall: pick(wl_, rnd()), lit: .3 }); }
  // the ones that make the skyline
  { const w = M.c_cream; tower(150, 92, 24, 20, 72, { wall: w, st: 'vert', lit: .3 }); tower(153, 90, 18, 16, 86, { wall: w, st: 'vert', lit: .3 }); tower(156, 88, 12, 12, 97, { wall: w, st: 'vert' }); for (let k = 0; k < 6; k++) fill(156 + k, 98 + k * 2, 77 + k, 167 - k, 99 + k * 2, 88 - k, M.copperOld); fill(161, 108, 82, 162, 111, 83, M.c_grey); }
  tower(96, 86, 16, 16, 78, { st: 'glass', wall: M.c_grey, lit: .2 }); fill(99, 79, 74, 108, 84, 83, M.c_grey); fill(103, 85, 78, 103, 98, 78, M.c_pale);
  tower(64, 108, 20, 18, 64, { wall: M.brick, st: 'grid', lit: .3 }); tower(186, 112, 20, 18, 66, { wall: M.brick, st: 'grid', lit: .3 }); tower(210, 96, 18, 18, 88, { st: 'glass', wall: M.c_grey, lit: .2 }); tower(38, 92, 18, 18, 92, { wall: M.c_tan, st: 'band', lit: .25 }); tower(18, 120, 20, 20, 74, { wall: M.c_pale, st: 'vert', lit: .25 }); tower(118, 54, 12, 12, 60, { wall: M.c_tan, st: 'grid' }); tower(134, 40, 12, 12, 66, { wall: M.c_pale, st: 'vert' });
  for (const [x, z, y] of [[72, 98, 65], [194, 102, 67]]) { for (const [a, b] of [[0, 0], [4, 0], [0, 4], [4, 4]]) fill(x + a, y, z + b, x + a, y + 2, z + b, M.dark); for (let k = 0; k < 6; k++) for (let a = -3; a <= 3; a++) for (let b = -3; b <= 3; b++) if (Math.hypot(a, b) < 3.3 - (k === 5 ? 1.2 : 0)) set(x + 2 + a, y + 3 + k, z + 2 + b, k === 5 ? M.dark : M.spruce); }
  // ---- our roof
  const x0 = 82, x1 = 176, z0 = 166, px0 = 119, px1 = 139, pz0 = 166, pz1 = 223;
  fill(x0, 20, z0, x1, R - 1, 255, M.c_cream); for (let z = z0; z < 256; z++) for (let x = x0; x <= x1; x++) { const pool = x >= px0 && x <= px1 && z <= pz1, rim = x >= px0 - 3 && x <= px1 + 3 && z <= pz1 + 3; set(x, R - 1, z, pool ? 0 : rim || (x - x0) % 9 === 0 || (z - z0) % 9 === 0 ? M.stoneT : M.deck); }
  for (let z = pz0; z <= pz1; z++) for (let x = px0; x <= px1; x++) { const dp = z > pz1 - 3 ? 2 : z > pz1 - 6 ? 3 : 4; for (let y = R - 5; y < R; y++) set(x, y, z, y < R - dp ? M.poolT : y === R - 1 ? M.water : M.waterFull); set(x, R - 6, z, M.poolT); if (x === px0) fill(x - 1, R - 5, z, x - 1, R - 2, z, M.poolT); if (x === px1) fill(x + 1, R - 5, z, x + 1, R - 2, z, M.poolT); }
  fill(px0 - 1, R - 6, pz0 - 1, px1 + 1, R - 2, pz0 - 1, M.stoneT); for (let z = pz0 + 5; z < pz1 - 4; z += 9) for (const x of [px0 - 1, px1 + 1]) set(x, R - 3, z, M.uw); fill(px0, R - 5, pz1 + 1, px1, R - 2, pz1 + 1, M.poolT);
  for (let x = x0; x <= x1; x++) if (x < px0 - 3 || x > px1 + 3) { set(x, R, z0, M.glassR); } for (let z = z0; z < 256; z++) { set(x0, R, z, M.glassRz); set(x1, R, z, M.glassRz); }
  // ---- planting
  const FL = ['lavBush', 'flowerP', 'fern', 'lavBush', 'flowerY', 'tallgrass', 'flowerB', 'lavBush', 'fern'];
  const bed = (a, b, c, d, hh = 1) => { for (let z = b; z <= d; z++) for (let x = a; x <= c; x++) { const e = x === a || x === c || z === b || z === d; fill(x, R, z, x, R + hh - 1, z, e ? M.stoneT : M.dirt); if (!e) { set(x, R + hh - 1, z, M.grass); const q = fbm(x * .3, z * .3, 4) + rnd() * .25; if (q > .42) set(x, R + hh, z, M[FL[Math.min(8, rnd() * 9 | 0)]]); } } };
  bed(93, 206, 112, 222, 2); bed(84, 168, 111, 174, 1); bed(146, 168, 174, 173, 1); bed(104, 228, 117, 232, 1); bed(139, 227, 150, 231, 1); bed(92, 188, 106, 198, 1);
  for (const [x, z, r] of [[97, 219, 2], [109, 208, 2], [95, 209, 3], [88, 171, 3], [102, 171, 2], [150, 171, 3], [163, 171, 2], [171, 171, 3], [104, 195, 2]]) blob(x, R + 2, z, r, r - 0, r, pick([M.oakLeaf, M.limeLeaf], rnd()));
  const palm = (x, y, z, n, lean, L) => { let fx = x, fz = z; for (let i = 0; i < n; i++) { fx = x + lean[0] * (i / n) ** 1.7; fz = z + lean[1] * (i / n) ** 1.7; const X = Math.round(fx), Z = Math.round(fz); set(X, y + i, Z, M.oakLog); if (i && !get(X, y + i - 1, Z)) set(X, y + i - 1, Z, M.oakLog); } const cx = Math.round(fx), cz = Math.round(fz), cy = y + n; set(cx, cy, cz, M.palmL); for (let k = 0; k < 9; k++) { const a = k / 9 * 6.283 + .3, up = k % 2 ? 2.4 : 1.1, l = L * (k % 2 ? .8 : 1); let py = null; for (let s = 1; s <= l; s += .5) { const t = s / l, yy = cy + up * Math.sin(t * 2.2) * 1.3 - 5.2 * t * t * (L / 9), X = Math.round(cx + Math.cos(a) * s), Z = Math.round(cz + Math.sin(a) * s), Y = Math.round(yy); set(X, Y, Z, M.palmL); if (py !== null && py - Y > 1) set(X, Y + 1, Z, M.palmL); if (t > .15 && t < .85) for (const q of [-1, 1]) { const X2 = Math.round(cx + Math.cos(a) * s - Math.sin(a) * q), Z2 = Math.round(cz + Math.sin(a) * s + Math.cos(a) * q); if (!get(X2, Y, Z2)) set(X2, Y, Z2, M.palmT); } py = Y; } } };
  palm(103, R + 2, 214, 20, [2, -1], 10); palm(98, R + 1, 193, 15, [-2, 1], 8); palm(158, R + 1, 171, 13, [2, 0], 7); palm(108, R + 1, 171, 11, [2, 0], 6);
  // ---- pergola with a sofa, a fire bowl, wisteria
  const gx0 = 147, gx1 = 168, gz0 = 196, gz1 = 215, gy = R + 8; for (const x of [gx0, gx0 + 10, gx1]) for (const z of [gz0, gz1]) fill(x, R, z, x, gy, z, M.spruceLog); for (const z of [gz0, gz1]) for (let x = gx0 - 2; x <= gx1 + 2; x++) set(x, gy, z, M.dark); for (let x = gx0 - 1; x <= gx1 + 1; x += 3) for (let z = gz0 - 2; z <= gz1 + 2; z++) set(x, gy + 1, z, M.spruce);
  for (let i = 0; i < 150; i++) { const x = gx0 - 2 + rnd() * (gx1 - gx0 + 4) | 0, z = rnd() < .55 ? gz1 + 1 - (rnd() * 3 | 0) : gz0 - 1 + (rnd() * 20 | 0), q = fbm(x * .2, z * .2, 9); if (q < .44) continue; if (!get(x, gy + 2, z)) set(x, gy + 2, z, rnd() < .5 ? M.oakLeaf : M.wistLeaf); const n = 1 + rnd() * 4 * (z > gz1 - 2 ? 1 : .5) | 0; for (let k = 0; k <= n; k++) if (!get(x, gy + 1 - k, z)) set(x, gy + 1 - k, z, M.wistLeaf); }
  for (let x = gx0 + 3; x <= gx1 - 3; x++) { set(x, R, gz0 + 2, M.cush); set(x, R, gz0 + 1, M.c_cream); set(x, R + 1, gz0 + 1, M.cush); } for (const [x, m] of [[gx0 + 4, 'c_orange'], [gx0 + 9, 'c_pink'], [gx0 + 13, 'c_cyan'], [gx0 + 17, 'c_yellow']]) set(x, R + 1, gz0 + 1, M[m]); for (let z = gz0 + 3; z < gz0 + 10; z++) { set(gx1 - 2, R, z, M.cush); }
  for (let x = gx0 + 2; x < gx1 - 1; x++) for (let z = gz0 + 4; z < gz1 - 1; z++) if (x < gx1 - 2) set(x, R - 1, z, x < gx0 + 4 || x > gx1 - 4 || z < gz0 + 6 || z > gz1 - 4 ? M.c_cream : M.c_red); for (let a = 0; a < 3; a++) for (let b = 0; b < 3; b++) set(gx0 + 8 + a, R, gz0 + 8 + b, M.stoneT); set(gx0 + 9, R + 1, gz0 + 9, M.fire); for (const x of [gx0 + 5, gx0 + 15]) { set(x, gy, gz0 + 8, M.post); set(x, gy - 1, gz0 + 8, M.lantern); }
  // loungers, pots, towels, a float in the pool
  for (const z of [180, 186, 192]) { for (const x of [144]) { set(x, R, z, M.loungeA); set(x, R, z + 1, M.loungeA); set(x, R, z + 2, M.loungeB); } } for (const [x, z] of [[114, 222], [143, 222], [116, 200], [116, 184], [143, 176]]) { set(x, R, z, M.pot); set(x, R + 1, z, M.oakLeaf); set(x, R + 2, z, M.fern); }
  for (const [x, z] of [[115, 215], [144, 206], [115, 176]]) { set(x, R, z, M.c_dark2); set(x, R + 1, z, M.lantern); }
  for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) { const d = Math.hypot(a, b); if (d > 1.2 && d < 2.6) set(132 + a, R, 192 + b, (a + b) & 1 ? M.cush : M.capW || M.cush); }
  // ---- strings of lights, straight across in x, hanging in a curve
  const string = (xa, xb, z, ya, yb, sag) => { for (let x = xa; x <= xb; x++) { const t = (x - xa) / (xb - xa), Y = lerp(ya, yb, t) - sag * 4 * t * (1 - t), y = Math.floor(Y), k = Math.min(3, Math.floor((Y - y) * 4)); if (!get(x, y, z)) set(x, y, z, M[(x % 3 === 0 ? 'bulb' : 'wire') + k]); } };
  const pole = (x, z, n) => fill(x, R, z, x, R + n, z, M.post); pole(114, 212, 13); pole(146, 212, 13); pole(114, 196, 13); pole(146, 190, 13); pole(114, 178, 13); pole(146, 176, 13);
  string(114, 146, 212, R + 13, R + 13, 3.4); string(114, 146, 195, R + 13, R + 13, 3.2); string(114, 146, 177, R + 13, R + 13, 3); string(83, 114, 212, R + 9, R + 13, 2.5); string(146, 175, 190, R + 13, R + 9, 2);
  CITY.patch({ haze: .35, soft: 12, picks: 40, bright: 1.7, gloss: '.12+.88', rough: .03, more: [['vec3 lo=mix(vec3(.55,.38,.52),vec3(1.7,.72,.24),az*az*az),mi=mix(vec3(.20,.30,.64),vec3(.88,.48,.42),az*az)', 'vec3 lo=mix(vec3(.42,.25,.40),vec3(1.6,.58,.15),az*az*az),mi=mix(vec3(.15,.18,.48),vec3(.80,.33,.33),az*az)'], ['lit=SKY==1?vec3(1.25,.52,.50):vec3(1.6,.95,.62),shd=SKY==1?vec3(.40,.22,.48):vec3(.52,.44,.66)', 'lit=vec3(1.5,.68,.40),shd=vec3(.42,.28,.50)'], ['lit=vec3(1.5,.88,.62);shd=vec3(.58,.42,.60)', 'lit=vec3(1.4,.66,.36);shd=vec3(.46,.28,.42)']] });
  return { cams: { span: { p: [128, R + 7.4, 238], t: [128, R + 7.4, 100], f: 50, foc: 40, ap: .01, cx: 1650, cy: 930 } }, sun: { d: [.13, .17, -1], c: [4.2, 2.0, .85], r: .035 }, sky: 2, fog: [.0024, .30, .16, .15], exp: .92, lamp: [1, .6, .28] };
};
