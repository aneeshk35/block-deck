/** Geometry and materials for everything standing in the room. */
import {
  BackSide, BoxGeometry, BufferAttribute, BufferGeometry, CanvasTexture, CatmullRomCurve3, CircleGeometry, Color, CylinderGeometry,
  DoubleSide, FrontSide, Group, LatheGeometry, Mesh, MeshBasicMaterial, MeshPhysicalMaterial, MeshStandardMaterial, PlaneGeometry,
  RingGeometry, Scene, ShaderMaterial, SphereGeometry, SRGBColorSpace, Texture, TorusGeometry, TubeGeometry, Vector2, Vector3,
} from 'three';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { seeded } from '../shared/ease';
import { SIZE } from './layouts';
import type { Surface } from './textures';

/** Projects UVs from world size so grain keeps its scale on every face. Grain follows the longest axis. */
export function worldUV<T extends BufferGeometry>(geo: T, tileU: number, tileV: number, along: 'x' | 'y' | 'z' = 'x', shift = 0): T {
  const pos = geo.getAttribute('position'), nor = geo.getAttribute('normal');
  const uv = new Float32Array(pos.count * 2);
  for (let i = 0; i < pos.count; i++) {
    const p = [pos.getX(i), pos.getY(i), pos.getZ(i)];
    const n = [Math.abs(nor.getX(i)), Math.abs(nor.getY(i)), Math.abs(nor.getZ(i))];
    const k = n[1] >= n[0] && n[1] >= n[2] ? 1 : n[2] >= n[0] ? 2 : 0;
    const main = { x: 0, y: 1, z: 2 }[along];
    const free = [0, 1, 2].filter((a) => a !== k);
    const u = free.includes(main) ? main : free[0];
    const v = free.find((a) => a !== u)!;
    uv[i * 2] = p[u] / tileU + shift;
    uv[i * 2 + 1] = (p[v] + k * 1.7) / tileV + shift * 1.3;
  }
  geo.setAttribute('uv', new BufferAttribute(uv, 2));
  return geo;
}

export function woodMaterial(s: Surface, extra: ConstructorParameters<typeof MeshStandardMaterial>[0] = {}) {
  return new MeshStandardMaterial({ map: s.color, bumpMap: s.relief, bumpScale: 0.6, roughnessMap: s.relief, roughness: 1, metalness: 0, ...extra });
}

export function shadowed<T extends Mesh>(m: T, cast = true, receive = true): T {
  m.castShadow = cast; m.receiveShadow = receive;
  return m;
}

/** Soft dark patch under an object: cheap, stable ambient occlusion on the table. */
export function contactShadow(w: number, d: number, softness: number, strength: number, round = false) {
  const key = 128;
  const c = document.createElement('canvas');
  c.width = c.height = key;
  const g = c.getContext('2d')!;
  const img = g.createImageData(key, key);
  const W = w + softness * 2, D = d + softness * 2;
  for (let y = 0; y < key; y++) for (let x = 0; x < key; x++) {
    const px = Math.abs((x + 0.5) / key - 0.5) * W, pz = Math.abs((y + 0.5) / key - 0.5) * D;
    let dist: number;
    if (round) dist = Math.hypot(px, pz) - w / 2;
    else dist = Math.hypot(Math.max(px - w / 2, 0), Math.max(pz - d / 2, 0));
    const a = Math.max(0, 1 - Math.max(0, dist) / softness);
    img.data[(y * key + x) * 4 + 3] = 255 * strength * a * a * a;
  }
  g.putImageData(img, 0, 0);
  const t = new CanvasTexture(c);
  const m = new Mesh(new PlaneGeometry(W, D), new MeshBasicMaterial({ map: t, color: 0x050100, transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 }));
  m.rotation.x = -Math.PI / 2;
  m.position.y = 0.004;
  m.renderOrder = 1;
  return m;
}

// ── Vinyl ───────────────────────────────────────────────────────────────────

function polarDisc(inner: number, outer: number, segments = 160, rings = 1) {
  const g = new RingGeometry(inner, outer, segments, rings);
  g.rotateX(-Math.PI / 2);
  const pos = g.getAttribute('position');
  const uv = new Float32Array(pos.count * 2), tan = new Float32Array(pos.count * 4);
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i), z = pos.getZ(i), r = Math.hypot(x, z);
    // Planar UVs; the groove shader works out the radius itself.
    uv[i * 2] = x / outer * 0.5 + 0.5; uv[i * 2 + 1] = z / outer * 0.5 + 0.5;
    tan[i * 4] = -z / r; tan[i * 4 + 1] = 0; tan[i * 4 + 2] = x / r; tan[i * 4 + 3] = 1;
  }
  g.setAttribute('uv', new BufferAttribute(uv, 2));
  g.setAttribute('tangent', new BufferAttribute(tan, 4));
  return g;
}

function vinylMaterial() {
  const m = new MeshPhysicalMaterial({ color: '#0a0705', roughness: 0.36, metalness: 0, anisotropy: 0.92, clearcoat: 0.25, clearcoatRoughness: 0.32, specularIntensity: 1, envMapIntensity: 0.9 });
  m.onBeforeCompile = (s) => {
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vDisc;').replace('#include <uv_vertex>', '#include <uv_vertex>\nvDisc = uv * 2. - 1.;');
    s.fragmentShader = s.fragmentShader
      .replace('#include <common>', /* glsl */ `#include <common>
        varying vec2 vDisc; float grooveGap; float grooveFine;
        float gh(float n){ return fract(sin(n * 91.345) * 47453.5453); }`)
      .replace('#include <color_fragment>', /* glsl */ `#include <color_fragment>
        float gr = length(vDisc); float ga = atan(vDisc.y, vDisc.x);
        // Wider, smoother bands between tracks, plus the lead-in and run-out.
        grooveGap = 0.;
        grooveGap = max(grooveGap, 1. - smoothstep(.0025, .006, abs(gr - .845)));
        grooveGap = max(grooveGap, 1. - smoothstep(.0025, .006, abs(gr - .705)));
        grooveGap = max(grooveGap, 1. - smoothstep(.0025, .006, abs(gr - .585)));
        grooveGap = max(grooveGap, 1. - smoothstep(.0025, .006, abs(gr - .475)));
        grooveGap = max(grooveGap, smoothstep(.968, .974, gr));
        grooveGap = max(grooveGap, 1. - smoothstep(.372, .385, gr));
        // Micro-grooves fade out before they can shimmer.
        float n = gr * 230.; float w = fwidth(n);
        float fine = mix(gh(floor(n)), .5, clamp(w * 1.2, 0., 1.));
        float coarse = gh(floor(gr * 42.)) * .5 + gh(floor(gr * 17.) + 9.) * .5;
        // Loudness ripples travel with the record.
        float ripple = sin(ga * 3. + gr * 40.) * .5 + .5;
        grooveFine = fine * .55 + coarse * .35 + ripple * .1;
        diffuseColor.rgb *= mix(.72 + grooveFine * .6, .5, grooveGap);`)
      .replace('#include <roughnessmap_fragment>', /* glsl */ `#include <roughnessmap_fragment>
        roughnessFactor *= mix(.78 + grooveFine * .44, .62, grooveGap);`);
  };
  return m;
}

// ── Turntable ───────────────────────────────────────────────────────────────

export interface Turntable {
  group: Group; spin: Group; label: Mesh<CircleGeometry, MeshStandardMaterial>; record: Group;
  yaw: Group; lift: Group; led: MeshStandardMaterial;
}

export const ARM = (() => {
  const pivot = { x: 1.72, y: 1.2, z: -1.08 }, spindle = { x: -0.55, z: 0 }, length = 2.6;
  const dx = pivot.x - spindle.x, dz = spindle.z - pivot.z, D = Math.hypot(dx, dz), base = Math.atan2(dz, dx);
  /** Arm yaw that puts the stylus at radius r on the record. */
  const yawFor = (r: number) => base + Math.acos((D * D + length * length - r * r) / (2 * D * length));
  return { pivot, spindle, length, outer: yawFor(1.29), inner: yawFor(0.56), rest: (78 * Math.PI) / 180, liftAngle: (4.2 * Math.PI) / 180 };
})();

export function buildTurntable(brush: Surface, walnut: Surface): Turntable {
  const group = new Group();
  const { w, d } = SIZE.turntable;
  const brass = new MeshStandardMaterial({ color: '#b98046', metalness: 1, roughness: 0.3, envMapIntensity: 1.25 });
  const steel = new MeshPhysicalMaterial({ color: '#a89684', metalness: 1, roughness: 0.42, roughnessMap: brush.relief, bumpMap: brush.relief, bumpScale: 0.08, envMapIntensity: 1.1 });
  const black = new MeshStandardMaterial({ color: '#15110f', roughness: 0.62, metalness: 0.15 });
  const satin = new MeshStandardMaterial({ color: '#241c18', roughness: 0.42, metalness: 0.5 });

  for (const x of [-1, 1]) for (const z of [-1, 1]) {
    const foot = shadowed(new Mesh(new CylinderGeometry(0.2, 0.17, 0.12, 32), black));
    foot.position.set(x * (w / 2 - 0.38), 0.06, z * (d / 2 - 0.36));
    group.add(foot);
  }
  const body = shadowed(new Mesh(worldUV(new RoundedBoxGeometry(w, 0.56, d, 5, 0.075), 6, 3), woodMaterial(walnut, { envMapIntensity: 0.9 })));
  body.position.y = 0.39;
  group.add(body);

  // The plate: warm beige lacquer with the faintest mottling.
  const plate = shadowed(new Mesh(new RoundedBoxGeometry(w - 0.1, 0.1, d - 0.1, 4, 0.03), new MeshPhysicalMaterial({ color: '#b4977a', roughness: 0.5, clearcoat: 0.18, clearcoatRoughness: 0.4, envMapIntensity: 0.7 })));
  plate.position.y = 0.685;
  group.add(plate);
  const top = 0.735;

  const well = shadowed(new Mesh(new RingGeometry(1.2, 1.535, 96), new MeshStandardMaterial({ color: '#1b120c', roughness: 0.85 })), false);
  well.rotation.x = -Math.PI / 2;
  well.position.set(ARM.spindle.x, top + 0.002, ARM.spindle.z);
  group.add(well);

  // Platter with three fine grooves turned into its rim.
  const spin = new Group();
  spin.position.set(ARM.spindle.x, top, ARM.spindle.z);
  group.add(spin);
  const R = 1.49, rim: Vector2[] = [new Vector2(1.3, 0.02), new Vector2(R - 0.02, 0.02), new Vector2(R, 0.04)];
  for (const y of [0.08, 0.125, 0.17]) rim.push(new Vector2(R, y - 0.009), new Vector2(R - 0.016, y - 0.005), new Vector2(R - 0.016, y + 0.005), new Vector2(R, y + 0.009));
  rim.push(new Vector2(R, 0.205), new Vector2(R - 0.008, 0.218), new Vector2(R - 0.022, 0.224), new Vector2(1.0, 0.224), new Vector2(0, 0.224));
  const platter = shadowed(new Mesh(flatLathe(rim, 160), steel));
  spin.add(platter);
  // A few drilled marks so the platter's own rotation is visible.
  const dots = new MeshStandardMaterial({ color: '#4a3a2c', roughness: 0.6, metalness: 0.6 });
  for (let i = 0; i < 36; i++) {
    const a = (i / 36) * Math.PI * 2;
    const dot = new Mesh(new CircleGeometry(0.011, 10), dots);
    dot.rotation.x = -Math.PI / 2;
    dot.position.set(Math.cos(a) * 1.44, 0.2255, Math.sin(a) * 1.44);
    spin.add(dot);
  }

  const record = new Group();
  record.position.y = 0.228;
  spin.add(record);
  const RR = 1.39, vinyl = vinylMaterial();
  const disc = shadowed(new Mesh(polarDisc(0.02, RR, 192, 3), vinyl), false);
  disc.position.y = 0.026;
  record.add(disc);
  const edge = shadowed(new Mesh(new LatheGeometry([new Vector2(RR - 0.03, 0), new Vector2(RR, 0.008), new Vector2(RR + 0.003, 0.014), new Vector2(RR, 0.026)], 160), new MeshStandardMaterial({ color: '#0b0705', roughness: 0.35 })));
  record.add(edge);
  const label = shadowed(new Mesh(new CircleGeometry(RR * 0.3, 96), new MeshStandardMaterial({ color: '#ffffff', roughness: 0.82 })), false);
  label.rotation.x = -Math.PI / 2;
  label.position.y = 0.029;
  record.add(label);
  const hole = new Mesh(new RingGeometry(0.028, 0.05, 32), new MeshStandardMaterial({ color: '#0c0806', roughness: 0.7 }));
  hole.rotation.x = -Math.PI / 2; hole.position.y = 0.0305;
  record.add(hole);
  const spindle = shadowed(new Mesh(new LatheGeometry([new Vector2(0.03, 0), new Vector2(0.03, 0.1), new Vector2(0.022, 0.125), new Vector2(0, 0.133)], 24), steel));
  spindle.position.y = 0.228;
  spin.add(spindle);

  // Tonearm. In its own space the arm points along -x.
  const base = new Group();
  base.position.set(ARM.pivot.x, top, ARM.pivot.z);
  group.add(base);
  const plinthDisc = shadowed(new Mesh(new LatheGeometry([new Vector2(0, 0), new Vector2(0.36, 0), new Vector2(0.37, 0.02), new Vector2(0.36, 0.045), new Vector2(0.27, 0.06), new Vector2(0.265, 0.3), new Vector2(0.25, 0.325), new Vector2(0, 0.33)], 64), black));
  base.add(plinthDisc);
  const collar = shadowed(new Mesh(new CylinderGeometry(0.13, 0.13, 0.12, 40), brass));
  collar.position.y = 0.36;
  base.add(collar);

  const yaw = new Group();
  yaw.position.set(ARM.pivot.x, ARM.pivot.y, ARM.pivot.z);
  group.add(yaw);
  const lift = new Group();
  yaw.add(lift);
  const yoke = shadowed(new Mesh(new RoundedBoxGeometry(0.2, 0.17, 0.3, 3, 0.04), satin));
  lift.add(yoke);
  for (const z of [-1, 1]) {
    const screw = shadowed(new Mesh(new CylinderGeometry(0.045, 0.045, 0.05, 24), brass));
    screw.rotation.x = Math.PI / 2; screw.position.z = z * 0.165;
    lift.add(screw);
  }
  const L = ARM.length, drop = ARM.pivot.y - (top + 0.228 + 0.026);
  const offset = (21 * Math.PI) / 180;
  // The headshell is turned towards the record centre, so the tube bends just before it.
  const neck = new Vector3(-L + 0.36 * Math.cos(offset), -drop + 0.15, 0.36 * Math.sin(offset));
  const path = new CatmullRomCurve3([new Vector3(0.05, 0.015, 0), new Vector3(-0.6, 0.012, 0), new Vector3(-1.4, -0.025, 0.012), new Vector3(-1.95, -0.065, 0.055), neck.clone().add(new Vector3(0.12, 0.012, 0.035)), neck], false, 'centripetal');
  lift.add(shadowed(new Mesh(new TubeGeometry(path, 90, 0.034, 16), brass)));
  const head = new Group();
  head.position.copy(neck);
  head.rotation.y = offset;
  lift.add(head);
  const shell = shadowed(new Mesh(new RoundedBoxGeometry(0.4, 0.035, 0.17, 3, 0.012), satin));
  shell.position.set(-0.2, 0, 0);
  head.add(shell);
  const ferrule = shadowed(new Mesh(new CylinderGeometry(0.044, 0.044, 0.09, 20), brass));
  ferrule.rotation.z = Math.PI / 2; ferrule.position.x = 0.01;
  head.add(ferrule);
  const cart = shadowed(new Mesh(new RoundedBoxGeometry(0.2, 0.085, 0.13, 3, 0.012), new MeshStandardMaterial({ color: '#8a5a2e', roughness: 0.45, metalness: 0.35 })));
  cart.position.set(-0.3, -0.06, 0);
  head.add(cart);
  const needle = shadowed(new Mesh(new CylinderGeometry(0.009, 0.003, 0.05, 8), brass));
  needle.position.set(-0.36, -0.124, 0);
  head.add(needle);
  const finger = shadowed(new Mesh(new TubeGeometry(new CatmullRomCurve3([new Vector3(-0.32, 0.01, 0.08), new Vector3(-0.34, 0.03, 0.17), new Vector3(-0.35, 0.075, 0.23)]), 12, 0.009, 8), brass));
  head.add(finger);
  const tail = shadowed(new Mesh(new CylinderGeometry(0.03, 0.03, 0.5, 16), satin));
  tail.rotation.z = Math.PI / 2; tail.position.set(0.3, 0.015, 0);
  lift.add(tail);
  const weight = shadowed(new Mesh(new LatheGeometry([new Vector2(0, -0.13), new Vector2(0.14, -0.13), new Vector2(0.165, -0.105), new Vector2(0.165, 0.02), new Vector2(0.155, 0.03), new Vector2(0.155, 0.05), new Vector2(0.165, 0.06), new Vector2(0.165, 0.105), new Vector2(0.14, 0.13), new Vector2(0, 0.13)], 48), brass));
  weight.rotation.z = Math.PI / 2; weight.position.set(0.38, 0.015, 0);
  lift.add(weight);

  // Arm rest under the parked arm.
  const restAt = 1.2;
  const post = new Group();
  post.position.set(ARM.pivot.x - Math.cos(ARM.rest) * restAt, top, ARM.pivot.z + Math.sin(ARM.rest) * restAt);
  const stem = shadowed(new Mesh(new CylinderGeometry(0.035, 0.05, 0.36, 20), black)); stem.position.y = 0.18;
  const cradle = shadowed(new Mesh(new TorusGeometry(0.052, 0.014, 10, 24, Math.PI), black)); cradle.rotation.z = Math.PI; cradle.position.y = 0.425;
  post.add(stem, cradle);
  group.add(post);

  const knob = new Group();
  knob.position.set(w / 2 - 0.42, top, d / 2 - 0.42);
  const skirt = shadowed(new Mesh(new CylinderGeometry(0.19, 0.2, 0.035, 48), brass)); skirt.position.y = 0.018;
  const cap = shadowed(new Mesh(worldUV(new CylinderGeometry(0.155, 0.165, 0.19, 48), 2, 1), woodMaterial(walnut, { color: '#ffd9b0' }))); cap.position.y = 0.13;
  const mark = new Mesh(new BoxGeometry(0.012, 0.004, 0.09), brass); mark.position.set(-0.04, 0.227, -0.06); mark.rotation.y = 0.6;
  knob.add(skirt, cap, mark);
  group.add(knob);
  const led = new MeshStandardMaterial({ color: '#17100c', roughness: 0.4, emissive: new Color('#ff7a35'), emissiveIntensity: 0 });
  const button = shadowed(new Mesh(new CylinderGeometry(0.05, 0.055, 0.035, 28), led)); button.position.set(w / 2 - 0.86, top + 0.017, d / 2 - 0.34);
  group.add(button);

  group.add(contactShadow(w, d, 0.6, 0.85));
  return { group, spin, label, record, yaw, lift, led };
}

/** Lathe with hard edges where the profile turns sharply. */
function flatLathe(points: Vector2[], segments: number) {
  const g = new LatheGeometry(points, segments).toNonIndexed();
  g.computeVertexNormals();
  // Smooth around the axis, flat along the profile.
  const p = g.getAttribute('position'), n = g.getAttribute('normal');
  for (let i = 0; i < p.count; i++) {
    const r = Math.hypot(p.getX(i), p.getZ(i));
    if (r < 1e-4) continue;
    const h = Math.hypot(n.getX(i), n.getZ(i)) * Math.sign(n.getX(i) * p.getX(i) + n.getZ(i) * p.getZ(i));
    n.setXYZ(i, (p.getX(i) / r) * h, n.getY(i), (p.getZ(i) / r) * h);
  }
  return g;
}

// ── Sleeves ─────────────────────────────────────────────────────────────────

const sleeveGeo = new Map<number, BufferGeometry>();
function sleeveGeometry(thickness: number) {
  let g = sleeveGeo.get(thickness);
  if (!g) { g = new RoundedBoxGeometry(SIZE.sleeve, SIZE.sleeve, thickness, 2, Math.min(0.018, thickness * 0.3)); sleeveGeo.set(thickness, g); }
  return g;
}

let paperRelief: CanvasTexture | null = null;
function paper() {
  if (paperRelief) return paperRelief;
  const c = document.createElement('canvas'); c.width = c.height = 512;
  const g = c.getContext('2d')!, img = g.createImageData(512, 512), r = seeded(4);
  for (let i = 0; i < 512 * 512; i++) { const v = 118 + r() * 34; img.data.set([v, v, v, 255], i * 4); }
  g.putImageData(img, 0, 0);
  g.globalAlpha = 0.07; g.strokeStyle = '#fff';
  for (let i = 0; i < 700; i++) { const x = r() * 512, y = r() * 512, a = r() * 6.28; g.beginPath(); g.moveTo(x, y); g.lineTo(x + Math.cos(a) * 14, y + Math.sin(a) * 14); g.stroke(); }
  paperRelief = new CanvasTexture(c);
  return paperRelief;
}

export class Sleeve {
  readonly mesh: Mesh;
  private face: MeshStandardMaterial;
  private edge: MeshStandardMaterial;
  constructor(readonly key: string, texture: Texture, thickness: number) {
    this.face = new MeshStandardMaterial({ map: texture, roughness: 0.78, bumpMap: paper(), bumpScale: 0.25, envMapIntensity: 0.55 });
    this.edge = new MeshStandardMaterial({ color: '#c9a98a', roughness: 0.9, envMapIntensity: 0.5 });
    this.mesh = shadowed(new Mesh(sleeveGeometry(thickness), [this.edge, this.edge, this.edge, this.edge, this.face, this.edge]));
  }
  setOpacity(o: number) {
    for (const m of [this.face, this.edge]) {
      const t = o < 0.999;
      if (m.transparent !== t) { m.transparent = t; m.needsUpdate = true; }
      m.opacity = o;
    }
    this.mesh.castShadow = o > 0.5;
    this.mesh.visible = o > 0.002;
  }
  dispose() { this.mesh.removeFromParent(); this.face.dispose(); this.edge.dispose(); }
}

export function buildStand(oak: Surface) {
  const g = new Group(), { w, h, d } = SIZE.stand;
  const mat = woodMaterial(oak);
  const add = (gw: number, gh: number, gd: number, x: number, y: number, z: number, shift: number) => {
    const m = shadowed(new Mesh(worldUV(new RoundedBoxGeometry(gw, gh, gd, 4, 0.03), 5, 2.5, 'x', shift), mat));
    m.position.set(x, y, z);
    g.add(m);
    return m;
  };
  add(w, 0.15, d, 0, 0.075, 0, 0);
  add(w, h - 0.13, 0.15, 0, 0.13 + (h - 0.13) / 2, d / 2 - 0.075, 0.31);
  const back = add(w * 0.62, 0.95, 0.11, 0, 0.56, -0.3, 0.57);
  back.rotation.x = -(8 * Math.PI) / 180;
  g.add(contactShadow(w, d, 0.5, 0.85));
  return g;
}

// ── Lamp ────────────────────────────────────────────────────────────────────

export interface Lamp { group: Group; setLevel(level: number): void; bulbY: number }

export function buildLamp(): Lamp {
  const group = new Group();
  const brass = new MeshStandardMaterial({ color: '#a8713a', metalness: 1, roughness: 0.27, envMapIntensity: 1.3 });
  const v = (r: number, y: number) => new Vector2(r, y);
  const foot = new CatmullRomCurve3([
    [0.62, 0.05], [0.6, 0.085], [0.5, 0.115], [0.34, 0.17], [0.21, 0.27], [0.125, 0.42], [0.082, 0.62], [0.072, 0.8], [0.09, 0.95], [0.15, 1.05],
  ].map(([r, y]) => new Vector3(r, y, 0)), false, 'centripetal').getPoints(70).map((p) => v(p.x, p.y));
  const profile = [v(0, 0), v(0.6, 0), v(0.62, 0.015), ...foot, v(0.175, 1.07), v(0.18, 1.1), v(0.165, 1.12), v(0.15, 1.13), v(0.15, 1.3), v(0.13, 1.33), v(0, 1.33)];
  group.add(shadowed(new Mesh(new LatheGeometry(profile, 96), brass)));
  const ring = shadowed(new Mesh(new TorusGeometry(0.095, 0.022, 12, 48), brass));
  ring.rotation.x = Math.PI / 2; ring.position.y = 0.92;
  group.add(ring);

  const bulbY = 1.86;
  const bulbMat = new ShaderMaterial({
    uniforms: { level: { value: 1 } },
    vertexShader: 'varying vec3 vN; varying vec3 vV; varying float vY; void main(){ vec4 mv = modelViewMatrix * vec4(position,1.); vN = normalize(normalMatrix*normal); vV = normalize(-mv.xyz); vY = position.y; gl_Position = projectionMatrix*mv; }',
    fragmentShader: `uniform float level; varying vec3 vN; varying vec3 vV; varying float vY;
      void main(){ float f = clamp(dot(normalize(vN), normalize(vV)), 0., 1.); float core = pow(f, 1.6);
      vec3 c = mix(vec3(2.4, .95, .45), vec3(6., 2.9, 1.65), core) * (.18 + .82 * level); gl_FragColor = vec4(c, 1.); }`,
  });
  const bulbShape = new CatmullRomCurve3([[0.09, -0.5], [0.12, -0.42], [0.2, -0.2], [0.235, 0.05], [0.2, 0.28], [0.1, 0.44], [0.001, 0.49]].map(([r, y]) => new Vector3(r, y, 0))).getPoints(40).map((p) => v(Math.max(0, p.x), p.y));
  const bulb = new Mesh(new LatheGeometry(bulbShape, 40), bulbMat);
  bulb.position.y = bulbY;
  group.add(bulb);

  // Ribbed glass bell: an open flared skirt narrowing to a rounded crown.
  const RIBS = 18, SEG = RIBS * 12, rows = 60;
  const shape = new CatmullRomCurve3([
    [0.86, 1.12], [0.835, 1.2], [0.78, 1.4], [0.735, 1.7], [0.7, 2.05], [0.64, 2.4], [0.52, 2.72], [0.35, 2.95], [0.16, 3.06], [0.001, 3.08],
  ].map(([r, y]) => new Vector3(r, y, 0)), false, 'centripetal').getPoints(rows);
  const glassGeo = new BufferGeometry();
  const P: number[] = [], U: number[] = [], I: number[] = [];
  shape.forEach((s, j) => {
    for (let i = 0; i <= SEG; i++) {
      const a = (i / SEG) * Math.PI * 2;
      const rib = Math.abs(Math.cos((a * RIBS) / 2));
      const r = Math.max(0, s.x) * (1 + 0.05 * (rib - 0.5) * Math.min(1, s.x * 3));
      P.push(Math.cos(a) * r, s.y, Math.sin(a) * r);
      U.push(i / SEG, j / rows);
    }
  });
  for (let j = 0; j < rows; j++) for (let i = 0; i < SEG; i++) { const a = j * (SEG + 1) + i, b = a + SEG + 1; I.push(a, b, a + 1, b, b + 1, a + 1); }
  glassGeo.setAttribute('position', new BufferAttribute(new Float32Array(P), 3));
  glassGeo.setAttribute('uv', new BufferAttribute(new Float32Array(U), 2));
  glassGeo.setIndex(I);
  glassGeo.computeVertexNormals();
  const glassUniforms = { level: { value: 1 } };
  const glass = (side: typeof FrontSide | typeof BackSide, alpha: number) => new ShaderMaterial({
    uniforms: { ...glassUniforms, alpha: { value: alpha }, bulbY: { value: bulbY }, ribs: { value: RIBS } },
    side, transparent: true, depthWrite: false,
    vertexShader: 'varying vec3 vN; varying vec3 vV; varying vec3 vP; varying vec2 vUv; void main(){ vec4 mv = modelViewMatrix * vec4(position,1.); vN = normalize(normalMatrix*normal); vV = normalize(-mv.xyz); vP = position; vUv = uv; gl_Position = projectionMatrix*mv; }',
    fragmentShader: `uniform float level, alpha, bulbY, ribs; varying vec3 vN; varying vec3 vV; varying vec3 vP; varying vec2 vUv;
      void main(){
        vec3 n = normalize(vN); if (!gl_FrontFacing) n = -n;
        float f = clamp(dot(n, normalize(vV)), 0., 1.);
        float fres = pow(1. - f, 2.2);
        float rib = abs(cos(vUv.x * 3.14159265 * ribs));
        float crease = pow(1. - rib, 3.);
        float d = length(vec2(length(vP.xz) * .55, (vP.y - bulbY) * .8));
        float near = 1. / (1. + 2.4 * d * d);
        vec3 amber = mix(vec3(1., .3, .1), vec3(1., .36, .17), near);
        // Light carried through the glass, collected in rims and ribs.
        vec3 c = amber * (near * 1.15 + .2) * (.62 + .5 * rib + .3 * crease) * (.14 + .86 * level);
        c += vec3(1., .5, .24) * fres * .4 * (.2 + .8 * level);
        vec3 h1 = normalize(vec3(-.55, .6, .6));
        c += vec3(1., .86, .7) * pow(clamp(dot(n, h1), 0., 1.), 60.) * .9;
        float rim = smoothstep(.035, .0, vUv.y);
        c += vec3(1., .5, .24) * rim * .5 * (.2 + .8 * level);
        float a = alpha * (.5 + .42 * fres + .2 * crease + .25 * rim);
        gl_FragColor = vec4(c, clamp(a, 0., .92));
      }`,
  });
  const inner = new Mesh(glassGeo, glass(BackSide, 0.8)); inner.renderOrder = 5;
  const outer = new Mesh(glassGeo, glass(FrontSide, 1)); outer.renderOrder = 7;
  bulb.renderOrder = 6;
  group.add(inner, outer);
  const finial = shadowed(new Mesh(new LatheGeometry([v(0, 3.05), v(0.1, 3.06), v(0.105, 3.085), v(0.05, 3.1), v(0.045, 3.12), v(0.05, 3.14), v(0, 3.165)], 32), brass), false);
  group.add(finial);
  group.add(contactShadow(1.2, 1.2, 0.45, 0.85, true));
  return {
    group, bulbY,
    setLevel(level) { bulbMat.uniforms.level.value = level; glassUniforms.level.value = level; },
  };
}

// ── Framed picture ──────────────────────────────────────────────────────────

function nocturne() {
  const c = document.createElement('canvas'); c.width = 1024; c.height = 660;
  const g = c.getContext('2d')!, r = seeded(77);
  g.fillStyle = '#0a0603'; g.fillRect(0, 0, 1024, 660);
  const sky = g.createLinearGradient(0, 0, 0, 660);
  sky.addColorStop(0, 'rgba(24,14,9,.9)'); sky.addColorStop(0.62, 'rgba(40,20,10,.75)'); sky.addColorStop(1, 'rgba(6,3,2,1)');
  g.fillStyle = sky; g.fillRect(0, 0, 1024, 660);
  // Rooflines, one behind the other.
  for (let layer = 0; layer < 3; layer++) {
    let x = -40;
    g.fillStyle = ['#160c07', '#100804', '#080402'][layer];
    while (x < 1064) {
      const w = 60 + r() * 130, top = 250 + layer * 90 + r() * 120;
      g.fillRect(x, top, w, 660 - top);
      if (r() < 0.35) { g.beginPath(); g.moveTo(x, top); g.lineTo(x + w / 2, top - 30 - r() * 34); g.lineTo(x + w, top); g.fill(); }
      x += w * (0.75 + r() * 0.4);
    }
  }
  const windowAt = (x: number, y: number, w: number, h: number, color: string, glow: number) => {
    const halo = g.createRadialGradient(x + w / 2, y + h / 2, 2, x + w / 2, y + h / 2, glow);
    halo.addColorStop(0, color); halo.addColorStop(1, 'rgba(0,0,0,0)');
    g.globalAlpha = 0.3; g.fillStyle = halo; g.fillRect(x - glow, y - glow, w + glow * 2, h + glow * 2);
    g.globalAlpha = 0.9; g.fillStyle = color; g.fillRect(x, y, w, h);
    g.fillStyle = '#0a0503'; g.fillRect(x + w / 2 - 1.5, y, 3, h); g.fillRect(x, y + h * 0.42, w, 3);
    g.globalAlpha = 1;
  };
  windowAt(640, 402, 34, 48, '#6e3614', 120);
  windowAt(262, 470, 20, 28, '#4a2410', 60);
  windowAt(842, 452, 18, 24, '#3f1f0d', 50);
  g.strokeStyle = 'rgba(70,38,20,.35)'; g.lineWidth = 2; g.beginPath(); g.moveTo(0, 300); g.bezierCurveTo(300, 372, 700, 352, 1024, 262); g.stroke();
  g.globalAlpha = 0.05;
  for (let i = 0; i < 2600; i++) { g.fillStyle = r() < 0.5 ? '#a0683c' : '#000'; g.fillRect(r() * 1024, r() * 660, 1 + r() * 26, 1 + r() * 2); }
  const t = new CanvasTexture(c); t.colorSpace = SRGBColorSpace; t.anisotropy = 8;
  return t;
}

export function buildFrame(walnut: Surface) {
  const g = new Group(), { w, h } = SIZE.frame, b = 0.27, depth = 0.2;
  const mat = woodMaterial(walnut, { color: '#ffd8b4' });
  const board = (len: number, vertical: boolean, sign: number) => {
    // A moulded, mitred bar: outer lip high, falling towards the picture.
    const half = len / 2;
    const prof: Array<[number, number]> = [[0, 0], [0, depth * 0.8], [0.03, depth], [0.1, depth], [0.13, depth * 0.86], [0.2, depth * 0.7], [b, depth * 0.52], [b, 0]];
    const pos: number[] = [], uv: number[] = [];
    for (let i = 0; i < prof.length - 1; i++) {
      const [a, za] = prof[i], [c, zc] = prof[i + 1];
      const q = [[-half + a, a, za], [half - a, a, za], [half - c, c, zc], [-half + c, c, zc]];
      const arc = i * 0.09;
      const quv = [[q[0][0] / 5, arc / 2.5], [q[1][0] / 5, arc / 2.5], [q[2][0] / 5, (arc + 0.09) / 2.5], [q[3][0] / 5, (arc + 0.09) / 2.5]];
      for (const k of [0, 1, 2, 0, 2, 3]) { pos.push(...q[k]); uv.push(...quv[k]); }
    }
    const geo = new BufferGeometry();
    geo.setAttribute('position', new BufferAttribute(new Float32Array(pos), 3));
    geo.setAttribute('uv', new BufferAttribute(new Float32Array(uv), 2));
    geo.computeVertexNormals();
    const m = shadowed(new Mesh(geo, mat));
    // Bars are modelled as the bottom edge, then turned into place.
    const pivot = new Group();
    pivot.rotation.z = vertical ? (sign > 0 ? Math.PI / 2 : -Math.PI / 2) : sign > 0 ? Math.PI : 0;
    m.position.y = -(vertical ? w : h) / 2;
    pivot.add(m);
    g.add(pivot);
  };
  board(w, false, -1); board(w, false, 1); board(h, true, 1); board(h, true, -1);
  const matW = 0.52;
  const mount = shadowed(new Mesh(new PlaneGeometry(w - b * 2 + 0.04, h - b * 2 + 0.04), new MeshStandardMaterial({ color: '#a8794f', roughness: 0.95, bumpMap: paper(), bumpScale: 0.2 })), false);
  mount.position.z = 0.07;
  g.add(mount);
  const iw = w - b * 2 - matW * 2, ih = h - b * 2 - matW * 2;
  const bevel = new Mesh(new PlaneGeometry(iw + 0.045, ih + 0.045), new MeshStandardMaterial({ color: '#d0a070', roughness: 0.9 }));
  bevel.position.z = 0.073;
  const art = shadowed(new Mesh(new PlaneGeometry(iw, ih), new MeshStandardMaterial({ map: nocturne(), roughness: 0.55, envMapIntensity: 0.35 })), false);
  art.position.z = 0.076;
  g.add(bevel, art);
  const block = shadowed(new Mesh(new BoxGeometry(w - 0.02, h - 0.02, 0.06), new MeshBasicMaterial({ color: 0x000000, side: DoubleSide })), true, false);
  block.position.z = 0.03;
  g.add(block);
  return g;
}

/** Tiny generated environment: a dark warm room with a few soft light patches, for reflections. */
export function environmentScene() {
  const s = new Scene();
  const panel = (w: number, h: number, x: number, y: number, z: number, color: string, power: number) => {
    const m = new Mesh(new PlaneGeometry(w, h), new MeshBasicMaterial({ color: new Color(color).multiplyScalar(power), side: DoubleSide }));
    m.position.set(x, y, z); m.lookAt(0, 0, 0);
    s.add(m);
  };
  s.add(new Mesh(new SphereGeometry(40, 32, 16), new MeshBasicMaterial({ color: new Color('#3a2114').multiplyScalar(0.55), side: BackSide })));
  panel(60, 60, 0, -14, 0, '#2a0d05', 0.6);
  panel(40, 18, 0, 4, -20, '#a06a44', 0.7);
  panel(7, 9, 15, 5, -8, '#ffb27a', 14);
  panel(9, 12, -17, 4, -9, '#ffd0aa', 4.5);
  panel(14, 5, 6, 17, 12, '#ffc79a', 2.6);
  panel(3, 12, -14, 9, 14, '#ffb98a', 2.2);
  return s;
}
