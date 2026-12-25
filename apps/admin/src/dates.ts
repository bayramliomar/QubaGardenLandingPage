import { language, type Language } from "./i18n";

const MONTHS: Record<Language, string[]> = {
  az: ["Yanvar", "Fevral", "Mart", "Aprel", "May", "İyun", "İyul", "Avqust", "Sentyabr", "Oktyabr", "Noyabr", "Dekabr"],
  en: ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"],
  ru: ["Январь", "Февраль", "Март", "Апрель", "Май", "Июнь", "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"],
};
/** "25 dekabr": in Russian the month changes its ending after a day. */
const MONTHS_AFTER_DAY: Record<Language, string[]> = {
  az: MONTHS.az.map(month => month.toLocaleLowerCase("az")),
  en: MONTHS.en,
  ru: ["января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря"],
};
const WEEKDAYS: Record<Language, string[]> = {
  az: ["B.e.", "Ç.a.", "Ç.", "C.a.", "C.", "Ş.", "B."],
  en: ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
  ru: ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс"],
};

export const monthNames = () => MONTHS[language()];
/** Monday first. */
export const weekdayNames = () => WEEKDAYS[language()];

/** Days are plain `YYYY-MM-DD` strings: they sort correctly and have no time zone. */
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
  return `${day} ${MONTHS_AFTER_DAY[language()][month - 1]} ${year}`;
}

/** Monday-first cells; `null` pads the first week. */
export function monthCells(year: number, month: number): (string | null)[] {
  const padding = (new Date(Date.UTC(year, month, 1)).getUTCDay() + 6) % 7;
  const days = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
  return [...Array<null>(padding).fill(null), ...Array.from({ length: days }, (_, i) => toKey(year, month, i + 1))];
}

export const formatMoment = (iso: string) =>
  new Date(iso).toLocaleString(language() === "en" ? "en-GB" : "ru-RU", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
