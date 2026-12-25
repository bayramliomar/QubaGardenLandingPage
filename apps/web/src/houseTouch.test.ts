import assert from "node:assert/strict";
import test from "node:test";
import { followPair, type Finger, type PairMove } from "./houseTouch.ts";

/** Moves the fingers one after the other, as a phone reports them, and adds up what was asked for. */
function play(path: (t: number) => [Finger, Finger], steps = 60) {
  const [a, b] = path(0), follow = followPair(a, b), sum: PairMove = { zoom: 1, turn: 0, right: 0, down: 0 };
  let last = [a, b];
  const add = (move: PairMove) => { sum.zoom *= move.zoom; sum.turn += move.turn; sum.right += move.right; sum.down += move.down; };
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

test("turning two fingers turns the yard the same way and hardly brings it nearer", () => {
  for (const way of [1, -1]) {
    const { zoom, turn, right, down } = play(t => around(way * t * 1.2, 80));
    assert.ok(turn * way > 0.9 && turn * way <= 1.2, `${turn}`);
    assert.ok(Math.abs(zoom - 1) < 0.02 && Math.abs(right) < 2 && Math.abs(down) < 2);
  }
});

test("a thumb held still while the other finger goes round it turns the yard too", () => {
  const thumb = { x: 80, y: 300 };
  const { turn } = play(t => [thumb, { x: 80 + 160 * Math.cos(-1 + t), y: 300 + 160 * Math.sin(-1 + t) }]);
  assert.ok(turn > 0.7);
});

test("spreading two fingers only brings the yard nearer", () => {
  const { zoom, turn } = play(t => around(0.4 + 0.05 * t, 50 + 50 * t));
  assert.ok(zoom > 1.6 && zoom <= 2.01);
  assert.equal(turn, 0);
});

test("sliding both fingers neither spreads nor turns", () => {
  const { zoom, turn, right, down } = play(t => [{ x: 100 + 120 * t, y: 200 + 10 * t }, { x: 200 + 120 * t, y: 220 + 10 * t }]);
  assert.ok(right > 100 && right <= 120 && down > 0);
  assert.equal(zoom, 1);
  assert.equal(turn, 0);
});

test("both fingers may slide and spread at once, and what was spread can be taken back", () => {
  const { zoom, right } = play(t => [{ x: 100 + 100 * t, y: 200 }, { x: 180 + 220 * t, y: 200 }]);
  assert.ok(right > 140 && zoom > 1.8, `${right} ${zoom}`);
  const back = play(t => around(0, 60 + 60 * Math.sin(t * Math.PI)));
  assert.ok(back.zoom < 1 && back.zoom > 0.8, `${back.zoom}`);
});

test("two resting fingers do nothing", () => {
  assert.deepEqual(play(t => around(0.02 * t, 80)), { zoom: 1, turn: 0, right: 0, down: 0 });
});

test("the caller may keep moving the same two fingers", () => {
  const a = { x: 100, y: 200 }, b = { x: 200, y: 200 }, follow = followPair(a, b);
  let zoom = 1;
  for (let i = 0; i < 30; i++) { b.x += 3; zoom *= follow(a, b).zoom; }
  assert.ok(zoom > 1.6);
});
