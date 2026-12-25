import assert from "node:assert/strict";
import test from "node:test";
import { followPair, type Finger, type PairMove } from "./houseTouch.ts";

/** Moves the fingers one after the other, as a phone reports them, and adds up what was asked for. */
function play(path: (t: number) => [Finger, Finger], steps = 60) {
  const [a, b] = path(0), follow = followPair(a, b), sum: PairMove = { zoom: 1, right: 0, down: 0 };
  let last = [a, b];
  const add = (move: PairMove) => { sum.zoom *= move.zoom; sum.right += move.right; sum.down += move.down; };
  for (let i = 1; i <= steps; i++) {
    const next = path(i / steps);
    add(follow(next[0], last[1]));
    add(follow(next[0], next[1]));
    last = next;
  }
  return sum;
}
const around = (angle: number, reach: number): [Finger, Finger] =>
  [{ x: 160 - Math.cos(angle) * reach, y: 200 - Math.sin(angle) * reach }, { x: 160 + Math.cos(angle) * reach, y: 200 + Math.sin(angle) * reach }];

test("spreading or closing two fingers never slides the yard, even when the hand drifts", () => {
  for (const drift of [0, 25]) {
    const nearer = play(t => around(0.4, 50 + 50 * t).map(({ x, y }) => ({ x: x + drift * t, y: y + drift * t })) as [Finger, Finger]);
    assert.ok(nearer.zoom > 1.6 && nearer.zoom <= 2.01, `${nearer.zoom}`);
    assert.deepEqual([nearer.right, nearer.down], [0, 0]);
  }
  const away = play(t => around(1.2, 100 - 50 * t));
  assert.ok(away.zoom < 0.62 && away.right === 0 && away.down === 0);
});

test("a thumb held still while the other finger goes away brings the yard nearer only", () => {
  const { zoom, right, down } = play(t => [{ x: 80, y: 300 }, { x: 160 + 120 * t, y: 220 - 120 * t }]);
  assert.ok(zoom > 1.8);
  assert.deepEqual([right, down], [0, 0]);
});

test("sliding two fingers any way never brings the yard nearer, even when they come apart a little", () => {
  for (const steps of [8, 60]) for (const [x, y] of [[120, 10], [-120, 0], [0, 130], [90, -90]]) {
    const { zoom, right, down } = play(t => [{ x: 160 + x * t, y: 200 + y * t }, { x: 250 + (x + 20) * t, y: 220 + y * t }], steps);
    assert.equal(zoom, 1);
    assert.ok(Math.hypot(right - x, down - y) < 45, `${steps} ${x} ${y}: ${right} ${down}`);
  }
});

test("what the fingers began with stays until they are lifted", () => {
  const { zoom, right } = play(t => t < 0.5 ? around(0, 50 + 100 * t) : around(0, 100).map(({ x, y }) => ({ x: x + 200 * (t - 0.5), y })) as [Finger, Finger]);
  assert.ok(zoom > 1.5);
  assert.equal(right, 0);
});

test("two resting fingers do nothing", () => {
  assert.deepEqual(play(t => around(0.02 * t, 80)), { zoom: 1, right: 0, down: 0 });
});

test("the caller may keep moving the same two fingers", () => {
  const a = { x: 100, y: 200 }, b = { x: 200, y: 200 }, follow = followPair(a, b);
  let zoom = 1;
  for (let i = 0; i < 30; i++) { b.x += 3; zoom *= follow(a, b).zoom; }
  assert.ok(zoom > 1.4);
});
