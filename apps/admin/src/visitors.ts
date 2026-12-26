import type { Visit } from "./api";

export interface Visitor { key: string; country: string; address: string | null; seconds: number; visits: Visit[] }

/** Visits from one address are one person; without an address each stands alone. The newest comes first, as the server sends them. */
export function visitorsOf(visits: Visit[]): Visitor[] {
  const visitors = new Map<string, Visitor>();
  for (const visit of visits) {
    const key = visit.address ?? visit.id;
    const visitor = visitors.get(key) ?? { key, country: visit.country, address: visit.address, seconds: 0, visits: [] };
    visitor.seconds += visit.seconds;
    visitor.visits.push(visit);
    visitors.set(key, visitor);
  }
  return [...visitors.values()];
}

/** 75 → "1:15". */
export const clock = (seconds: number) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;
