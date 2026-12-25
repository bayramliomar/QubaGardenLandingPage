/**
 * What stands around the house, placed by the satellite map and the drone video.
 * The balconies look south-west: x grows to the south-south-east, z to the west-south-west.
 * Distances beyond 40 metres are shortened, directions are kept.
 */
import type { Kind } from "./seasons.ts";

export type Spot = readonly [x: number, z: number];

/** Xınalıq yolu passes the yard's wall, meets the village street and climbs on; a dirt road leaves it behind the house. */
export const ROADS: readonly { kind: Kind; width: number; line: readonly Spot[] }[] = [
  { kind: "road", width: 8, line: [[-3, -66], [-24, -61], [-38, -50], [-34, -39], [-25, -28], [-17, -13], [-13.2, 0], [-13.5, 12], [-16, 23], [-22, 32], [-32, 37.5], [-41, 44], [-44, 53], [-41, 62]] },
  { kind: "road", width: 5.5, line: [[-20, 30], [-13, 37], [-4, 42], [6, 44], [14, 46], [21, 50], [26, 57]] },
  { kind: "road", width: 5, line: [[-20.4, 37.5], [-21.5, 44], [-21, 50]] },
  { kind: "road", width: 4, line: [[-42, 45], [-46, 40], [-48, 36]] },
  { kind: "dirt", width: 3.6, line: [[-19, -19], [-10, -25], [4, -27], [18, -29], [37, -31], [51, -35], [58, -42]] },
  { kind: "dirt", width: 2.6, line: [[21.4, 47], [28, 46.6], [36, 43], [46, 34], [54, 26]] },
];

/** The stream at the foot of the yard comes out of a pipe under the village street and runs on behind the gazebo. */
export const STREAM: readonly Spot[] = [[22.5, 43.6], [25, 37.5], [28, 30], [30.5, 21], [33.5, 11], [36, 0], [37, -10], [39, -17], [45, -17], [54, -13], [64, -12]];
export const GAZEBO: Spot = [23, 25];
/** The way the water runs past the gazebo. The gazebo lies along it with its open end downstream, and the rest follows in the same line. */
export const FLOW_TURN = 1.297;
/** A place `down` metres downstream of the gazebo's middle and `aside` metres towards the stream. */
export const alongFlow = (down: number, aside: number): Spot =>
  [GAZEBO[0] + down * Math.cos(FLOW_TURN) + aside * Math.sin(FLOW_TURN), GAZEBO[1] - down * Math.sin(FLOW_TURN) + aside * Math.cos(FLOW_TURN)];
/** Between the gazebo and the open table: where the kebab is grilled and the tea is made. */
export const GRILL = alongFlow(5.9, 0);
export const SAMOVAR = alongFlow(7.5, -0.2);
/** The same table and benches without a roof, eight metres on, so that each floor has its own place to sit. */
export const OPEN_TABLE = alongFlow(11.5, 0);
/** How far a spot is from this whole row. */
export const awayFromSeats = (spot: Spot) => distanceTo([GAZEBO, OPEN_TABLE], spot);
/** The yard between the road's wall and the stream, from the wire at the back to the street in front. */
export const PLOT = { left: -7.6, right: 33, back: -14, front: 36 } as const;
/** The wall of sandstone blocks from the car gate along the road, round the corner and down the village street. */
export const YARD_WALL: readonly Spot[] = [[-7.9, 15], [-8.6, 20], [-10.5, 25.5], [-8.5, 32], [-2, 36.5], [7, 38.6], [17, 40]];
/** The low wall with pillars around the field across the road. */
export const FIELD_WALL: readonly Spot[] = [[-26, 24.5], [-20.5, 17], [-19.2, 8], [-19.2, -2], [-22.5, -13], [-30, -26]];
/** Trees of the yard itself, by the stream and behind the house. */
export const YARD_TREES: readonly { at: Spot; height: number }[] = [
  { at: [40, -7], height: 2.8 }, { at: [41, 14], height: 2.3 }, { at: [30, -10], height: 2.4 }, { at: [17, -18], height: 2.6 }, { at: [10, -20], height: 3 },
  { at: [26, 3], height: 2 }, { at: [24, -5], height: 2.5 }, { at: [29, -2], height: 2.2 }, { at: [21, -10.5], height: 2.3 }, { at: [28, 9], height: 1.7 },
];

/** The white arched fence of the park: on both sides of its stone gate. */
export const PARK_GATE: readonly [Spot, Spot] = [[-23.4, 38.4], [-17.4, 39.4]];
export const PARK_FENCES: readonly (readonly Spot[])[] = [
  [PARK_GATE[0], [-31, 42], [-37, 47], [-39.5, 53]],
  [PARK_GATE[1], [-10, 44.5], [-2, 47], [6, 49]],
];
export const MONUMENT: Spot = [-20.5, 53.5];
export const RESORT: readonly Spot[] = [[-52, 36], [-49, 31], [-55, 29], [-55, 41], [-50.5, 25]];

/**
 * `degrees` is the model's own direction (245 minus the compass), `from` and `to` a part of the cliff's height.
 * The first four are the streams of the mountain over the resort, from left to right as the drone video shows them;
 * the fourth is the one the resort's guests walk to, placed by the satellite map (298 degrees of the compass, 455 metres).
 * None of the four has a name on the picture: the map names no small ones. The last is Afurja, whose direction is true (south-east, 109 degrees of the compass) and whose 28 kilometres are not.
 */
export const WATERFALLS: readonly { degrees: number; from: number; to: number; width: number }[] = [
  { degrees: 328, from: 0.1, to: 0.9, width: 2 },
  { degrees: 322, from: 0.1, to: 0.62, width: 1.2 },
  { degrees: 317, from: 0.15, to: 0.5, width: 1 },
  { degrees: 307, from: 0.1, to: 0.66, width: 1.6 },
  { degrees: 136, from: 0.05, to: 0.9, width: 2.6 },
];

export const HOUSES: readonly { at: Spot; size: number; roof: Kind; wall: Kind }[] = [
  // Behind the house, along the dirt road.
  { at: [21, -43], size: 1.5, roof: "slate", wall: "stone" }, { at: [50, -28.5], size: 1.1, roof: "roof", wall: "wall" },
  { at: [60, -26], size: 1, roof: "roof", wall: "sand" }, { at: [44, -40], size: 1, roof: "roof", wall: "wall" },
  { at: [33, -55], size: 1.1, roof: "roof", wall: "wall" }, { at: [24, -58], size: 0.9, roof: "greenRoof", wall: "sand" },
  { at: [8, -47], size: 1, roof: "roof", wall: "sand" }, { at: [-12, -45], size: 1.2, roof: "slate", wall: "sand" },
  // The upper village beyond the road.
  { at: [-52, -27], size: 1, roof: "roof", wall: "wall" }, { at: [-58, -20], size: 1, roof: "slate", wall: "wall" }, { at: [-57, -31], size: 0.9, roof: "roof", wall: "sand" },
  // Across the junction: the red wooden cottage and the one beside the resort's lane.
  { at: [-45, 17], size: 0.9, roof: "greenRoof", wall: "redWood" }, { at: [-50, 11], size: 0.9, roof: "greenRoof", wall: "redWood" },
  // In front of the balconies and on the boulder hill.
  { at: [31.5, 37], size: 1.1, roof: "roof", wall: "redBrick" }, { at: [2, 56], size: 1, roof: "slate", wall: "wall" },
  { at: [33, 50], size: 1, roof: "slate", wall: "wall" }, { at: [27, 53], size: 0.9, roof: "roof", wall: "wall" }, { at: [43, 45], size: 0.9, roof: "roof", wall: "sand" },
  { at: [46, 6], size: 1.2, roof: "greenRoof", wall: "redBrick" }, { at: [55, 0], size: 1, roof: "roof", wall: "wall" },
  { at: [52, 14], size: 1, roof: "slate", wall: "stone" }, { at: [58, 22], size: 1, roof: "roof", wall: "wall" },
];
/** The dark wooden tower on a stone foot, on the corner of the road. */
export const TOWER: Spot = [-36, 21];
/** The grassy hill full of boulders to the left of the balconies' view. */
export const HILL = { at: [43, 50] as Spot, height: 7, reach: 12 };

/** How far a spot is from a chain of straight pieces. */
export function distanceTo(line: readonly Spot[], [x, z]: Spot): number {
  let nearest = Infinity;
  for (let i = 1; i < line.length; i++) {
    const [[ax, az], [bx, bz]] = [line[i - 1], line[i]];
    const [dx, dz] = [bx - ax, bz - az];
    const t = Math.min(1, Math.max(0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)));
    nearest = Math.min(nearest, Math.hypot(ax + dx * t - x, az + dz * t - z));
  }
  return nearest;
}

/** Whether a tree of this size would stand on a road, in a house or in front of the monument. */
export function isTaken(spot: Spot, room: number): boolean {
  const near = ([x, z]: Spot, reach: number) => Math.hypot(x - spot[0], z - spot[1]) < reach + room;
  return ROADS.some(({ line, width }) => distanceTo(line, spot) < width / 2 + room) || distanceTo(STREAM, spot) < 1.6 + room
    || HOUSES.some(({ at, size }) => near(at, 2.6 * size)) || RESORT.some(at => near(at, 3.4))
    || near(MONUMENT, 6) || near(TOWER, 2.5) || PARK_FENCES.some(line => distanceTo(line, spot) < room);
}

/** Rounds the corners of a line and cuts it into short pieces. */
export function smoothLine(line: readonly Spot[], pieces = 6): Spot[] {
  const at = (i: number) => line[Math.min(line.length - 1, Math.max(0, i))];
  const points: Spot[] = [];
  for (let i = 0; i < line.length - 1; i++) {
    const [a, b, c, d] = [at(i - 1), at(i), at(i + 1), at(i + 2)];
    for (let j = 0; j < pieces; j++) {
      const t = j / pieces;
      const along = (n: 0 | 1) => 0.5 * (2 * b[n] + (c[n] - a[n]) * t + (2 * a[n] - 5 * b[n] + 4 * c[n] - d[n]) * t * t + (3 * b[n] - a[n] - 3 * c[n] + d[n]) * t ** 3);
      points.push([along(0), along(1)]);
    }
  }
  return [...points, line[line.length - 1]];
}

/** Names on the picture; the height is above the ground there. */
export const PLACES = {
  yard: { at: [-7.6, 7.5], height: 2.6 },
  gazebo: { at: GAZEBO, height: 4.4 },
  table: { at: OPEN_TABLE, height: 1.9 },
  stream: { at: [33.5, 11], height: 0.7 },
  park: { at: MONUMENT, height: 9 },
  resort: { at: RESORT[0], height: 6 },
  waterfall: { at: [43.1, -44.6], height: 5 },
} as const satisfies Record<string, { at: Spot; height: number }>;
/** The road's name goes to the first of these that is in the picture. */
export const ROAD_SIGNS: readonly Spot[] = [[-13, 3], [-13, -3], [-15, -9], [-18, -15], [-13.5, 10], [-23, -25], [-22, 32], [-32, 37.5]];
export type PlaceId = keyof typeof PLACES;

/** The grid of the ground's heights: `side` numbers in a row, `step` metres apart, the house in the middle. */
export const GRID = { side: 49, middle: 24, step: 4 };
