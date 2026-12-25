/** The valley around the house as the photos show it: meadow, woods, grey cliffs above them, a few roofs. */
import { cross, unit, type Point } from "./houseSolids.ts";

export const SEASONS = ["winter", "spring", "summer", "autumn"] as const;
export type Season = (typeof SEASONS)[number];

/** What a surface is made of; its colour depends on the season. */
const KINDS = [
  "meadow", "woods", "rock", "heights", "leaf", "paleLeaf", "blossom", "evergreen", "trunk", "wall", "roof", "boulder", "lawn", "soil",
] as const;
export type Kind = (typeof KINDS)[number];
export const KIND_COUNT = KINDS.length;
export const kindIndex = (kind: Kind) => KINDS.indexOf(kind);

type Look = Record<Kind | "skyTop" | "skyLow", number>;
const LOOKS: Record<Season, Look> = {
  winter: {
    meadow: 0xeef3f7, woods: 0xc4cfd7, rock: 0x959ca3, heights: 0xf8fbfe, leaf: 0xdde5eb, paleLeaf: 0xc9d3da, blossom: 0xe9eff3, evergreen: 0x7f9a92,
    trunk: 0x6d6058, wall: 0xe6dccb, roof: 0xf4f7fa, boulder: 0xcfd6dc, lawn: 0xf3f7fa, soil: 0xc9d3da, skyTop: 0xaebfce, skyLow: 0xe8eef3,
  },
  spring: {
    meadow: 0x9ccc62, woods: 0x79ad55, rock: 0xb4b5b0, heights: 0xa4c27c, leaf: 0xa3cd62, paleLeaf: 0xc4dc7c, blossom: 0xf5cbd7, evergreen: 0x4b7d50,
    trunk: 0x7a604c, wall: 0xf0e4d0, roof: 0xb8564a, boulder: 0xb9b9b2, lawn: 0xb9da93, soil: 0x9fb48b, skyTop: 0x9fcdf0, skyLow: 0xeaf5f4,
  },
  summer: {
    meadow: 0x7fb04d, woods: 0x4b7f3d, rock: 0xa9aba7, heights: 0x82a55e, leaf: 0x4f8f3d, paleLeaf: 0x6ca547, blossom: 0x5f9c42, evergreen: 0x2f5f3c,
    trunk: 0x6f5643, wall: 0xeadfca, roof: 0xb04a3f, boulder: 0xb0b0a9, lawn: 0xbccfa9, soil: 0x9fb48b, skyTop: 0x7fbcec, skyLow: 0xe2f1f9,
  },
  autumn: {
    meadow: 0xbcae62, woods: 0xb27a37, rock: 0xada69d, heights: 0xb6a56c, leaf: 0xd98a2f, paleLeaf: 0xe5b645, blossom: 0xc24f2d, evergreen: 0x4a6a42,
    trunk: 0x6b4f3d, wall: 0xeadcc4, roof: 0xa5483c, boulder: 0xb2aba0, lawn: 0xcdc48b, soil: 0xa99a70, skyTop: 0xa9c4d8, skyLow: 0xf7e9d2,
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
  { at: 0, height: 40, rock: 1, woods: 0.9 },
  { at: 24, height: 37, rock: 1, woods: 0.8 },
  { at: 40, height: 19, rock: 0.2, woods: 0.6 },
  { at: 62, height: 32, rock: 0.8, woods: 0.6 },
  { at: 100, height: 28, rock: 0.6, woods: 0.35 },
  { at: 135, height: 37, rock: 0.9, woods: 0.35 },
  { at: 165, height: 31, rock: 0.7, woods: 0.45 },
  { at: 188, height: 18, rock: 0.1, woods: 0.8 },
  { at: 218, height: 30, rock: 0.7, woods: 0.9 },
  { at: 255, height: 34, rock: 0.8, woods: 0.9 },
  { at: 290, height: 27, rock: 0.4, woods: 0.9 },
  { at: 318, height: 17, rock: 0.1, woods: 0.6 },
  { at: 338, height: 37, rock: 1, woods: 0.9 },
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
/** The viewer walks around the house at 36 metres; nothing tall stands closer than this. */
const CLEAR = 43;

function ground(angle: number, radius: number) {
  const { height, rock, woods } = skyline(angle);
  const top = height * (1 + 0.05 * ripple(angle, 23, 1) + 0.035 * ripple(angle, 57, 4));
  const foot = 74 + 3.5 * ripple(angle, 17, 2) + 2 * ripple(angle, 41, 0);
  const meadow = 5 * smooth(20, 52, radius) + 0.9 * smooth(14, 30, radius) * Math.sin(radius * 0.24 + 3 * ripple(angle, 5, 1));
  const slope = (top * 0.5 - 5) * smooth(42, foot, radius);
  // A cliff climbs within a few metres, a grassy mountain over a long way.
  const wall = top * 0.5 * smooth(foot, foot + 5 + 34 * (1 - rock), radius);
  return { y: meadow + slope + wall - 0.6, foot, rock, woods, climb: wall / (top * 0.5) };
}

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

  const parts = 200, rings = [0, 14, 22, 30, 38, 46, 54, 62, 68, 72, 75, 77, 79, 81, 84, 89, 97, 107, EDGE];
  for (let i = 0; i < parts; i++) {
    const a = i / parts * 2 * Math.PI, b = (i + 1) / parts * 2 * Math.PI, middle = (a + b) / 2;
    for (let j = 1; j < rings.length; j++) {
      const [near, far] = [rings[j - 1], rings[j]];
      const { foot, rock, woods, climb } = ground(middle, (near + far) / 2);
      const steep = ground(middle, far).y - ground(middle, near).y > (far - near) * 0.95;
      const kind: Kind = steep && rock > 0.3 && climb > 0.02 && random() < 0.93 ? "rock"
        : climb > 0.5 ? "heights"
          : near > 50 && far <= foot + 14 && woods > 0.5 + 0.3 * ripple(middle, 11, 3) ? "woods" : climb > 0.1 ? "heights" : "meadow";
      const shade = kind === "rock" ? 0.8 + 0.32 * random() : kind === "meadow" ? 1 : 0.95 + 0.08 * random();
      const [p, q, r, s] = [at(a, near), at(b, near), at(b, far), at(a, far)];
      const under: Point = [p[0], p[1] - 500, p[2]];
      if (near > 0) triangle(p, q, r, kind, shade, under);
      triangle(p, r, s, kind, shade, under);
    }
  }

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
    if (radius > foot || random() > woods * 0.95) continue;
    const size = 1.3 + random();
    const kind: Kind = random() < 0.1 ? "evergreen" : random() < 0.42 ? "paleLeaf" : "leaf";
    crown(at(angle, radius), size, size * 1.9, kind, 5);
  }
  // Single trees in the meadow, behind the viewer's circle so that none stands in front of the house; some of them blossom in spring and turn red in autumn.
  for (let i = 0; i < 95; i++) {
    const angle = random() * 2 * Math.PI, radius = CLEAR + 12 * random(), root = at(angle, radius);
    if (random() < 0.2) { crown(root, 0.75, 4.8 + random(), "evergreen", 6, 0.5); continue; }
    const height = 2.2 + 1.6 * random(), kind: Kind = random() < 0.35 ? "blossom" : random() < 0.5 ? "paleLeaf" : "leaf";
    trunk(root, height);
    crown([root[0], root[1] + height * 0.4, root[2]], height * 0.55, height * 1.1, kind, 7);
    crown([root[0] + 0.5, root[1] + height * 0.75, root[2] + 0.3], height * 0.38, height * 0.8, kind, 6);
  }
  // Boulders that rolled down from the cliffs.
  for (let i = 0; i < 90; i++) {
    const angle = random() * 2 * Math.PI, radius = CLEAR + 11 * random(), size = 0.35 + 0.75 * random() ** 2;
    crown(at(angle, radius), size, size * 1.2, "boulder", 5, 0.75);
  }
  // The neighbours' houses up the slope.
  for (const [degrees, radius] of [[8, 50], [14, 53], [-14, 51], [-20, 47], [58, 48], [74, 44], [108, 46], [146, 49], [152, 45], [212, 48], [262, 50], [300, 46]]) {
    const [x, y, z] = at(degrees * Math.PI / 180, radius), middle: Point = [x, y + 1, z];
    const w = 1.7, d = 1.3, h = 1.7, top: Point = [x, y + h + 1.2, z];
    const corners = [[-w, -d], [w, -d], [w, d], [-w, d]];
    corners.forEach(([u, v], i) => {
      const [nu, nv] = corners[(i + 1) % 4];
      const [a, b, c, e]: Point[] = [[x + u, y - 1, z + v], [x + nu, y - 1, z + nv], [x + nu, y + h, z + nv], [x + u, y + h, z + v]];
      triangle(a, b, c, "wall", 1, middle);
      triangle(a, c, e, "wall", 1, middle);
      triangle([x + u * 1.2, y + h, z + v * 1.2], [x + nu * 1.2, y + h, z + nv * 1.2], top, "roof", 1, middle);
    });
  }
  return new Float32Array(data);
}
