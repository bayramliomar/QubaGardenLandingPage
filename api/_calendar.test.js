import { test, beforeEach, afterEach } from "node:test";
import assert from "node:assert/strict";

const airbnb = "https://www.airbnb.com/calendar/ical/1.ics?t=secret-token";
const booking = "https://ical.booking.com/v1/export?t=secret-token";
const vrbo = "https://www.vrbo.com/icalendar/secret-token.ics";

/** Each test imports a fresh copy so the module-level cache starts empty. */
async function freshModule() {
  return import(`./_calendar.js?case=${Math.random()}`);
}

function envFor(unit) {
  if (unit === "whole") return { Channels__Airbnb__Whole__ImportUrl: airbnb };
  return {
    [`Channels__Airbnb__${unit === "floor1" ? "Floor1" : "Floor2"}__ImportUrl`]: airbnb,
    [`Channels__Booking__${unit === "floor1" ? "Floor1" : "Floor2"}__ImportUrl`]: booking,
    ...(unit === "floor1" ? { Channels__Vrbo__Floor1__ImportUrl: vrbo } : {}),
  };
}

const realFetch = globalThis.fetch;
let calls = [];

/** Replaces fetch so no test ever reaches a real OTA. */
function stubFetch(responder) {
  calls = [];
  globalThis.fetch = async (url, init) => {
    calls.push({ url: String(url), init });
    return responder(String(url));
  };
}

const ics = (uid) => `BEGIN:VCALENDAR\nBEGIN:VEVENT\nUID:${uid}\nEND:VEVENT\nEND:VCALENDAR`;
const ok = (body) => new Response(body, { status: 200 });

beforeEach(() => { calls = []; });
afterEach(() => { globalThis.fetch = realFetch; });

test("merges every feed of a unit into one calendar", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(url => ok(ics(`from-${new URL(url).hostname.split(".")[1]}`)));

  const result = await getUnitCalendar("floor1", envFor("floor1"));

  assert.equal(result.ok, true);
  assert.equal(calls.length, 3);
  assert.match(result.calendar, /from-airbnb/);
  assert.match(result.calendar, /from-booking/);
  assert.match(result.calendar, /from-vrbo/);
});

test("serves the cache on the next call instead of hitting the OTA again", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(() => ok(ics("one")));

  const first = await getUnitCalendar("whole", envFor("whole"));
  const second = await getUnitCalendar("whole", envFor("whole"));

  assert.equal(first.cached, false);
  assert.equal(second.cached, true);
  assert.equal(calls.length, 1, "second call must not reach the network");
  assert.equal(second.calendar, first.calendar);
});

test("fails rather than serving a calendar built from some of the feeds", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(url => (url.includes("booking") ? new Response("nope", { status: 503 }) : ok(ics("airbnb"))));

  const result = await getUnitCalendar("floor1", envFor("floor1"));

  assert.equal(result.ok, false);
  assert.equal(result.status, 502);
});

test("keeps serving the last good calendar when a later refresh fails", async (t) => {
  const { getUnitCalendar } = await freshModule();
  t.mock.timers.enable({ apis: ["Date"] });

  stubFetch(() => ok(ics("good")));
  const good = await getUnitCalendar("whole", envFor("whole"));
  assert.equal(good.ok, true);
  assert.equal(good.cached, false);

  // Past the cache window, so the next call really does refetch.
  t.mock.timers.tick(2 * 60 * 1000);

  stubFetch(() => { throw new Error("network down"); });
  const afterFailure = await getUnitCalendar("whole", envFor("whole"));

  assert.equal(calls.length, 1, "the refresh must actually have been attempted");
  assert.equal(afterFailure.ok, true);
  assert.equal(afterFailure.stale, true);
  assert.match(afterFailure.calendar, /good/);
});

test("reports a missing configuration without reaching the network", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(() => { throw new Error("must not be called"); });

  const result = await getUnitCalendar("floor1", { Channels__Airbnb__Floor1__ImportUrl: airbnb });

  assert.equal(result.ok, false);
  assert.equal(result.status, 503);
  assert.equal(calls.length, 0);
});

test("never puts a feed URL in an error message", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(() => new Response("nope", { status: 403 }));

  const result = await getUnitCalendar("whole", envFor("whole"));

  assert.equal(result.ok, false);
  assert.doesNotMatch(result.error, /secret-token/);
  assert.match(result.error, /Channels__Airbnb__Whole__ImportUrl/);
});

test("refuses to follow a redirect", async () => {
  const { getUnitCalendar } = await freshModule();
  stubFetch(() => ok(ics("one")));

  await getUnitCalendar("whole", envFor("whole"));

  assert.equal(calls[0].init.redirect, "error");
});
