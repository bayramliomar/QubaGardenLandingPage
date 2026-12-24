/**
 * Feed registry for the availability proxy.
 *
 * ADR-0005: the proxy accepts an internal identifier, never a URL from the
 * client. Feed URLs carry secret OTA tokens and are read from configuration
 * on the server only — they must never reach the browser bundle.
 */

/** Hosts the proxy may contact. Defence in depth: URLs come from our own
 *  configuration, but a typo in configuration must not turn into a request
 *  to an arbitrary host. Keep in sync with CLAUDE.md. */
const allowedHosts = new Set(["www.airbnb.com", "ical.booking.com", "www.vrbo.com"]);

/**
 * Which configuration keys make up each unit's occupancy.
 *
 * Every key listed here is required: a unit served from only some of its feeds
 * would show booked days as free. The whole house is listed on Airbnb only,
 * so it has one feed — adding another listing is a deliberate code change
 * (ADR-0005), not something a forgotten variable can do silently.
 */
const feedKeysByUnit = {
  floor1: [
    "Channels__Airbnb__Floor1__ImportUrl",
    "Channels__Booking__Floor1__ImportUrl",
    "Channels__Vrbo__Floor1__ImportUrl",
  ],
  floor2: ["Channels__Airbnb__Floor2__ImportUrl", "Channels__Booking__Floor2__ImportUrl"],
  whole: ["Channels__Airbnb__Whole__ImportUrl"],
};

export const knownUnits = Object.keys(feedKeysByUnit);

export function isKnownUnit(value) {
  return typeof value === "string" && Object.hasOwn(feedKeysByUnit, value);
}

/**
 * Reads a configuration key, ignoring case.
 *
 * Hosting panels upper-case names inconsistently and .NET reads environment
 * configuration case-insensitively; matching that here keeps one spelling in
 * the docs working everywhere.
 */
function readConfig(env, key) {
  const direct = env[key];
  if (typeof direct === "string" && direct.trim()) return direct.trim();

  const wanted = key.toUpperCase();
  for (const [name, value] of Object.entries(env)) {
    if (name.toUpperCase() !== wanted) continue;
    if (typeof value === "string" && value.trim()) return value.trim();
  }

  return null;
}

/** Validates a configured feed URL. Returns null when it is unusable. */
function toFeedUrl(raw) {
  let parsed;
  try {
    parsed = new URL(raw);
  } catch {
    return null;
  }

  if (parsed.protocol !== "https:") return null;
  if (!allowedHosts.has(parsed.hostname)) return null;

  return parsed;
}

/**
 * Resolves the configured feeds for one unit.
 *
 * `missing` lists keys that are absent or invalid, so the caller can report a
 * configuration problem instead of serving an incomplete calendar.
 */
export function resolveUnitFeeds(unit, env = process.env) {
  const keys = feedKeysByUnit[unit] ?? [];
  const feeds = [];
  const missing = [];

  for (const key of keys) {
    const url = toFeedUrl(readConfig(env, key) ?? "");
    if (url) {
      feeds.push({ key, url });
    } else {
      missing.push(key);
    }
  }

  return { feeds, missing };
}
