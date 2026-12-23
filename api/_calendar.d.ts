export type UnitCalendarResult =
  | { ok: true; calendar: string; cached: boolean; stale?: boolean }
  | { ok: false; status: number; error: string };

export declare function getUnitCalendar(
  unit: string,
  env?: NodeJS.ProcessEnv,
): Promise<UnitCalendarResult>;
