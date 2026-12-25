import assert from "node:assert/strict";
import test from "node:test";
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
    if (Math.hypot(data[i], data[i + 2]) < 11) assert.ok(data[i + 1] < 0);
  }
});
