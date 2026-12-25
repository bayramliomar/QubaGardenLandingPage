import { MESSAGES, SERVER_MESSAGES } from "./messages.ts";

export type Language = "az" | "en" | "ru";
/** An Azerbaijani text of the panel; one without translations does not compile. */
export type Text = keyof typeof MESSAGES;

export const LANGUAGES: Language[] = ["az", "en", "ru"];
const STORAGE_KEY = "qg_admin_language";

let current: Language = "az";

export const language = () => current;

/** `App` draws everything again after this. */
export function setLanguage(next: Language) {
  current = next;
  document.documentElement.lang = next;
  document.title = `Quba Garden — ${t("İdarə paneli")}`;
  localStorage.setItem(STORAGE_KEY, next);
}

/** The language chosen in this browser the last time. */
export function restoreLanguage() {
  const saved = localStorage.getItem(STORAGE_KEY);
  setLanguage(LANGUAGES.find(candidate => candidate === saved) ?? "az");
}

export function t(text: Text, values: Record<string, string | number> = {}): string {
  const translated = current === "az" ? text : MESSAGES[text][current];
  return translated.replace(/\{(\w+)\}/g, (placeholder, name: string) => String(values[name] ?? placeholder));
}

/** A text that came from the server. */
export function translateServer(text: string, to: Language = current): string {
  if (to === "az") return text;
  const numbers = text.match(/\d+/g) ?? [];
  const translated = SERVER_MESSAGES[text.replace(/\d+/g, "#")]?.[to];
  return translated?.replace(/#/g, () => numbers.shift() ?? "") ?? text;
}
