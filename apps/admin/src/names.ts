import { translations } from "../../web/src/i18n";
import type { Channel, SectionKey, Unit } from "./api";
import { language, t } from "./i18n";

const UNITS = { floor1: "1-ci mərtəbə", floor2: "2-ci mərtəbə", wholeHouse: "Bütöv ev" } as const;

export const unitName = (unit: Unit) => t(UNITS[unit]);
export const channelName = (channel: Channel) =>
  ({ airbnb: "Airbnb", booking: "Booking.com", vrbo: "VRBO", direct: t("Birbaşa") })[channel];

const SECTIONS = {
  hero: "Yuxarı karusel", about: "«Haqqımızda» fon videosu",
  floor1Gallery: "1-ci mərtəbə — şəkillər", floor2Gallery: "2-ci mərtəbə — şəkillər",
  floor1Video: "1-ci mərtəbə — video", floor2Video: "2-ci mərtəbə — video",
} as const;

export function sectionName(key: SectionKey): string {
  if (key in SECTIONS) return t(SECTIONS[key as keyof typeof SECTIONS]);
  const [, floor, room] = /^(floor[12])Room(\d)$/.exec(key) ?? [];
  return `${unitName(floor as "floor1" | "floor2")} — ${translations[language()].floors[floor as "floor1" | "floor2"].rooms[Number(room) - 1].name}`;
}

/** The history writes a section by its server name: `Floor1Gallery: 18 → 19`. */
export function withSectionName(details: string): string {
  const name = /^([A-Z]\w+): \d+ → \d+$/.exec(details)?.[1];
  const key = name && name[0].toLowerCase() + name.slice(1);
  return key && (key in SECTIONS || /^floor(1Room[1-5]|2Room[1-6])$/.test(key)) ? details.replace(name, sectionName(key as SectionKey)) : details;
}
