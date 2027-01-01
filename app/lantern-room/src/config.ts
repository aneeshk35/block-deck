/** The three shapes of the widget, as on an iPhone's home screen. */
export type Shape = 'small' | 'medium' | 'large';
export const SHAPES: Shape[] = ['small', 'medium', 'large'];

export const CONFIG = {
  recordRpm: 100 / 3,
  /** Frames a second while something moves. Nothing is drawn while nothing does. */
  fps: 30,
} as const;

export const isShape = (v: unknown): v is Shape => SHAPES.includes(v as Shape);
