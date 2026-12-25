import assert from "node:assert/strict";
import test from "node:test";
import { distanceTo, HOUSES, isTaken, MONUMENT, PLACES, RESORT, ROAD_SIGNS, ROADS } from "./neighbourhood.ts";
import { YARD } from "./houseShape.ts";
import { buildLandscape, KIND_COUNT, LANDSCAPE_FLOATS, palette, seasonOf, SEASONS } from "./landscape.ts";

test("each month opens with its own season", () => {
  assert.deepEqual([11, 0, 1].map(seasonOf), ["winter", "winter", "winter"]);
  assert.deepEqual([2, 5, 8, 10].map(seasonOf), ["spring", "summer", "autumn", "autumn"]);
});

test("every season paints every surface and the sky", () => {
  for (const season of SEASONS) {
    const colors = palette(season);
    assert.equal(colors.length, (KIND_COUNT + 2) * 3);
    assert.ok(colors.every(value => value >= 0 && value <= 1));
  }
});

test("the valley is whole triangles of known surfaces, and none of it stands inside the yard", () => {
  const data = buildLandscape();
  assert.equal(data.length % (LANDSCAPE_FLOATS * 3), 0);
  for (let i = 0; i < data.length; i += LANDSCAPE_FLOATS) {
    assert.ok(data.subarray(i, i + LANDSCAPE_FLOATS).every(Number.isFinite));
    assert.ok(data[i + 6] >= 0 && data[i + 6] < KIND_COUNT);
    if (Math.hypot(data[i], data[i + 2]) < 9) assert.ok(data[i + 1] < 0);
  }
});

test("the road runs along the yard's wall without entering the yard, and no building stands on a road", () => {
  const road = ROADS[0];
  const middle = [YARD.wall, (YARD.gate[0] + YARD.gate[1]) / 2] as const;
  assert.ok(distanceTo(road.line, middle) < 8);
  for (const { line, width } of ROADS) {
    for (let z = YARD.back; z <= YARD.front; z++) for (const x of [YARD.wall, YARD.right]) assert.ok(distanceTo(line, [x, z]) > width / 2);
    for (const spot of [...HOUSES.map(house => house.at), ...RESORT, MONUMENT]) assert.ok(distanceTo(line, spot) > width / 2, `${spot}`);
  }
  assert.ok(ROAD_SIGNS.every(spot => ROADS.some(({ line, width }) => distanceTo(line, spot) < width / 2)));
  assert.ok(isTaken(ROAD_SIGNS[0], 0));
});

test("the park, the resort and the waterfall lie where the map shows them: beyond the road, north-west of the house", () => {
  // The balconies look at 245 degrees of the compass, and the model's angles run the other way.
  const compass = ([x, z]: readonly [number, number]) => (245 - Math.atan2(x, z) * 180 / Math.PI + 360) % 360;
  for (const id of ["park", "resort", "waterfall"] as const) {
    const direction = compass(PLACES[id].at);
    assert.ok(direction > 260 && direction < 310, `${id} ${direction}`);
  }
});
