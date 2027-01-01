// node engine/scenes/skylive_pack.cjs  : looks/_sky_a (full) + looks/_sky_b (no foliage) -> looks/skylands
// t0 sun+sky light, t1 all lamplight, t2 what is behind the leaves, t3 (sky, sky behind leaves or water, sway px/12, leaf), t4 distance
const fs = require('fs'), z = require('zlib'), path = require('path'), L = path.join(__dirname, '..', '..', 'looks');
const rd = f => { const b = fs.readFileSync(path.join(L, f)); return z.inflateRawSync(b.subarray(16)); }, W = 3000, H = 1920, N = W * H;
const put = (f, fmt, u8) => { const h = Buffer.alloc(16); h.write('BDL1'); h.writeUInt32LE(W, 4); h.writeUInt32LE(H, 8); h.writeUInt32LE(fmt, 12); fs.writeFileSync(path.join(L, 'skylands', f), Buffer.concat([h, z.deflateRawSync(Buffer.from(u8.buffer, u8.byteOffset, u8.byteLength), { level: 6 })])); };
const u32 = b => new Uint32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength)), u16 = b => new Uint16Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
const sum = l => { const o = new Uint32Array(N), P = new Float64Array(32); for (let i = 0; i < 32; i++) P[i] = Math.pow(2, i - 24); for (let i = 0; i < N; i++) { let r = 0, g = 0, b = 0; for (const a of l) { const v = a[i], k = P[v >>> 27]; r += (v & 511) * k; g += (v >>> 9 & 511) * k; b += (v >>> 18 & 511) * k; } const m = Math.max(r, g, b); if (m < 1e-6) continue; let e = Math.max(-16, Math.floor(Math.log2(m))) + 1, q = Math.pow(2, 9 - e); if (Math.round(m * q) >= 512) { e++; q /= 2; } const n = v => Math.min(511, Math.round(v * q)); o[i] = (n(r) | n(g) << 9 | n(b) << 18 | (e + 15) << 27) >>> 0; } return o; };
const enc = (r, g, b) => { const m = Math.max(r, g, b); if (m < 1e-6) return 0; let e = Math.max(-16, Math.floor(Math.log2(m))) + 1, q = Math.pow(2, 9 - e); if (Math.round(m * q) >= 512) { e++; q /= 2; } const n = v => Math.min(511, Math.round(v * q)); return (n(r) | n(g) << 9 | n(b) << 18 | (e + 15) << 27) >>> 0; };
const hf = v => { const e = Math.floor(Math.log2(v)); return ((e + 15) << 10) + Math.min(1023, Math.round((v / Math.pow(2, e) - 1) * 1024)); }, fh = h => Math.pow(2, (h >> 10) - 15) * (1 + (h & 1023) / 1024);
fs.mkdirSync(path.join(L, 'skylands'), { recursive: true });
fs.copyFileSync(path.join(L, '_sky_a/cam.hlsl'), path.join(L, 'skylands/cam.hlsl'));
const A = rd('_sky_a/t3.bdl'), B = rd('_sky_b/t3.bdl'), D = u16(rd('_sky_a/t4.bdl')), sw = fs.readFileSync(path.join(L, '_sky_a/sway.bin')), cam = fs.readFileSync(path.join(L, '_sky_a/cam.hlsl'), 'utf8');
// take the rendered sky out again (t0 and t2 keep only the solid part, premultiplied), because the live sky is drawn behind it
const unsky = (a, M) => { const P = new Float64Array(32); for (let i = 0; i < 32; i++) P[i] = Math.pow(2, i - 24); const c = i => { const v = a[i], k = P[v >>> 27]; return [(v & 511) * k, (v >>> 9 & 511) * k, (v >>> 18 & 511) * k]; };
  const B = 12, bw = W / B, bh = H / B; let g = new Float64Array(bw * bh * 4); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (M[i * 4] < 255) continue; const q = c(i), j = ((y / B | 0) * bw + (x / B | 0)) * 4; for (let k = 0; k < 3; k++) g[j + k] += q[k]; g[j + 3]++; }
  for (let n = 0; n < 60; n++) { const o = g.slice(); for (let y = 0; y < bh; y++) for (let x = 0; x < bw; x++) { const j = (y * bw + x) * 4; if (g[j + 3] > 0) continue; for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= bw || Y >= bh) continue; const m = (Y * bw + X) * 4; if (g[m + 3] > 0) for (let k = 0; k < 4; k++) o[j + k] += g[m + k] / g[m + 3]; } } g = o; }
  const o = new Uint32Array(N); for (let i = 0; i < N; i++) { const s = M[i * 4] / 255; if (s > .995) continue; const q = c(i); if (s > 0) { const j = (((i / W | 0) / B | 0) * bw + ((i % W) / B | 0)) * 4, w = g[j + 3] || 1; for (let k = 0; k < 3; k++) q[k] = Math.max(0, q[k] - s * g[j + k] / w); } o[i] = enc(...q); } return o; };
const v3 = n => cam.match(new RegExp(n + '=float3\\(([^)]*)'))[1].split(',').map(Number), CP = v3('CP'), CX = v3('CX'), CY = v3('CY'), CZ = v3('CZ'), FV = +cam.match(/FV=([\d.]+)/)[1];
put('t0.bdl', 67, unsky(u32(rd('_sky_a/t0.bdl')), A)); put('t1.bdl', 67, sum([u32(rd('_sky_a/t1.bdl')), u32(rd('_sky_a/t2.bdl'))])); put('t2.bdl', 67, sum([unsky(u32(rd('_sky_b/t0.bdl')), B), u32(rd('_sky_b/t1.bdl')), u32(rd('_sky_b/t2.bdl'))]));
let S = new Float32Array(N);
// distance of the solid part of every pixel; thin edge pixels borrow it from their neighbours
const G = new Float32Array(N); for (let i = 0; i < N; i++) { const s = A[i * 4] / 255; G[i] = s > .995 ? 600 : Math.max(1, (fh(D[i]) - 600 * s) / (1 - s)); }
const G2 = G.slice(); for (let i = W * 3; i < N - W * 3; i++) { if (A[i * 4] < 40 || A[i * 4] > 253) continue; let m = 1e9; for (let r = 1; r < 4 && m > 1e8; r++) for (let y = -r; y <= r; y++) for (let x = -r; x <= r; x++) { const j = i + y * W + x; if (A[j * 4] < 100) m = Math.min(m, G[j]); } G2[i] = m < 1e8 ? m : A[i * 4] > 200 ? 600 : G[i]; }
for (let y = 0, i = 0; y < H; y++) for (let x = 0; x < W; x++, i++) {
  const d = G2[i]; D[i] = hf(d); if (A[i * 4 + 3] < 100) continue;
  const u = (x + .5 - 1700) / 540 * FV, v = (960 - y - .5) / 540 * FV, r = [0, 1, 2].map(k => CX[k] * u + CY[k] * v + CZ[k]), l = Math.hypot(...r); let best = 0, zc = d / l;
  for (const e of [.02, .3, -.3, .7]) { const p = r.map((q, k) => CP[k] + q / l * (d + e)), c = p.map(Math.floor); if (c[0] < 0 || c[1] < 0 || c[2] < 0 || c[0] > 255 || c[1] > 111 || c[2] > 255) continue; const w = sw[c[0] + 256 * (c[1] + 112 * c[2])]; if (w) { best = (w === 255 ? .16 * Math.pow(p[1] - c[1], 1.4) : w / 500) * 1272 / zc; break; } }
  S[i] = Math.min(12, best);
}
{ // let leaves swing out over their surroundings: spread the weight a little past their edges, then smooth it
  const T = new Float32Array(N); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { let m = 0; for (let k = -22; k <= 22; k++) { const q = x + k; if (q >= 0 && q < W) m = Math.max(m, S[y * W + q]); } T[y * W + x] = m; }
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { let m = 0; for (let k = -3; k <= 3; k++) { const q = y + k; if (q >= 0 && q < H) m = Math.max(m, T[q * W + x]); } S[y * W + x] = m; }
  for (const [st, a, b] of [[1, S, T], [W, T, S]]) for (let i = 0; i < N; i++) { let s = 0; for (let k = -4; k <= 4; k++) s += a[Math.max(0, Math.min(N - 1, i + k * st))]; b[i] = s / 9; } }
const M = new Uint8Array(N * 4); for (let i = 0; i < N; i++) { M[i * 4] = A[i * 4]; M[i * 4 + 1] = A[i * 4] < 3 && A[i * 4 + 3] < 3 ? A[i * 4 + 1] : B[i * 4]; /* water, or sky behind leaves */ M[i * 4 + 2] = Math.round(S[i] / 12 * 255); M[i * 4 + 3] = A[i * 4 + 3]; }
put('t3.bdl', 28, M); put('t4.bdl', 54, D); console.log('packed');
