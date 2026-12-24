/** Days are plain `YYYY-MM-DD` strings: they sort correctly and have no time zone. */
export const MONTHS = ["Yanvar", "Fevral", "Mart", "Aprel", "May", "İyun", "İyul", "Avqust", "Sentyabr", "Oktyabr", "Noyabr", "Dekabr"];
export const WEEKDAYS = ["B.e.", "Ç.a.", "Ç.", "C.a.", "C.", "Ş.", "B."];

export const toKey = (year: number, month: number, day: number) =>
  new Date(Date.UTC(year, month, day)).toISOString().slice(0, 10);

export function addDays(key: string, days: number): string {
  const [year, month, day] = key.split("-").map(Number);
  return toKey(year, month - 1, day + days);
}

/** The resort's date, wherever the panel is opened from. */
export const today = () => new Date(Date.now() + 4 * 3_600_000).toISOString().slice(0, 10);

export const nightsBetween = (start: string, end: string) => (Date.parse(end) - Date.parse(start)) / 86_400_000;

export function formatDay(key: string): string {
  const [year, month, day] = key.split("-").map(Number);
  return `${day} ${MONTHS[month - 1].toLocaleLowerCase("az")} ${year}`;
}

/** Monday-first cells; `null` pads the first week. */
export function monthCells(year: number, month: number): (string | null)[] {
  const padding = (new Date(Date.UTC(year, month, 1)).getUTCDay() + 6) % 7;
  const days = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
  return [...Array<null>(padding).fill(null), ...Array.from({ length: days }, (_, i) => toKey(year, month, i + 1))];
}

export const formatMoment = (iso: string) =>
  new Date(iso).toLocaleString("az-AZ", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
