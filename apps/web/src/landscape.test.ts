import assert from "node:assert/strict";
import test from "node:test";
import { distanceTo, GAZEBO, GRILL, HOUSES, isTaken, MONUMENT, OPEN_TABLE, PLACES, RESORT, ROAD_SIGNS, ROADS, SAMOVAR, STREAM, WATERFALLS } from "./neighbourhood.ts";
import { YARD } from "./houseShape.ts";
import { above, buildLandscape, LANDSCAPE_FLOATS } from "./landscape.ts";
import { clearPitch, farthestZoom, groundUnder, inSight, project, viewOf, type Gaze } from "./housePainter.ts";
import { buildScene, HOUSE_FLOATS, LAND_FLOATS } from "./houseScene.ts";
import { KIND_COUNT, palette, seasonOf, SEASONS } from "./seasons.ts";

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
    if (i % (3 * LANDSCAPE_FLOATS) === 0) {
      // Every triangle runs counterclockwise around its own normal, or it would vanish.
      const at = (corner: number, axis: number) => data[i + corner * LANDSCAPE_FLOATS + axis] - data[i + axis];
      const [ux, uy, uz, vx, vy, vz] = [at(1, 0), at(1, 1), at(1, 2), at(2, 0), at(2, 1), at(2, 2)];
      assert.ok((uy * vz - uz * vy) * data[i + 3] + (uz * vx - ux * vz) * data[i + 4] + (ux * vy - uy * vx) * data[i + 5] > -1e-4);
    }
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

test("the park and the resort lie where the map shows them: beyond the road, north-west of the house", () => {
  // The balconies look at 245 degrees of the compass, and the model's angles run the other way.
  const compass = ([x, z]: readonly [number, number]) => (245 - Math.atan2(x, z) * 180 / Math.PI + 360) % 360;
  for (const id of ["park", "resort"] as const) {
    const direction = compass(PLACES[id].at);
    assert.ok(direction > 260 && direction < 310, `${id} ${direction}`);
  }
});

test("the stream runs behind the gazebo, away from the house, and crosses no road", () => {
  assert.ok(distanceTo(STREAM, GAZEBO) > 3.5 && distanceTo(STREAM, GAZEBO) < 8);
  assert.ok(distanceTo(STREAM, [0, 0]) > 30 && Math.hypot(...GAZEBO) > 25);
  for (const { line, width } of ROADS) assert.ok(STREAM.every(spot => distanceTo(line, spot) > width / 2 + 1));
});

test("the prepared scene holds every triangle once and only finite numbers", () => {
  const { solid, clear, land, chunks, places, road } = buildScene();
  assert.equal(land.length / LAND_FLOATS, buildLandscape().length / LANDSCAPE_FLOATS);
  assert.equal(chunks.reduce((end, { first, count }) => { assert.equal(first, end); return first + count; }, 0), land.length / LAND_FLOATS);
  assert.equal(solid.length % (3 * HOUSE_FLOATS), 0);
  for (const list of [solid, land, ...clear.map(face => face.data), ...Object.values(places), ...road]) assert.ok(list.every(Number.isFinite));
});

test("the viewer stays above the ground, wherever one walks, turns and zooms", () => {
  const { heights } = buildScene();
  for (const [width, height] of [[327, 392], [896, 597]]) for (const x of [-14, 0, 17, 38]) for (const z of [-17, 0, 18, 36])
    for (const zoom of [0.3, 0.8, 2]) for (let yaw = 0; yaw < 6.2; yaw += 0.3) {
      const asked: Gaze = { x, z, yaw, zoom, pitch: 0.14 }, gaze = { ...asked, pitch: Math.max(asked.pitch, clearPitch(asked, width, height, heights)) };
      const [eyeX, eyeY, eyeZ] = viewOf(gaze, width, height, heights).stand;
      const ground = above([eyeX, eyeZ], 0)[1];
      assert.ok(eyeY > ground, `${[width, x, z, zoom, yaw]}: ${eyeY} is under ${ground}`);
    }
});

test("no ground that is in the picture is left out, and much that is not is", () => {
  const { land, chunks, heights } = buildScene();
  const ground = chunks.filter(({ angle }) => angle === null);
  let drawn = 0, all = 0;
  for (const [width, height] of [[327, 392], [896, 597]]) for (const [x, z] of [[0, 0], [12, 9], [18, 21], [38, 36], [-14, -17]]) for (const zoom of [0.42, 0.9, 2])
    for (let yaw = 0; yaw < 6.2; yaw += 0.7) {
      const asked: Gaze = { x, z, yaw, zoom, pitch: 0.3 };
      const view = viewOf({ ...asked, pitch: Math.max(0.3, clearPitch(asked, width, height, heights)) }, width, height, heights);
      for (const chunk of ground) {
        all += chunk.count;
        if (inSight(view, chunk)) { drawn += chunk.count; continue; }
        for (let i = chunk.first; i < chunk.first + chunk.count; i += 7) {
          const { left, top, ahead } = project(view, [land[i * LAND_FLOATS], land[i * LAND_FLOATS + 1], land[i * LAND_FLOATS + 2]]);
          assert.ok(!ahead || left < 0 || left > 100 || top < 0 || top > 100, `${[width, x, z, zoom, yaw]}`);
        }
      }
    }
  assert.ok(drawn < all * 0.6, `${drawn / all}`);
});

test("the grill and the samovar stand between the gazebo and the open table", () => {
  const from = (spot: readonly [number, number]) => Math.hypot(spot[0] - GAZEBO[0], spot[1] - GAZEBO[1]);
  for (const spot of [GRILL, SAMOVAR]) assert.ok(from(spot) < from(OPEN_TABLE) - 1.5);
  // One row beside the stream, on level ground.
  for (const spot of [GAZEBO, GRILL, SAMOVAR, OPEN_TABLE]) {
    assert.ok(distanceTo(STREAM, spot) > 4 && distanceTo(STREAM, spot) < 8);
    assert.ok(Math.abs(above(spot, 0)[1] - above(GAZEBO, 0)[1]) < 0.05);
  }
});

test("nothing bends: what is straight in the yard and the valley is straight in the picture", () => {
  const { heights } = buildScene();
  for (const [width, height] of [[342, 410], [896, 597]]) for (const [x, z] of [[0, 0], [38, 36], [-14, -17]]) for (const zoom of [0.3, 0.88, 2]) for (let yaw = 0; yaw < 6.2; yaw += 0.7) {
    const view = viewOf({ x, z, yaw, zoom, pitch: 0.3 }, width, height, heights);
    for (const [from, to] of [[[-60, 0, 20], [60, 12, -30]], [[20, 0, 50], [20, 9, -70]]] as const) {
      const [a, b, c] = [0, 0.4, 1].map(t => project(view, [from[0] + (to[0] - from[0]) * t, from[1] + (to[1] - from[1]) * t, from[2] + (to[2] - from[2]) * t]));
      if (!a.ahead || !b.ahead || !c.ahead) continue;
      const length = Math.hypot(c.left - a.left, c.top - a.top);
      assert.ok(Math.abs((c.left - a.left) * (b.top - a.top) - (c.top - a.top) * (b.left - a.left)) < 1e-3 * length * Math.max(1, length), `${[width, x, z, zoom, yaw]}`);
    }
  }
});

test("the ground under a finger is the ground drawn there", () => {
  const { heights } = buildScene();
  for (const [width, height] of [[342, 410], [390, 844], [896, 597]]) for (const [x, z] of [[0, 0], [20, 15]]) for (const zoom of [0.6, 1.4]) for (const yaw of [-0.5, 2]) {
    const gaze: Gaze = { x, z, yaw, zoom, pitch: 0.3 }, view = viewOf(gaze, width, height, heights), flat = above([x, z], 0)[1];
    for (const [right, down] of [[0.5, 0.5], [0.2, 0.8], [0.8, 0.45]]) {
      const [groundX, groundZ] = groundUnder(gaze, right * width, down * height, width, height, heights);
      const { left, top } = project(view, [groundX, flat, groundZ]);
      assert.ok(Math.abs(left - right * 100) < 1 && Math.abs(top - down * 100) < 1, `${[width, x, zoom, yaw]}: ${left} ${top}`);
    }
  }
});

test("Afurja stands in its true direction, south-east of the house", () => {
  const [x, z] = PLACES.waterfall.at, compass = (245 - Math.atan2(x, z) * 180 / Math.PI + 360) % 360;
  assert.ok(Math.abs(compass - 109) < 3, `${compass}`);
});

test("four waterfalls come down the mountain over the resort, the guests' one straight behind it", () => {
  const over = WATERFALLS.map(({ degrees }) => degrees).filter(degrees => degrees > 285 && degrees < 335);
  assert.equal(over.length, 4);
  const resort = (Math.atan2(...RESORT[0]) * 180 / Math.PI + 360) % 360;
  assert.ok(Math.abs(over[3] - resort) < 5, `${over[3]} ${resort}`);
});

test("the whole yard fits before the picture stops going away", () => {
  for (const [width, height] of [[342, 410], [390, 844], [896, 597], [1920, 1080]]) assert.ok(farthestZoom(width, height) < 0.7);
});
