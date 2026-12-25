/**
 * The simple solids the house and its furniture are built of, in metres.
 * x grows to the right of someone facing the front, y goes up, z comes towards them.
 */
export type Point = readonly [number, number, number];
export type Color = readonly [number, number, number];
export interface Face { points: Point[]; color: Color; alpha: number }

export const hex = (value: number): Color => [(value >> 16) / 255, ((value >> 8) & 255) / 255, (value & 255) / 255];

export const faces: Face[] = [];

export const sub = (a: Point, b: Point): Point => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
export const cross = (a: Point, b: Point): Point => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const unit = (a: Point): Point => {
  const length = Math.hypot(...a) || 1;
  return [a[0] / length, a[1] / length, a[2] / length];
};

export function face(points: Point[], color: Color, alpha = 1) {
  faces.push({ points, color, alpha });
}

/** Six faces around a centre line; `u` and `v` are the half sizes across it. */
function prism(from: Point, to: Point, u: Point, v: Point, color: Color, alpha: number) {
  const corner = (p: Point, i: number, j: number): Point =>
    [p[0] + u[0] * i + v[0] * j, p[1] + u[1] * i + v[1] * j, p[2] + u[2] * i + v[2] * j];
  const ring = [[-1, -1], [1, -1], [1, 1], [-1, 1]] as const;
  const a = ring.map(([i, j]) => corner(from, i, j));
  const b = ring.map(([i, j]) => corner(to, i, j));
  face([a[3], a[2], a[1], a[0]], color, alpha);
  face(b, color, alpha);
  for (let i = 0; i < 4; i++) {
    const next = (i + 1) % 4;
    face([a[i], a[next], b[next], b[i]], color, alpha);
  }
}

export function box(x0: number, y0: number, z0: number, x1: number, y1: number, z1: number, color: Color, alpha = 1) {
  const y = (y0 + y1) / 2, z = (z0 + z1) / 2;
  prism([x0, y, z], [x1, y, z], [0, (y1 - y0) / 2, 0], [0, 0, (z1 - z0) / 2], color, alpha);
}

export function beam(from: Point, to: Point, color: Color, thickness = 0.07) {
  const along = unit(sub(to, from));
  const side = unit(cross(along, Math.abs(along[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0]));
  const up = cross(side, along);
  const half = thickness / 2;
  prism(from, to, [side[0] * half, side[1] * half, side[2] * half], [up[0] * half, up[1] * half, up[2] * half], color, 1);
}

export function outline(points: Point[], color: Color, thickness?: number) {
  points.forEach((point, i) => beam(point, points[(i + 1) % points.length], color, thickness));
}
