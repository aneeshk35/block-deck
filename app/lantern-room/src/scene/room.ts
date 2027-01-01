/**
 * The listening room. It owns no clock: every animation advances only through
 * `update(dt, …)`. This is Lantern Room's own src/scene/room.ts without what a widget has no use for: the pile of finished
 * albums, moving cameras and picking things with the mouse. Textures and shadows are smaller, like the picture.
 */
import {
  CanvasTexture, Color, Fog, Group, HemisphereLight, Mesh, PerspectiveCamera, PlaneGeometry, PMREMGenerator,
  PointLight, Scene, SpotLight, SRGBColorSpace, Texture, WebGLRenderer, PCFShadowMap,
} from 'three';
import { CONFIG, type Shape } from '../config';
import { clamp, easeInOutCubic, easeOutCubic, lerp, smooth, Tween } from '../shared/ease';
import { applyShot, LAYOUTS, SIZE } from './layouts';
import { ARM, buildFrame, buildLamp, buildStand, buildTurntable, contactShadow, environmentScene, Sleeve, woodMaterial, type Lamp, type Turntable } from './models';
import { Pipeline } from './pipeline';
import { brushed, plaster, wood, type Surface } from './textures';
import { Wall, type WallText } from './wall';

export interface AlbumVisual { key: string; image: HTMLCanvasElement }
export interface RoomFrame { hasTrack: boolean; isPlaying: boolean; position: number; sideProgress: number; lyricTime: number }

type PoseKey = 'album' | 'turntable' | 'lamp' | 'frame';
const POSES: PoseKey[] = ['album', 'turntable', 'lamp', 'frame'];
const STANDING = 0.07;
const LEAN = (8 * Math.PI) / 180;
const SPIN = (CONFIG.recordRpm / 60) * Math.PI * 2;
const SLEEVE_SWAP = 0.7;

export class Room {
  readonly scene = new Scene();
  readonly camera = new PerspectiveCamera(32, 1, 0.3, 80);
  private pipeline: Pipeline;
  private surfaces: Surface[] = [];
  private env: Texture;
  private wall: Wall;
  private tt: Turntable;
  private lamp: Lamp;
  private groups: Record<PoseKey, Group>;
  private textures = new Map<string, { texture: CanvasTexture; refs: number }>();
  private lampLights: PointLight[] = [];
  private bounce: SpotLight;
  private leftGlow: PointLight;
  private albumFill: SpotLight;

  private clock = 0;
  private spinU = 0;
  private angle = 0;
  private yaw = new Tween(ARM.rest);
  private lift = new Tween(0);
  private swap: { t: number; next: AlbumVisual | null; phase: 'park' | 'out' | 'in' } | null = null;
  private labelKey = '';
  private lampLevel = new Tween(1, smooth);

  private album: { visual: AlbumVisual; sleeve: Sleeve; t: number } | null = null;
  private leaving: Array<{ visual: AlbumVisual; sleeve: Sleeve; t: number }> = [];
  /** Something other than the record moves. */
  private moving = true;
  private shadowDirty = 3;

  constructor(private renderer: WebGLRenderer, private shape: Shape) {
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = PCFShadowMap;
    this.pipeline = new Pipeline(renderer, 4);
    const { scene } = this;
    scene.background = new Color('#120803');
    scene.fog = new Fog('#1a0c06', 40, 80);

    const table = wood(renderer, { dark: '#2c0d07', light: '#8a3820', size: [15, 7.5], seed: 3, rings: 1.9, gloss: 0.46, px: [2048, 1024] });
    const walnut = wood(renderer, { dark: '#2c140a', light: '#7d4a2a', size: [6, 3], seed: 9, rings: 3.4, gloss: 0.52, px: [1024, 512] });
    const oak = wood(renderer, { dark: '#3d1f0d', light: '#94592c', size: [5, 2.5], seed: 5, rings: 2.2, gloss: 0.5, px: [1024, 512] });
    const wallSurface = plaster(renderer), brush = brushed(renderer);
    this.surfaces.push(table, walnut, oak, wallSurface, brush);

    const pmrem = new PMREMGenerator(renderer), envScene = environmentScene();
    this.env = pmrem.fromScene(envScene, 0.02).texture;
    pmrem.dispose();
    scene.environment = this.env;
    scene.environmentIntensity = 0.42;

    this.wall = new Wall(renderer, wallSurface, shape);
    scene.add(this.wall.mesh);

    const top = new Mesh(new PlaneGeometry(70, 34), woodMaterial(table, { bumpScale: 0.5, envMapIntensity: 0.55 }));
    const uv = top.geometry.getAttribute('uv'), pos = top.geometry.getAttribute('position');
    for (let i = 0; i < uv.count; i++) uv.setXY(i, pos.getX(i) / 15 + 0.37, pos.getY(i) / 7.5);
    top.rotation.x = -Math.PI / 2;
    top.position.set(0, 0, 17);
    top.receiveShadow = true;
    scene.add(top);
    // Darkening where table and wall meet.
    const seam = contactShadow(70, 0.02, 0.7, 0.6);
    seam.position.z = 0;
    scene.add(seam);

    this.tt = buildTurntable(brush, walnut);
    this.lamp = buildLamp();
    const stand = buildStand(oak);
    this.groups = { album: stand, turntable: this.tt.group, lamp: this.lamp.group, frame: buildFrame(walnut) };
    for (const k of POSES) scene.add(this.groups[k]);

    // ── Lights ──
    // The lamp: several close point lights give the wide, soft shadow of a glass shade.
    for (const [x, y, z] of [[0.3, 0.12, 0.1], [-0.26, -0.18, 0.2], [0.02, 0.3, -0.3]]) {
      const l = new PointLight('#ffb27a', 1, 40, 1.75);
      l.position.set(x, this.lamp.bulbY + y, z);
      l.castShadow = true;
      l.shadow.mapSize.set(512, 512);
      l.shadow.camera.near = 0.15; l.shadow.camera.far = 30;
      l.shadow.radius = 5; l.shadow.bias = -0.0008; l.shadow.normalBias = 0.03;
      l.shadow.autoUpdate = false;
      this.lamp.group.add(l);
      this.lampLights.push(l);
    }
    // Lamp light returning from the room, high on the right: lifts the fronts and drops the frame's shadow down-left.
    this.bounce = new SpotLight('#ffdcc0', 1, 60, 0.62, 0.9, 1.6);
    this.bounce.position.set(8.5, 13, 15.5);
    this.bounce.target.position.set(-0.5, 0.6, 2.4);
    this.bounce.castShadow = true;
    this.bounce.shadow.mapSize.set(1024, 1024);
    this.bounce.shadow.camera.near = 6; this.bounce.shadow.camera.far = 40;
    this.bounce.shadow.radius = 4; this.bounce.shadow.bias = -0.0006; this.bounce.shadow.normalBias = 0.03;
    this.bounce.shadow.autoUpdate = false;
    // Hidden peach light at the far left.
    this.leftGlow = new PointLight('#ffc6a0', 1, 14, 1.6);
    // A breath of light on the standing sleeve so the artwork reads.
    this.albumFill = new SpotLight('#ffd0a8', 1, 40, 0.2, 1, 1.6);
    this.albumFill.position.set(-1, 6.5, 14);
    scene.add(this.bounce, this.bounce.target, this.leftGlow, this.albumFill, this.albumFill.target, new HemisphereLight('#c08a68', '#3a140a', 0.5));

    this.placeAll();
  }

  // ── Layout and camera ─────────────────────────────────────────────────────

  setShape(shape: Shape) {
    if (shape === this.shape) return;
    this.shape = shape;
    this.wall.setShape(shape);
    this.wall.settle();
    this.placeAll();
  }

  private placeAll() {
    const room = LAYOUTS[this.shape];
    for (const k of POSES) {
      const p = room[k], g = this.groups[k];
      g.visible = !!p;
      if (!p) continue;
      g.position.set(p.x, p.y, p.z);
      g.rotation.y = p.ry;
      g.scale.setScalar(p.s);
    }
    const u = this.wall.uniforms, { lamp, glow } = room, album = room.album ?? room.turntable;
    u.lampAt.value.set(lamp.x, this.lamp.bulbY * lamp.s, lamp.z);
    u.lampReach.value = lamp.s / 0.94;
    u.glowAt.value.set(glow.x, glow.y);
    u.glowSize.value.set(glow.sx, glow.sy);
    this.leftGlow.position.set(glow.x * 1.02, 2.0, 1.5);
    this.albumFill.target.position.set(album.x, 1.5 * album.s, album.z);
    this.shadowDirty = Math.max(this.shadowDirty, 2);
  }

  // ── Albums ────────────────────────────────────────────────────────────────

  private acquire(v: AlbumVisual) {
    let t = this.textures.get(v.key);
    if (!t) {
      const texture = new CanvasTexture(v.image as HTMLCanvasElement);
      texture.colorSpace = SRGBColorSpace;
      texture.anisotropy = this.renderer.capabilities.getMaxAnisotropy();
      t = { texture, refs: 0 };
      this.textures.set(v.key, t);
    }
    t.refs++;
    return t.texture;
  }
  private release(key: string) {
    const t = this.textures.get(key);
    if (t && --t.refs <= 0) { t.texture.dispose(); this.textures.delete(key); }
  }

  /** Stands a new album up and puts its record on the platter. */
  setAlbum(v: AlbumVisual | null, instant = false) {
    if ((v?.key ?? '') === (this.album?.visual.key ?? '')) return;
    if (this.album) {
      if (instant) this.dropSleeve(this.album); else this.leaving.push({ ...this.album, t: 0 });
      this.album = null;
    }
    if (v) {
      const sleeve = new Sleeve(v.key, this.acquire(v), STANDING);
      this.groups.album.add(sleeve.mesh);
      this.album = { visual: v, sleeve, t: instant ? 1 : -0.18 };
      this.poseStanding(sleeve, instant ? 1 : 0);
    }
    if (instant || !this.labelKey) { this.putLabel(v); this.swap = null; this.tt.record.position.y = 0.228; this.tt.record.visible = !!v; }
    else this.swap = { t: this.swap?.t ?? 0, next: v, phase: this.swap?.phase === 'out' ? 'out' : 'park' };
    this.shadowDirty = 3;
  }

  private dropSleeve(a: { visual: AlbumVisual; sleeve: Sleeve }) { a.sleeve.dispose(); this.release(a.visual.key); }

  private putLabel(v: AlbumVisual | null) {
    const old = this.labelKey;
    this.labelKey = v?.key ?? '';
    const m = this.tt.label.material;
    m.map = v ? this.acquire(v) : null;
    m.needsUpdate = true;
    if (old) this.release(old);
  }

  private poseStanding(s: Sleeve, k: number) {
    const e = easeOutCubic(clamp(k)), half = SIZE.sleeve / 2;
    const m = s.mesh;
    m.rotation.set(-LEAN - (1 - e) * 0.05, 0, (1 - e) * 0.02);
    m.position.set((1 - e) * 0.1, 0.152 + half * Math.cos(LEAN) + Math.sin(e * Math.PI) * 0.12, 0.24 - half * Math.sin(LEAN) + (1 - e) * 1.0);
    m.scale.setScalar(0.94 + 0.06 * e);
    s.setOpacity(clamp(k * 2.2));
  }

  private poseLeaving(s: Sleeve, k: number) {
    const e = easeInOutCubic(clamp(k)), half = SIZE.sleeve / 2;
    s.mesh.rotation.set(-LEAN, 0, e * 0.05);
    s.mesh.position.set(-e * 0.9, 0.152 + half * Math.cos(LEAN) + easeOutCubic(clamp(k)) * 0.42, 0.24 - half * Math.sin(LEAN));
    s.setOpacity(1 - smooth(clamp((k - 0.25) / 0.7)));
  }

  // ── Per-frame ─────────────────────────────────────────────────────────────

  setLamp(level: number) { this.lampLevel.to(level, 0.6); }
  /** Whether the next picture would be another one than the last. */
  get busy() { return this.spinU > 0 || this.moving || this.shadowDirty > 0 || this.lampLevel.moving || this.wall.moving; }
  showText(text: WallText | null) { this.wall.show(text); }

  private armWant(f: RoomFrame) {
    const cued = f.hasTrack && !this.swap && (f.isPlaying || f.position > 0.05);
    return cued ? lerp(ARM.outer, ARM.inner, clamp(f.sideProgress)) : ARM.rest;
  }

  /** Jumps every running motion to its end: for the first picture. */
  settle(f: RoomFrame) {
    this.swap = null;
    this.yaw.set(this.armWant(f));
    this.lift.set(f.isPlaying || this.yaw.value === ARM.rest ? 0 : 1);
    this.spinU = f.isPlaying ? 1 : 0;
    this.wall.settle();
    this.lampLevel.set(this.lampLevel.target);
    this.shadowDirty = 3;
  }

  update(dt: number, f: RoomFrame) {
    this.clock += dt;
    let moving = false;

    // Record: 33 1/3 rpm, clockwise from above; soft start and stop.
    const spinning = f.isPlaying && f.hasTrack && !this.swap;
    this.spinU = clamp(this.spinU + (spinning ? dt / 0.6 : -dt / 0.8));
    this.angle = (this.angle + SPIN * smooth(this.spinU) * dt) % (Math.PI * 2);
    this.tt.spin.rotation.y = -this.angle;
    this.tt.led.emissiveIntensity = 0.5 * smooth(this.spinU);

    moving = this.stepArm(dt, f) || moving;
    moving = this.stepSwap(dt) || moving;
    moving = this.stepSleeves(dt) || moving;

    // Lamp: steady, with a barely visible breath.
    const t = this.clock;
    const flicker = 1 + 0.006 * Math.sin(t * 7.3) + 0.005 * Math.sin(t * 11.9 + 1.3) + 0.007 * Math.sin(t * 2.1 + 0.4);
    const level = this.lampLevel.step(dt) * flicker;
    this.lamp.setLevel(level);
    for (const l of this.lampLights) l.intensity = (LIGHT.lamp * level) / this.lampLights.length;
    this.wall.uniforms.lampLevel.value = LIGHT.halo * level;
    const soft = 0.45 + 0.55 * this.lampLevel.value;
    this.wall.uniforms.glowLevel.value = LIGHT.wash * soft;
    this.bounce.intensity = LIGHT.bounce * soft;
    this.leftGlow.intensity = LIGHT.left * soft;
    this.albumFill.intensity = LIGHT.album * soft;

    this.wall.update(dt, f.lyricTime);
    this.moving = moving;
    if (moving) this.shadowDirty = 2;
    if (this.shadowDirty > 0) {
      this.shadowDirty--;
      for (const l of [...this.lampLights, this.bounce]) l.shadow.needsUpdate = true;
    }
  }

  private stepArm(dt: number, f: RoomFrame) {
    const want = this.armWant(f), parked = want === ARM.rest;
    const far = Math.abs(this.yaw.value - want) > 0.05;
    const busy = this.yaw.moving || this.lift.moving;
    if (this.yaw.moving) this.yaw.step(dt);
    else if (far) {
      this.lift.to(1, 0.3);
      if (this.lift.value > 0.8) { this.yaw.to(want, 0.5); this.yaw.step(dt); }
    } else {
      this.yaw.set(parked ? want : this.yaw.value + (want - this.yaw.value) * Math.min(1, dt * 5));
      this.lift.to(parked || f.isPlaying ? 0 : 1, 0.5);
    }
    this.lift.step(dt);
    this.tt.yaw.rotation.y = this.yaw.value;
    // Parked, the arm settles into its cradle a touch above record height.
    const rest = smooth(clamp((this.yaw.value - 1.12) / 0.2)) * 0.028;
    this.tt.lift.rotation.z = -(this.lift.value * ARM.liftAngle + rest);
    return busy;
  }

  private stepSwap(dt: number) {
    const s = this.swap, rec = this.tt.record;
    if (!s) return false;
    if (s.phase === 'park') {
      if (Math.abs(this.yaw.value - ARM.rest) < 0.01 && !this.yaw.moving) { s.phase = 'out'; s.t = 0; }
      return true;
    }
    s.t += dt;
    if (s.phase === 'out') {
      const k = easeInOutCubic(clamp(s.t / 0.3));
      rec.position.y = 0.228 + k * 0.5; rec.scale.setScalar(Math.max(0.001, 1 - k));
      if (k >= 1) { this.putLabel(s.next); rec.visible = !!s.next; s.phase = 'in'; s.t = 0; }
    } else {
      const k = easeOutCubic(clamp(s.t / 0.4));
      rec.position.y = 0.228 + (1 - k) * 0.5; rec.scale.setScalar(Math.max(0.001, 0.5 + 0.5 * k));
      if (s.t >= 0.4) this.swap = null;
    }
    return true;
  }

  private stepSleeves(dt: number) {
    let moving = false;
    if (this.album && this.album.t < 1) {
      this.album.t = Math.min(1, this.album.t + dt / SLEEVE_SWAP);
      this.poseStanding(this.album.sleeve, Math.max(0, this.album.t));
      moving = true;
    }
    for (const a of [...this.leaving]) {
      a.t += dt / 0.45;
      this.poseLeaving(a.sleeve, a.t);
      if (a.t >= 1) { this.dropSleeve(a); this.leaving.splice(this.leaving.indexOf(a), 1); }
      moving = true;
    }
    return moving;
  }

  /** `w` and `h` are the size on the screen, in pixels. */
  render(w: number, h: number) {
    const { sharp, exposure } = LAYOUTS[this.shape];
    applyShot(this.camera, this.shape, w / h);
    this.pipeline.setSize(Math.round(w * sharp), Math.round(h * sharp));
    this.pipeline.render(this.scene, this.camera, null, { time: this.clock, grain: 0.7, vignette: 0.8, exposure });
  }
}

/** Light balance, tuned against the target palette. */
export const LIGHT = { lamp: 9, halo: 0.36, wash: 3.1, bounce: 172, left: 3, album: 120 };
