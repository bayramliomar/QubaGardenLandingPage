import type { Language } from "./i18n.ts";

/** The days the server looked up in the calendar, apart from what the assistant says about them. */
export interface Stay {
  checkIn: string;
  checkOut: string;
  free: Record<"floor1" | "floor2" | "wholeHouse", boolean>;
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
  writing: string; free: string; taken: string; whatsapp: string; whatsappDays: string; limit: string; failed: string; held: string; privacy: string;
}> = {
  az: {
    open: "Qubidən soruşun",
    greeting: "Qubi sizi salamlayır!",
    title: "Qubi",
    close: "Bağla",
    hello: "Salam, xoş gəlmisiniz! Mən Qubi, Quba Garden Resort-un rəqəmsal köməkçisiyəm. Boş günləri yoxlamaqda, ev və yol barədə suallarınızda sizə məmnuniyyətlə kömək edərəm.",
    questions: [
      "Bu həftəsonu boş yer var?", "8 nəfərik, hansı mərtəbə uyğundur?", "Evdə və həyətdə nə var?",
      "Bura necə gəlmək olar?", "Qışda yol açıqdır?", "Yaxınlıqda nə görmək olar?",
    ],
    placeholder: "Sualınızı yazın",
    send: "Göndər",
    writing: "Cavab yazılır",
    free: "boşdur",
    taken: "tutulub",
    whatsapp: "WhatsApp-da ev sahibinə yazın",
    whatsappDays: "Bu günləri WhatsApp-da soruşun",
    limit: "Bu gün üçün sual sayı bitdi. WhatsApp-da yazın, ev sahibi cavab verəcək.",
    held: "Bu suala burada cavab verə bilmirəm. WhatsApp-da yazın, ev sahibi cavab verəcək.",
    failed: "Cavab gəlmədi. Bir az sonra yenidən göndərin və ya WhatsApp-da yazın.",
    privacy: "Cavabları süni intellekt (Claude, Anthropic) yazır, səhv ola bilər. Yazışma 30 gün saxlanılır. Kart və sənəd məlumatı yazmayın.",
  },
  en: {
    open: "Ask Qubi",
    greeting: "Qubi says hello!",
    title: "Qubi",
    close: "Close",
    hello: "Hello and welcome! I am Qubi, the digital assistant of Quba Garden Resort. I will gladly check free dates for you and answer your questions about the house and the way here.",
    questions: [
      "Is there a free place this weekend?", "We are 8, which floor suits us?", "What is in the house and the yard?",
      "How do we get there?", "Is the road open in winter?", "What is there to see nearby?",
    ],
    placeholder: "Type your question",
    send: "Send",
    writing: "Writing an answer",
    free: "free",
    taken: "taken",
    whatsapp: "Write to the host on WhatsApp",
    whatsappDays: "Ask about these days on WhatsApp",
    limit: "No more questions can be asked today. Write on WhatsApp and the host will answer.",
    held: "I cannot answer this here. Write on WhatsApp and the host will answer.",
    failed: "No answer came. Send it again a little later or write on WhatsApp.",
    privacy: "Answers are written by artificial intelligence (Claude, Anthropic) and can be wrong. The chat is kept for 30 days. Do not write card or document details.",
  },
  ru: {
    open: "Спросить Qubi",
    greeting: "Qubi приветствует вас!",
    title: "Qubi",
    close: "Закрыть",
    hello: "Здравствуйте, добро пожаловать! Я Qubi, цифровой помощник Quba Garden Resort. С удовольствием проверю свободные даты и отвечу на вопросы о доме и дороге.",
    questions: [
      "Есть ли место на эти выходные?", "Нас 8, какой этаж подойдёт?", "Что есть в доме и во дворе?",
      "Как к вам доехать?", "Открыта ли дорога зимой?", "Что посмотреть рядом?",
    ],
    placeholder: "Напишите вопрос",
    send: "Отправить",
    writing: "Пишется ответ",
    free: "свободно",
    taken: "занято",
    whatsapp: "Написать хозяину в WhatsApp",
    whatsappDays: "Спросить об этих днях в WhatsApp",
    limit: "На сегодня вопросы закончились. Напишите в WhatsApp, хозяин ответит.",
    held: "Здесь я не могу на это ответить. Напишите в WhatsApp, хозяин ответит.",
    failed: "Ответ не пришёл. Отправьте ещё раз чуть позже или напишите в WhatsApp.",
    privacy: "Ответы пишет искусственный интеллект (Claude, Anthropic), возможны ошибки. Переписка хранится 30 дней. Не пишите данные карт и документов.",
  },
  it: {
    open: "Chiedi a Qubi",
    greeting: "Qubi vi saluta!",
    title: "Qubi",
    close: "Chiudi",
    hello: "Buongiorno e benvenuti! Sono Qubi, l’assistente digitale di Quba Garden Resort. Sarò lieto di verificare le date libere e di rispondere alle vostre domande sulla casa e su come arrivare.",
    questions: [
      "C’è posto questo fine settimana?", "Siamo in 8, quale piano va bene?", "Cosa c’è nella casa e nel cortile?",
      "Come si arriva?", "La strada è aperta in inverno?", "Cosa c’è da vedere nei dintorni?",
    ],
    placeholder: "Scrivete la vostra domanda",
    send: "Invia",
    writing: "Sto scrivendo la risposta",
    free: "libero",
    taken: "occupato",
    whatsapp: "Scrivete al proprietario su WhatsApp",
    whatsappDays: "Chiedete di questi giorni su WhatsApp",
    limit: "Per oggi non si possono fare altre domande. Scrivete su WhatsApp e il proprietario risponderà.",
    held: "Qui non posso rispondere. Scrivete su WhatsApp e il proprietario risponderà.",
    failed: "La risposta non è arrivata. Riprovate tra poco o scrivete su WhatsApp.",
    privacy: "Le risposte sono scritte dall’intelligenza artificiale (Claude, Anthropic) e possono contenere errori. La chat è conservata per 30 giorni. Non scrivete dati di carte o documenti.",
  },
};
