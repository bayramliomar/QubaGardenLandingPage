import assert from "node:assert/strict";
import { test } from "node:test";
import { bookingTexts, clock, MAX_GUESTS } from "./booking.ts";
import { translations } from "./i18n.ts";

test("the form takes as many guests as the site promises", () => {
  const count = (text: string) => Number(text.match(/\d+/)![0]);
  const { floor1, floor2, whole } = translations.en.floors;
  assert.deepEqual(MAX_GUESTS, { floor1: count(floor1.guests), floor2: count(floor2.guests), wholeHouse: count(whole.guests) });
});

test("every language says how long the days are held", () => {
  for (const { hold } of Object.values(bookingTexts)) assert.match(hold, /15/);
});

test("the time left is written as minutes and seconds", () => {
  assert.equal(clock(900), "15:00");
  assert.equal(clock(65), "1:05");
  assert.equal(clock(0), "0:00");
});
