/** The valley around the house as the photos show it: meadow, woods, grey cliffs above them, a few roofs. */
import { cross, unit, type Point } from "./houseSolids.ts";
import { HILL, HOUSES, isTaken, MONUMENT, PARK_FENCES, PARK_GATE, RESORT, ROADS, smoothLine, TOWER, WATERFALLS, type Spot } from "./neighbourhood.ts";

export const SEASONS = ["winter", "spring", "summer", "autumn"] as const;
export type Season = (typeof SEASONS)[number];

/** What a surface is made of; its colour depends on the season. */
const KINDS = [
  "meadow", "woods", "rock", "heights", "leaf", "paleLeaf", "blossom", "evergreen", "trunk", "wall", "roof", "boulder", "lawn",
  "road", "dirt", "white", "sand", "stone", "slate", "greenRoof", "redWood", "redBrick", "darkWood", "water",
] as const;
export type Kind = (typeof KINDS)[number];
export const KIND_COUNT = KINDS.length;
export const kindIndex = (kind: Kind) => KINDS.indexOf(kind);

type Look = Record<Kind | "skyTop" | "skyLow", number>;
const LOOKS: Record<Season, Look> = {
  winter: {
    meadow: 0xeef3f7, woods: 0xc4cfd7, rock: 0x959ca3, heights: 0xf8fbfe, leaf: 0xdde5eb, paleLeaf: 0xc9d3da, blossom: 0xe9eff3, evergreen: 0x7f9a92,
    trunk: 0x6d6058, wall: 0xe6dccb, roof: 0xf4f7fa, boulder: 0xcfd6dc, lawn: 0xf3f7fa, skyTop: 0xaebfce, skyLow: 0xe8eef3,
    road: 0x9aa3ab, dirt: 0xd3d2cf, white: 0xffffff, sand: 0xe0c9a2, stone: 0x9b948b, slate: 0xe3e9ee, greenRoof: 0xdfe9ea, redWood: 0x9c4a3f, redBrick: 0xb9785c, darkWood: 0x4a3f38, water: 0xe6f3fa,
  },
  spring: {
    meadow: 0x9ccc62, woods: 0x79ad55, rock: 0xb4b5b0, heights: 0xa4c27c, leaf: 0xa3cd62, paleLeaf: 0xc4dc7c, blossom: 0xf5cbd7, evergreen: 0x4b7d50,
    trunk: 0x7a604c, wall: 0xf0e4d0, roof: 0xb8564a, boulder: 0xb9b9b2, lawn: 0xb9da93, skyTop: 0x9fcdf0, skyLow: 0xeaf5f4,
    road: 0x8d9298, dirt: 0xcbb892, white: 0xfbfaf5, sand: 0xe6cf9f, stone: 0xa39a8d, slate: 0x7d8791, greenRoof: 0x5d938b, redWood: 0xa4473b, redBrick: 0xc47e5d, darkWood: 0x4a3b32, water: 0xf3fbff,
  },
  summer: {
    meadow: 0x7fb04d, woods: 0x4b7f3d, rock: 0xa9aba7, heights: 0x82a55e, leaf: 0x4f8f3d, paleLeaf: 0x6ca547, blossom: 0x5f9c42, evergreen: 0x2f5f3c,
    trunk: 0x6f5643, wall: 0xeadfca, roof: 0xb04a3f, boulder: 0xb0b0a9, lawn: 0xbccfa9, skyTop: 0x7fbcec, skyLow: 0xe2f1f9,
    road: 0x868b90, dirt: 0xcdb98f, white: 0xfbfaf5, sand: 0xe6cd99, stone: 0xa0978a, slate: 0x757f89, greenRoof: 0x4f8780, redWood: 0xa04136, redBrick: 0xc07856, darkWood: 0x45372f, water: 0xeef8fd,
  },
  autumn: {
    meadow: 0xbcae62, woods: 0xb27a37, rock: 0xada69d, heights: 0xb6a56c, leaf: 0xd98a2f, paleLeaf: 0xe5b645, blossom: 0xc24f2d, evergreen: 0x4a6a42,
    trunk: 0x6b4f3d, wall: 0xeadcc4, roof: 0xa5483c, boulder: 0xb2aba0, lawn: 0xcdc48b, skyTop: 0xa9c4d8, skyLow: 0xf7e9d2,
    road: 0x8b8c8d, dirt: 0xc4a97c, white: 0xf9f5ec, sand: 0xe3c892, stone: 0x9f9484, slate: 0x79808a, greenRoof: 0x55847c, redWood: 0x9a4033, redBrick: 0xb87253, darkWood: 0x46372e, water: 0xeaf4f8,
  },
};

/** The colours of all kinds in order, then the top and the foot of the sky: three numbers from 0 to 1 each. */
export const palette = (season: Season): Float32Array =>
  new Float32Array([...KINDS, "skyTop" as const, "skyLow" as const].flatMap(name => {
    const value = LOOKS[season][name];
    return [(value >> 16) / 255, ((value >> 8) & 255) / 255, (value & 255) / 255];
  }));

export const seasonOf = (month: number): Season => SEASONS[Math.floor(((month + 1) % 12) / 3)];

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
  { at: 142, height: 32, rock: 0.35, woods: 0.2 },
  { at: 165, height: 24, rock: 0.05, woods: 0.9 },
  { at: 184, height: 15, rock: 0, woods: 0.9 },
  { at: 214, height: 33, rock: 0.1, woods: 0.95 },
  { at: 245, height: 23, rock: 0.05, woods: 0.75 },
  { at: 272, height: 19, rock: 0.05, woods: 0.9 },
  // The mountain with the waterfalls ends abruptly on the right.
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

function ground(angle: number, radius: number) {
  const { height, rock, woods } = skyline(angle);
  const top = height * (0.8 + 0.035 * ripple(angle, 11, 1) + 0.02 * ripple(angle, 31, 4));
  const foot = 74 + 2.2 * ripple(angle, 9, 2) + 0.9 * ripple(angle, 37, 0);
  const meadow = 5 * smooth(20, 52, radius) + 0.7 * smooth(18, 34, radius) * Math.sin(radius * 0.24 + 3 * ripple(angle, 5, 1))
    + HILL.height * Math.exp(-(((Math.sin(angle) * radius - HILL.at[0]) ** 2 + (Math.cos(angle) * radius - HILL.at[1]) ** 2) / HILL.reach ** 2));
  const slope = (top * 0.5 - 5) * smooth(42, foot, radius);
  // A cliff climbs within a few metres, a grassy mountain over a long way.
  const wall = top * 0.5 * smooth(foot, foot + 5 + 34 * (1 - rock), radius);
  return { y: meadow + slope + wall - 0.12, foot, rock, woods, climb: wall / (top * 0.5) };
}

const PARTS = 200, RINGS = [0, 9, 13, 15.5, 18, 20, 22, 24, 26, 28, 30, 32, 34, 36, 38, 42, 46, 50, 54, 58, 62, 68, 72, 75, 77, 79, 81, 84, 89, 97, 107, EDGE];

/** The height of the drawn ground, which is flat between its corners. */
function surface(x: number, z: number): number {
  const radius = Math.min(EDGE - 0.01, Math.hypot(x, z)), part = ((Math.atan2(x, z) / (2 * Math.PI) + 1) % 1) * PARTS;
  const side = Math.floor(part), ring = RINGS.findIndex(edge => edge > radius);
  const [near, far] = [RINGS[ring - 1], RINGS[ring]], t = part - side, u = (radius - near) / (far - near);
  const at = (step: number, edge: number) => ground((side + step) / PARTS * 2 * Math.PI, edge).y;
  return (at(0, near) * (1 - t) + at(1, near) * t) * (1 - u) + (at(0, far) * (1 - t) + at(1, far) * t) * u;
}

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
  const data: number[] = [];
  const random = dice(20261225);
  const triangle = (a: Point, b: Point, c: Point, kind: Kind, shade: number, inside: Point) => {
    let normal = unit(cross([b[0] - a[0], b[1] - a[1], b[2] - a[2]], [c[0] - a[0], c[1] - a[1], c[2] - a[2]]));
    if (normal[0] * (a[0] - inside[0]) + normal[1] * (a[1] - inside[1]) + normal[2] * (a[2] - inside[2]) < 0) {
      normal = [-normal[0], -normal[1], -normal[2]];
    }
    for (const point of [a, b, c]) data.push(...point, ...normal, kindIndex(kind), shade);
  };
  const at = (angle: number, radius: number): Point => [Math.sin(angle) * radius, ground(angle, radius).y, Math.cos(angle) * radius];

  const parts = PARTS, rings = RINGS;
  for (let i = 0; i < parts; i++) {
    const a = i / parts * 2 * Math.PI, b = (i + 1) / parts * 2 * Math.PI, middle = (a + b) / 2;
    for (let j = 1; j < rings.length; j++) {
      const [near, far] = [rings[j - 1], rings[j]];
      const { foot, rock, woods, climb } = ground(middle, (near + far) / 2);
      const steep = ground(middle, far).y - ground(middle, near).y > (far - near) * 0.95;
      const kind: Kind = steep && rock > 0.3 && climb > 0.02 ? "rock"
        : climb > 0.5 ? "heights"
          : near > 50 && far <= foot + 14 && woods > 0.5 + 0.3 * ripple(middle, 11, 3) ? "woods" : climb > 0.1 ? "heights" : "meadow";
      // Here and there a shrub holds on to the cliff.
      const paint = (): [Kind, number] => kind === "rock" ? random() < 0.13 ? ["woods", 0.95] : ["rock", 0.86 + 0.2 * random()]
        : [kind, kind === "meadow" ? 1 : 0.95 + 0.08 * random()];
      const [p, q, r, s] = [at(a, near), at(b, near), at(b, far), at(a, far)];
      const under: Point = [p[0], p[1] - 500, p[2]];
      if (near > 0) triangle(p, q, r, ...paint(), under);
      triangle(p, r, s, ...paint(), under);
    }
  }

  const spot = (angle: number, radius: number): Spot => [Math.sin(angle) * radius, Math.cos(angle) * radius];
  /** A crown of leaves: two rings between a top and a bottom point. */
  const crown = ([x, y, z]: Point, width: number, height: number, kind: Kind, sides: number, waist = 0.62) => {
    const turn = random() * 6, shade = 0.86 + 0.24 * random();
    const ring = (size: number, level: number) => Array.from({ length: sides }, (_, i): Point => {
      const angle = turn + i / sides * 2 * Math.PI, reach = width * size * (0.88 + 0.24 * random());
      return [x + Math.sin(angle) * reach, y + height * level, z + Math.cos(angle) * reach];
    });
    const low = ring(1, 0.32), high = ring(waist, 0.76), middle: Point = [x, y + height * 0.45, z];
    for (let i = 0; i < sides; i++) {
      const next = (i + 1) % sides;
      triangle([x, y, z], low[i], low[next], kind, shade * 0.84, middle);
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

  // The forest under the cliffs.
  for (let i = 0; i < 1500; i++) {
    const angle = random() * 2 * Math.PI, radius = 48 + 32 * Math.sqrt(random());
    const { foot, woods } = ground(angle, radius);
    const size = 1.3 + random();
    if (radius > foot || random() > woods * 0.95 || isTaken(spot(angle, radius), size)) continue;
    const kind: Kind = random() < 0.1 ? "evergreen" : random() < 0.42 ? "paleLeaf" : "leaf";
    crown(at(angle, radius), size, size * 1.9, kind, 5);
  }
  // Single trees in the meadow, behind the viewer's circle so that none stands in front of the house; some of them blossom in spring and turn red in autumn.
  for (let i = 0; i < 95; i++) {
    const angle = random() * 2 * Math.PI, radius = CLEAR + 12 * random(), root = at(angle, radius);
    if (isTaken(spot(angle, radius), 1.5)) continue;
    if (random() < 0.2) { crown(root, 0.75, 4.8 + random(), "evergreen", 6, 0.5); continue; }
    const height = 2.2 + 1.6 * random(), kind: Kind = random() < 0.35 ? "blossom" : random() < 0.5 ? "paleLeaf" : "leaf";
    trunk(root, height);
    crown([root[0], root[1] + height * 0.4, root[2]], height * 0.55, height * 1.1, kind, 7);
    crown([root[0] + 0.5, root[1] + height * 0.75, root[2] + 0.3], height * 0.38, height * 0.8, kind, 6);
  }
  // Boulders: a few everywhere, most of them on the hill.
  for (let i = 0; i < 170; i++) {
    const angle = random() * 2 * Math.PI, reach = HILL.reach * Math.sqrt(random()), size = 0.3 + 0.8 * random() ** 2;
    const [x, z] = i < 40 ? spot(angle, CLEAR + 11 * random()) : [HILL.at[0] + Math.sin(angle) * reach, HILL.at[1] + Math.cos(angle) * reach];
    if (Math.hypot(x, z) > 40 && !isTaken([x, z], size)) crown([x, surface(x, z) - 0.1, z], size, size * 1.2, "boulder", 5, 0.75);
  }

  const quad = (a: Point, b: Point, c: Point, d: Point, kind: Kind, shade: number, inside: Point) => {
    triangle(a, b, c, kind, shade, inside);
    triangle(a, c, d, kind, shade, inside);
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

  // Roads lie on the ground like a ribbon.
  for (const { kind, width, line } of ROADS) {
    const points = smoothLine(line);
    const edges = points.map(([x, z], i) => {
      const [ax, az] = points[Math.max(0, i - 1)], [bx, bz] = points[Math.min(points.length - 1, i + 1)];
      const length = Math.hypot(bx - ax, bz - az);
      return Array.from({ length: 5 }, (_, j): Point => {
        const off = (j / 4 - 0.5) * width, px = x + (bz - az) / length * off, pz = z - (bx - ax) / length * off;
        return [px, surface(px, pz) + 0.13, pz];
      });
    });
    for (let i = 1; i < edges.length; i++) {
      for (let j = 1; j < 5; j++) {
        const under: Point = [edges[i][j][0], -500, edges[i][j][2]];
        quad(edges[i - 1][j - 1], edges[i - 1][j], edges[i][j], edges[i][j - 1], kind, 1, under);
      }
    }
  }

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
        quad([x - u, y, z - v], [x + u, y, z + v], [x + u, y + height, z + v], [x - u, y + height, z - v], "white", 1, [x * 2, y, z * 2]);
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
    for (let i = 1; i < edge.length; i++) quad(edge[i - 1][0], edge[i - 1][1], edge[i][1], edge[i][0], "water", 1.05, [Math.sin(angle) * 200, 0, Math.cos(angle) * 200]);
  }
  return new Float32Array(data);
}
