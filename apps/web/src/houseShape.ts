/**
 * The house as simple solids, measured by eye from the photos, in metres.
 * x grows to the right of someone facing the front, y goes up, z comes towards them.
 */
export type Point = readonly [number, number, number];
type Color = readonly [number, number, number];
export interface Face { points: Point[]; color: Color; alpha: number }

const hex = (value: number): Color => [(value >> 16) / 255, ((value >> 8) & 255) / 255, (value & 255) / 255];

/** The label of a floor has the same colour as the floor. */
export const FLOOR_COLOR = { floor1: "#7c56c4", floor2: "#c98a12" } as const;

const FIRST = { line: hex(0x7c56c4), wall: hex(0x9a78dc), thing: hex(0xe6dcfb), door: hex(0x5b35a6) };
const SECOND = { line: hex(0xd9991c), wall: hex(0xf0b63a), thing: hex(0xffefc9), door: hex(0xb06f00) };
type Tone = typeof FIRST;
const GLASS = hex(0xbfe0ee), GRASS = hex(0xbccfa9), SOIL = hex(0x9fb48b), STONE = hex(0xe9e7e1);

/** Floor levels: the ground is 0. */
export const LEVEL = { floor1: 0.4, floor2: 3.5, attic: 6.6 } as const;
const LEFT = -4.6, RIGHT = 4.6, BACK = -3.5, FRONT = 3.5;
const BALCONY = { left: -2.5, right: 3.9, front: 5.7 };

export const faces: Face[] = [];

const sub = (a: Point, b: Point): Point => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
export const cross = (a: Point, b: Point): Point => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const unit = (a: Point): Point => {
  const length = Math.hypot(...a) || 1;
  return [a[0] / length, a[1] / length, a[2] / length];
};

function face(points: Point[], color: Color, alpha = 1) {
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

function box(x0: number, y0: number, z0: number, x1: number, y1: number, z1: number, color: Color, alpha = 1) {
  const y = (y0 + y1) / 2, z = (z0 + z1) / 2;
  prism([x0, y, z], [x1, y, z], [0, (y1 - y0) / 2, 0], [0, 0, (z1 - z0) / 2], color, alpha);
}

function beam(from: Point, to: Point, color: Color, thickness = 0.07) {
  const along = unit(sub(to, from));
  const side = unit(cross(along, Math.abs(along[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0]));
  const up = cross(side, along);
  const half = thickness / 2;
  prism(from, to, [side[0] * half, side[1] * half, side[2] * half], [up[0] * half, up[1] * half, up[2] * half], color, 1);
}

function outline(points: Point[], color: Color, thickness?: number) {
  points.forEach((point, i) => beam(point, points[(i + 1) % points.length], color, thickness));
}

/** An upright rectangle on a wall: along x when the wall faces front or back, along z when it faces a side. */
function onWall(wall: "x" | "z", at: number, middle: number, width: number, bottom: number, height: number): Point[] {
  const point = (along: number, y: number): Point => wall === "z" ? [along, y, at] : [at, y, along];
  const a = middle - width / 2, b = middle + width / 2;
  return [point(a, bottom), point(b, bottom), point(b, bottom + height), point(a, bottom + height)];
}

function opening(wall: "x" | "z", at: number, middle: number, width: number, bottom: number, height: number, tone: Tone) {
  const points = onWall(wall, at, middle, width, bottom, height);
  face(points, GLASS, 0.45);
  outline(points, tone.line, 0.1);
}

function door(wall: "x" | "z", at: number, middle: number, bottom: number, tone: Tone) {
  const a = middle - 0.5, b = middle + 0.5;
  if (wall === "z") box(a, bottom, at - 0.07, b, bottom + 2.1, at + 0.07, tone.door);
  else box(at - 0.07, bottom, a, at + 0.07, bottom + 2.1, b, tone.door);
}

/** Posts, two rails and slanted bars between them. */
function railing(from: Point, to: Point, tone: Tone) {
  const at = (t: number, y: number): Point =>
    [from[0] + (to[0] - from[0]) * t, from[1] + (to[1] - from[1]) * t + y, from[2] + (to[2] - from[2]) * t];
  const parts = Math.max(1, Math.round(Math.hypot(...sub(to, from)) / 0.8));
  beam(at(0, 0.95), at(1, 0.95), tone.line, 0.07);
  beam(at(0, 0.12), at(1, 0.12), tone.line, 0.04);
  for (let i = 0; i <= parts; i++) {
    beam(at(i / parts, 0), at(i / parts, 0.95), tone.line, 0.05);
    if (i < parts) beam(at((i + i % 2) / parts, 0.12), at((i + 1 - i % 2) / parts, 0.95), tone.line, 0.03);
  }
}

function flight(from: Point, to: Point, width: number, tone: Tone) {
  const steps = 8;
  const [z0, z1] = [from[2] - width / 2, from[2] + width / 2];
  const run = (to[0] - from[0]) / steps, rise = (to[1] - from[1]) / steps;
  for (let i = 0; i < steps; i++) {
    const x = from[0] + run * i, y = from[1] + rise * (i + 1);
    box(Math.min(x, x + run), y - 0.07, z0, Math.max(x, x + run), y, z1, tone.line);
  }
  for (const z of [z0, z1]) {
    beam([from[0], from[1], z], [to[0], to[1] - 0.05, z], tone.door, 0.12);
    railing([from[0], from[1] + rise, z], [to[0], to[1], z], tone);
  }
}

function bed(x: number, y: number, z: number, width: number, length: number, tone: Tone) {
  box(x, y, z, x + width, y + 0.42, z + length, tone.thing);
  box(x - 0.03, y, z - 0.05, x + width + 0.03, y + 0.85, z + 0.05, tone.line);
  box(x + 0.12, y + 0.42, z + 0.16, x + width - 0.12, y + 0.54, z + 0.55, hex(0xffffff));
}

function table(x: number, y: number, z: number, tone: Tone) {
  box(x - 0.75, y + 0.68, z - 0.42, x + 0.75, y + 0.76, z + 0.42, tone.line);
  box(x - 0.1, y, z - 0.1, x + 0.1, y + 0.68, z + 0.1, tone.line);
  for (const side of [-1, 1]) {
    for (const along of [-0.42, 0.42]) {
      const middle = z + side * 0.72;
      box(x + along - 0.2, y, middle - 0.2, x + along + 0.2, y + 0.42, middle + 0.2, tone.thing);
      box(x + along - 0.2, y + 0.42, middle + side * 0.15, x + along + 0.2, y + 0.85, middle + side * 0.2, tone.thing);
    }
  }
}

/** What both floors share: walls, the balcony, the kitchen and the living room at the front. */
function storey(bottom: number, top: number, tone: Tone) {
  const corners: [number, number][] = [[LEFT, BACK], [RIGHT, BACK], [RIGHT, FRONT], [LEFT, FRONT]];
  box(LEFT, bottom - 0.12, BACK, RIGHT, bottom, FRONT, tone.wall, 0.3);
  corners.forEach(([x, z], i) => {
    const [nx, nz] = corners[(i + 1) % 4];
    face([[x, bottom, z], [nx, bottom, nz], [nx, top, nz], [x, top, z]], tone.wall, 0.15);
    beam([x, bottom, z], [x, top, z], tone.line, 0.16);
  });
  for (const y of [bottom, top - 0.12]) outline(corners.map(([x, z]) => [x, y, z]), tone.line, 0.1);

  const { left, right, front } = BALCONY;
  box(left, bottom - 0.2, FRONT, right, bottom, front, tone.line);
  for (const x of [left + 0.2, right - 0.2]) box(x - 0.2, bottom, front - 0.4, x + 0.2, top - 0.2, front, tone.thing);
  railing([left + 0.4, bottom, front - 0.1], [right - 0.4, bottom, front - 0.1], tone);
  railing([right - 0.1, bottom, FRONT], [right - 0.1, bottom, front - 0.4], tone);
  table(1.6, bottom, 4.55, tone);

  opening("z", FRONT, 0.7, 4.2, bottom + 0.05, 2.45, tone);
  beam([0.9, bottom, FRONT], [0.9, bottom + 2.5, FRONT], tone.line, 0.08);
  beam([-0.4, bottom, FRONT], [-0.4, bottom + 2.5, FRONT], tone.line, 0.08);

  // Kitchen along the left wall, the sofa and the two single beds on the other side.
  box(LEFT + 0.1, bottom, 0.9, LEFT + 0.7, bottom + 0.9, 2.6, tone.thing);
  box(LEFT + 0.1, bottom, 2.65, LEFT + 0.75, bottom + 1.9, 3.3, tone.line);
  box(-1.6, bottom, 0.15, 0.4, bottom + 0.42, 1.0, tone.thing);
  box(-1.6, bottom + 0.42, 0.15, 0.4, bottom + 0.85, 0.4, tone.thing);
  bed(2.2, bottom, 0.15, 0.9, 1.9, tone);
  bed(3.5, bottom, 0.15, 0.9, 1.9, tone);
}

function partition(x0: number, z0: number, x1: number, z1: number, bottom: number, top: number, tone: Tone) {
  face([[x0, bottom, z0], [x1, bottom, z1], [x1, top, z1], [x0, top, z0]], tone.wall, 0.28);
  beam([x0, bottom + 0.02, z0], [x1, bottom + 0.02, z1], tone.line, 0.06);
}

/** Shower cabin, basin and toilet. */
function bathroom(x: number, y: number, z: number, tone: Tone) {
  box(x, y, z, x + 0.9, y + 2, z + 0.9, GLASS, 0.45);
  box(x + 1.1, y, z, x + 1.6, y + 0.8, z + 0.4, hex(0xffffff));
  box(x + 1.85, y, z, x + 2.2, y + 0.42, z + 0.6, hex(0xffffff));
}

function ground() {
  box(-7, -0.35, -7, 7, -0.02, 7, GRASS);
  box(-7, -0.5, -7, 7, -0.35, 7, SOIL);
  // Stone path along the left side, to the first floor's door and round to the outside stairs.
  box(-6.7, -0.02, -6.7, -5.9, 0.03, 7, STONE);
  box(-5.9, -0.02, -2, -4.7, 0.03, -0.6, STONE);
  box(-5.9, -0.02, -6.7, 0.4, 0.03, -5.8, STONE);
  box(-0.8, -0.02, -5.8, 0.4, 0.03, -4.7, STONE);
  box(-5.9, -0.02, 3.6, -2.5, 0.03, 5.7, STONE);
}

function firstFloor() {
  const bottom = LEVEL.floor1, top = LEVEL.floor2 - 0.12;
  box(LEFT, 0, BACK, RIGHT, bottom - 0.12, FRONT, FIRST.line, 0.55);
  storey(bottom, top, FIRST);
  // Its own door on the left side, two steps above the path.
  door("x", LEFT, -1.3, bottom, FIRST);
  box(LEFT - 0.9, 0, -2, LEFT - 0.07, 0.2, -0.6, STONE);
  box(LEFT - 0.5, 0.2, -1.9, LEFT - 0.07, bottom, -0.7, STONE);
  opening("x", LEFT, -2.6, 0.6, bottom + 0.9, 1.6, FIRST);
  opening("x", LEFT, 1.6, 1.1, bottom + 0.8, 1.7, FIRST);
  opening("x", RIGHT, 1.5, 1.2, bottom + 0.8, 1.7, FIRST);
  opening("x", RIGHT, -1.7, 1.1, bottom + 0.8, 1.7, FIRST);
  opening("z", BACK, -1.9, 0.7, bottom + 1.5, 0.7, FIRST);

  partition(LEFT, 0, RIGHT, 0, bottom, top, FIRST);
  partition(-0.3, BACK, -0.3, 0, bottom, top, FIRST);
  partition(LEFT, -2.1, -0.3, -2.1, bottom, top, FIRST);
  bed(1.4, bottom, BACK + 0.15, 1.8, 2.1, FIRST);
  bathroom(-3.4, bottom, BACK + 0.15, FIRST);
}

const RIDGE = 9.6, EAVE = 6.3, EAVE_Z = 3.85;
const GABLE = { middle: 0.7, half: 3.7, ridge: 9, front: 6 };

function secondFloor() {
  const bottom = LEVEL.floor2, top = LEVEL.attic;
  storey(bottom, top, SECOND);
  opening("x", LEFT, -1.9, 0.6, bottom + 0.8, 1.7, SECOND);
  opening("x", LEFT, 1.6, 1.1, bottom + 0.8, 1.7, SECOND);
  opening("x", RIGHT, 1.5, 1.2, bottom + 0.8, 1.7, SECOND);
  opening("x", RIGHT, -1.7, 1.1, bottom + 0.8, 1.7, SECOND);
  opening("z", BACK, 2, 1.3, bottom + 0.8, 1.7, SECOND);

  partition(LEFT, 0, RIGHT, 0, bottom, top, SECOND);
  partition(-0.3, BACK, -0.3, 0, bottom, top, SECOND);
  partition(-2, BACK, -2, 0, bottom, top, SECOND);
  bed(1.4, bottom, BACK + 0.15, 1.8, 2.1, SECOND);
  bathroom(LEFT + 0.15, bottom, BACK + 0.15, SECOND);
  outsideStairs();
  attic();
}

/** Two flights along the back wall, from the ground to the second floor's own door. */
export const STAIRS = {
  ground: [0.4, 0, -5.3], turn: [3.4, 1.75, -5.3], turnBack: [3.4, 1.75, -4.1], top: [-0.3, LEVEL.floor2, -4.1],
} as const satisfies Record<string, Point>;

function outsideStairs() {
  const level = LEVEL.floor2, turn = STAIRS.turn[1];
  door("z", BACK, -1.2, level, SECOND);
  flight(STAIRS.ground, STAIRS.turn, 1.05, SECOND);
  flight(STAIRS.turnBack, STAIRS.top, 1.05, SECOND);

  box(3.4, turn - 0.12, -5.85, 4.8, turn, BACK - 0.05, SECOND.line);
  for (const z of [-5.75, -3.7]) box(4.6, 0, z - 0.08, 4.76, turn, z + 0.08, SECOND.line);
  box(3.45, 0, -5.83, 3.6, turn, -5.68, SECOND.line);
  railing([4.72, turn, -5.8], [4.72, turn, BACK - 0.1], SECOND);
  railing([3.4, turn, -5.8], [4.72, turn, -5.8], SECOND);

  box(-3.4, level - 0.18, -4.7, -0.3, level, BACK, SECOND.line);
  railing([-0.3, level, -4.62], [-3.32, level, -4.62], SECOND);
  railing([-3.32, level, -4.62], [-3.32, level, BACK], SECOND);

  // The small roof over that door.
  const ridge: Point = [-1.85, 7.4, -5], inner: Point = [-1.85, 7.4, -2.55];
  for (const x of [-3.6, -0.1]) {
    face([[x, EAVE, -5], ridge, inner, [x, EAVE, -EAVE_Z]], SECOND.wall, 0.45);
    beam([x, EAVE, -5], ridge, SECOND.line, 0.12);
    beam([x, EAVE, -5], [x, EAVE, -EAVE_Z], SECOND.line, 0.12);
  }
  beam(ridge, inner, SECOND.line, 0.1);
}

/** Under the roof: the second bedroom of the second floor. */
function attic() {
  const level = LEVEL.attic, { middle, half, ridge, front } = GABLE;
  const [l, r] = [LEFT - 0.3, RIGHT + 0.3];
  const roof = (points: Point[]) => face(points, SECOND.wall, 0.24);
  box(LEFT, level - 0.12, BACK, RIGHT, level, FRONT, SECOND.wall, 0.3);

  const join: Point = [middle, ridge, (RIDGE - ridge) * EAVE_Z / (RIDGE - EAVE)];
  roof([[l, EAVE, -EAVE_Z], [r, EAVE, -EAVE_Z], [r, RIDGE, 0], [l, RIDGE, 0]]);
  roof([[l, EAVE, EAVE_Z], [middle - half, EAVE, EAVE_Z], join, [middle, RIDGE, 0], [l, RIDGE, 0]]);
  roof([[r, EAVE, EAVE_Z], [middle + half, EAVE, EAVE_Z], join, [middle, RIDGE, 0], [r, RIDGE, 0]]);
  beam([l, RIDGE, 0], [r, RIDGE, 0], SECOND.line, 0.14);
  beam([l, EAVE, -EAVE_Z], [r, EAVE, -EAVE_Z], SECOND.line, 0.14);
  beam([l, EAVE, EAVE_Z], [middle - half, EAVE, EAVE_Z], SECOND.line, 0.14);
  beam([r, EAVE, EAVE_Z], [middle + half, EAVE, EAVE_Z], SECOND.line, 0.14);
  for (const [x, wall] of [[l, LEFT], [r, RIGHT]]) {
    for (const z of [-EAVE_Z, EAVE_Z]) beam([x, EAVE, z], [x, RIDGE, 0], SECOND.line, 0.16);
    face([[wall, level, BACK], [wall, level, FRONT], [wall, RIDGE, 0]], SECOND.wall, 0.2);
    opening("x", wall, 0, 0.9, level + 0.5, 1.4, SECOND);
  }

  const peak: Point = [middle, ridge, front];
  for (const x of [middle - half, middle + half]) {
    roof([[x, EAVE, front], peak, join, [x, EAVE, EAVE_Z]]);
    beam([x, EAVE, front], peak, SECOND.line, 0.16);
    beam([x, EAVE, front], [x, EAVE, EAVE_Z], SECOND.line, 0.14);
    beam([x, EAVE, EAVE_Z], join, SECOND.line, 0.08);
  }
  beam(peak, join, SECOND.line, 0.14);
  const wall = BALCONY.front;
  face([[BALCONY.left, level, wall], [BALCONY.right, level, wall], [middle, ridge - 0.1, wall]], SECOND.wall, 0.25);
  beam([BALCONY.left, level - 0.1, wall], [BALCONY.right, level - 0.1, wall], SECOND.line, 0.2);
  opening("z", wall, middle, 0.75, level + 0.6, 0.85, SECOND);

  for (const x of [-3.2, -0.45, 2.3]) bed(x, level, -1, 0.9, 1.9, SECOND);
}

ground();
firstFloor();
secondFloor();

/** Where the doors' labels hang, and the side each door is on: a label shows only from there. */
export const LABELS = {
  door1: { at: [LEFT - 0.3, LEVEL.floor1 + 2.6, -1.3], faces: [-1, 0, 0] },
  door2: { at: [-1.2, LEVEL.floor2 + 2.5, BACK - 0.6], faces: [0, 0, -1] },
} as const satisfies Record<string, { at: Point; faces: Point }>;
