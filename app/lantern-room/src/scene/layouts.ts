/**
 * The room composed three times, once for each shape of the widget. Units: 1 = 10 cm. The wall is the plane z = 0, the
 * tabletop is y = 0, and the listener sits at positive z. Lantern Room itself has a 16:9 and a 9:16 room; these are
 * arranged for a widget of a few centimetres, so less is in them and it is bigger.
 */
import { PerspectiveCamera, Vector3 } from 'three';
import type { Shape } from '../config';

export interface Pose { x: number; y: number; z: number; ry: number; s: number }
export interface ScreenBox { x0: number; y0: number; x1: number; y1: number }

export interface Layout {
  aspect: number;
  /** Null for things that aren't in this room. */
  album: Pose | null;
  turntable: Pose;
  lamp: Pose;
  /** Centre of the picture frame on the wall. */
  frame: Pose | null;
  /** Centre of the peach glow on the wall (x, y) and its size. */
  glow: { x: number; y: number; sx: number; sy: number };
  /** Where the words are, in fractions of the picture, and how many lines of the song are up at once. Null for no words. */
  lyrics: { box: ScreenBox; align: 'left' | 'center'; maxLines: number; together: number } | null;
  shot: { pos: [number, number, number]; target: [number, number, number]; fov: number };
  /** The picture is drawn this much bigger than it is shown, for smooth edges. */
  sharp: number;
  /** Like a longer exposure, where the lamp is out of the picture. */
  exposure: number;
}

/** Real sizes of the objects before scaling. */
export const SIZE = {
  turntable: { w: 4.6, h: 0.78, d: 3.3 },
  sleeve: 3.1,
  stand: { w: 3.5, h: 0.34, d: 1.15 },
  lamp: { r: 0.86, h: 3.15 },
  frame: { w: 4.7, h: 3.4 },
};

export const LAYOUTS: Record<Shape, Layout> = {
  small: {
    aspect: 1,
    album: null,
    turntable: { x: 0, y: 0, z: 4.6, ry: -0.24, s: 1 },
    lamp: { x: 4.3, y: 0, z: 2.0, ry: 0, s: 0.94 },
    frame: null,
    glow: { x: -5, y: 1.3, sx: 4.3, sy: 4.2 },
    lyrics: null,
    shot: { pos: [-0.5, 6.6, 10.6], target: [0.02, 0.5, 4.5], fov: 35 },
    sharp: 2,
    exposure: 1.35,
  },
  medium: {
    aspect: 358 / 164,
    album: { x: -4.0, y: 0, z: 3.5, ry: 0.12, s: 0.86 },
    turntable: { x: 0.1, y: 0, z: 4.5, ry: 0, s: 0.96 },
    lamp: { x: 4.3, y: 0, z: 2.6, ry: 0, s: 0.86 },
    frame: null,
    glow: { x: -7, y: 1.3, sx: 4, sy: 4 },
    lyrics: { box: { x0: 0.315, y0: 0.07, x1: 0.765, y1: 0.43 }, align: 'left', maxLines: 2, together: 1 },
    shot: { pos: [0, 6.2, 14.6], target: [0, 0.92, 2.2], fov: 25.5 },
    sharp: 2,
    exposure: 1.1,
  },
  large: {
    aspect: 1,
    album: { x: -2.15, y: 0, z: 2.0, ry: 0.1, s: 0.8 },
    turntable: { x: 0, y: 0, z: 5, ry: 0, s: 1 },
    lamp: { x: 2.55, y: 0, z: 1.9, ry: 0, s: 0.9 },
    frame: null,
    glow: { x: -4.6, y: 1, sx: 2.6, sy: 3.4 },
    lyrics: { box: { x0: 0.07, y0: 0.045, x1: 0.93, y1: 0.285 }, align: 'center', maxLines: 3, together: 2 },
    shot: { pos: [0, 7.8, 15.7], target: [0, 1.22, 1.8], fov: 30.5 },
    sharp: 1.5,
    exposure: 1,
  },
};

/** Points the camera; keeps the framing when the shape is a little off. */
export function applyShot(cam: PerspectiveCamera, shape: Shape, aspect: number) {
  const { shot, aspect: design } = LAYOUTS[shape];
  cam.position.set(...shot.pos);
  cam.up.set(0, 1, 0);
  cam.lookAt(new Vector3(...shot.target));
  cam.aspect = aspect;
  const half = Math.tan((shot.fov * Math.PI) / 360) * Math.max(1, design / aspect);
  cam.fov = (Math.atan(half) * 360) / Math.PI;
  cam.updateProjectionMatrix();
  cam.updateMatrixWorld(true);
}

/** The camera of a shape, for measurements. */
export function shotCamera(shape: Shape) {
  const cam = new PerspectiveCamera(30, 1, 0.5, 80);
  applyShot(cam, shape, LAYOUTS[shape].aspect);
  return cam;
}
