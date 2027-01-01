// Original procedural 16x16 block textures + material table. No game assets used.
function h3(x, y, s) { let n = Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263) + Math.imul(s | 0, 1274126177); n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; }
const TEX = [], TEXID = {};
function tex(name, fn) {
  const d = new Uint8Array(16 * 16 * 4), s = TEX.length * 17 + 3;
  for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) {
    const c = fn(x, y, (a = 0, q = 1) => h3((x / q) | 0, (y / q) | 0, s + a));
    const i = (y * 16 + x) * 4; for (let k = 0; k < 3; k++) d[i + k] = Math.max(0, Math.min(255, c[k])); d[i + 3] = c[3] === undefined ? 255 : c[3];
  }
  TEXID[name] = TEX.length; TEX.push(d);
}
const mul = (c, f) => [c[0] * f, c[1] * f, c[2] * f, c[3]];
const pick = (cols, r) => cols[Math.min(cols.length - 1, (r * cols.length) | 0)];
const hex = s => [parseInt(s.slice(0, 2), 16), parseInt(s.slice(2, 4), 16), parseInt(s.slice(4, 6), 16)];
const pal = s => s.split(' ').map(hex);
const noisy = p => (x, y, r) => mul(pick(p, r() * .6 + r(1, 2) * .4), .94 + .1 * r(2));

const DIRT = pal('6b4a31 7d583b 8b6444 5d402b 96704f'), GRASS = pal('4c7a3a 56863f 5f9147 6b9c50 446f35');
const SNOW = pal('e6eef7 eef4fb f6faff dfe9f4'), STONE = pal('6f7278 7b7e84 878a90 73767c 666970');
tex('dirt', noisy(DIRT)); tex('grassTop', noisy(GRASS)); tex('snow', noisy(SNOW)); tex('stone', noisy(STONE));
tex('grassSide', (x, y, r) => y < 3 + h3(x, 1, 9) * 3 ? noisy(GRASS)(x, y, r) : noisy(DIRT)(x, y, r));
tex('snowSide', (x, y, r) => y < 3 + h3(x, 1, 8) * 3 ? noisy(SNOW)(x, y, r) : noisy(DIRT)(x, y, r));
const planks = (c, dark) => (x, y, r) => { const row = y >> 2, seam = (y & 3) === 3, joint = ((x + row * 7) % 16) === 0; const g = .9 + .16 * h3(x >> 2, y, 5 + row) + .05 * r(); return mul(seam || joint ? dark : c, g); };
tex('spruce', planks(hex('7a5733'), hex('4d351e'))); tex('darkPlank', planks(hex('4e3420'), hex('2e1d11'))); tex('oak', planks(hex('b38f57'), hex('7d6139'))); tex('cherryPlank', planks(hex('e0a9a0'), hex('b0766f')));
const bark = p => (x, y, r) => mul(pick(p, h3(x, y >> 2, 4)), .92 + .14 * r());
const rings = (a, b, e) => (x, y, r) => { const d = Math.max(Math.abs(x - 7.5), Math.abs(y - 7.5)) | 0; return mul(d >= 7 ? e : (d & 1 ? a : b), .93 + .12 * r()); };
tex('spruceLog', bark(pal('3b2816 4a321c 2f2012 543a22'))); tex('spruceTop', rings(hex('7a5733'), hex('64462a'), hex('3b2816')));
tex('oakLog', bark(pal('6b5433 7a6140 594528 866c48'))); tex('oakTop', rings(hex('b8945f'), hex('9a7a4a'), hex('6b5433')));
tex('cherryLog', bark(pal('3a222b 4a2d37 2c1920 56353f'))); tex('cherryTop', rings(hex('d9a29a'), hex('c08a84'), hex('3a222b')));
const leaves = (p, hole) => (x, y, r) => { const v = r(1, 2) * .5 + r() * .5; const c = pick(p, r(3)); return [c[0], c[1], c[2], v < hole ? 0 : 255]; };
tex('spruceLeaf', leaves(pal('1f3f2a 28503a 305c40 183424'), .2)); tex('oakLeaf', leaves(pal('3f7a2a 4c8c33 5a9c3e 336522'), .24));
tex('cherryLeaf', leaves(pal('f3a6c8 f7bcd6 ec8db8 fbd3e4 e378a8'), .22)); tex('goldLeaf', leaves(pal('e0902c eba63c d67a22 f2bd56'), .24));
tex('snowLeaf', (x, y, r) => r() < .12 ? [40, 80, 58] : noisy(SNOW)(x, y, r));
tex('spruceSnow', (x, y, r) => y < 2 + h3(x >> 1, 1, 12) * 6 ? noisy(SNOW)(x, y, r) : leaves(pal('1f3f2a 28503a 305c40 183424'), .2)(x, y, r));
tex('cobble', (x, y, r) => { let b = 9, id = 0, b2 = 9; for (let i = 0; i < 9; i++) for (let ox = -16; ox <= 16; ox += 16) for (let oy = -16; oy <= 16; oy += 16) { const d = Math.hypot(x - h3(i, 1, 77) * 16 - ox, y - h3(i, 2, 77) * 16 - oy); if (d < b) { b2 = b; b = d; id = i; } else if (d < b2) b2 = d; } const g = 90 + 50 * h3(id, 3, 77); return b2 - b < 1 ? [58, 60, 65] : mul([g, g + 2, g + 6], .92 + .14 * r()); });
tex('brick', (x, y, r) => { const row = y >> 2, m = (y & 3) === 3 || ((x + (row & 1) * 4) & 7) === 7; return mul(m ? [70, 72, 78] : [118, 121, 128], .9 + .16 * r()); });
tex('ice', (x, y, r) => mul(pick(pal('7fa5c6 8db3d2 9cc1dc 86abcb'), r(1, 3)), (x + y * 2) % 11 === 0 ? 1.18 : .96 + .06 * r()));
tex('water', () => [30, 80, 120]);
tex('window', (x, y, r) => { const f = x === 0 || y === 0 || x === 15 || y === 15 || x === 7 || x === 8 || y === 7 || y === 8; return f ? [58, 38, 22] : [255, 186 + 18 * r(1, 2), 98 + 24 * r(1, 2)]; });
tex('lampBody', (x, y, r) => { const f = x < 6 || x > 9 || y < 8 || y > 13; return f ? mul([52, 54, 66], .85 + .3 * r()) : [255, 200 + 30 * r(), 110 + 40 * r()]; });
tex('lampTop', (x, y, r) => mul([52, 54, 66], .85 + .3 * r()));
tex('glow', (x, y, r) => pick(pal('ffd98a ffc766 ffe6a8 f0b050'), r(1, 2)));
tex('sand', noisy(pal('d9c892 e2d29e cfbd86 e8dbab'))); tex('path', noisy(pal('9a7c4a a88853 8b6e40 b2935e')));
tex('lily', (x, y, r) => { const d = Math.hypot(x - 7.5, y - 7.5); return d > 7.4 || (x > 7 && Math.abs(y - 8) < (x - 7) * .4) ? [0, 0, 0, 0] : mul(pick(pal('3c8a3a 4a9c46 317a32'), r()), 1); });
const plant = (stem, head, hy, rad) => (x, y, r) => { const d = Math.hypot(x - 7.5, y - hy); if (d < rad) return [...pick(head, r()), 255]; if ((x === 7 || x === 8) && y > hy) return [...pick(stem, r()), 255]; if (y > 11 && Math.abs(x - 7.5) < 3 && r(4) > .5) return [...pick(stem, r()), 255]; return [0, 0, 0, 0]; };
const STEM = pal('3f7d33 4f9340');
tex('tallgrass', (x, y, r) => { const t = 4 + h3(x, 0, 31) * 11; return y > t && (x & 1 || h3(x, 2, 31) > .5) ? [...pick(pal('4f8a35 5c9a3d 6aab47 77b852'), r()), 255] : [0, 0, 0, 0]; });
tex('flowerP', plant(STEM, pal('f7a8cf fbd0e6 e87fb4'), 5, 3)); tex('flowerY', plant(STEM, pal('ffd84a ffe88a f2b92e'), 6, 2.6)); tex('flowerB', plant(STEM, pal('7fa8ff a9c4ff 5f86ea'), 6, 2.6));
tex('petals', (x, y, r) => r() > .72 ? [...pick(pal('f7bcd6 fbd3e4 ec8db8'), r(2)), 255] : [0, 0, 0, 0]);
tex('door', (x, y, r) => { const e = x < 1 || x > 14; const p = (x > 2 && x < 7 || x > 8 && x < 13) && y > 2 && y < 13; return mul(e ? [52, 34, 20] : p ? [92, 64, 38] : [116, 82, 48], .92 + .12 * r()); });
tex('ore', (x, y, r) => h3(x >> 1, y >> 1, 55) > .82 ? pick(pal('5fe6e0 9ff5f0 38c4c4'), r()) : noisy(STONE)(x, y, r));
tex('wool', noisy(pal('b8363a c4423f a82e34')));

// shapes -> up to 3 boxes [x0,y0,z0,x1,y1,z1] in 1/16ths. shape 0 = full cube, shape 1 = crossed planes
const SHAPES = [[], []];
const shape = b => (SHAPES.push(b), SHAPES.length - 1);
const S_SLAB = shape([[0, 0, 0, 16, 8, 16]]), S_LANTERN = shape([[5, 1, 5, 11, 9, 11], [6, 9, 6, 10, 11, 10], [7, 11, 7, 9, 16, 9]]), S_POST = shape([[6, 0, 6, 10, 16, 10]]);
const S_LAYER = shape([[0, 0, 0, 16, 3, 16]]), S_THIN = shape([[0, 0, 0, 16, .5, 16]]), S_WATER = shape([[0, 0, 0, 16, 13, 16]]);
const S_ST = [shape([[0, 0, 0, 16, 8, 16], [0, 8, 8, 16, 16, 16]]), shape([[0, 0, 0, 16, 8, 16], [0, 8, 0, 16, 16, 8]]), shape([[0, 0, 0, 16, 8, 16], [8, 8, 0, 16, 16, 16]]), shape([[0, 0, 0, 16, 8, 16], [0, 8, 0, 8, 16, 16]])];
const S_FX = shape([[6, 0, 6, 10, 16, 10], [0, 12, 7, 16, 15, 9], [0, 6, 7, 16, 9, 9]]), S_FZ = shape([[6, 0, 6, 10, 16, 10], [7, 12, 0, 9, 15, 16], [7, 6, 0, 9, 9, 16]]), S_BEAMX = shape([[0, 6, 6, 16, 10, 10]]), S_BEAMZ = shape([[6, 6, 0, 10, 10, 16]]);

const MATS = [null], M = {};
// type: 0 solid, 1 cutout, 2 water, 3 glossy ice
function mat(name, side, o = {}) { MATS.push({ top: TEXID[o.top || side], side: TEXID[side], bot: TEXID[o.bot || o.top || side], shape: o.shape || 0, em: o.em || 0, type: o.type || 0, area: o.area || 0 }); M[name] = MATS.length - 1; }
mat('dirt', 'dirt'); mat('grass', 'grassSide', { top: 'grassTop', bot: 'dirt' }); mat('snow', 'snow'); mat('snowDirt', 'snowSide', { top: 'snow', bot: 'dirt' }); mat('stone', 'stone'); mat('cobble', 'cobble'); mat('brick', 'brick'); mat('ore', 'ore', { em: 0 });
mat('spruce', 'spruce'); mat('dark', 'darkPlank'); mat('oak', 'oak'); mat('cherryPlank', 'cherryPlank');
mat('spruceLog', 'spruceLog', { top: 'spruceTop' }); mat('oakLog', 'oakLog', { top: 'oakTop' }); mat('cherryLog', 'cherryLog', { top: 'cherryTop' });
mat('spruceLeaf', 'spruceLeaf', { type: 1 }); mat('snowSpruce', 'spruceSnow', { type: 1, top: 'snowLeaf', bot: 'spruceLeaf' }); mat('oakLeaf', 'oakLeaf', { type: 1 }); mat('cherryLeaf', 'cherryLeaf', { type: 1 }); mat('goldLeaf', 'goldLeaf', { type: 1 });
mat('ice', 'ice', { type: 3 }); mat('water', 'water', { type: 2, shape: S_WATER }); mat('waterFull', 'water', { type: 2 });
mat('window', 'window', { em: 5 }); mat('lantern', 'lampBody', { em: 26, top: 'lampTop', shape: S_LANTERN }); mat('glow', 'glow', { em: 9 });
mat('sand', 'sand'); mat('path', 'path'); mat('lily', 'lily', { type: 1, shape: S_THIN }); mat('petals', 'petals', { type: 1, shape: S_THIN });
mat('tallgrass', 'tallgrass', { type: 1, shape: 1 }); mat('flowerP', 'flowerP', { type: 1, shape: 1 }); mat('flowerY', 'flowerY', { type: 1, shape: 1 }); mat('flowerB', 'flowerB', { type: 1, shape: 1 });
mat('snowLayer', 'snow', { shape: S_LAYER }); mat('post', 'spruceLog', { shape: S_POST }); mat('fenceX', 'darkPlank', { shape: S_FX }); mat('fenceZ', 'darkPlank', { shape: S_FZ }); mat('beamX', 'spruceLog', { shape: S_BEAMX }); mat('beamZ', 'spruceLog', { shape: S_BEAMZ });
mat('slab', 'spruce', { shape: S_SLAB }); mat('darkSlab', 'darkPlank', { shape: S_SLAB }); mat('snowSlab', 'snow', { shape: S_SLAB }); mat('door', 'door'); mat('wool', 'wool');
// stairs: index = which side is the tall half: 0 +z, 1 -z, 2 +x, 3 -x
for (const [n, t] of [['dark', 'darkPlank'], ['snow', 'snow'], ['oak', 'oak'], ['brick', 'brick'], ['spruce', 'spruce']]) S_ST.forEach((s, i) => mat(n + 'St' + i, t, { shape: s }));
