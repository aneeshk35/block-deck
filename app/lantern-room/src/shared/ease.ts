export const clamp = (v: number, a = 0, b = 1) => Math.min(b, Math.max(a, v));
export const lerp = (a: number, b: number, t: number) => a + (b - a) * t;
export const easeInOutCubic = (t: number) => (t < 0.5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2);
export const easeOutCubic = (t: number) => 1 - (1 - t) ** 3;
export const smooth = (t: number) => { const x = clamp(t); return x * x * (3 - 2 * x); };

/** A value that eases to a new target whenever one is set. Time only advances through `step`. */
export class Tween {
  private from: number;
  private elapsed = 0;
  private duration = 0;
  target: number;
  value: number;
  private ease: (t: number) => number;
  constructor(value: number, ease: (t: number) => number = easeInOutCubic) {
    this.ease = ease;
    this.value = this.from = this.target = value;
  }
  to(target: number, seconds: number) {
    if (target === this.target) return;
    this.from = this.value;
    this.target = target;
    this.elapsed = 0;
    this.duration = seconds;
    if (seconds <= 0) this.value = target;
  }
  set(value: number) { this.value = this.from = this.target = value; this.duration = 0; }
  get moving() { return this.value !== this.target; }
  step(dt: number) {
    if (!this.moving) return this.value;
    this.elapsed += dt;
    const k = this.duration > 0 ? clamp(this.elapsed / this.duration) : 1;
    this.value = k >= 1 ? this.target : lerp(this.from, this.target, this.ease(k));
    return this.value;
  }
}

/** Small repeatable random generator. */
export function seeded(seed: number) {
  let s = seed >>> 0;
  return () => {
    s = (s + 0x6d2b79f5) | 0;
    let t = Math.imul(s ^ (s >>> 15), 1 | s);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function hashString(s: string) {
  let h = 2166136261;
  for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619);
  return h >>> 0;
}
