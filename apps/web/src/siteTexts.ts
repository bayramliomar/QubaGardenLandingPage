import { translations, type Language } from "./i18n.ts";

/** Texts changed in the admin panel: `az.hero.title` → text. A list has one item per line. */
export type TextChanges = Record<string, string>;
export type SiteTranslation = (typeof translations)[Language];

/** The calendar counts on 12 months and 7 weekdays. */
const FIXED = new Set(["booking.months", "booking.weekdays"]);

export const linesOf = (text: string) => text.split("\n").map(line => line.trim()).filter(Boolean);

/** Keeps only real texts; for the rest the built-in text stays. */
export function parseTexts(value: unknown): TextChanges {
  if (typeof value !== "object" || value === null || Array.isArray(value)) return {};
  return Object.fromEntries(Object.entries(value).filter(
    (entry): entry is [string, string] => typeof entry[1] === "string" && entry[1].trim() !== ""));
}

/** The built-in texts of one language with the panel's changes on top. */
export function translate(lang: Language, changes: TextChanges): SiteTranslation {
  const apply = (node: unknown, path: string): unknown => {
    if (FIXED.has(path)) return node;
    const changed = Object.hasOwn(changes, `${lang}.${path}`) ? changes[`${lang}.${path}`] : undefined;
    if (typeof node === "string") return changed ?? node;
    if (Array.isArray(node)) {
      return node.every(item => typeof item === "string")
        ? (changed === undefined ? node : linesOf(changed))
        : node.map((item, index) => apply(item, `${path}.${index}`));
    }
    return Object.fromEntries(Object.entries(node as object).map(
      ([key, child]) => [key, apply(child, path ? `${path}.${key}` : key)]));
  };
  return apply(translations[lang], "") as SiteTranslation;
}
