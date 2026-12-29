import type { Language } from "./i18n.ts";

/** The days the server looked up in the calendar, apart from what the assistant says about them. */
export interface Stay {
  checkIn: string;
  checkOut: string;
  free: Record<"floor1" | "floor2" | "wholeHouse", boolean>;
  /** For all nights, in manats. Empty when booking is not turned on. */
  prices?: Partial<Record<"floor1" | "floor2" | "wholeHouse", number>>;
}
/** `text` is null when the server held the answer back. */
export interface Answer { id: string; text: string | null; stay: Stay | null }
export type Failure = "limit" | "failed";

/** The longest question the server takes. */
export const MAX_QUESTION = 500;
const CHAT_URL = `${import.meta.env?.BASE_URL ?? "/"}api/chat`;

/** Whether the owner has turned the chat on. */
export async function isChatOpen(): Promise<boolean> {
  try {
    const response = await fetch(CHAT_URL);
    return response.ok && ((await response.json()) as { enabled?: unknown }).enabled === true;
  } catch {
    return false;
  }
}

export async function ask(id: string | undefined, text: string): Promise<Answer | Failure> {
  try {
    const response = await fetch(CHAT_URL, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ id, text }),
      signal: AbortSignal.timeout(60_000),
    });
    if (response.status === 429) return "limit";
    return response.ok ? (await response.json()) as Answer : "failed";
  } catch {
    return "failed";
  }
}

/** Splits an answer so that the map can be pressed. No other address becomes a link. */
export const splitLinks = (text: string) =>
  text.split(/(https:\/\/www\.google\.com\/maps[^\s<>"]*[^\s<>".,;:!?)])/).map((part, index) => ({ part, isLink: index % 2 === 1 }));

export const chatTexts: Record<Language, {
  open: string; greeting: string; title: string; close: string; hello: string; questions: string[]; placeholder: string; send: string;
  writing: string; arrival: string; leaving: string; free: string; taken: string; whatsapp: string; whatsappDays: string; limit: string; failed: string; held: string; privacy: string;
}> = {
  az: {
    open: "Qubidən soruşun",
    greeting: "Qubi sizi salamlayır!",
    title: "Qubi",
    close: "Bağla",
    hello: "Salam, xoş gəlmisiniz! Mən Qubi, Quba Garden Resort-un süni intellekt köməkçisiyəm. İstirahətinizlə bağlı sizə necə kömək edə bilərəm?",
    questions: [
      "Bu həftəsonu boş yer var?", "8 nəfərik, hansı mərtəbə uyğundur?", "Evdə və həyətdə nə var?",
      "Bura necə gəlmək olar?", "Qışda yol açıqdır?", "Yaxınlıqda nə görmək olar?",
    ],
    placeholder: "Sualınızı yazın",
    send: "Göndər",
    writing: "Cavab yazılır",
    arrival: "Giriş",
    leaving: "Çıxış",
    free: "boşdur",
    taken: "tutulub",
    whatsapp: "WhatsApp-da ev sahibinə yazın",
    whatsappDays: "Bu günləri WhatsApp-da soruşun",
    limit: "Bu gün üçün sual sayı bitdi. WhatsApp-da yazın, ev sahibi cavab verəcək.",
    held: "Bu suala burada cavab verə bilmirəm. WhatsApp-da yazın, ev sahibi cavab verəcək.",
    failed: "Cavab gəlmədi. Bir az sonra yenidən göndərin və ya WhatsApp-da yazın.",
    privacy: "Qubi səhv edə bilər, vacib məlumatı dəqiqləşdirin. Kart və sənəd məlumatlarını paylaşmayın.",
  },
  en: {
    open: "Ask Qubi",
    greeting: "Qubi says hello!",
    title: "Qubi",
    close: "Close",
    hello: "Hello and welcome! I am Qubi, the artificial intelligence assistant of Quba Garden Resort. How may I help you with your stay?",
    questions: [
      "Is there a free place this weekend?", "We are 8, which floor suits us?", "What is in the house and the yard?",
      "How do we get there?", "Is the road open in winter?", "What is there to see nearby?",
    ],
    placeholder: "Type your question",
    send: "Send",
    writing: "Writing an answer",
    arrival: "Arrival",
    leaving: "Departure",
    free: "free",
    taken: "taken",
    whatsapp: "Write to the host on WhatsApp",
    whatsappDays: "Ask about these days on WhatsApp",
    limit: "No more questions can be asked today. Write on WhatsApp and the host will answer.",
    held: "I cannot answer this here. Write on WhatsApp and the host will answer.",
    failed: "No answer came. Send it again a little later or write on WhatsApp.",
    privacy: "Qubi can make mistakes, so please check important information. Do not share card or document details.",
  },
  ru: {
    open: "Спросить Qubi",
    greeting: "Qubi приветствует вас!",
    title: "Qubi",
    close: "Закрыть",
    hello: "Здравствуйте, добро пожаловать! Я Qubi, помощник Quba Garden Resort на основе искусственного интеллекта. Чем могу помочь с вашим отдыхом?",
    questions: [
      "Есть ли место на эти выходные?", "Нас 8, какой этаж подойдёт?", "Что есть в доме и во дворе?",
      "Как к вам доехать?", "Открыта ли дорога зимой?", "Что посмотреть рядом?",
    ],
    placeholder: "Напишите вопрос",
    send: "Отправить",
    writing: "Пишется ответ",
    arrival: "Заезд",
    leaving: "Выезд",
    free: "свободно",
    taken: "занято",
    whatsapp: "Написать хозяину в WhatsApp",
    whatsappDays: "Спросить об этих днях в WhatsApp",
    limit: "На сегодня вопросы закончились. Напишите в WhatsApp, хозяин ответит.",
    held: "Здесь я не могу на это ответить. Напишите в WhatsApp, хозяин ответит.",
    failed: "Ответ не пришёл. Отправьте ещё раз чуть позже или напишите в WhatsApp.",
    privacy: "Qubi может ошибаться, уточняйте важную информацию. Не сообщайте данные карт и документов.",
  },
  it: {
    open: "Chiedi a Qubi",
    greeting: "Qubi vi saluta!",
    title: "Qubi",
    close: "Chiudi",
    hello: "Buongiorno e benvenuti! Sono Qubi, l’assistente di Quba Garden Resort basato sull’intelligenza artificiale. Come posso aiutarvi per il vostro soggiorno?",
    questions: [
      "C’è posto questo fine settimana?", "Siamo in 8, quale piano va bene?", "Cosa c’è nella casa e nel cortile?",
      "Come si arriva?", "La strada è aperta in inverno?", "Cosa c’è da vedere nei dintorni?",
    ],
    placeholder: "Scrivete la vostra domanda",
    send: "Invia",
    writing: "Sto scrivendo la risposta",
    arrival: "Arrivo",
    leaving: "Partenza",
    free: "libero",
    taken: "occupato",
    whatsapp: "Scrivete al proprietario su WhatsApp",
    whatsappDays: "Chiedete di questi giorni su WhatsApp",
    limit: "Per oggi non si possono fare altre domande. Scrivete su WhatsApp e il proprietario risponderà.",
    held: "Qui non posso rispondere. Scrivete su WhatsApp e il proprietario risponderà.",
    failed: "La risposta non è arrivata. Riprovate tra poco o scrivete su WhatsApp.",
    privacy: "Qubi può commettere errori: verificate le informazioni importanti. Non condividete dati di carte o documenti.",
  },
  ar: {
    open: "اسأل Qubi",
    greeting: "Qubi يرحب بكم!",
    title: "Qubi",
    close: "إغلاق",
    hello: "السلام عليكم، أهلًا وسهلًا بكم! أنا Qubi، مساعد الذكاء الاصطناعي لـ Quba Garden Resort. كيف يمكنني مساعدتكم في إقامتكم؟",
    questions: [
      "هل يوجد مكان متاح نهاية هذا الأسبوع؟", "نحن 8 أشخاص، أي طابق يناسبنا؟", "ماذا يوجد في البيت والفناء؟",
      "كيف نصل إليكم؟", "هل الطريق مفتوح في الشتاء؟", "ماذا يمكن أن نرى في الجوار؟",
    ],
    placeholder: "اكتبوا سؤالكم",
    send: "إرسال",
    writing: "جارٍ كتابة الجواب",
    arrival: "الوصول",
    leaving: "المغادرة",
    free: "متاح",
    taken: "محجوز",
    whatsapp: "راسلوا صاحب البيت عبر WhatsApp",
    whatsappDays: "اسألوا عن هذه الأيام عبر WhatsApp",
    limit: "انتهى عدد الأسئلة لهذا اليوم. راسلونا عبر WhatsApp وسيجيبكم صاحب البيت.",
    held: "لا أستطيع الإجابة عن هذا السؤال هنا. راسلونا عبر WhatsApp وسيجيبكم صاحب البيت.",
    failed: "لم يصل الجواب. أعيدوا الإرسال بعد قليل أو راسلونا عبر WhatsApp.",
    privacy: "قد يخطئ Qubi، يُرجى التأكد من المعلومات المهمة. لا تشاركوا بيانات البطاقات أو الوثائق.",
  },
};
