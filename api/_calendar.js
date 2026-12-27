/**
 * Fetches and caches OTA calendar feeds.
 *
 * Shared by the deployed serverless function and the Vite dev/preview proxy so
 * the three former copies of this logic cannot drift apart (ROADMAP O-1).
 */
import { resolveUnitFeeds } from "./_feeds.js";

/** OTAs reject plain scripted requests; these headers mirror a browser. */
const browserHeaders = {
  Accept: "text/calendar,text/plain;q=0.9,*/*;q=0.8",
  "Accept-Language": "en-US,en;q=0.9,az;q=0.8",
  "Cache-Control": "no-cache",
  Pragma: "no-cache",
  "User-Agent":
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36",
};

const CACHE_TTL_MS = 60 * 1000;

/**
 * unit -> { calendar, expiresAt }.
 *
 * One minute, matching how often the page refreshes: the calendar is never
 * more than a minute behind the OTAs, while the requests we send them stay
 * capped no matter how many people open the site at once.
 */
const cache = new Map();

function refererFor(hostname) {
  if (hostname.includes("booking.com")) return "https://www.booking.com/";
  if (hostname.includes("vrbo.com")) return "https://www.vrbo.com/";
  return "https://www.airbnb.com/";
}

async function fetchFeed(url) {
  const referer = refererFor(url.hostname);
  const target = url.toString();

  const primary = await fetch(target, {
    cache: "no-store",
    redirect: "error",
    headers: { ...browserHeaders, Referer: referer, Origin: referer },
  });

  if (primary.ok) return primary;

  // Some endpoints reject the Origin header; retry once without it.
  return fetch(target, {
    cache: "no-store",
    redirect: "error",
    headers: { ...browserHeaders, Referer: referer },
  });
}

const PUBLIC_LINE =
  /^(?:(?:BEGIN|END):(?:VCALENDAR|VEVENT)|(?:DTSTART|DTEND)(?:;[^:]*)?:\d{8}(?:T\d{6}Z?)?|STATUS:\w+)$/i;

/**
 * Keeps only the dates of a feed. The result is public, and platforms put the
 * reservation link and part of the guest's phone number next to the dates, so
 * lines are allowed by name: a field added by a platform later stays out too.
 */
function onlyDates(calendar) {
  return calendar
    .replace(/\r\n?/g, "\n")
    .replace(/\n[ \t]/g, "")
    .split("\n")
    .map(line => line.trim())
    .filter(line => PUBLIC_LINE.test(line))
    .join("\n");
}

/**
 * Builds one unit's calendar from every feed configured for it.
 *
 * Returns `{ ok: false }` when any feed is missing or fails. A partial
 * calendar is never returned: a booked day that reads as free is the one
 * failure mode that costs real money.
 */
export async function getUnitCalendar(unit, env = process.env) {
  const cached = cache.get(unit);
  if (cached && cached.expiresAt > Date.now()) {
    return { ok: true, calendar: cached.calendar, cached: true };
  }

  const { feeds, missing } = resolveUnitFeeds(unit, env);

  if (missing.length || !feeds.length) {
    const detail = missing.length ? missing.join(", ") : `no feeds defined for "${unit}"`;
    return { ok: false, status: 503, error: `Calendar not configured: ${detail}` };
  }

  const results = await Promise.allSettled(
    feeds.map(async ({ key, url }) => {
      const response = await fetchFeed(url);
      if (!response.ok) throw new Error(`${key}: HTTP ${response.status}`);
      const body = await response.text();
      // An error page sent with HTTP 200 would otherwise read as "all days are free".
      if (!/BEGIN:VCALENDAR/i.test(body)) throw new Error(`${key}: not a calendar`);
      return onlyDates(body);
    }),
  );

  const failures = results
    .filter(result => result.status === "rejected")
    // Report our own key, never the upstream URL: it carries a secret token.
    .map(result => (result.reason instanceof Error ? result.reason.message : "fetch failed"));

  if (failures.length) {
    // Serve a stale calendar rather than nothing — a network blip is not a
    // cancellation (CLAUDE.md, sync safety).
    if (cached) return { ok: true, calendar: cached.calendar, cached: true, stale: true };
    return { ok: false, status: 502, error: failures.join("; ") };
  }

  // The consumer scans for VEVENT blocks, so concatenation is enough.
  const calendar = results.map(result => result.value).join("\n");
  cache.set(unit, { calendar, expiresAt: Date.now() + CACHE_TTL_MS });

  return { ok: true, calendar, cached: false };
}
