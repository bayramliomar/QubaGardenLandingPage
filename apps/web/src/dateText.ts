/** Dates as people here write them, 25.12.2026, next to the keys the calendar uses, 2026-12-25. */

export const dateText = (key: string) => key.split("-").reverse().join(".");

/** Puts the dots in while someone types. "5.3.2027" becomes "05.03.2027". */
export function maskDateText(typed: string): string {
  const padded = typed.replace(/^(\d)\D/, "0$1.").replace(/^(\d\d\D?)(\d)\D/, (_, day: string, month: string) => `${day}0${month}.`);
  const digits = padded.replace(/\D/g, "").slice(0, 8);
  return [digits.slice(0, 2), digits.slice(2, 4), digits.slice(4)].filter(Boolean).join(".");
}

/** The calendar's key for a complete date that exists, otherwise null. */
export function parseDateText(text: string): string | null {
  const match = /^(\d{2})\.(\d{2})\.(\d{4})$/.exec(text);
  if (!match) return null;
  const [, day, month, year] = match;
  const date = new Date(Number(year), Number(month) - 1, Number(day));
  return date.getMonth() === Number(month) - 1 && date.getDate() === Number(day) ? `${year}-${month}-${day}` : null;
}
