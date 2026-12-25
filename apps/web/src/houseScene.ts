/** Everything the painter needs, as ready lists of numbers. It takes a moment to put together, so `houseWorker.ts` does it away from the page. */
import { LAWN } from "./houseShape.ts";
import { cross, faces, unit, type Face, type Point } from "./houseSolids.ts";
import { above, buildLandscape, LANDSCAPE_FLOATS } from "./landscape.ts";
import { PLACES, ROAD_SIGNS, type PlaceId } from "./neighbourhood.ts";
import { kindIndex, type Kind } from "./seasons.ts";

/** Ten numbers a corner of the house: place, normal, colour and how solid it is. */
export const HOUSE_FLOATS = 10;

function vertices({ points, color, alpha }: Face): number[] {
  const [a, b, c] = points;
  const normal = unit(cross([b[0] - a[0], b[1] - a[1], b[2] - a[2]], [c[0] - a[0], c[1] - a[1], c[2] - a[2]]));
  return points.slice(2).flatMap((point, i) => [a, points[i + 1], point].flatMap(p => [...p, ...normal, ...color, alpha]));
}

/** The yard changes with the season, like the valley. */
const isGround = ({ color }: Face) => color === LAWN;

export const SECTORS = 24;

const FLAT: readonly Kind[] = ["meadow", "road", "dirt", "stream"];
const FLAT_KINDS = new Set(FLAT.map(kindIndex));

/** Puts the triangles of one direction side by side, so that what is behind the viewer need not be drawn. */
function bySector(data: Float32Array) {
  const size = LANDSCAPE_FLOATS * 3;
  // The last group is the ground around the house, which is always in sight.
  const groups = Array.from({ length: SECTORS + 1 }, (): number[] => []);
  for (let i = 0; i < data.length; i += size) {
    const middle = (axis: number) => (data[i + axis] + data[i + LANDSCAPE_FLOATS + axis] + data[i + 2 * LANDSCAPE_FLOATS + axis]) / 3;
    const x = middle(0), z = middle(2), turn = (Math.atan2(x, z) / (2 * Math.PI) + 1) % 1;
    groups[Math.hypot(x, z) < 42 && (FLAT_KINDS.has(data[i + 6]) || Math.hypot(x, z) < 27) ? SECTORS : Math.floor(turn * SECTORS) % SECTORS].push(i);
  }
  const sorted = new Float32Array(data.length);
  let offset = 0;
  const ranges = groups.map(group => {
    const first = offset / LANDSCAPE_FLOATS;
    for (const i of group) { sorted.set(data.subarray(i, i + size), offset); offset += size; }
    return { first, count: group.length * 3 };
  });
  return { sorted, ranges };
}

export interface Scene {
  solid: Float32Array;
  clear: { data: Float32Array; middle: Point }[];
  yard: Float32Array;
  land: Float32Array;
  /** The triangles of each direction, and last those around the house. */
  ranges: { first: number; count: number }[];
  places: Record<PlaceId, Point>;
  road: Point[];
}

export function buildScene(): Scene {
  const { sorted, ranges } = bySector(buildLandscape());
  const lawn = kindIndex("lawn");
  return {
    solid: new Float32Array(faces.filter(face => face.alpha === 1 && !isGround(face)).flatMap(vertices)),
    clear: faces.filter(face => face.alpha < 1).map(face => {
      const middle = (axis: 0 | 1 | 2) => face.points.reduce((sum, point) => sum + point[axis], 0) / face.points.length;
      return { data: new Float32Array(vertices(face)), middle: [middle(0), middle(1), middle(2)] };
    }),
    yard: new Float32Array(faces.filter(isGround).flatMap(face => {
      const corners = vertices(face);
      return Array.from({ length: corners.length / HOUSE_FLOATS }, (_, i) => [...corners.slice(i * HOUSE_FLOATS, i * HOUSE_FLOATS + 6), lawn, 1]).flat();
    })),
    land: sorted,
    ranges,
    places: Object.fromEntries(Object.entries(PLACES).map(([id, { at, height }]) => [id, above(at, height)])) as Record<PlaceId, Point>,
    road: ROAD_SIGNS.map(at => above(at, 0.5)),
  };
}
