import { translations, type Language } from "../../web/src/i18n";
import { defaultContact, type Contact } from "../../web/src/contact";
import { ROOMS } from "../../web/src/houseLabels";
import { t, type Text } from "./i18n";
import type { TextGroup } from "./api";

/** `all`: the same in every language. */
type TextLanguage = Language | "all";
interface LanguageInfo { id: TextLanguage; name: Text }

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

const field = (path: string, ...label: Text[]): TextField => ({ path, label: label.map(part => t(part)).join(": ") });

const card = (path: string, number: number, part: Text): TextField =>
  ({ path, label: `${t("Kart {number}", { number })}: ${t(part)}` });

const room = (floor: "floor1" | "floor2", index: number, name: Text, part: "adı" | "nələr var"): TextField => ({
  path: `floors.${floor}.rooms.${index}.${part === "adı" ? "name" : "items"}`,
  label: `${t(name)}: ${t("Otaq {number}", { number: index + 1 })}: ${t(part)}`,
});

const floorFields = (floor: "floor1" | "floor2", name: Text) => [
  field(`floors.${floor}.title`, name, "adı"),
  field(`floors.${floor}.guests`, name, "qonaq sayı"),
  field(`floors.${floor}.summary`, name, "otaqların sayı"),
  ...translations.az.floors[floor].rooms.flatMap((_, index) => [
    room(floor, index, name, "adı"),
    room(floor, index, name, "nələr var"),
  ]),
  field(`floors.${floor}.amenities`, name, "başqa nələr var"),
  field(`floors.${floor}.videoLabel`, name, "videonun üstündəki yazı"),
];

const MODEL_NAMES: [name: keyof typeof translations.az.floors.model, label: Text][] = [
  ["entrance", "giriş qapısı"], ["spare", "əlavə qapı"], ["kitchen", "mətbəx"],
  ["gazebo", "besedka"], ["table", "açıq oturacaq"], ["stream", "arx"], ["road", "yol"], ["yard", "həyətin girişi"],
  ["park", "park"], ["resort", "məstdərgah"], ["waterfall", "şəlalə"],
  ["winter", "qış"], ["spring", "yaz"], ["summer", "yay"], ["autumn", "payız"],
  ["toHouse", "evə aparan düymə"], ["toYard", "həyətə aparan düymə"], ["toGazebo", "besedkaya aparan düymə"], ["toRooms", "otaqlara aparan düymə"],
  ["rotate", "fırladan düymə"], ["walk", "gəzdirən düymə"], ["mouseHint", "kompüterdə göstəriş"], ["touchHint", "telefonda göstəriş"],
  ["note", "modelin altındakı qeyd"],
];

const MODEL_PATH = "floors.model.";
/** Texts that stand only on the 3D house, so they are changed next to it. */
export const isOnlyOnModel = (path: string) => path.startsWith(MODEL_PATH);
/** Everything written on the 3D house: its own names, and the names of the floors and rooms. */
export const isOnModel = (path: string) => isOnlyOnModel(path) || /^floors\.floor[12]\.(title|guests)$/.test(path)
  || ROOMS.some(({ floor, room: index }) => path === `floors.${floor}.rooms.${index}.name`);

/** Named in the panel's language of the moment. */
export const textGroups = (): TextGroupInfo[] => [
  { key: "contact", title: t("Telefon və WhatsApp"), hint: t("Qonaqların zəng etdiyi və yazdığı nömrələr. Dəyişəndən sonra saytda özünüz sınayın."), fields: [
    field("contact.phone", "Zəng nömrəsi"),
    field("contact.whatsapp", "WhatsApp nömrəsi"),
  ] },
  { key: "hero", title: t("Yuxarı hissə"), hint: t("Sayt açılanda videonun üstündə görünən yazılar."), fields: [
    field("hero.title", "Böyük başlıq"),
    field("hero.subtitle", "Başlığın altındakı mətn"),
    field("hero.location", "Yer"),
    field("hero.book", "Düymə", "rezervasiya"),
    { path: "hero.whatsapp", label: `${t("Düymə")}: WhatsApp` },
    { path: "hero.airbnb", label: `${t("Düymə")}: Airbnb` },
  ] },
  { key: "about", title: t("Haqqımızda"), hint: "", fields: [
    field("about.title", "Başlıq"),
    field("about.subtitle", "Mətn"),
    ...[1, 2, 3, 4].flatMap(number => [
      card(`about.rooms.${number - 1}.name`, number, "adı"),
      card(`about.rooms.${number - 1}.items`, number, "nələr var"),
    ]),
    card("about.rooms.4.name", 5, "adı"),
    card("about.rooms.4.text", 5, "mətn"),
  ] },
  { key: "floors", title: t("Mərtəbələr"), hint: "", fields: [
    field("floors.title", "Başlıq"),
    field("floors.subtitle", "Mətn"),
    ...floorFields("floor1", "1-ci mərtəbə"),
    ...floorFields("floor2", "2-ci mərtəbə"),
    field("floors.whole.title", "Bütöv ev", "adı"),
    field("floors.whole.total", "Bütöv ev", "cəmin başlığı"),
    field("floors.whole.guests", "Bütöv ev", "qonaq sayı"),
    field("floors.whole.summary", "Bütöv ev", "otaqların sayı"),
    field("floors.whole.beds", "Bütöv ev", "çarpayıların sayı"),
    ...MODEL_NAMES.map(([name, label]) => field(`floors.model.${name}`, "3D ev", label)),
  ] },
  { key: "amenities", title: t("İmkanlar"), hint: "", fields: [
    field("amenities.title", "Başlıq"),
    field("amenities.list", "Siyahı"),
  ] },
  { key: "whyUs", title: t("Niyə bizi seçməlisiniz"), hint: "", fields: [
    field("whyUs.title", "Başlıq"),
    ...[1, 2, 3, 4].flatMap(number => [
      card(`whyUs.cards.${number - 1}.title`, number, "başlıq"),
      card(`whyUs.cards.${number - 1}.text`, number, "mətn"),
    ]),
  ] },
  { key: "location", title: t("Yer və yol"), hint: "", fields: [
    field("location.title", "Başlıq"),
    field("location.address", "Ünvan"),
    field("location.directions", "Yol təsvirinin başlığı"),
    field("location.steps", "Yolun addımları"),
    field("location.note", "Yol haqqında qeyd"),
    field("location.nearby", "Yaxınlıqdakı yerlərin başlığı"),
    field("location.nearbyList", "Yaxınlıqdakı yerlər"),
    field("location.openMaps", "Düymə", "xəritə"),
  ] },
  { key: "booking", title: t("Rezervasiya bölməsi"), hint: t("Təqvimin ətrafındakı yazılar və WhatsApp-da hazır gələn mesaj."), fields: [
    field("booking.title", "Başlıq"),
    field("booking.subtitle", "Mətn"),
    field("booking.floor1", "1-ci mərtəbənin düyməsi"),
    field("booking.floor2", "2-ci mərtəbənin düyməsi"),
    field("booking.wholeHouse", "Bütün evin düyməsi"),
    field("booking.available", "Yaşıl gün"),
    field("booking.selected", "Seçilmiş gün"),
    field("booking.blocked", "Qırmızı gün"),
    field("booking.selectedFloor", "Seçilmiş mərtəbənin yazısı"),
    field("booking.checkin", "Giriş tarixi xanası"),
    field("booking.checkout", "Çıxış tarixi xanası"),
    field("booking.guests", "Qonaq sayı xanası"),
    field("booking.note", "Qeyd xanası"),
    field("booking.notePlaceholder", "Qeyd xanasının içindəki nümunə"),
    field("booking.clearDates", "Düymə", "tarixləri təmizlə"),
    field("booking.selectDates", "Tarix seçilməyəndə"),
    field("booking.invalidRange", "Seçilən günlər bağlı olanda"),
    field("booking.sendRequest", "Düymə", "sorğu göndər"),
    field("booking.whatsappGreeting", "WhatsApp mesajı", "salamlama"),
    field("booking.whatsappFloor", "WhatsApp mesajı", "mərtəbə"),
    field("booking.whatsappCheckin", "WhatsApp mesajı", "giriş"),
    field("booking.whatsappCheckout", "WhatsApp mesajı", "çıxış"),
    field("booking.whatsappNights", "WhatsApp mesajı", "gecə sayı"),
    field("booking.whatsappGuests", "WhatsApp mesajı", "qonaq sayı"),
    field("booking.whatsappNote", "WhatsApp mesajı", "qeyd"),
    field("booking.updated", "Təqvim yenilənəndən sonra"),
    field("booking.refreshing", "Təqvim yenilənəndə"),
    field("booking.waiting", "Təqvim gözləniləndə"),
    field("booking.feedErrorTitle", "Təqvim yüklənməyəndə", "başlıq"),
    field("booking.feedErrorHint", "Təqvim yüklənməyəndə", "izah"),
    field("booking.feedErrorDetails", "Təqvim yüklənməyəndə", "düymə"),
  ] },
  { key: "nav", title: t("Menyu"), hint: t("Saytın ən üstündəki sözlər."), fields: [
    field("nav.home", "Ana səhifə"),
    field("nav.floors", "Evimiz"),
    field("nav.about", "Haqqımızda"),
    field("nav.amenities", "İmkanlar"),
    field("nav.location", "Yer"),
    field("nav.contact", "Rezervasiya"),
    field("nav.bookNow", "Yaşıl düymə"),
  ] },
  { key: "footer", title: t("Saytın aşağısı"), hint: "", fields: [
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
