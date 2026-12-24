export type FloorId = "floor1" | "floor2" | "whole";

export interface FetchAvailabilityResult {
  blockedDates: Set<string>;
  /** False when the calendar could not be loaded. The caller must then keep
   *  the dates it already had: clearing them would show booked days as free. */
  ok: boolean;
  errors: string[];
}

/**
 * Builds the proxy URL for one unit.
 *
 * ADR-0005: the browser asks for a unit by name. It never holds a feed URL,
 * because those carry secret OTA tokens.
 */
function buildProxyUrl(unit: FloorId): string {
  const base = import.meta.env.BASE_URL ?? "/";
  const normalizedBase = base.endsWith("/") ? base : `${base}/`;
  return `${normalizedBase}api/availability/${unit}`;
}

function dateKey(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, "0");
  const d = String(date.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

function addDays(date: Date, days: number): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
}

function parseIcsDateToken(raw: string): { date: Date; allDay: boolean } | null {
  const value = raw.trim();
  const allDayMatch = value.match(/^(\d{4})(\d{2})(\d{2})$/);
  if (allDayMatch) {
    const [, y, m, d] = allDayMatch;
    return { date: new Date(Number(y), Number(m) - 1, Number(d)), allDay: true };
  }

  const dateTimeMatch = value.match(/^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})(Z?)$/);
  if (!dateTimeMatch) return null;

  const [, y, m, d, hh, mm, ss, z] = dateTimeMatch;
  const year = Number(y);
  const month = Number(m) - 1;
  const day = Number(d);
  const hour = Number(hh);
  const minute = Number(mm);
  const second = Number(ss);

  if (z === "Z") {
    return { date: new Date(Date.UTC(year, month, day, hour, minute, second)), allDay: false };
  }

  return { date: new Date(year, month, day, hour, minute, second), allDay: false };
}

function unfoldIcsLines(raw: string): string[] {
  const normalized = raw.replace(/\r\n?/g, "\n");
  const lines: string[] = [];

  for (const line of normalized.split("\n")) {
    if (/^[ \t]/.test(line) && lines.length) {
      lines[lines.length - 1] += line.slice(1);
    } else {
      lines.push(line);
    }
  }

  return lines;
}

function parseEventBlock(block: string): { start: Date | null; end: Date | null } | null {
  const lines = unfoldIcsLines(block);
  const fields = new Map<string, string[]>();

  for (const rawLine of lines) {
    const line = rawLine.trim();
    const idx = line.indexOf(":");
    if (idx < 0) continue;

    const key = line.slice(0, idx).split(";")[0].toUpperCase();
    const value = line.slice(idx + 1);
    const current = fields.get(key) ?? [];
    current.push(value);
    fields.set(key, current);
  }

  const status = (fields.get("STATUS") ?? []).join(" ").toUpperCase();
  if (status.includes("CANCELLED")) return null;

  const startRaw = fields.get("DTSTART")?.[0] ?? null;
  const endRaw = fields.get("DTEND")?.[0] ?? null;
  if (!startRaw) return null;

  const start = parseIcsDateToken(startRaw);
  const end = endRaw ? parseIcsDateToken(endRaw) : null;

  if (!start) return null;
  return { start: start.date, end: end?.date ?? null };
}

function expandBlockedDates(start: Date, end: Date | null): Set<string> {
  const blocked = new Set<string>();
  const normalizedStart = new Date(start.getFullYear(), start.getMonth(), start.getDate());
  const normalizedEnd = end
    ? new Date(end.getFullYear(), end.getMonth(), end.getDate())
    : addDays(normalizedStart, 1);

  const safeEnd = normalizedEnd <= normalizedStart ? addDays(normalizedStart, 1) : normalizedEnd;

  for (let current = normalizedStart; current < safeEnd; current = addDays(current, 1)) {
    blocked.add(dateKey(current));
  }

  return blocked;
}

function parseBusyDatesFromIcs(raw: string): Set<string> {
  const blocked = new Set<string>();
  const text = raw.replace(/\r\n?/g, "\n");
  const blocks = text.match(/BEGIN:VEVENT[\s\S]*?END:VEVENT/g) ?? [];

  for (const block of blocks) {
    const event = parseEventBlock(block);
    if (!event || !event.start) continue;
    for (const date of expandBlockedDates(event.start, event.end)) {
      blocked.add(date);
    }
  }

  return blocked;
}

/** Loads one unit's blocked dates through the site's own proxy. */
export async function fetchBusyDates(unit: FloorId): Promise<FetchAvailabilityResult> {
  try {
    const response = await fetch(buildProxyUrl(unit), { cache: "no-store" });

    if (!response.ok) {
      const detail = (await response.text().catch(() => "")).trim();
      throw new Error(detail || `HTTP ${response.status}`);
    }

    return { blockedDates: parseBusyDatesFromIcs(await response.text()), ok: true, errors: [] };
  } catch (err) {
    const message = err instanceof Error ? err.message : String(err);
    return { blockedDates: new Set<string>(), ok: false, errors: [`${unit}: ${message}`] };
  }
}

interface ClosedRange { start: string; end: string }

const localDay = (day: string) => new Date(`${day}T00:00:00`);

/**
 * Days closed in our own calendar, including those closed by hand in the
 * admin panel. `null` when our server cannot answer: the caller keeps what it
 * had, and the platforms' calendars still apply.
 */
export async function fetchClosedDays(): Promise<Record<FloorId, Set<string>> | null> {
  try {
    const response = await fetch(`${import.meta.env.BASE_URL}api/closed-days`, { cache: "no-store" });
    if (!response.ok) return null;

    const units = (await response.json()) as Record<"floor1" | "floor2" | "wholeHouse", ClosedRange[]>;
    const daysOf = (ranges: ClosedRange[]) =>
      new Set(ranges.flatMap(({ start, end }) => [...expandBlockedDates(localDay(start), localDay(end))]));

    return { floor1: daysOf(units.floor1), floor2: daysOf(units.floor2), whole: daysOf(units.wholeHouse) };
  } catch {
    return null;
  }
}
