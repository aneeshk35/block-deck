"""Sakura layers. bash tools/gpu.sh python engine/scenes/sakura_render.py 3000 1920 400 sakura
Uses engine/render.html, scenes.js and render.py unchanged: makes temporary copies with
 - mirror-flat water (all ripples are made live in look.hlsl) and, on water, t3.a = how much open sky is reflected there
 - lamp posts whose arm and chain really reach the lantern, one-cell pits in the near ground filled
 - almost no lens blur, so near flowers and leaves are pin sharp
 - a real meadow in front: dense blades of three heights, flower drifts and loose fallen petals instead of a bare lawn with square petal mats
Add the word prev to write the layers to renders/shots/sakura_x/prev instead of looks/ (small test renders)."""
import os, sys, subprocess
E = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); w, h, n, o = sys.argv[1:5]
def rep(s, a, b): assert a in s, a; return s.replace(a, b)
rd = lambda f: open(E + '/' + f, encoding='utf-8').read()
s = rep(rd('render.html'), '(k0-kx)*.16,1,(k0-kz)*.16)+vec3(r4().x-.5,0,r4().x-.5)*.012', '0,1,0)+vec3(r4().x-.5,0,r4().x-.5)*.003')
s = rep(s, 'if(!ok){if(b==0)mk.x=1.;', 'if(!ok){if(b==0)mk.x=1.;if(b==1&&mk.y>.5&&!nw)leaf=1.;')
# meadow plants (vary 3 grass, 4 flowers) stand on planes turned roughly towards the camera, so no flower is seen edge-on and no lattice of crosses shows
s = rep(s, 'for(int k=0;k<2;k++){vec3 n=k==0?vec3(.7071,0,-.7071):vec3(.7071,0,.7071);float w=k==0?0.:.7071;', 'bool md=b.w>2.5;int np=b.w>3.5?2:md?6:2;for(int k=0;k<np;k++){vec3 n=k==0?vec3(.7071,0,-.7071):vec3(.7071,0,.7071);float w=k==0?0.:.7071;float hu=0.;vec2 tg;if(md){hu=h1(fc.xz*1.7+float(k)*5.3);vec2 e=normalize(cp.xz-fc.xz-.5);float an=(hu-.5)*(b.w>3.5?.5:1.3);e=mat2(cos(an),sin(an),-sin(an),cos(an))*e;n=vec3(e.x,0,e.y);tg=vec2(-e.y,e.x);w=dot(e,vec2(.5))+(b.w>3.5?float(k)*.26-.13:(float(k)+hu-3.)*.19);}')
s = rep(s, 'vec4 x=texture(T,vec3(l.x,1.-l.y,a.y));if(x.a>.5){bt=q;', 'float tu=l.x;if(md){tu=dot(l.xz-.5,tg)+.5;tu=b.w>3.5?(hu>.5?1.-tu:tu):fract(tu+hu*7.);if(tu<0.||tu>1.)continue;}vec4 x=texture(T,vec3(tu,1.-l.y,a.y));if(x.a>.5){bt=q;')
s = rep(s, 'src="scenes.js"', 'src="sakura_tmp_scenes.js"')
j = rep(rd('scenes.js'), 'function lampPost(', 'function lampPostOld(')
j = rep(j, 'foc: 70, ap: .014', 'foc: 70, ap: .0015')
a = 'flat(160, 104, 15, 11, wl + 4); cabin(160, wl + 4, 104'
j = rep(j, a, '{ const g = (x, z) => { let y = 60; while (y > 0 && !get(x, y, z)) y--; return y; }; for (let k = 0; k < 2; k++) for (let z = 170; z < 252; z++) for (let x = 60; x < 210; x++) { const y = g(x, z); if (y > wl && [[1, 0], [-1, 0], [0, 1], [0, -1]].filter(([a, b]) => g(x + a, z + b) > y).length > 2) { set(x, y, z, M.dirt); set(x, y + 1, z, M.grass); } } for (let z = 203; z < 212; z++) for (let x = 126; x < 148; x++) if (g(x, z) === wl + 1) { set(x, wl + 1, z, M.dirt); set(x, wl + 2, z, M.grass); } } ' + a)
j = rep(j, 'fbm(x * .1, z * .1, 71) > .5) set(x, y, z, M.water), set(x, y + 1, z, rnd() < .55 ? M.lily : M.petals)', 'fbm(x * .1, z * .1, 71) > .5) set(x, y, z, M.water), set(x, y + 1, z, (rnd() < .55 ? M.lily : M.petals) * (z < 176))')  # no lily pads at the near shore; same random order, so the lamps stay where they were
MEADOW = '''for (let z = 166; z < 252; z++) for (let x = 24; x < 246; x++) { let y = wl + 14; while (y > 10 && (!get(x, y, z) || PLANT.has(get(x, y, z)))) y--; if (get(x, y, z) !== M.grass || y < wl) continue;
      const r = h3(x, z, 901), q = h3(x, z, 902), fl = fbm(x * .13 + 3, z * .13, 77), pe = fbm(x * .10, z * .10 + 9, 78), far = sstep(196, 166, z); let m = 0;
      if (fl > .56 && r < .42) m = q < .42 ? M.drP : q < .66 ? M.drW : q < .88 ? M.drB : M.drY;
      else if (pe > .53 && r < .50) m = q < .5 ? M.fallen : M.lawnP;
      else if (r < .93 - far * .35) m = q < .04 ? M.drW : q < .10 ? M.lawnP : q < .16 ? M.lawnC : fbm(x * .2, z * .2, 79) + (q - .5) * .3 > .5 ? M.lawnB : M.lawnA; else m = q < .6 ? M.fallen : 0;
      set(x, y + 1, z, m); }
    '''
j = rep(j, 'return { cams: { span: { p: [134.37', MEADOW + 'return { cams: { span: { p: [134.37')
j += '''
const addTex = (n, f) => { const N = 128, c = new Uint8Array(N * N * 4), q = new Uint8Array(N * N * 4); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const r = f((x + .5) / N, (y + .5) / N), i = (y * N + x) * 4; for (let k = 0; k < 3; k++) c[i + k] = Math.max(0, Math.min(255, r[k])); c[i + 3] = r[3]; q[i] = q[i + 1] = 127; q[i + 2] = q[i + 3] = 255; } TEXID[n] = HD.length; TEX.push(null); HD.push(c); HN.push(q); };
const HX = s => s.split(' ').map(h => [0, 2, 4].map(k => parseInt(h.substr(k, 2), 16))), RP = (c, t) => { t = Math.max(0, Math.min(.9999, t)) * (c.length - 1); const i = t | 0, f = t - i; return c[i].map((v, k) => v + (c[i + 1][k] - v) * f); }, WR = x => x - Math.round(x);
const GREEN = HX('4f8436 6b9f42 8fbb55 b9d777');
const blades = (n, lo, hi, w, s) => (u, v) => { let c = null; for (let i = 0; i < n; i++) { const H = lo + (hi - lo) * h3(i, 2, s), t = (1 - v) / H; if (t > 1) continue; const x = WR(u - h3(i, 1, s) - (h3(i, 3, s) - .5) * .34 * t * t); if (Math.abs(x) < w * (.6 + .8 * h3(i, 5, s)) * (1 - t * .88)) c = RP(GREEN, h3(i, 4, s) * .75 + t * .25).map(k => k * (.42 + .68 * t)); } return c ? [...c, 255] : [110, 150, 70, 0]; };
const caught = (g, n, s) => (u, v) => { for (let i = 0; i < n; i++) { const a = h3(i, 3, s) * 6.28, dx = WR(u - h3(i, 1, s)), dy = v - .52 - .42 * h3(i, 2, s), x = (dx * Math.cos(a) + dy * Math.sin(a)) / .042, y = (dy * Math.cos(a) - dx * Math.sin(a)) / .026; if (Math.abs(x) < 1 && Math.abs(y) < Math.sqrt(1 - x * x)) return [...RP(HX('ee8fbb f8bcd8 ffe2ee'), h3(i, 4, s)), 255]; } return g(u, v); };
const drift = (g, cols, eye, n, np, R, s) => { const F = []; for (let i = 0; i < n; i++) F.push([.2 + .6 * (i + .15 + .7 * h3(i, 1, s)) / n, .16 + .5 * h3(i, 2, s), R * (.75 + .5 * h3(i, 3, s)), h3(i, 4, s), h3(i, 5, s) * 6.28]); return (u, v) => { for (const [fx, fy, r, k, a0] of F) { const x = u - fx, y = (v - fy) * 1.25, d = Math.hypot(x, y) / r, a = Math.atan2(y, x) + a0, e = .62 + .38 * Math.abs(Math.cos(a * np / 2)); if (d < .24) return [...eye, 255]; if (d < e) return [...RP(cols, .2 + .5 * k + .3 * d).map(q => q * (.82 + .2 * Math.abs(Math.cos(a * np / 2)))), 255]; } const b = g(u, v); if (b[3]) return b; for (const [fx, fy] of F) if (v > fy && Math.abs(WR(u - fx - Math.sin((v - fy) * 5) * .02)) < .009) return [98, 146, 66, 255]; return b; }; };
addTex('lawnA', blades(64, .14, .36, .013, 311)); addTex('lawnB', blades(58, .22, .56, .013, 321)); addTex('lawnC', blades(46, .35, .86, .013, 331)); addTex('lawnP', caught(blades(62, .16, .46, .013, 341), 3, 342));
const low = blades(52, .16, .44, .013, 351);
addTex('drP', drift(low, HX('e85f9d f58fbf ffc6de'), [255, 214, 96], 4, 5, .085, 361)); addTex('drW', drift(low, HX('f3dfe8 fff4f8 ffffff'), [250, 196, 70], 4, 8, .070, 362)); addTex('drB', drift(low, HX('5a72e0 88a0fb c2d0ff'), [255, 232, 140], 5, 5, .062, 363)); addTex('drY', drift(low, HX('f2a02a ffc94e ffe58a'), [190, 96, 30], 4, 6, .068, 364));
addTex('fallen', (u, v) => { for (let i = 0; i < 34; i++) { const a = h3(i, 3, 371) * 6.28, dx = WR(u - h3(i, 1, 371)), dy = WR(v - h3(i, 2, 371)), x = (dx * Math.cos(a) + dy * Math.sin(a)) / .040, y = (dy * Math.cos(a) - dx * Math.sin(a)) / .027; if (Math.abs(x) < 1 && Math.abs(y) < Math.sqrt(1 - x * x)) return [...RP(HX('e983b2 f6b4d2 ffdcea'), h3(i, 4, 371)).map(k => k * (.9 + .1 * x)), 255]; } return [230, 150, 190, 0]; });
for (const n of ['lawnA', 'lawnB', 'lawnC', 'lawnP', 'drP', 'drW', 'drB', 'drY']) { mat(n, n, { type: 1, shape: 1 }); MATS[M[n]].vary = n[0] === 'd' ? 4 : 3; }
mat('fallen', 'fallen', { type: 1, shape: S_THIN }); MATS[M.fallen].vary = 1;
const PLANT = new Set(['petals', 'tallgrass', 'flowerP', 'flowerY', 'flowerB'].map(n => M[n]));
mat('armR', 'spruceLog', { shape: shape([[6, 0, 6, 10, 13, 10], [10, 6, 6, 16, 10, 10]]) }); mat('armL', 'spruceLog', { shape: shape([[6, 0, 6, 10, 13, 10], [0, 6, 6, 6, 10, 10]]) });
mat('hangR', 'spruceLog', { shape: shape([[0, 6, 6, 12, 10, 10], [7, 0, 7, 9, 6, 9]]) }); mat('hangL', 'spruceLog', { shape: shape([[4, 6, 6, 16, 10, 10], [7, 0, 7, 9, 6, 9]]) });
function lampPost(x, y, z, h = 3, dx = 1) { for (let i = 0; i < h; i++) set(x, y + i, z, M.post); set(x, y + h, z, dx > 0 ? M.armR : M.armL); set(x + dx, y + h, z, dx > 0 ? M.hangR : M.hangL); set(x + dx, y + h - 1, z, M.lantern); }
'''
T = {'sakura_tmp.html': s, 'sakura_tmp_scenes.js': j, 'sakura_tmp.py': rep(rd('render.py'), '/engine/render.html', '/engine/sakura_tmp.html')}
if 'prev' in sys.argv: T['sakura_tmp.py'] = rep(T['sakura_tmp.py'], "'..', 'looks', os.path.basename(q['dir'][0])", "'..', 'renders', 'shots', 'sakura_x', 'prev'")
try:
    for f, v in T.items(): open(E + '/' + f, 'w', encoding='utf-8').write(v)
    r = subprocess.call([sys.executable, E + '/sakura_tmp.py', 'sakura', 'span', w, h, n, o, 'layers'])
finally:
    for f in T:
        if os.path.exists(E + '/' + f): os.remove(E + '/' + f)
sys.exit(r)
