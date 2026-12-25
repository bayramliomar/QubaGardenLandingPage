/** Everything the painter needs, as ready lists of numbers. It takes a moment to put together, so `houseWorker.ts` does it away from the page. */
import "./houseShape.ts";
import { cross, faces, unit, type Face, type Point } from "./houseSolids.ts";
import { above, buildLandscape, heightGrid, LANDSCAPE_FLOATS } from "./landscape.ts";
import { PLACES, ROAD_SIGNS, type PlaceId } from "./neighbourhood.ts";
import { kindIndex } from "./seasons.ts";

/** Seven numbers a corner of the house: place, colour in its light and how solid it is. */
export const HOUSE_FLOATS = 7;
/** Five numbers a corner of the valley: place, kind and brightness in its light. */
export const LAND_FLOATS = 5;

const SUN = unit([-0.35, 0.8, 0.5]);
/** The light never moves, so it is worked out here once and not for every picture. */
const lightOn = (x: number, y: number, z: number) => 0.8 + 0.2 * (x * SUN[0] + y * SUN[1] + z * SUN[2]);

function vertices({ points, color, alpha }: Face): number[] {
  const [a, b, c] = points;
  const light = lightOn(...unit(cross([b[0] - a[0], b[1] - a[1], b[2] - a[2]], [c[0] - a[0], c[1] - a[1], c[2] - a[2]]))) * alpha;
  return points.slice(2).flatMap((point, i) => [a, points[i + 1], point].flatMap(p => [...p, color[0] * light, color[1] * light, color[2] * light, alpha]));
}

const SECTORS = 24;
/** The rings the valley is cut into, in metres from the house. */
const BANDS = [0, 24, 42, 66, 100, Infinity];
/** The open ground reaches farther towards the viewer than anything that stands on it. */
const FLAT = new Set((["meadow", "road", "dirt", "stream", "woods", "rock", "heights"] as const).map(kindIndex));

/** A piece of the valley: its triangles, the box around them, and for what stands far out the direction in which it is worth showing. */
export interface Chunk { first: number; count: number; low: Point; high: Point; angle: number | null }

/** Puts the triangles of one piece of the valley side by side, the nearest to the house first, so that what is out of the picture need not be drawn. */
function cut(data: Float32Array) {
  const size = LANDSCAPE_FLOATS * 3, groups = new Map<number, number[]>();
  for (let i = 0; i < data.length; i += size) {
    const middle = (axis: number) => (data[i + axis] + data[i + LANDSCAPE_FLOATS + axis] + data[i + 2 * LANDSCAPE_FLOATS + axis]) / 3;
    const x = middle(0), z = middle(2), away = Math.hypot(x, z), band = BANDS.findIndex(edge => edge > away) - 1;
    const sector = Math.floor((Math.atan2(x, z) / (2 * Math.PI) + 1) % 1 * SECTORS) % SECTORS, stands = away >= (FLAT.has(data[i + 6]) ? 100 : 42);
    const key = (band * 2 + Number(stands)) * SECTORS + sector, group = groups.get(key);
    if (group) group.push(i); else groups.set(key, [i]);
  }
  const sorted = new Float32Array(data.length / LANDSCAPE_FLOATS * LAND_FLOATS);
  let offset = 0;
  const chunks = [...groups.keys()].sort((a, b) => a - b).map((key): Chunk => {
    const first = offset / LAND_FLOATS, low = [Infinity, Infinity, Infinity], high = [-Infinity, -Infinity, -Infinity], group = groups.get(key) ?? [];
    for (const start of group) for (let i = start; i < start + size; i += LANDSCAPE_FLOATS) {
      for (let axis = 0; axis < 3; axis++) {
        const value = data[i + axis];
        sorted[offset++] = value;
        low[axis] = Math.min(low[axis], value);
        high[axis] = Math.max(high[axis], value);
      }
      sorted[offset++] = data[i + 6];
      sorted[offset++] = Math.min(1.12, lightOn(data[i + 3], data[i + 4], data[i + 5]) * data[i + 7]);
    }
    const stands = Math.floor(key / SECTORS) % 2 === 1;
    return {
      first, count: group.length * 3, low: [low[0], low[1], low[2]], high: [high[0], high[1], high[2]],
      angle: stands ? (key % SECTORS + 0.5) / SECTORS * 2 * Math.PI : null,
    };
  });
  return { sorted, chunks };
}

export interface Scene {
  solid: Float32Array;
  clear: { data: Float32Array; middle: Point }[];
  land: Float32Array;
  chunks: Chunk[];
  places: Record<PlaceId, Point>;
  road: Point[];
  /** The ground's heights on `GRID`. */
  heights: Float32Array;
}

export function buildScene(): Scene {
  const { sorted, chunks } = cut(buildLandscape());
  return {
    solid: new Float32Array(faces.filter(face => face.alpha === 1).flatMap(vertices)),
    clear: faces.filter(face => face.alpha < 1).map(face => {
      const middle = (axis: 0 | 1 | 2) => face.points.reduce((sum, point) => sum + point[axis], 0) / face.points.length;
      return { data: new Float32Array(vertices(face)), middle: [middle(0), middle(1), middle(2)] };
    }),
    land: sorted,
    chunks,
    places: Object.fromEntries(Object.entries(PLACES).map(([id, { at, height }]) => [id, above(at, height)])) as Record<PlaceId, Point>,
    road: ROAD_SIGNS.map(at => above(at, 0.5)),
    heights: heightGrid(),
  };
}
