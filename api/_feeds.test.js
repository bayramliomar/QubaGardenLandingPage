import { test } from "node:test";
import assert from "node:assert/strict";
import { isKnownUnit, knownUnits, resolveUnitFeeds } from "./_feeds.js";

const airbnb = "https://www.airbnb.com/calendar/ical/1.ics?t=token";
const booking = "https://ical.booking.com/v1/export?t=token";
const vrbo = "https://www.vrbo.com/icalendar/token.ics";

const fullEnv = {
  Channels__Airbnb__Floor1__ImportUrl: airbnb,
  Channels__Booking__Floor1__ImportUrl: booking,
  Channels__Vrbo__Floor1__ImportUrl: vrbo,
  Channels__Airbnb__Floor2__ImportUrl: airbnb,
  Channels__Booking__Floor2__ImportUrl: booking,
  Channels__Airbnb__Whole__ImportUrl: airbnb,
};

test("knows exactly the three units", () => {
  assert.deepEqual(knownUnits, ["floor1", "floor2", "whole"]);
});

test("rejects anything that is not a known unit", () => {
  for (const value of ["", "hacker", "../etc/passwd", "FLOOR1", null, undefined, 1, "constructor"]) {
    assert.equal(isKnownUnit(value), false, `expected ${String(value)} to be rejected`);
  }
});

test("accepts the known units", () => {
  for (const unit of knownUnits) assert.equal(isKnownUnit(unit), true);
});

test("resolves every configured feed", () => {
  const floor1 = resolveUnitFeeds("floor1", fullEnv);
  assert.deepEqual(floor1.missing, []);
  assert.equal(floor1.feeds.length, 3);

  const floor2 = resolveUnitFeeds("floor2", fullEnv);
  assert.deepEqual(floor2.missing, []);
  assert.equal(floor2.feeds.length, 2, "VRBO lists the first floor only");

  const whole = resolveUnitFeeds("whole", fullEnv);
  assert.deepEqual(whole.missing, []);
  assert.equal(whole.feeds.length, 1);
});

test("reports an absent feed instead of serving a partial calendar", () => {
  const env = { ...fullEnv };
  delete env.Channels__Booking__Floor1__ImportUrl;

  const { feeds, missing } = resolveUnitFeeds("floor1", env);
  assert.deepEqual(missing, ["Channels__Booking__Floor1__ImportUrl"]);
  assert.equal(feeds.length, 2);
});

test("treats a blank value as absent", () => {
  const { missing } = resolveUnitFeeds("whole", { Channels__Airbnb__Whole__ImportUrl: "   " });
  assert.deepEqual(missing, ["Channels__Airbnb__Whole__ImportUrl"]);
});

test("reads configuration keys case-insensitively", () => {
  const { feeds, missing } = resolveUnitFeeds("whole", { CHANNELS__AIRBNB__WHOLE__IMPORTURL: airbnb });
  assert.deepEqual(missing, []);
  assert.equal(feeds[0].url.hostname, "www.airbnb.com");
});

test("refuses a feed on a host outside the allowlist", () => {
  for (const url of [
    "https://evil.example.com/feed.ics",
    "https://airbnb.com.evil.example/feed.ics",
    "http://169.254.169.254/latest/meta-data/",
    "https://localhost/feed.ics",
    "file:///etc/passwd",
    "not a url",
  ]) {
    const { feeds, missing } = resolveUnitFeeds("whole", { Channels__Airbnb__Whole__ImportUrl: url });
    assert.equal(feeds.length, 0, `expected ${url} to be refused`);
    assert.deepEqual(missing, ["Channels__Airbnb__Whole__ImportUrl"]);
  }
});

test("refuses an allowlisted host over plain http", () => {
  const { feeds } = resolveUnitFeeds("whole", {
    Channels__Airbnb__Whole__ImportUrl: "http://www.airbnb.com/calendar/ical/1.ics",
  });
  assert.equal(feeds.length, 0);
});
