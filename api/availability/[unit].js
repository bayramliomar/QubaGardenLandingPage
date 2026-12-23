/**
 * GET /api/availability/{floor1|floor2|whole}
 *
 * ADR-0005: takes an internal identifier, not a URL. The client never sees or
 * sends a feed URL, so the secret OTA tokens stay on the server (ROADMAP K-1)
 * and there is no attacker-controlled request target (ROADMAP K-2).
 */
import { isKnownUnit } from "../_feeds.js";
import { getUnitCalendar } from "../_calendar.js";

export default async function handler(req, res) {
  if (req.method !== "GET") {
    res.setHeader("Allow", "GET");
    res.status(405).send("Method not allowed");
    return;
  }

  const raw = req.query?.unit;
  const unit = Array.isArray(raw) ? raw[0] : raw;

  if (!isKnownUnit(unit)) {
    res.status(404).send("Unknown unit");
    return;
  }

  const result = await getUnitCalendar(unit);

  if (!result.ok) {
    res.status(result.status).send(result.error);
    return;
  }

  res.setHeader("Content-Type", "text/calendar; charset=utf-8");
  res.setHeader("Cache-Control", "no-store, max-age=0");
  res.status(200).send(result.calendar);
}
