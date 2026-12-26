import assert from "node:assert/strict";
import test from "node:test";
import type { Visit } from "./api.ts";
import { clock, visitorsOf } from "./visitors.ts";

const visit = (id: string, address: string | null, seconds: number): Visit =>
  ({ id, address, seconds, startedAt: "2026-12-27T10:00:00Z", country: "İtaliya", actions: [], steps: [] });

test("one address is one person, and visits without an address are not mixed", () => {
  const visitors = visitorsOf([visit("a", "203.0.113.5", 30), visit("b", null, 10), visit("c", "203.0.113.5", 45), visit("d", null, 5)]);

  assert.deepEqual(visitors.map(({ key, seconds, visits }) => [key, seconds, visits.length]), [["203.0.113.5", 75, 2], ["b", 10, 1], ["d", 5, 1]]);
});

test("the moment of a step reads as a clock", () => {
  assert.deepEqual([0, 9, 75, 600].map(clock), ["0:00", "0:09", "1:15", "10:00"]);
});
