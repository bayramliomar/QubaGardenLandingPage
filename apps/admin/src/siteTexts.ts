import { translations, type Language } from "../../web/src/i18n";
import { defaultContact, type Contact } from "../../web/src/contact";
import type { TextGroup } from "./api";

/** `all`: the same in every language. */
type TextLanguage = Language | "all";
interface LanguageInfo { id: TextLanguage; name: string }

const LANGUAGES: LanguageInfo[] = [
  { id: "az", name: "Azərbaycanca" },
  { id: "en", name: "İngiliscə" },
  { id: "ru", name: "Rusca" },
];

const EVERY_LANGUAGE: LanguageInfo[] = [{ id: "all", name: "Bütün dillərdə" }];
export const languagesOf = (group: TextGroup) => (group === "contact" ? EVERY_LANGUAGE : LANGUAGES);

/** Where the text lives in the site's own `i18n.ts`, and what the owner sees above it. */
export interface TextField { path: string; label: string }
export interface TextGroupInfo { key: TextGroup; title: string; hint: string; fields: TextField[] }

const field = (path: string, label: string): TextField => ({ path, label });

const floorFields = (floor: "floor1" | "floor2", name: string) => [
  field(`floors.${floor}.title`, `${name}: adı`),
  field(`floors.${floor}.guests`, `${name}: qonaq sayı`),
  field(`floors.${floor}.description`, `${name}: təsvir`),
  field(`floors.${floor}.amenities`, `${name}: nələr var`),
  field(`floors.${floor}.videoLabel`, `${name}: videonun üstündəki yazı`),
];

export const TEXT_GROUPS: TextGroupInfo[] = [
  { key: "contact", title: "Telefon və WhatsApp", hint: "Qonaqların zəng etdiyi və yazdığı nömrələr. Dəyişəndən sonra saytda özünüz sınayın.", fields: [
    field("contact.phone", "Zəng nömrəsi"),
    field("contact.whatsapp", "WhatsApp nömrəsi"),
  ] },
  { key: "hero", title: "Yuxarı hissə", hint: "Sayt açılanda videonun üstündə görünən yazılar.", fields: [
    field("hero.title", "Böyük başlıq"),
    field("hero.subtitle", "Başlığın altındakı mətn"),
    field("hero.location", "Yer"),
    field("hero.book", "Düymə: rezervasiya"),
    field("hero.whatsapp", "Düymə: WhatsApp"),
    field("hero.airbnb", "Düymə: Airbnb"),
  ] },
  { key: "about", title: "Haqqımızda", hint: "", fields: [
    field("about.title", "Başlıq"),
    field("about.subtitle", "Mətn"),
    ...[1, 2, 3, 4].flatMap(number => [
      field(`about.rooms.${number - 1}.name`, `${number}-ci kart: adı`),
      field(`about.rooms.${number - 1}.items`, `${number}-ci kart: nələr var`),
    ]),
    field("about.rooms.4.name", "5-ci kart: adı"),
    field("about.rooms.4.text", "5-ci kart: mətn"),
  ] },
  { key: "floors", title: "Mərtəbələr", hint: "", fields: [
    field("floors.title", "Başlıq"),
    field("floors.subtitle", "Mətn"),
    ...floorFields("floor1", "1-ci mərtəbə"),
    ...floorFields("floor2", "2-ci mərtəbə"),
  ] },
  { key: "amenities", title: "İmkanlar", hint: "", fields: [
    field("amenities.title", "Başlıq"),
    field("amenities.list", "Siyahı"),
  ] },
  { key: "whyUs", title: "Niyə bizi seçməlisiniz", hint: "", fields: [
    field("whyUs.title", "Başlıq"),
    ...[1, 2, 3, 4].flatMap(number => [
      field(`whyUs.cards.${number - 1}.title`, `${number}-ci kart: başlıq`),
      field(`whyUs.cards.${number - 1}.text`, `${number}-ci kart: mətn`),
    ]),
  ] },
  { key: "location", title: "Yer və yol", hint: "", fields: [
    field("location.title", "Başlıq"),
    field("location.address", "Ünvan"),
    field("location.directions", "Yol təsvirinin başlığı"),
    field("location.steps", "Yolun addımları"),
    field("location.note", "Yol haqqında qeyd"),
    field("location.nearby", "Yaxınlıqdakı yerlərin başlığı"),
    field("location.nearbyList", "Yaxınlıqdakı yerlər"),
    field("location.openMaps", "Düymə: xəritə"),
  ] },
  { key: "booking", title: "Rezervasiya bölməsi", hint: "Təqvimin ətrafındakı yazılar və WhatsApp-da hazır gələn mesaj.", fields: [
    field("booking.title", "Başlıq"),
    field("booking.subtitle", "Mətn"),
    field("booking.floor1", "1-ci mərtəbənin düyməsi"),
    field("booking.floor2", "2-ci mərtəbənin düyməsi"),
    field("booking.wholeHouse", "Bütün evin düyməsi"),
    field("booking.monthHint", "Rənglərin izahı"),
    field("booking.available", "Yaşıl gün"),
    field("booking.selected", "Seçilmiş gün"),
    field("booking.blocked", "Qırmızı gün"),
    field("booking.selectedFloor", "Seçilmiş mərtəbənin yazısı"),
    field("booking.checkin", "Giriş tarixi xanası"),
    field("booking.checkout", "Çıxış tarixi xanası"),
    field("booking.guests", "Qonaq sayı xanası"),
    field("booking.note", "Qeyd xanası"),
    field("booking.notePlaceholder", "Qeyd xanasının içindəki nümunə"),
    field("booking.clearDates", "Düymə: tarixləri təmizlə"),
    field("booking.calendarOnly", "Tarix seçmək barədə izah"),
    field("booking.selectDates", "Tarix seçilməyəndə"),
    field("booking.requestReady", "Tarix seçiləndə"),
    field("booking.invalidRange", "Seçilən günlər bağlı olanda"),
    field("booking.sendRequest", "Düymə: sorğu göndər"),
    field("booking.airbnbBtn", "Düymə: Airbnb"),
    field("booking.whatsappGreeting", "WhatsApp mesajı: salamlama"),
    field("booking.whatsappFloor", "WhatsApp mesajı: mərtəbə"),
    field("booking.whatsappCheckin", "WhatsApp mesajı: giriş"),
    field("booking.whatsappCheckout", "WhatsApp mesajı: çıxış"),
    field("booking.whatsappNights", "WhatsApp mesajı: gecə sayı"),
    field("booking.whatsappGuests", "WhatsApp mesajı: qonaq sayı"),
    field("booking.whatsappNote", "WhatsApp mesajı: qeyd"),
    field("booking.updated", "Təqvim yenilənəndən sonra"),
    field("booking.refreshing", "Təqvim yenilənəndə"),
    field("booking.waiting", "Təqvim gözləniləndə"),
    field("booking.feedErrorTitle", "Təqvim yüklənməyəndə: başlıq"),
    field("booking.feedErrorHint", "Təqvim yüklənməyəndə: izah"),
    field("booking.feedErrorDetails", "Təqvim yüklənməyəndə: düymə"),
  ] },
  { key: "nav", title: "Menyu", hint: "Saytın ən üstündəki sözlər.", fields: [
    field("nav.home", "Ana səhifə"),
    field("nav.about", "Haqqımızda"),
    field("nav.amenities", "İmkanlar"),
    field("nav.location", "Yer"),
    field("nav.contact", "Rezervasiya"),
    field("nav.bookNow", "Yaşıl düymə"),
  ] },
  { key: "footer", title: "Saytın aşağısı", hint: "", fields: [
    field("footer.address", "Ünvan"),
    field("footer.rights", "Hüquqlar yazısı"),
  ] },
];

export const keyOf = (language: TextLanguage, path: string) => `${language}.${path}`;

export type TextKind = "text" | "list" | "phone";
export interface BuiltInText { text: string; kind: TextKind }

/** The text the site has when the panel changed nothing. */
export function builtIn(language: TextLanguage, path: string): BuiltInText {
  if (language === "all") return { text: defaultContact[path.replace("contact.", "") as keyof Contact], kind: "phone" };
  let node: unknown = translations[language];
  for (const name of path.split(".")) node = (node as Record<string, unknown>)[name];
  return Array.isArray(node) ? { text: node.join("\n"), kind: "list" } : { text: node as string, kind: "text" };
}

/** "055 667 30 67" and "994 55…" as "+99455…"; what cannot be read is left for the server to refuse. */
function cleanPhone(text: string): string {
  const digits = text.replace(/[\s()-]/g, "").replace(/^00/, "+");
  if (/^0\d{9}$/.test(digits)) return `+994${digits.slice(1)}`;
  return /^994\d{9}$/.test(digits) ? `+${digits}` : digits;
}

/** As the server and the site read it: no stray spaces or empty lines. */
export function clean(text: string, kind: TextKind): string {
  if (kind === "phone") return cleanPhone(text);
  return kind === "list"
    ? text.split("\n").map(line => line.trim()).filter(Boolean).join("\n")
    : text.replace(/\s+/g, " ").trim();
}
