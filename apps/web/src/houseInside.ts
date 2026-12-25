/** The furniture, in the places and colours the photos show. */
import { beam, box, face, hex, type Color, type Point } from "./houseSolids.ts";

const LEATHER = hex(0xdccbb0), PILLOW = hex(0xc2aa87), WALNUT = hex(0x8f5a34), OAK = hex(0xc99a5b), WHITE = hex(0xffffff);
const CREAM = hex(0xf3ead9), STEEL = hex(0x9da3a6), BLACK = hex(0x2b2b2d), GOLD = hex(0xc7a04a), WICKER = hex(0x4a4b4f);
const BROWN_CURTAIN = hex(0xa98362), GREY_CURTAIN = hex(0x77736a), BLUE = hex(0xaebdd0), CARPET = hex(0xd8cbb8), MIRROR = hex(0xc4d9e0);
const SHOWER = hex(0xa9c9c4);

type Facing = "front" | "back" | "left" | "right";
type LocalBox = (u0: number, y0: number, v0: number, u1: number, y1: number, v1: number, color: Color, alpha?: number) => void;

/** A piece standing with its back at a point: `u` runs along it, `v` away from the wall, y from the floor. */
function standing(x: number, floor: number, z: number, facing: Facing): LocalBox {
  const place = (u: number, v: number): [number, number] =>
    facing === "front" ? [x + u, z + v] : facing === "back" ? [x - u, z - v] : facing === "right" ? [x + v, z - u] : [x - v, z + u];
  return (u0, y0, v0, u1, y1, v1, color, alpha) => {
    const [ax, az] = place(u0, v0), [bx, bz] = place(u1, v1);
    box(Math.min(ax, bx), floor + y0, Math.min(az, bz), Math.max(ax, bx), floor + y1, Math.max(az, bz), color, alpha);
  };
}

function sofa(put: LocalBox, width: number, seats: number) {
  const half = width / 2, inner = half - 0.18, seat = 2 * inner / seats;
  put(-half, 0.1, 0.05, half, 0.42, 0.9, LEATHER);
  put(-half, 0.42, 0, half, 0.8, 0.2, LEATHER);
  for (const side of [-1, 1]) {
    put(side < 0 ? -half : inner, 0.42, 0.2, side < 0 ? -inner : half, 0.62, 0.9, LEATHER);
    put(side < 0 ? -half - 0.02 : half - 0.04, 0, 0.9, side < 0 ? -half + 0.04 : half + 0.02, 0.6, 0.94, WALNUT);
  }
  for (let i = 0; i < seats; i++) put(-inner + seat * i + 0.03, 0.44, 0.2, -inner + seat * (i + 1) - 0.03, 0.92, 0.36, CREAM);
  put(-inner + 0.05, 0.44, 0.38, -inner + 0.45, 0.76, 0.5, PILLOW);
}

function bed(put: LocalBox, width: number, wood: Color, blanket: Color) {
  const half = width / 2;
  put(-half - 0.05, 0, 0, half + 0.05, 1.05, 0.08, wood);
  put(-half, 0.12, 0.08, half, 0.34, 2.08, wood);
  put(-half + 0.04, 0.34, 0.08, half - 0.04, 0.54, 2.04, WHITE);
  put(-half - 0.01, 0.4, 1.15, half + 0.01, 0.57, 2.1, blanket);
  const pillows = width > 1.3 ? 2 : 1, each = (width - 0.1) / pillows;
  for (let i = 0; i < pillows; i++) {
    const from = -half + 0.05 + each * i;
    put(from + 0.05, 0.54, 0.12, from + each - 0.05, 0.72, 0.34, WHITE);
    if (pillows > 1) put(from + 0.1, 0.54, 0.36, from + each - 0.1, 0.78, 0.48, blanket);
  }
}

function chair(put: LocalBox) {
  for (const u of [-0.2, 0.16]) for (const v of [0, 0.36]) put(u, 0, v, u + 0.04, 0.44, v + 0.04, WALNUT);
  put(-0.22, 0.42, 0, 0.22, 0.5, 0.42, LEATHER);
  put(-0.22, 0.62, -0.02, 0.22, 0.88, 0.04, LEATHER);
}

function diningTable(x: number, floor: number, z: number) {
  const put = standing(x, floor, z, "front");
  put(-0.8, 0.7, -0.42, 0.8, 0.78, 0.42, OAK);
  put(-0.74, 0.62, -0.36, 0.74, 0.7, 0.36, WHITE);
  for (const u of [-0.72, 0.64]) for (const v of [-0.36, 0.28]) put(u, 0, v, u + 0.08, 0.62, v + 0.08, WALNUT);
  for (const along of [-0.38, 0.38]) {
    chair(standing(x + along, floor, z - 0.78, "front"));
    chair(standing(x + along, floor, z + 0.78, "back"));
  }
  chair(standing(x - 1.15, floor, z, "right"));
  chair(standing(x + 1.15, floor, z, "left"));
}

/** The black wicker set of a balcony, with the samovar on it. */
export function terraceTable(x: number, floor: number, z: number) {
  const put = standing(x, floor, z, "front");
  put(-0.8, 0.68, -0.42, 0.8, 0.75, 0.42, BLACK);
  for (const u of [-0.72, 0.65]) for (const v of [-0.36, 0.29]) put(u, 0, v, u + 0.07, 0.68, v + 0.07, BLACK);
  put(0.3, 0.75, -0.1, 0.5, 1.15, 0.1, GOLD);
  const seat = (at: LocalBox) => {
    at(-0.22, 0.06, 0, 0.22, 0.44, 0.42, WICKER);
    at(-0.22, 0.44, -0.02, 0.22, 0.88, 0.05, WICKER);
  };
  for (const along of [-0.4, 0.4]) {
    seat(standing(x + along, floor, z - 0.8, "front"));
    seat(standing(x + along, floor, z + 0.72, "back"));
  }
}

/** From the refrigerator in the front corner to `end`, along the left wall. */
function kitchen(floor: number, end: number, cupboards: [number, number][]) {
  const wall = -4.55;
  box(wall, floor, 2.75, wall + 0.65, floor + 1.7, 3.4, STEEL);
  box(wall, floor + 1.7, 2.75, wall + 0.65, floor + 2.5, 3.4, CREAM);
  box(wall, floor + 0.1, end, wall + 0.6, floor + 0.84, 2.72, WHITE);
  box(wall, floor + 0.84, end, wall + 0.63, floor + 0.9, 2.72, WALNUT);
  for (const [from, to] of cupboards) box(wall, floor + 1.5, from, wall + 0.35, floor + 2.5, to, OAK);
  box(wall + 0.15, floor + 0.9, end + 0.1, wall + 0.5, floor + 0.94, end + 0.6, BLACK);
  box(wall + 0.12, floor + 0.9, 2.25, wall + 0.45, floor + 1.15, 2.65, BLACK);
  beam([wall + 0.2, floor + 0.9, 1.7], [wall + 0.2, floor + 1.2, 1.7], STEEL, 0.04);
}

function curtain(from: Point, to: Point, color: Color) {
  const alongX = Math.abs(to[0] - from[0]) > Math.abs(to[2] - from[2]);
  const pad = 0.05;
  box(Math.min(from[0], to[0]) - (alongX ? 0 : pad), from[1], Math.min(from[2], to[2]) - (alongX ? pad : 0),
    Math.max(from[0], to[0]) + (alongX ? 0 : pad), to[1], Math.max(from[2], to[2]) + (alongX ? pad : 0), color);
}

function chandelier(x: number, ceiling: number, z: number) {
  const y = ceiling - 0.6;
  beam([x, ceiling, z], [x, y, z], GOLD, 0.04);
  for (let i = 0; i < 8; i++) {
    const turn = i * Math.PI / 4, end: Point = [x + Math.cos(turn) * 0.38, y + 0.08, z + Math.sin(turn) * 0.38];
    beam([x, y - 0.08, z], end, GOLD, 0.035);
    beam(end, [end[0], y + 0.24, end[2]], CREAM, 0.05);
  }
}

/** The sofa with the armchair beside it, the table by the balcony and the television in the corner: the same on both floors. */
function livingRoom(floor: number) {
  sofa(standing(1.15, floor, 0.08, "front"), 2.4, 3);
  sofa(standing(3.2, floor, 0.08, "front"), 1.05, 1);
  diningTable(2.6, floor, 2.35);
  face([[4.5, floor + 1.35, 2.65], [3.8, floor + 1.35, 3.4], [3.8, floor + 1.95, 3.4], [4.5, floor + 1.95, 2.65]], BLACK);
  curtain([4.48, floor + 0.05, 0.1], [4.48, floor + 2.75, 0.7], BROWN_CURTAIN);
  curtain([2.75, floor + 0.05, 3.4], [3.4, floor + 2.75, 3.4], BROWN_CURTAIN);
  chandelier(1.2, floor + 2.9, 1.8);
}

/** The bed stands with its head at the back wall, the chest of drawers and its mirror opposite. */
function bedroom(floor: number, middle: number, wood: Color, blanket: Color, drapes: Color) {
  const back = -3.42;
  bed(standing(middle, floor, back, "front"), 1.7, wood, blanket);
  for (const side of [-1.2, 1.2]) {
    const put = standing(middle + side, floor, back, "front");
    put(-0.22, 0.1, 0, 0.22, 0.46, 0.4, CREAM);
    put(-0.24, 0.46, 0, 0.24, 0.5, 0.42, wood);
  }
  const chest = standing(3.6, floor, -0.08, "back");
  chest(-0.5, 0.08, 0, 0.5, 0.78, 0.45, CREAM);
  chest(-0.52, 0.78, 0, 0.52, 0.83, 0.47, wood);
  chest(-0.4, 0.83, 0, 0.4, 1.75, 0.05, wood);
  chest(-0.33, 0.9, 0.05, 0.33, 1.68, 0.07, MIRROR);
  curtain([4.48, floor + 0.05, -2.95], [4.48, floor + 2.75, -2.4], drapes);
  curtain([4.48, floor + 0.05, -1], [4.48, floor + 2.75, -0.45], drapes);
}

function shower(x0: number, floor: number, z0: number, x1: number, z1: number) {
  box(x0, floor, z0, x1, floor + 0.08, z1, STEEL);
  box(x0, floor + 0.08, z0, x1, floor + 2, z1, SHOWER, 0.5);
  for (const [x, z] of [[x0, z1], [x1, z0], [x1, z1]]) beam([x, floor, z], [x, floor + 2, z], STEEL, 0.05);
}

function toilet(put: LocalBox) {
  put(-0.2, 0, 0, 0.2, 0.8, 0.18, WHITE);
  put(-0.19, 0, 0.18, 0.19, 0.42, 0.68, WHITE);
}

function basin(put: LocalBox) {
  put(-0.32, 0.25, 0, 0.32, 0.85, 0.45, WHITE);
  put(-0.3, 1.05, 0, 0.3, 1.8, 0.04, MIRROR);
}

export function firstFloorThings(floor: number) {
  livingRoom(floor);
  kitchen(floor, 0.15, [[0.15, 0.95], [2.25, 2.72]]);
  bedroom(floor, 2, WALNUT, PILLOW, BROWN_CURTAIN);
  shower(-2.95, floor, -3.45, -2, -2.55);
  toilet(standing(-2.95, floor, -2.1, "right"));
  basin(standing(-0.75, floor, -3.45, "front"));
}

export function secondFloorThings(floor: number, attic: number) {
  livingRoom(floor);
  kitchen(floor, 1.45, [[2.3, 2.72]]);
  bedroom(floor, 2, OAK, STEEL, GREY_CURTAIN);
  const wardrobe = standing(-0.24, floor, -2.45, "right");
  wardrobe(-0.95, 0, 0, 0.95, 2.3, 0.55, OAK);
  wardrobe(-0.9, 0.15, 0.55, 0.9, 2.25, 0.58, CREAM);
  wardrobe(-0.42, 0.2, 0.58, 0.42, 2.2, 0.6, MIRROR);
  shower(-4.55, floor, -3.45, -3.1, -2.55);
  toilet(standing(-4.55, floor, -1.7, "right"));
  basin(standing(-3.4, floor, -0.05, "back"));
  woodenStairs(floor, attic);
}

/** Up to a landing at the left wall, then back along the inner wall to the room under the roof. */
function woodenStairs(floor: number, attic: number) {
  const landing = floor + 1, turn = -3.6;
  const step = (x: number, y: number, z0: number, z1: number) => box(x, y - 0.06, z0, x + 0.3, y, z1, OAK);
  for (let i = 0; i < 4; i++) step(-2.7 - 0.24 * i, floor + 0.2 * (i + 1), 0.95, 1.4);
  box(-4.5, landing - 0.08, 0.1, turn, landing, 1.4, OAK);
  const steps = 10, rise = (attic - landing) / steps, run = 2.4 / steps;
  for (let i = 0; i < steps; i++) step(turn + run * i, landing + rise * (i + 1), 0.12, 0.85);
  for (const z of [0.12, 0.85]) beam([turn, landing, z], [turn + 2.4, attic - 0.05, z], WHITE, 0.08);
  for (const z of [0.95, 1.4]) beam([-2.4, floor, z], [turn, landing, z], WHITE, 0.08);
  beam([-2.4, floor + 0.95, 1.4], [turn, landing + 0.9, 1.4], OAK, 0.06);
  for (let i = 0; i <= 4; i++) {
    const x = -2.4 - 0.3 * i, y = floor + 0.25 * i;
    beam([x, y, 1.4], [x, y + 0.93, 1.4], WHITE, 0.035);
  }
}

/** Two beds at the right end, one at the left, the carpet between them and the rail around the stairs. */
export function atticThings(floor: number, hole: { left: number; right: number; back: number; front: number }) {
  for (const z of [-1.75, 1.75]) bed(standing(4.5, floor, z, "left"), 0.9, CREAM, STEEL);
  bed(standing(-4.5, floor, -1.75, "right"), 0.9, CREAM, BLUE);
  box(-0.6, floor, -1.15, 3.9, floor + 0.03, 1.15, CARPET);
  const rail = (x0: number, z0: number, x1: number, z1: number) => {
    const at = (t: number, y: number): Point => [x0 + (x1 - x0) * t, floor + y, z0 + (z1 - z0) * t];
    const parts = Math.max(2, Math.round(Math.hypot(x1 - x0, z1 - z0) / 0.25));
    beam(at(0, 0.85), at(1, 0.85), WALNUT, 0.06);
    for (let i = 0; i <= parts; i++) beam(at(i / parts, 0), at(i / parts, 0.85), OAK, 0.035);
  };
  rail(hole.left, hole.front, hole.right, hole.front);
  rail(hole.left, hole.back, hole.right, hole.back);
  rail(hole.left, hole.back, hole.left, hole.front);
}
