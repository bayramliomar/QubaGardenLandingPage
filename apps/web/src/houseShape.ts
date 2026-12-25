/** The house itself, measured by eye from the photos: walls, roof, stairs, doors and rooms. */
import { beam, box, cross, face, hex, outline, sub, type Color, type Point } from "./houseSolids.ts";
import { firstFloorThings, secondFloorThings, atticThings, terraceTable } from "./houseInside.ts";

/** The label of a floor has the same colour as the floor. */
export const FLOOR_COLOR = { floor1: "#7c56c4", floor2: "#c98a12" } as const;

const FIRST = { line: hex(0x7c56c4), wall: hex(0x9a78dc), pillar: hex(0xe6dcfb), door: hex(0x5b35a6) };
const SECOND = { line: hex(0xd9991c), wall: hex(0xf0b63a), pillar: hex(0xffefc9), door: hex(0xb06f00) };
type Tone = typeof FIRST;
const GLASS = hex(0xbfe0ee), STONE = hex(0xe9e7e1);
/** The yard changes with the season. */
export const LAWN = hex(0xbccfa9);
const PLASTER = hex(0xf6f4ef), IRON = hex(0x3a3431);
const PARQUET = hex(0xc98d52), TILE = hex(0xf1ece4), MARBLE = hex(0x9fb0b4), PINE = hex(0xe0b981), LEAF = hex(0xfaf7f1);

/** Floor levels: the ground is 0. */
export const LEVEL = { floor1: 0.4, floor2: 3.5, attic: 6.6 } as const;
const LEFT = -4.6, RIGHT = 4.6, BACK = -3.5, FRONT = 3.5;
const BALCONY = { left: -2.5, right: 3.9, front: 5.7 };
/** Seen from above: where the balcony's gate hangs and where its open end is, as x and z. */
const GATE = { hinge: [-2.4, 4.85], end: [-3.45, 4.45] } as const;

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

/** What both floors share: walls, the balcony and its glass door. */
function storey(bottom: number, top: number, tone: Tone) {
  const corners: [number, number][] = [[LEFT, BACK], [RIGHT, BACK], [RIGHT, FRONT], [LEFT, FRONT]];
  corners.forEach(([x, z], i) => {
    const [nx, nz] = corners[(i + 1) % 4];
    face([[x, bottom, z], [nx, bottom, nz], [nx, top, nz], [x, top, z]], tone.wall, 0.15);
    beam([x, bottom, z], [x, top, z], tone.line, 0.16);
  });
  for (const y of [bottom, top - 0.12]) outline(corners.map(([x, z]) => [x, y, z]), tone.line, 0.1);

  const { left, right, front } = BALCONY;
  box(left, bottom - 0.2, FRONT, right, bottom, front, tone.line);
  for (const x of [left + 0.2, right - 0.2]) box(x - 0.2, bottom, front - 0.4, x + 0.2, top - 0.2, front, tone.pillar);
  railing([left + 0.4, bottom, front - 0.1], [right - 0.4, bottom, front - 0.1], tone);
  railing([right - 0.1, bottom, FRONT], [right - 0.1, bottom, front - 0.4], tone);
  terraceTable(1.7, bottom, 4.55);

  opening("z", FRONT, 0.7, 4.2, bottom + 0.05, 2.45, tone);
  beam([0.9, bottom, FRONT], [0.9, bottom + 2.5, FRONT], tone.line, 0.08);
  beam([-0.55, bottom, FRONT], [-0.55, bottom + 2.5, FRONT], tone.line, 0.08);
}

/** The floor of a room: wood where people live, tiles in the hall and the kitchen, marble in the bathroom. */
function flooring(x0: number, z0: number, x1: number, z1: number, level: number, color: Color) {
  box(x0, level - 0.1, z0, x1, level, z1, color, 0.85);
}

/** A white door between two rooms. */
function innerDoor(wall: "x" | "z", at: number, middle: number, bottom: number) {
  const a = middle - 0.42, b = middle + 0.42;
  if (wall === "z") box(a, bottom, at - 0.04, b, bottom + 2.05, at + 0.04, LEAF);
  else box(at - 0.04, bottom, a, at + 0.04, bottom + 2.05, b, LEAF);
}

function partition(x0: number, z0: number, x1: number, z1: number, bottom: number, top: number, tone: Tone) {
  face([[x0, bottom, z0], [x1, bottom, z1], [x1, top, z1], [x0, top, z0]], tone.wall, 0.28);
  beam([x0, bottom + 0.02, z0], [x1, bottom + 0.02, z1], tone.line, 0.06);
}

/** The yard's wall along the road, as z: the gate for people stands before the balcony, the wide one for cars after it. */
export const YARD = { wall: -7.6, right: 9, back: -11, front: 11.6, gate: [6.9, 8.1], carGate: [8.7, 11.4] } as const;

/** A white wall with iron bars on it, and two dark gates to the road. */
function yardWall() {
  const { wall, back, front, gate, carGate } = YARD;
  const pillar = (z: number) => {
    box(wall - 0.2, -0.1, z - 0.2, wall + 0.2, 1.65, z + 0.2, PLASTER);
    box(wall - 0.25, 1.65, z - 0.25, wall + 0.25, 1.72, z + 0.25, IRON);
  };
  const bars = (from: number, to: number, bottom: number, top: number) => {
    for (const y of [bottom + 0.08, top - 0.12]) beam([wall, y, from], [wall, y, to], IRON, 0.05);
    const count = Math.round((to - from) / 0.28);
    for (let i = 1; i < count; i++) {
      const z = from + (to - from) * i / count;
      beam([wall, bottom, z], [wall, top, z], IRON, 0.035);
    }
  };
  const spans = 7, step = (gate[0] - 0.2 - back) / spans;
  for (let i = 0; i < spans; i++) {
    const from = back + step * i;
    pillar(from);
    box(wall - 0.1, -0.1, from + 0.2, wall + 0.1, 0.75, from + step - 0.2, PLASTER);
    bars(from + 0.2, from + step - 0.2, 0.75, 1.45);
  }
  for (const z of [gate[0] - 0.2, (gate[1] + carGate[0]) / 2, carGate[1] + 0.2]) pillar(z);
  for (const [from, to] of [gate, carGate]) {
    box(wall - 0.04, 0.05, from, wall + 0.04, 0.75, to, IRON);
    bars(from, to, 0.75, 1.6);
  }
  // The low wall at the front of the yard.
  box(wall + 0.2, -0.1, front - 0.15, YARD.right, 0.45, front, STONE);
}

function ground() {
  box(YARD.wall, -0.1, YARD.back, YARD.right, -0.02, YARD.front, LAWN);
  yardWall();
  // Stone path along the left side, to the first floor's door and round to the outside stairs.
  box(-6.7, -0.02, -6.7, -5.9, 0.03, YARD.gate[1], STONE);
  box(YARD.wall, -0.02, YARD.gate[0], -6.7, 0.03, YARD.gate[1], STONE);
  box(-5.9, -0.02, -1.7, -4.7, 0.03, -0.3, STONE);
  box(-5.9, -0.02, -6.7, 0.4, 0.03, -5.8, STONE);
  box(-0.8, -0.02, -5.8, 0.4, 0.03, -4.7, STONE);
  box(-5.9, -0.02, 3.6, -2.5, 0.03, 5.7, STONE);
}

function firstFloor() {
  const bottom = LEVEL.floor1, top = LEVEL.floor2 - 0.12;
  box(LEFT, 0, BACK, RIGHT, bottom - 0.12, FRONT, FIRST.line, 0.55);
  storey(bottom, top, FIRST);
  // The way in: an iron gate in the balcony's railing, left open.
  railing([BALCONY.left + 0.1, bottom, 4.9], [BALCONY.left + 0.1, bottom, 5.3], FIRST);
  railing([GATE.hinge[0], bottom, GATE.hinge[1]], [GATE.end[0], bottom, GATE.end[1]], FIRST);
  // The spare door on the left side, two steps above the path.
  door("x", LEFT, -1, bottom, FIRST);
  box(LEFT - 0.9, 0, -1.7, LEFT - 0.07, 0.2, -0.3, STONE);
  box(LEFT - 0.5, 0.2, -1.6, LEFT - 0.07, bottom, -0.4, STONE);
  opening("x", LEFT, -2.6, 0.6, bottom + 0.9, 1.6, FIRST);
  opening("x", LEFT, 1.6, 1.1, bottom + 1, 1.5, FIRST);
  opening("x", RIGHT, 1.5, 1.2, bottom + 0.8, 1.7, FIRST);
  opening("x", RIGHT, -1.7, 1.1, bottom + 0.8, 1.7, FIRST);
  opening("z", BACK, -1.4, 0.7, bottom + 1.5, 0.7, FIRST);

  flooring(-3.4, 0, RIGHT, FRONT, bottom, PARQUET);
  flooring(LEFT, 0, -3.4, FRONT, bottom, TILE);
  flooring(-0.3, BACK, RIGHT, 0, bottom, PARQUET);
  flooring(LEFT, BACK, -3, 0, bottom, TILE);
  flooring(-3, -1.7, -0.3, 0, bottom, TILE);
  flooring(-3, BACK, -0.3, -1.7, bottom, MARBLE);
  partition(LEFT, 0, RIGHT, 0, bottom, top, FIRST);
  partition(-0.3, BACK, -0.3, 0, bottom, top, FIRST);
  partition(-3, -1.7, -0.3, -1.7, bottom, top, FIRST);
  partition(-3, BACK, -3, -1.7, bottom, top, FIRST);
  innerDoor("z", 0, -3.1, bottom);
  innerDoor("z", -1.7, -1, bottom);
  innerDoor("x", -0.3, -0.85, bottom);
  firstFloorThings(bottom);
}

const RIDGE = 9.6, EAVE = 6.3, EAVE_Z = 3.85;
const GABLE = { middle: 0.7, half: 3.7, ridge: 9, front: 6 };

function secondFloor() {
  const bottom = LEVEL.floor2, top = LEVEL.attic;
  storey(bottom, top, SECOND);
  // Closed all round up here; only the first floor's balcony has a gate on this side.
  railing([BALCONY.left + 0.1, bottom, FRONT], [BALCONY.left + 0.1, bottom, BALCONY.front - 0.4], SECOND);
  opening("x", LEFT, -1.9, 0.6, bottom + 0.8, 1.7, SECOND);
  opening("x", LEFT, 1.75, 0.9, bottom + 1, 1.5, SECOND);
  opening("x", RIGHT, 1.5, 1.2, bottom + 0.8, 1.7, SECOND);
  opening("x", RIGHT, -1.7, 1.1, bottom + 0.8, 1.7, SECOND);
  opening("z", BACK, 2, 1.3, bottom + 0.8, 1.7, SECOND);

  flooring(-3.4, 0, RIGHT, FRONT, bottom, PARQUET);
  flooring(LEFT, 0, -3.4, FRONT, bottom, TILE);
  flooring(-0.3, BACK, RIGHT, 0, bottom, PARQUET);
  flooring(-2, BACK, -0.3, 0, bottom, TILE);
  flooring(LEFT, BACK, -2, 0, bottom, MARBLE);
  partition(LEFT, 0, RIGHT, 0, bottom, top, SECOND);
  partition(-0.3, BACK, -0.3, 0, bottom, top, SECOND);
  partition(-2, BACK, -2, 0, bottom, top, SECOND);
  innerDoor("z", 0, -0.8, bottom);
  innerDoor("x", -2, -0.8, bottom);
  innerDoor("x", -0.3, -1.1, bottom);
  secondFloorThings(bottom, LEVEL.attic);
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
  // The floor leaves a hole for the wooden stairs.
  const hole = { left: -3.7, right: -1.2, back: 0.05, front: 0.95 };
  flooring(LEFT, BACK, RIGHT, hole.back, level, PINE);
  flooring(LEFT, hole.front, RIGHT, FRONT, level, PINE);
  flooring(LEFT, hole.back, hole.left, hole.front, level, PINE);
  flooring(hole.right, hole.back, RIGHT, hole.front, level, PINE);
  atticThings(level, hole);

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

}

ground();
firstFloor();
secondFloor();

export interface Label { at: Point; /** The side it is seen from; without one it always shows. */ faces?: Point }

export const DOORS = {
  entrance1: { at: [-2.9, LEVEL.floor1 + 1.5, 4.7], faces: [-0.6, 0, 0.8] },
  spare: { at: [LEFT - 0.3, LEVEL.floor1 + 2.5, -1], faces: [-1, 0, 0] },
  entrance2: { at: [-1.2, LEVEL.floor2 + 0.75, BACK - 1.2], faces: [0, 0, -1] },
} as const satisfies Record<string, Label>;

/** `room` counts the floor's rooms in `i18n.ts`; the kitchen has a shorter name of its own here. */
export const ROOMS = [
  { floor: "floor1", room: 0, at: [2.1, LEVEL.floor1 + 1.7, -1.8], faces: [0.45, 0, -0.9] },
  { floor: "floor1", room: 1, at: [2, LEVEL.floor1 + 1.9, 1.6], faces: [0.45, 0, 0.9] },
  { floor: "floor1", room: 2, at: [-1.8, LEVEL.floor1 + 1.7, -2.7], faces: [0.1, 0, -1] },
  { floor: "floor1", room: "kitchen", at: [-3.9, LEVEL.floor1 + 1.9, 1.8], faces: [-0.8, 0, 0.6] },
  { floor: "floor2", room: 0, at: [2.1, LEVEL.floor2 + 1.7, -1.8], faces: [0.45, 0, -0.9] },
  { floor: "floor2", room: 1, at: [1, LEVEL.attic + 1.3, 0] },
  { floor: "floor2", room: 2, at: [2, LEVEL.floor2 + 1.9, 1.6], faces: [0.45, 0, 0.9] },
  { floor: "floor2", room: 3, at: [-3.4, LEVEL.floor2 + 1.7, -1.8], faces: [-0.8, 0, -0.6] },
  { floor: "floor2", room: "kitchen", at: [-3.9, LEVEL.floor2 + 1.9, 2.1], faces: [-0.8, 0, 0.6] },
] as const satisfies readonly (Label & { floor: "floor1" | "floor2"; room: number | "kitchen" })[];
