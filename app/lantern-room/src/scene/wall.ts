/** The plaster wall, with lamp halo, left glow and lyrics painted into its surface. */
import {
  CanvasTexture, Color, DataTexture, FloatType, LinearFilter, LinearMipmapLinearFilter, Mesh, MeshStandardMaterial, NearestFilter,
  PerspectiveCamera, PlaneGeometry, RedFormat, Vector2, Vector3, Vector4, WebGLRenderer,
} from 'three';
import type { Shape } from '../config';
import type { Phrase } from '../lyrics/lrc';
import { clamp } from '../shared/ease';
import { LAYOUTS, shotCamera, type ScreenBox } from './layouts';
import type { Surface } from './textures';

const REVEAL_W = 512, REVEAL_H = 8, CANVAS_W = 1024;
const FADE_OUT = 0.25, FADE_IN = 0.45;
/** Reveal value for ink that is always dark (titles). */
const ALWAYS = -1e6;

class InkSlot {
  canvas = document.createElement('canvas');
  texture: CanvasTexture;
  reveal: DataTexture;
  data = new Float32Array(REVEAL_W * REVEAL_H);
  rect = new Vector4(0, 0, 1, 1);
  rows = 1;
  top = 0;
  rowHeight = 1;
  alpha = 0;
  target = 0;
  id = '';
  constructor(anisotropy: number) {
    this.canvas.width = CANVAS_W; this.canvas.height = 256;
    this.texture = this.makeTexture(anisotropy);
    this.reveal = new DataTexture(this.data, REVEAL_W, REVEAL_H, RedFormat, FloatType);
    this.reveal.minFilter = this.reveal.magFilter = NearestFilter;
  }
  makeTexture(anisotropy: number) {
    const t = new CanvasTexture(this.canvas);
    t.minFilter = LinearMipmapLinearFilter; t.magFilter = LinearFilter; t.anisotropy = anisotropy;
    return t;
  }
}

export interface WallText { id: string; phrase?: Phrase; title?: string; artist?: string }

/** Rectangle on the wall (x, bottom y, width, height) that matches a box in the picture. */
function lyricsRect(shape: Shape, box: ScreenBox): Vector4 {
  return hit(shotCamera(shape), box.x0, box.y0, box.x1, box.y1);
}
function hit(cam: PerspectiveCamera, x0: number, y0: number, x1: number, y1: number) {
  const at = (x: number, y: number) => {
    const p = new Vector3(x * 2 - 1, 1 - y * 2, 0.5).unproject(cam).sub(cam.position);
    return cam.position.clone().addScaledVector(p, -cam.position.z / p.z);
  };
  const a = at(x0, y0), b = at(x1, y0), c = at(x0, y1);
  return new Vector4(a.x, c.y, b.x - a.x, a.y - c.y);
}

export class Wall {
  readonly mesh: Mesh<PlaneGeometry, MeshStandardMaterial>;
  private slots: [InkSlot, InkSlot];
  private front = 0;
  private anisotropy: number;
  private wanted: WallText | null = null;
  private shape: Shape;
  readonly uniforms;

  constructor(renderer: WebGLRenderer, plaster: Surface, shape: Shape) {
    this.shape = shape;
    this.anisotropy = renderer.capabilities.getMaxAnisotropy();
    this.slots = [new InkSlot(this.anisotropy), new InkSlot(this.anisotropy)];
    const [a, b] = this.slots;
    this.uniforms = {
      inkA: { value: a.texture }, inkB: { value: b.texture }, revealA: { value: a.reveal }, revealB: { value: b.reveal },
      rectA: { value: a.rect }, rectB: { value: b.rect },
      rowsA: { value: new Vector4() }, rowsB: { value: new Vector4() },
      alphaA: { value: 0 }, alphaB: { value: 0 }, lyricTime: { value: 0 },
      lampAt: { value: new Vector3(6, 1.8, 2) }, lampLevel: { value: 1 }, lampReach: { value: 1 },
      glowAt: { value: new Vector2(-8, 1) }, glowSize: { value: new Vector2(6, 5) }, glowLevel: { value: 1 },
      glowColor: { value: new Color(1.12, 0.55, 0.43) }, haloColor: { value: new Color(1.0, 0.36, 0.09) },
      inkColor: { value: new Color('#52321a') },
    };
    const geo = new PlaneGeometry(90, 40);
    geo.translate(0, 20, 0);
    const uv = geo.getAttribute('uv'), pos = geo.getAttribute('position');
    for (let i = 0; i < uv.count; i++) uv.setXY(i, pos.getX(i) / 7, pos.getY(i) / 7);
    const mat = new MeshStandardMaterial({ color: '#b39c89', map: plaster.color, bumpMap: plaster.relief, bumpScale: 1.1, roughness: 0.96, metalness: 0, envMapIntensity: 0.35 });
    mat.onBeforeCompile = (s) => {
      Object.assign(s.uniforms, this.uniforms);
      s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWall;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvWall = position;');
      s.fragmentShader = s.fragmentShader
        .replace('#include <common>', /* glsl */ `#include <common>
          varying vec3 vWall;
          uniform sampler2D inkA, inkB, revealA, revealB; uniform vec4 rectA, rectB, rowsA, rowsB;
          uniform float alphaA, alphaB, lyricTime, lampLevel, lampReach, glowLevel; uniform vec3 lampAt, glowColor, haloColor, inkColor; uniform vec2 glowAt, glowSize;
          float swept(sampler2D t, vec2 uv, vec4 rows){
            // rows: x = top (0..1 from the top), y = row height, z = row count
            float row = clamp(floor((1. - uv.y - rows.x) / rows.y), 0., rows.z - 1.);
            float x = clamp(uv.x, 0., 1.) * ${REVEAL_W - 1}.;
            int i = int(floor(x)); int y = int(row);
            float at = mix(texelFetch(t, ivec2(i, y), 0).r, texelFetch(t, ivec2(min(i + 1, ${REVEAL_W - 1}), y), 0).r, fract(x));
            return smoothstep(-.05, .07, lyricTime - at);
          }
          vec3 paintInk(vec3 wall, sampler2D ink, sampler2D reveal, vec4 rect, vec4 rows, float alpha, float tone){
            if (alpha < .002) return wall;
            vec2 uv = (vWall.xy - rect.xy) / rect.zw;
            vec2 g1 = dFdx(uv), g2 = dFdy(uv);
            if (uv.x < 0. || uv.x > 1. || uv.y < 0. || uv.y > 1.) return wall;
            float cover = textureGrad(ink, uv, g1, g2).a;
            // Paint sits unevenly in the plaster.
            cover *= clamp(1.06 - (1. - tone) * 2.2, .7, 1.);
            float s = swept(reveal, uv, rows);
            vec3 faint = wall * vec3(.77, .72, .68);
            vec3 dark = mix(inkColor, wall, .05);
            return mix(wall, mix(faint, dark, s), cover * alpha);
          }`)
        .replace('#include <map_fragment>', /* glsl */ `#include <map_fragment>
          { float tone = texture2D(map, vMapUv).r;
            diffuseColor.rgb = paintInk(diffuseColor.rgb, inkA, revealA, rectA, rowsA, alphaA, tone);
            diffuseColor.rgb = paintInk(diffuseColor.rgb, inkB, revealB, rectB, rowsB, alphaB, tone); }`)
        .replace('#include <lights_fragment_end>', /* glsl */ `#include <lights_fragment_end>
          {
            // Light that reaches the wall through the ribbed glass, and the peach wash from the left.
            vec2 d = (vWall.xy - lampAt.xy) / lampReach;
            float r = length(d * vec2(1., .92));
            float halo = 1.15 / (1. + pow(r / 1.55, 2.2)) + .34 / (1. + pow(r / 4.2, 2.6));
            float ribs = 1. + .035 * sin(atan(d.x, d.y) * 18.) * smoothstep(.8, 2., r) * smoothstep(6., 2., r);
            vec2 q = (vWall.xy - glowAt) / glowSize;
            q.y = q.y < 0. ? q.y * 1.9 : q.y;
            float wash = exp(-dot(q, q) * 1.15);
            float low = smoothstep(-.1, 1.1, vWall.y);
            reflectedLight.directDiffuse += diffuseColor.rgb * (haloColor * halo * ribs * lampLevel + glowColor * wash * glowLevel * (.8 + .2 * low));
          }`);
    };
    this.mesh = new Mesh(geo, mat);
    this.mesh.receiveShadow = true;
  }

  setShape(o: Shape) {
    if (o === this.shape) return;
    this.shape = o;
    const text = this.wanted;
    this.wanted = null;
    this.slots[this.front].target = 0;
    if (text) this.show(text);
  }

  /** Puts a phrase (or a title) on the wall; the previous one fades out. */
  show(text: WallText | null) {
    if ((text?.id ?? '') === (this.wanted?.id ?? '')) return;
    this.wanted = text;
    this.slots[this.front].target = 0;
    if (!text) return;
    this.front = 1 - this.front;
    const slot = this.slots[this.front];
    this.draw(slot, text);
    slot.alpha = 0;
    slot.target = 1;
  }

  private draw(slot: InkSlot, text: WallText) {
    const spec = LAYOUTS[this.shape].lyrics;
    if (!spec) return;
    const rect = lyricsRect(this.shape, spec.box);
    slot.rect.copy(rect);
    const W = CANVAS_W, H = Math.round((CANVAS_W * rect.w) / rect.z);
    if (slot.canvas.height !== H) {
      slot.canvas.height = H;
      slot.texture.dispose();
    }
    const g = slot.canvas.getContext('2d')!;
    g.clearRect(0, 0, W, H);
    g.fillStyle = '#000';
    g.textBaseline = 'alphabetic';
    const LINE = 1.15;
    const font = (px: number) => `400 ${px}px Newsreader, "Noto Serif", serif`;
    slot.data.fill(1e6);

    let size = H / (spec.maxLines * LINE);
    if (text.phrase) {
      interface Bit { text: string; start: number; end: number }
      const wrap = (px: number) => {
        g.font = font(px);
        const rows: Bit[][] = [];
        const space = g.measureText(' ').width;
        const flow = (words: Bit[], limit: number) => {
          const out: Bit[][] = [];
          let row: Bit[] = [], width = 0;
          for (const word of words) {
            const w = g.measureText(word.text).width;
            if (row.length && width + space + w > limit) { out.push(row); row = []; width = 0; }
            width += (row.length ? space : 0) + w;
            row.push(word);
          }
          if (row.length) out.push(row);
          return out;
        };
        for (const line of text.phrase!.lines) {
          let best = flow(line.words, W);
          // Balance a wrapped line, so no word is left alone on its own row.
          for (let limit = W * 0.95; best.length > 1 && limit > W * 0.4; limit *= 0.95) {
            const tighter = flow(line.words, limit);
            if (tighter.length > best.length) break;
            best = tighter;
          }
          rows.push(...best);
        }
        const widest = Math.max(...rows.flat().map((b) => g.measureText(b.text).width));
        return { rows, ok: rows.length <= spec.maxLines && rows.length * px * LINE <= H * 1.001 && widest <= W };
      };
      let laid = wrap(size);
      while (!laid.ok && size > 24) { size *= 0.95; laid = wrap(size); }
      // A slightly smaller size is worth it when it avoids wrapping.
      for (let s = size * 0.97; s > size * 0.78 && laid.rows.length > text.phrase.lines.length; s *= 0.97) {
        const next = wrap(s);
        if (next.rows.length < laid.rows.length) { laid = next; size = s; }
      }
      laid = wrap(size);
      const step = size * LINE;
      const top = spec.align === 'center' ? (H - laid.rows.length * step) / 2 : 0;
      slot.rows = laid.rows.length; slot.top = top / H; slot.rowHeight = step / H;
      const space = g.measureText(' ').width;
      laid.rows.forEach((row, i) => {
        const total = g.measureText(row.map((b) => b.text).join(' ')).width;
        let x = spec.align === 'center' ? (W - total) / 2 : 0;
        const y = top + step * i + size * 0.86;
        const toTexel = (px: number) => (px / W) * (REVEAL_W - 1);
        const base = i * REVEAL_W;
        slot.data.fill(row[0].start, base, base + Math.max(0, Math.ceil(toTexel(x))));
        for (const bit of row) {
          const w = g.measureText(bit.text).width;
          g.fillText(bit.text, x, y);
          const a = toTexel(x), b = toTexel(x + w), c = Math.min(REVEAL_W - 1, toTexel(x + w + space));
          for (let k = Math.ceil(a); k <= Math.min(REVEAL_W - 1, c); k++) slot.data[base + k] = bit.start + (bit.end - bit.start) * clamp((k - a) / Math.max(1e-3, b - a));
          x += w + space;
        }
        const last = Math.ceil(toTexel(x));
        slot.data.fill(row.at(-1)!.end, base + Math.min(REVEAL_W, last), base + REVEAL_W);
      });
    } else {
      slot.rows = 1; slot.top = 0; slot.rowHeight = 1;
      slot.data.fill(ALWAYS);
      const center = spec.align === 'center';
      g.textAlign = center ? 'center' : 'left';
      const x = center ? W / 2 : 0;
      const put = (value: string, px: number, y: number, alpha: number) => {
        g.font = font(px);
        let s = value;
        while (g.measureText(s).width > W && px > size * 0.55) { px *= 0.95; g.font = font(px); }
        while (g.measureText(s).width > W && s.length > 4) s = `${s.slice(0, -2).trimEnd()}…`;
        g.globalAlpha = alpha;
        g.fillText(s, x, y);
        g.globalAlpha = 1;
      };
      const mid = center ? H * 0.2 : 0;
      put(text.title ?? '', size * 1.12, mid + size * 1.02, 1);
      put(text.artist ?? '', size * 0.68, mid + size * 2.02, 0.72);
      g.textAlign = 'left';
    }
    slot.texture.needsUpdate = true;
    slot.reveal.needsUpdate = true;
  }

  update(dt: number, lyricTime: number) {
    const u = this.uniforms;
    u.lyricTime.value = lyricTime;
    for (const s of this.slots) {
      const rate = s.target > s.alpha ? dt / FADE_IN : dt / FADE_OUT;
      s.alpha = s.alpha < s.target ? Math.min(s.target, s.alpha + rate) : Math.max(s.target, s.alpha - rate);
    }
    const [a, b] = this.slots;
    u.alphaA.value = a.alpha; u.alphaB.value = b.alpha;
    u.rowsA.value.set(a.top, a.rowHeight, a.rows, 0); u.rowsB.value.set(b.top, b.rowHeight, b.rows, 0);
  }

  /** A phrase is fading in or out. */
  get moving() { return this.slots.some((s) => s.alpha !== s.target); }

  /** Skips the fades. */
  settle() { for (const s of this.slots) s.alpha = s.target; }

  dispose() {
    for (const s of this.slots) { s.texture.dispose(); s.reveal.dispose(); }
    this.mesh.geometry.dispose(); this.mesh.material.dispose();
  }
}
