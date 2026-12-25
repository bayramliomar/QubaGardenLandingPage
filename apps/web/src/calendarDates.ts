/** Day arithmetic shared by the large calendar and the small ones in the date fields. */

export function formatDateKey(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, "0");
  const d = String(date.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

export function parseDateKey(key: string): Date {
  const [y, m, d] = key.split("-").map(Number);
  return new Date(y, m - 1, d);
}

export function addDays(date: Date, days: number): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
}

export function startOfMonth(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), 1);
}

export function endOfMonth(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth() + 1, 0);
}

export function isSameDay(left: Date, right: Date): boolean {
  return formatDateKey(left) === formatDateKey(right);
}

export function isBeforeDay(left: Date, right: Date): boolean {
  return formatDateKey(left) < formatDateKey(right);
}

export function isAfterDay(left: Date, right: Date): boolean {
  return formatDateKey(left) > formatDateKey(right);
}

export function diffInNights(checkinKey: string, checkoutKey: string): number {
  const start = parseDateKey(checkinKey);
  const end = parseDateKey(checkoutKey);
  return Math.max(0, Math.round((end.getTime() - start.getTime()) / 86400000));
}

export function shiftMonth(month: Date, delta: number): Date {
  return new Date(month.getFullYear(), month.getMonth() + delta, 1);
}

export function buildMonthCells(month: Date): Array<Date | null> {
  const firstDay = startOfMonth(month).getDay();
  const daysInMonth = endOfMonth(month).getDate();
  const cells: Array<Date | null> = [];

  for (let i = 0; i < firstDay; i++) cells.push(null);
  for (let day = 1; day <= daysInMonth; day++) {
    cells.push(new Date(month.getFullYear(), month.getMonth(), day));
  }

  return cells;
}

export function isBlockedOrPast(date: Date, blockedDates: Set<string>): boolean {
  const today = new Date();
  const todayStart = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  return isBeforeDay(date, todayStart) || blockedDates.has(formatDateKey(date));
}

export function isPastDate(date: Date): boolean {
  const today = new Date();
  const todayStart = new Date(today.getFullYear(), today.getMonth(), today.getDate());
  return isBeforeDay(date, todayStart);
}

export function rangeContainsBlockedDates(startKey: string, endKey: string, blockedDates: Set<string>): boolean {
  const start = parseDateKey(startKey);
  const end = parseDateKey(endKey);
  if (end <= start) return true;

  for (let current = start; isBeforeDay(current, end); current = addDays(current, 1)) {
    if (blockedDates.has(formatDateKey(current))) return true;
  }

  return false;
}

export const canCheckIn = (day: Date, blockedDates: Set<string>) => !isBlockedOrPast(day, blockedDates);

/** The last day must come after the first one, with nobody else's days in between. */
export const canCheckOut = (day: Date, checkin: string, blockedDates: Set<string>) =>
  !isBlockedOrPast(day, blockedDates) && (!checkin || !rangeContainsBlockedDates(checkin, formatDateKey(day), blockedDates));
