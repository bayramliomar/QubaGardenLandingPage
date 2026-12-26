import { LANG_KEY, LANGUAGE_NAMES, type Language } from "./i18n.ts";

/**
 * Where Russian is the language to start with: Russia, Belarus, Kazakhstan and Kyrgyzstan.
 * The device's time zone tells the country at once, without asking a server, and also when the guest uses a VPN.
 */
const RUSSIAN = new Set([
  ...["Moscow", "Kaliningrad", "Samara", "Saratov", "Volgograd", "Astrakhan", "Ulyanovsk", "Kirov", "Simferopol", "Minsk"].map(city => `Europe/${city}`),
  ...["Yekaterinburg", "Omsk", "Novosibirsk", "Barnaul", "Tomsk", "Novokuznetsk", "Krasnoyarsk", "Irkutsk", "Chita", "Yakutsk", "Khandyga",
    "Vladivostok", "Ust-Nera", "Magadan", "Sakhalin", "Srednekolymsk", "Kamchatka", "Anadyr",
    "Almaty", "Qyzylorda", "Qostanay", "Aqtobe", "Aqtau", "Atyrau", "Oral", "Bishkek"].map(city => `Asia/${city}`),
]);

/** Where Arabic is the language to start with. */
const ARABIC = new Set([
  ...["Riyadh", "Dubai", "Kuwait", "Qatar", "Bahrain", "Muscat", "Aden", "Baghdad", "Amman", "Beirut", "Damascus", "Gaza", "Hebron"].map(city => `Asia/${city}`),
  ...["Cairo", "Tripoli", "Tunis", "Algiers", "Casablanca", "Khartoum"].map(city => `Africa/${city}`),
]);

export function languageOf(timeZone: string | undefined): Language {
  if (timeZone === "Asia/Baku") return "az";
  if (timeZone === "Europe/Rome") return "it";
  if (timeZone !== undefined && ARABIC.has(timeZone)) return "ar";
  return timeZone !== undefined && RUSSIAN.has(timeZone) ? "ru" : "en";
}

/** The guest's own choice, otherwise the language of the country. A search engine reads from America, but the site is found in Azerbaijani. */
export function firstLanguage(): Language {
  const chosen = localStorage.getItem(LANG_KEY);
  if (chosen !== null && Object.hasOwn(LANGUAGE_NAMES, chosen)) return chosen as Language;
  return /bot|crawl|spider/i.test(navigator.userAgent) ? "az" : languageOf(Intl.DateTimeFormat().resolvedOptions().timeZone);
}
