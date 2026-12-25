import assert from "node:assert/strict";
import test from "node:test";
import { addDays, canCheckIn, canCheckOut, formatDateKey } from "./calendarDates.ts";

const day = (offset: number) => addDays(new Date(), offset);
const taken = new Set([formatDateKey(day(5))]);

test("taken and past days cannot be picked at all", () => {
  assert.equal(canCheckIn(day(5), taken), false);
  assert.equal(canCheckOut(day(5), "", taken), false);
  assert.equal(canCheckIn(day(-1), taken), false);
  assert.equal(canCheckIn(day(0), taken), true);
});

test("the last day comes after the first and never across a taken day", () => {
  const checkin = formatDateKey(day(3));
  assert.equal(canCheckOut(day(4), checkin, taken), true);
  assert.equal(canCheckOut(day(3), checkin, taken), false);
  assert.equal(canCheckOut(day(2), checkin, taken), false);
  assert.equal(canCheckOut(day(6), checkin, taken), false);
});
