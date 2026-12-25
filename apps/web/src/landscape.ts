/** The valley around the house as the photos show it: meadow, woods, grey cliffs above them, a few roofs. */
import type { Point } from "./houseSolids.ts";
import { kindIndex, type Kind } from "./seasons.ts";
import {
  alongFlow, awayFromSeats, distanceTo, FIELD_WALL, FLOW_TURN, GAZEBO, GRID, GRILL, HILL, HOUSES, isTaken, MONUMENT, OPEN_TABLE, PARK_FENCES, PARK_GATE, PLOT, RESORT, ROADS, SAMOVAR, smoothLine, STREAM, TOWER, WATERFALLS,
  YARD_TREES, YARD_WALL, type Spot,
} from "./neighbourhood.ts";
import { YARD } from "./houseShape.ts";

/**
 * The skyline by direction from the house, in degrees: 0 is what the balconies look at, 180 what stands behind the outside stairs.
 * `rock` and `woods` say how much of the slope is cliff and how much is forest.
 */
const SKYLINE = [
  // The grey cliff over the balconies, which falls to the gorge of Qudyalçay.
  { at: 0, height: 40, rock: 1, woods: 0.9 },
  { at: 16, height: 37, rock: 1, woods: 0.9 },
  { at: 29, height: 19, rock: 0.2, woods: 0.8 },
  // The wide wall in the south with a notch in the middle.
  { at: 44, height: 32, rock: 1, woods: 0.9 },
  { at: 60, height: 35, rock: 1, woods: 0.9 },
  { at: 68, height: 27, rock: 0.8, woods: 1 },
  { at: 77, height: 35, rock: 1, woods: 0.9 },
  { at: 98, height: 33, rock: 0.9, woods: 0.6 },
  // Pastures over the river, then the forest down to Quba.
  { at: 118, height: 30, rock: 0.25, woods: 0.1 },
  // The rock Afurja falls from.
  { at: 129, height: 36, rock: 1, woods: 0.3 },
  { at: 143, height: 37, rock: 1, woods: 0.3 },
  { at: 152, height: 30, rock: 0.3, woods: 0.4 },
  { at: 165, height: 24, rock: 0.05, woods: 0.9 },
  { at: 184, height: 15, rock: 0, woods: 0.9 },
  { at: 214, height: 33, rock: 0.1, woods: 0.95 },
  { at: 245, height: 23, rock: 0.05, woods: 0.75 },
  { at: 272, height: 19, rock: 0.05, woods: 0.9 },
  // The rocky mountain ends abruptly on the right.
  { at: 285, height: 36, rock: 1, woods: 0.95 },
  { at: 302, height: 42, rock: 1, woods: 1 },
  { at: 330, height: 38, rock: 1, woods: 0.95 },
];

const smooth = (from: number, to: number, value: number) => {
  const t = Math.min(1, Math.max(0, (value - from) / (to - from)));
  return t * t * (3 - 2 * t);
};

function skyline(angle: number) {
  const degrees = ((angle * 180 / Math.PI) % 360 + 360) % 360;
  const next = SKYLINE.findIndex(point => point.at > degrees);
  const a = SKYLINE[(next < 0 ? SKYLINE.length : next) - 1], b = next < 0 ? { ...SKYLINE[0], at: 360 } : SKYLINE[next];
  const t = smooth(a.at, b.at, degrees);
  const mix = (name: "height" | "rock" | "woods") => a[name] + (b[name] - a[name]) * t;
  return { height: mix("height"), rock: mix("rock"), woods: mix("woods") };
}

/** Repeats every full turn, so the ring closes without a seam. */
const ripple = (angle: number, turns: number, shift: number) => Math.sin(angle * turns + shift);
const EDGE = 118;
/** The viewer walks around the house at 36 metres; no wild tree stands closer than this. */
const CLEAR = 43;

/** The gazebo, the grill and the open table stand on level grass. */
const SEATS_LEVEL = -0.4;

function ground(angle: number, radius: number) {
  const x = Math.sin(angle) * radius, z = Math.cos(angle) * radius;
  const { height, rock, woods } = skyline(angle);
  const top = height * (0.8 + 0.035 * ripple(angle, 11, 1) + 0.02 * ripple(angle, 31, 4));
  const foot = 74 + 2.2 * ripple(angle, 9, 2) + 0.9 * ripple(angle, 37, 0);
  const meadow = 5 * smooth(20, 52, radius) + 0.7 * smooth(18, 34, radius) * Math.sin(radius * 0.24 + 3 * ripple(angle, 5, 1))
    + HILL.height * Math.exp(-(((x - HILL.at[0]) ** 2 + (z - HILL.at[1]) ** 2) / HILL.reach ** 2))
    // The yard goes down to the stream.
    - 4 * smooth(10, 36, x) * (1 - smooth(40, 58, x)) * (1 - smooth(24, 42, Math.abs(z)));
  const slope = (top * 0.5 - 5) * smooth(42, foot, radius);
  // A cliff climbs within a few metres, a grassy mountain over a long way.
  const wall = top * 0.5 * smooth(foot, foot + 5 + 34 * (1 - rock), radius);
  const level = 1 - smooth(3.6, 11, awayFromSeats([x, z]));
  // Between the house and the village street the yard hardly rises.
  const even = 1 - 0.65 * smooth(-8, 0, x) * (1 - smooth(30, 46, x)) * smooth(12, 20, z) * (1 - smooth(40, 56, z));
  return { y: ((meadow + slope + wall) * even - 0.12) * (1 - level) + SEATS_LEVEL * level, foot, rock, woods, climb: wall / (top * 0.5) };
}

const PARTS = 200, RINGS = [0, 9, 13, 15.5, 18, 20, 22, 24, 26, 28, 30, 32, 34, 36, 38, 40, 42, 44, 46, 48, 50, 54, 58, 62, 68, 72, 75, 77, 79, 81, 84, 89, 97, 107, EDGE];

/** The height of every corner of the drawn ground, ring by ring. */
let heights: Float32Array | undefined;
const heightAt = (side: number, ring: number): number => {
  heights ??= Float32Array.from({ length: PARTS * RINGS.length }, (_, i) => ground(i % PARTS / PARTS * 2 * Math.PI, RINGS[Math.floor(i / PARTS)]).y);
  return heights[ring * PARTS + side % PARTS];
};

/** The height of the drawn ground, which is flat between its corners. */
function surface(x: number, z: number): number {
  const radius = Math.min(EDGE - 0.01, Math.hypot(x, z)), part = ((Math.atan2(x, z) / (2 * Math.PI) + 1) % 1) * PARTS;
  const side = Math.floor(part), ring = RINGS.findIndex(edge => edge > radius);
  const [near, far] = [RINGS[ring - 1], RINGS[ring]], t = part - side, u = (radius - near) / (far - near);
  return (heightAt(side, ring - 1) * (1 - t) + heightAt(side + 1, ring - 1) * t) * (1 - u) + (heightAt(side, ring) * (1 - t) + heightAt(side + 1, ring) * t) * u;
}

/** The ground's height every four metres, row by row, so that the viewer can be kept above it. */
export const heightGrid = (): Float32Array =>
  Float32Array.from({ length: GRID.side ** 2 }, (_, i) => surface((i % GRID.side - GRID.middle) * GRID.step, (Math.floor(i / GRID.side) - GRID.middle) * GRID.step));

/** A point above the drawn ground, for a name on the picture. */
export const above = ([x, z]: Spot, height: number): Point => [x, surface(x, z) + height, z];

/** Always the same valley. */
function dice(seed: number) {
  let state = seed;
  return () => {
    state = (state * 16807) % 2147483647;
    return state / 2147483647;
  };
}

/** Eight numbers a corner: place, normal, kind and brightness. */
export const LANDSCAPE_FLOATS = 8;

export function buildLandscape(): Float32Array {
  let data = new Float32Array(1 << 20), length = 0;
  const random = dice(20261225);
  const triangle = (a: Point, b: Point, c: Point, kind: Kind, shade: number, inside: Point) => {
    const ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
    const x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
    const outward = x * (a[0] - inside[0]) + y * (a[1] - inside[1]) + z * (a[2] - inside[2]) < 0 ? -1 : 1, scale = outward / (Math.hypot(x, y, z) || 1);
    if (length + 3 * LANDSCAPE_FLOATS > data.length) {
      const wider = new Float32Array(data.length * 2);
      wider.set(data);
      data = wider;
    }
    const paint = kindIndex(kind);
    // The outer side runs counterclockwise, so that the graphics card can leave out what faces away.
    for (const point of outward > 0 ? [a, b, c] : [a, c, b]) {
      data[length++] = point[0]; data[length++] = point[1]; data[length++] = point[2];
      data[length++] = x * scale; data[length++] = y * scale; data[length++] = z * scale;
      data[length++] = paint; data[length++] = shade;
    }
  };
  const at = (angle: number, radius: number): Point => {
    const x = Math.sin(angle) * radius, z = Math.cos(angle) * radius;
    return [x, surface(x, z), z];
  };

  for (let i = 0; i < PARTS; i++) {
    const a = i / PARTS * 2 * Math.PI, b = (i + 1) / PARTS * 2 * Math.PI, middle = (a + b) / 2;
    const corner = (side: number, angle: number, ring: number): Point => [Math.sin(angle) * RINGS[ring], heightAt(side, ring), Math.cos(angle) * RINGS[ring]];
    for (let j = 1; j < RINGS.length; j++) {
      const near = RINGS[j - 1], far = RINGS[j];
      const { foot, rock, woods, climb } = ground(middle, (near + far) / 2);
      const steep = heightAt(i, j) - heightAt(i, j - 1) > (far - near) * 0.6;
      const kind: Kind = steep && rock > 0.3 && climb > 0.02 ? "rock"
        : climb > 0.5 ? "heights"
          : near > 50 && far <= foot + 14 && woods > 0.5 + 0.3 * ripple(middle, 11, 3) ? "woods" : climb > 0.1 ? "heights" : "meadow";
      // The cliffs are of one colour, so that the mountain reads as one shape; only its light differs.
      const paint = (): [Kind, number] => [kind, kind === "meadow" ? 1 : kind === "rock" ? 0.94 + 0.08 * random() : 0.97 + 0.04 * random()];
      const [p, q, r, s] = [corner(i, a, j - 1), corner(i + 1, b, j - 1), corner(i + 1, b, j), corner(i, a, j)];
      const under: Point = [p[0], p[1] - 500, p[2]];
      if (near > 0) triangle(p, q, r, ...paint(), under);
      triangle(p, r, s, ...paint(), under);
    }
  }

  const spot = (angle: number, radius: number): Spot => [Math.sin(angle) * radius, Math.cos(angle) * radius];
  /** A crown of leaves: two rings under a top. One on a trunk also narrows downwards; the others stand on the ground, where nobody sees their underside. */
  const crown = ([x, y, z]: Point, width: number, height: number, kind: Kind, sides: number, waist = 0.62, onTrunk = false) => {
    const turn = random() * 6, shade = 0.86 + 0.24 * random();
    const ring = (size: number, level: number) => Array.from({ length: sides }, (_, i): Point => {
      const angle = turn + i / sides * 2 * Math.PI, reach = width * size * (0.88 + 0.24 * random());
      return [x + Math.sin(angle) * reach, y + height * level, z + Math.cos(angle) * reach];
    });
    const low = ring(1, onTrunk ? 0.32 : 0.04), high = ring(waist, 0.76), middle: Point = [x, y + height * 0.45, z];
    for (let i = 0; i < sides; i++) {
      const next = (i + 1) % sides;
      if (onTrunk) triangle([x, y, z], low[i], low[next], kind, shade * 0.84, middle);
      triangle(low[i], low[next], high[next], kind, shade, middle);
      triangle(low[i], high[next], high[i], kind, shade, middle);
      triangle(high[i], high[next], [x, y + height, z], kind, shade * 1.06, middle);
    }
  };
  const trunk = ([x, y, z]: Point, height: number) => {
    const size = 0.16, inside: Point = [x, y + height / 2, z];
    const corners = [[-size, -size], [size, -size], [size, size], [-size, size]];
    corners.forEach(([u, v], i) => {
      const [nu, nv] = corners[(i + 1) % 4];
      triangle([x + u, y - 0.3, z + v], [x + nu, y - 0.3, z + nv], [x, y + height, z], "trunk", 1, inside);
    });
  };

  const tree = (root: Point, height: number, kind: Kind) => {
    trunk(root, height);
    crown([root[0], root[1] + height * 0.4, root[2]], height * 0.55, height * 1.1, kind, 7, 0.62, true);
    crown([root[0] + 0.5, root[1] + height * 0.75, root[2] + 0.3], height * 0.38, height * 0.8, kind, 6, 0.62, true);
  };

  // The forest under the cliffs.
  for (let i = 0; i < 750; i++) {
    const angle = random() * 2 * Math.PI, radius = 48 + 32 * Math.sqrt(random());
    const { foot, woods } = ground(angle, radius);
    const size = 1.3 + random();
    if (radius > foot || random() > woods * 0.95 || isTaken(spot(angle, radius), size)) continue;
    const kind: Kind = random() < 0.1 ? "evergreen" : random() < 0.42 ? "paleLeaf" : "leaf";
    crown(at(angle, radius), size, size * 1.9, kind, 5);
  }
  // Single trees in the meadow, behind the viewer's circle so that none stands in front of the house; some of them blossom in spring and turn red in autumn.
  for (let i = 0; i < 60; i++) {
    const angle = random() * 2 * Math.PI, radius = CLEAR + 12 * random(), root = at(angle, radius);
    if (isTaken(spot(angle, radius), 1.5)) continue;
    if (random() < 0.2) { crown(root, 0.75, 4.8 + random(), "evergreen", 6, 0.5); continue; }
    tree(root, 2.2 + 1.6 * random(), random() < 0.35 ? "blossom" : random() < 0.5 ? "paleLeaf" : "leaf");
  }
  // Boulders: a few everywhere, most of them on the hill.
  for (let i = 0; i < 70; i++) {
    const angle = random() * 2 * Math.PI, reach = HILL.reach * Math.sqrt(random()), size = 0.3 + 0.8 * random() ** 2;
    const [x, z] = i < 25 ? spot(angle, CLEAR + 11 * random()) : [HILL.at[0] + Math.sin(angle) * reach, HILL.at[1] + Math.cos(angle) * reach];
    if (Math.hypot(x, z) > 40 && !isTaken([x, z], size)) crown([x, surface(x, z) - 0.1, z], size, size * 1.2, "boulder", 5, 0.75);
  }

  const quad = (a: Point, b: Point, c: Point, d: Point, kind: Kind, shade: number, inside: Point) => {
    triangle(a, b, c, kind, shade, inside);
    triangle(a, c, d, kind, shade, inside);
  };
  /** A thin strip seen from both sides. */
  const strip = (a: Point, b: Point, c: Point, d: Point, kind: Kind, inside: Point) => {
    quad(a, b, c, d, kind, 1, inside);
    quad(a, b, c, d, kind, 1, [2 * a[0] - inside[0], 2 * a[1] - inside[1], 2 * a[2] - inside[2]]);
  };
  /** An upright block, turned by `turn`; its top may be narrower than its foot. */
  const block = ([x, y, z]: Point, half: Spot, height: number, kind: Kind, turn = 0, top = 1) => {
    const middle: Point = [x, y + height / 2, z], [cos, sin] = [Math.cos(turn), Math.sin(turn)];
    const corner = (u: number, v: number, level: number, size: number): Point =>
      [x + (u * half[0] * cos + v * half[1] * sin) * size, y + level, z + (v * half[1] * cos - u * half[0] * sin) * size];
    const ring = [[-1, -1], [1, -1], [1, 1], [-1, 1]] as const;
    ring.forEach(([u, v], i) => {
      const [nu, nv] = ring[(i + 1) % 4];
      quad(corner(u, v, 0, 1), corner(nu, nv, 0, 1), corner(nu, nv, height, top), corner(u, v, height, top), kind, 1, middle);
    });
    const [a, b, c, d] = ring.map(([u, v]) => corner(u, v, height, top));
    if (top > 0) quad(a, b, c, d, kind, 1, middle);
  };
  const cottage = ([x, z]: Spot, size: number, roof: Kind, wall: Kind, turn: number) => {
    const y = surface(x, z), half: Spot = [2.1 * size, 1.6 * size];
    block([x, y - 1.2, z], half, 1.2 + 2.1 * size, wall, turn);
    // Dark windows on all sides, then the roof with its eaves.
    for (const [shiftX, shiftZ] of [[-0.5, 0], [0.5, 0]]) {
      const [cos, sin] = [Math.cos(turn), Math.sin(turn)], u = shiftX * half[0], v = shiftZ;
      block([x + u * cos + v * sin, y + 0.8 * size, z + v * cos - u * sin], [0.28 * size, half[1] + 0.05], 0.8 * size, "darkWood", turn);
    }
    block([x, y + 2.1 * size, z], [half[0] * 1.18, half[1] * 1.2], 1.25 * size, roof, turn, 0.18);
  };

  /** Lies on the ground along a line. */
  const ribbon = (line: readonly Spot[], width: number, kind: Kind, lift: number) => {
    const points = smoothLine(line);
    const edges = points.map(([x, z], i) => {
      const [ax, az] = points[Math.max(0, i - 1)], [bx, bz] = points[Math.min(points.length - 1, i + 1)];
      const length = Math.hypot(bx - ax, bz - az);
      return Array.from({ length: 5 }, (_, j): Point => {
        const off = (j / 4 - 0.5) * width, px = x + (bz - az) / length * off, pz = z - (bx - ax) / length * off;
        return [px, surface(px, pz) + lift, pz];
      });
    });
    for (let i = 1; i < edges.length; i++) {
      for (let j = 1; j < 5; j++) {
        const under: Point = [edges[i][j][0], -500, edges[i][j][2]];
        quad(edges[i - 1][j - 1], edges[i - 1][j], edges[i][j], edges[i][j - 1], kind, 1, under);
      }
    }
  };
  for (const { kind, width, line } of ROADS) ribbon(line, width, kind, 0.13);

  // The stream between its earth banks, with white water, the pipe it comes from and green tufts along it.
  ribbon(STREAM, 3.3, "dirt", 0.06);
  ribbon(STREAM, 2.3, "stream", 0.13);
  const flow = smoothLine(STREAM, 10);
  for (let i = 1; i < flow.length; i++) {
    const [[ax, az], [bx, bz]] = [flow[i - 1], flow[i]], length = Math.hypot(bx - ax, bz - az), side: Spot = [(bz - az) / length, -(bx - ax) / length];
    const foam = (off: number, wide: number) => {
      const corner = (x: number, z: number, o: number): Point => [x + side[0] * o, surface(x + side[0] * o, z + side[1] * o) + 0.17, z + side[1] * o];
      quad(corner(ax, az, off), corner(ax, az, off + wide), corner(bx, bz, off + wide * 0.4), corner(bx, bz, off), "water", 1, [ax, -500, az]);
    };
    if (random() < 0.6) foam(-0.9 + 1.5 * random(), 0.12 + 0.14 * random());
    if (random() < 0.35) {
      const off = (random() < 0.5 ? -1 : 1) * (1.7 + 0.8 * random()), x = ax + side[0] * off, z = az + side[1] * off, size = 0.25 + 0.3 * random();
      crown([x, surface(x, z) - 0.05, z], size, size * 1.7, random() < 0.25 ? "blossom" : random() < 0.5 ? "paleLeaf" : "leaf", 5);
    }
  }
  const [pipeX, pipeZ] = STREAM[0], pipeY = surface(pipeX, pipeZ);
  block([pipeX, pipeY - 0.5, pipeZ + 0.6], [2, 0.5], 2.1, "stone", 0.1);
  block([pipeX - 0.05, pipeY - 0.2, pipeZ + 0.1], [0.75, 0.1], 1.2, "darkWood", 0.1);

  /** A long table with a bench on both sides. */
  const tableAndBenches = ([x, z]: Spot) => {
    const y = surface(x, z);
    const [cos, sin] = [Math.cos(FLOW_TURN), Math.sin(FLOW_TURN)];
    block([x, y + 0.68, z], [1.25, 0.42], 0.09, "wood", FLOW_TURN);
    for (const u of [-1, 1]) block([x + u * cos, y - 0.5, z - u * sin], [0.1, 0.3], 1.2, "wood", FLOW_TURN);
    for (const v of [-0.85, 0.85]) block([x + v * sin, y - 0.4, z + v * cos], [1.2, 0.17], 0.85, "darkWood", FLOW_TURN);
  };
  tableAndBenches(GAZEBO);
  tableAndBenches(OPEN_TABLE);
  // The gazebo: six posts, a low railing, a tiled roof lined with wood.
  {
    const y = surface(...GAZEBO), [w, d] = [2.3, 1.6];
    const on = (u: number, v: number, up: number): Point => { const [x, z] = alongFlow(u, v); return [x, y + up, z]; };
    const put = (u: number, v: number, up: number, half: Spot, height: number, kind: Kind, top = 1) => block(on(u, v, up), half, height, kind, FLOW_TURN, top);
    for (const u of [-w, 0, w]) for (const v of [-d, d]) put(u, v, -0.8, [0.07, 0.07], 3.4, "darkWood");
    for (const level of [0.45, 0.9]) {
      for (const v of [-d, d]) put(0, v, level, [w, 0.04], 0.09, "darkWood");
      // The other end, downstream, is open: that is the way in.
      put(-w, 0, level, [0.04, d], 0.09, "darkWood");
    }
    for (const v of [-d, d]) for (const u of [-w, 0]) for (const from of [0, w])
      strip(on(u + from, v, 0.45), on(u + from, v, 0.52), on(u + w / 2, v, 0.95), on(u + w / 2, v, 0.88), "darkWood", on(0, 0, 0));
    put(0, 0, 2.52, [w + 0.35, d + 0.35], 0.08, "wood");
    put(0, 0, 2.6, [w + 0.45, d + 0.45], 0.95, "slate", 0.12);
  }
  // The grill on its four thin legs, with skewers over the coals.
  {
    const [x, z] = GRILL, y = surface(x, z), turn = FLOW_TURN, [cos, sin] = [Math.cos(turn), Math.sin(turn)];
    const on = (u: number, v: number, up: number): Point => [x + u * cos + v * sin, y + up, z + v * cos - u * sin];
    for (const u of [-0.7, 0.7]) for (const v of [-0.2, 0.2]) block(on(u, v, -0.4), [0.035, 0.035], 1.2, "redBrick", turn);
    block(on(0, 0, 0.78), [0.8, 0.26], 0.2, "darkWood", turn);
    for (let i = 0; i < 7; i++) {
      block(on(-0.6 + i * 0.2, 0, 1.02), [0.012, 0.45], 0.02, "slate", turn);
      block(on(-0.6 + i * 0.2, 0, 1), [0.04, 0.2], 0.07, "redBrick", turn);
    }
  }
  // The brass samovar on the grass beside it: a foot, a round belly with a tap and handles, a lid and the tall chimney.
  {
    const [x, z] = SAMOVAR, y = surface(x, z);
    const round = (up: number, size: number, height: number, kind: Kind, top: number) => {
      const at = (i: number, level: number, width: number): Point => [x + Math.sin(i * Math.PI / 5) * width, y + level, z + Math.cos(i * Math.PI / 5) * width];
      for (let i = 0; i < 10; i++) {
        quad(at(i, up, size), at(i + 1, up, size), at(i + 1, up + height, size * top), at(i, up + height, size * top), kind, 1, [x, y + up + height / 2, z]);
        triangle(at(i, up + height, size * top), at(i + 1, up + height, size * top), [x, y + up + height, z], kind, 1, [x, y, z]);
      }
    };
    round(-0.1, 0.2, 0.24, "brass", 0.7);
    round(0.14, 0.26, 0.5, "brass", 1.12);
    round(0.64, 0.3, 0.12, "brass", 0.45);
    round(0.76, 0.1, 0.75, "darkWood", 1);
    block([x + 0.34, y + 0.24, z], [0.1, 0.025], 0.05, "brass");
    for (const v of [-0.33, 0.33]) block([x, y + 0.5, z + v], [0.1, 0.05], 0.06, "darkWood");
  }
  // Gravel for the cars inside the car gate, running out into the grass without a straight edge.
  {
    const [columns, rows] = [14, 6], left = YARD.wall + 0.2, back = YARD.gate[1] + 0.35;
    const corner = (i: number, j: number): Point => {
      const x = left + (6.6 - left + 0.7 * Math.sin(j * 2.1) + 0.4 * Math.sin(j * 4.7)) * i / columns;
      const z = back + (YARD.front - back - 0.5 + 0.5 * Math.sin(i * 1.7) + 0.35 * Math.sin(i * 3.9)) * j / rows;
      return [x, surface(x, z) + 0.09, z];
    };
    for (let i = 0; i < columns; i++) for (let j = 0; j < rows; j++)
      quad(corner(i, j), corner(i + 1, j), corner(i + 1, j + 1), corner(i, j + 1), "gravel", 0.97 + 0.05 * random(), [0, -500, 10]);
  }
  /** A stone wall along a line, with or without pillars standing out of it. */
  const stoneWall = (line: readonly Spot[], height: number, pillars: number) => {
    const points = smoothLine(line, 4);
    for (let i = 1; i < points.length; i++) {
      const [[ax, az], [bx, bz]] = [points[i - 1], points[i]], turn = Math.atan2(ax - bx, az - bz) + Math.PI / 2;
      const low = Math.min(surface(ax, az), surface(bx, bz));
      block([(ax + bx) / 2, low - 0.4, (az + bz) / 2], [Math.hypot(bx - ax, bz - az) / 2 + 0.05, 0.14], height + 0.4, "sand", turn);
      if (pillars) block([bx, surface(bx, bz) - 0.2, bz], [0.22, 0.22], pillars + 0.2, "sand", turn);
    }
  };
  stoneWall(YARD_WALL, 1.5, 0);
  stoneWall(FIELD_WALL, 0.7, 1.5);
  // Posts and wire at the back of the yard.
  for (let x = PLOT.left + 3; x < PLOT.right; x += 3) {
    const y = surface(x, PLOT.back), next = surface(x + 3, PLOT.back);
    block([x, y - 0.2, PLOT.back], [0.05, 0.05], 1.4, "darkWood");
    if (x + 3 < PLOT.right) for (const level of [0.45, 0.95]) {
      const wire = (at: number, up: number): Point => [at, up + level, PLOT.back];
      strip(wire(x, y), wire(x + 3, next), wire(x + 3, next + 0.04), wire(x, y + 0.04), "darkWood", [x, y, 0]);
    }
  }
  const behindStream = ([x, z]: Spot) => x > 24 && Math.hypot(x, z) > 40;
  // Wild grass and flowers between the lawn and the stream.
  for (let i = 0; i < 80; i++) {
    const x = -6 + 38 * random(), z = PLOT.back + 1 + (PLOT.front - PLOT.back - 2) * random(), size = 0.1 + 0.15 * random();
    if ((x < 9.2 && z < 16) || distanceTo(YARD_WALL, [x, z]) < 0.8 || isTaken([x, z], 0.4) || behindStream([x, z]) || awayFromSeats([x, z]) < 5) continue;
    crown([x, surface(x, z) - 0.04, z], size, size * 1.9, random() < 0.12 ? "blossom" : random() < 0.5 ? "paleLeaf" : "leaf", 3);
  }
  for (const { at: [x, z], height } of YARD_TREES) tree([x, surface(x, z), z], height, "leaf");

  for (const [i, { at: where, size, roof, wall }] of HOUSES.entries()) cottage(where, size, roof, wall, i * 0.7);
  RESORT.forEach((where, i) => cottage(where, 1.35, "greenRoof", "stone", 0.6 + i * 0.35));

  // The tower on the corner: a stone foot with a wooden room on it.
  const tower: Point = [TOWER[0], surface(...TOWER), TOWER[1]];
  block([tower[0], tower[1] - 1, tower[2]], [1.2, 1.2], 3.6, "stone", 0.5);
  block([tower[0], tower[1] + 2.6, tower[2]], [1.5, 1.5], 2, "darkWood", 0.5);
  block([tower[0], tower[1] + 4.6, tower[2]], [1.8, 1.8], 1.3, "slate", 0.5, 0);

  // Heydər Əliyev park: the stone gate, the white fence with cypresses behind it, the asphalt way and the sandstone wall with two domes.
  for (const [x, z] of PARK_GATE) {
    const y = surface(x, z);
    block([x, y - 0.3, z], [0.55, 0.55], 3, "stone", 0.2);
    crown([x, y + 2.6, z], 0.42, 1.5, "redBrick", 6, 0.6);
  }
  for (const line of [PARK_GATE, ...PARK_FENCES]) {
    const points = smoothLine(line, 5);
    for (let i = 1; i < points.length; i++) {
      const [[ax, az], [bx, bz]] = [points[i - 1], points[i]], [ay, by] = [surface(ax, az), surface(bx, bz)];
      const turn = Math.atan2(ax - bx, az - bz) + Math.PI / 2, half = Math.hypot(bx - ax, bz - az) / 2;
      const middle: Point = [(ax + bx) / 2, (ay + by) / 2, (az + bz) / 2];
      if (line !== PARK_GATE) block([middle[0], middle[1] - 0.5, middle[2]], [half, 0.12], 0.8, "stone", turn);
      for (const level of [0.45, 1.25]) block([middle[0], middle[1] + level, middle[2]], [half, 0.04], 0.08, "white", turn);
      const bars = Math.max(2, Math.round(half * 2 / 0.45));
      for (let j = 0; j < bars; j++) {
        const t = j / bars;
        // Seen from this far, a bar is a flat strip.
        const [x, y, z] = [ax + (bx - ax) * t, ay + (by - ay) * t + 0.3, az + (bz - az) * t], wide = 0.04 / (half * 2), height = 1.05 + 0.35 * Math.sin(Math.PI * t);
        const [u, v] = [(bx - ax) * wide, (bz - az) * wide];
        strip([x - u, y, z - v], [x + u, y, z + v], [x + u, y + height, z + v], [x - u, y + height, z - v], "white", [x * 2, y, z * 2]);
      }
      // Cypresses on the park's side, away from the house.
      if (line !== PARK_GATE && i % 2 === 0) {
        const away = 1 + 1.6 / Math.hypot(ax, az), [cx, cz] = [ax * away, az * away];
        crown([cx, surface(cx, cz), cz], 0.5, 3 + 0.8 * random(), "evergreen", 6, 0.6);
      }
    }
  }
  for (const where of [[-27, 46], [-30, 50], [-25, 51], [-33, 54], [-28, 57], [-14, 50], [-10, 53], [-13, 56], [-5, 52]] as Spot[]) {
    crown([where[0], surface(...where), where[1]], 0.5, 3.2 + 0.8 * random(), "evergreen", 6, 0.6);
  }
  const [mx, mz] = MONUMENT, my = surface(mx, mz), facing = Math.atan2(-mx, -mz);
  const along = (off: number): Spot => [mx + Math.cos(facing) * off, mz - Math.sin(facing) * off];
  block([mx, my - 1, mz], [5.6, 1.6], 1.4, "white", facing);
  block([mx, my + 0.4, mz], [3.1, 0.5], 4.4, "sand", facing);
  block([mx, my + 4.8, mz], [2.3, 0.5], 0.9, "sand", facing, 0.6);
  block([mx - Math.sin(-facing) * 0.12, my + 1.6, mz + Math.cos(facing) * 0.12], [2.2, 0.5], 2.4, "white", facing);
  for (const off of [-4, 4]) {
    const [x, z] = along(off);
    block([x, my + 0.4, z], [0.9, 0.9], 4, "sand", facing);
    crown([x, my + 4, z], 1, 1.9, "redBrick", 8, 0.7);
  }


  // Waterfalls hang down the cliff a little in front of it.
  for (const { degrees, from, to, width } of WATERFALLS) {
    const angle = degrees * Math.PI / 180, { foot } = ground(angle, 70);
    const edge = Array.from({ length: 9 }, (_, i) => {
      const radius = foot - 1 + 6 * (from + (to - from) * i / 8), wide = width * (1.15 - 0.6 * i / 8) / 2, sway = 0.08 * Math.sin(i * 1.7);
      const y = surface(Math.sin(angle) * radius, Math.cos(angle) * radius);
      return [-wide, wide].map((off): Point => [Math.sin(angle) * (radius - 0.9) + Math.cos(angle) * (off + sway), y + 0.2, Math.cos(angle) * (radius - 0.9) - Math.sin(angle) * (off + sway)]);
    });
    for (let i = 1; i < edge.length; i++) quad(edge[i - 1][0], edge[i - 1][1], edge[i][1], edge[i][0], "water", 1.25, [Math.sin(angle) * 200, 0, Math.cos(angle) * 200]);
  }
  return data.slice(0, length);
}
