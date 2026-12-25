import assert from "node:assert/strict";
import test from "node:test";
import { LEVEL, ROOMS } from "./houseLabels.ts";
import { STAIRS } from "./houseShape.ts";
import { cross, faces, type Point } from "./houseSolids.ts";
import { translations } from "./i18n.ts";

const minus = (a: Point, b: Point): Point => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];

test("every face is flat, has an area and a visible colour", () => {
  assert.ok(faces.length > 0);
  for (const { points, alpha } of faces) {
    const normal = cross(minus(points[1], points[0]), minus(points[2], points[0]));
    const size = Math.hypot(...normal);
    assert.ok(size > 1e-6);
    for (const point of points) {
      const away = minus(point, points[0]);
      assert.ok(Math.abs(away[0] * normal[0] + away[1] * normal[1] + away[2] * normal[2]) / size < 1e-6);
    }
    assert.ok(alpha > 0 && alpha <= 1);
  }
});

test("the outside stairs lead from the ground to the second floor, behind the house", () => {
  assert.equal(STAIRS.ground[1], 0);
  assert.equal(STAIRS.turn[1], STAIRS.turnBack[1]);
  assert.equal(STAIRS.top[1], LEVEL.floor2);
  assert.ok(Object.values(STAIRS).every(point => point[2] < -3.5));
});

test("every room of the text has a place in the house, except the balcony", () => {
  for (const floor of ["floor1", "floor2"] as const) {
    const placed = ROOMS.filter(room => room.floor === floor);
    // The kitchen is the one before the balcony.
    assert.deepEqual(placed.map(room => room.room).filter(room => room !== "kitchen"),
      translations.az.floors[floor].rooms.slice(0, -2).map((_, index) => index));
    assert.equal(placed.filter(room => room.room === "kitchen").length, 1);
  }
});
