import type { Stay } from "./chat.ts";
import type { Language } from "./i18n.ts";

export type Unit = keyof Stay["free"];

/** What the server knows about a request. `account` is there only while the days are held. */
export interface Booking {
  id: string;
  number: number;
  status: "waiting" | "expired" | "confirmed";
  total: number;
  deposit: number;
  account: string | null;
  secondsLeft: number;
  saidPaid: boolean;
}
export interface BookingWish { conversation?: string; checkIn: string; checkOut: string; unit: Unit; guests: number; name: string; phone: string; total: number }
export type BookingFailure = "changed" | "limit" | "invalid" | "failed";

/** The server refuses more guests than this. */
export const MAX_GUESTS: Record<Unit, number> = { floor1: 6, floor2: 8, wholeHouse: 14 };
const BOOKINGS_URL = `${import.meta.env?.BASE_URL ?? "/"}api/bookings`;

async function call(path: string, body?: BookingWish | null): Promise<Booking | BookingFailure> {
  try {
    const response = await fetch(`${BOOKINGS_URL}${path}`, {
      ...(body !== undefined && { method: "POST" }),
      ...(body && { headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) }),
      signal: AbortSignal.timeout(20_000),
    });
    if (response.ok) return (await response.json()) as Booking;
    return ({ 400: "invalid", 409: "changed", 429: "limit" } as Record<number, BookingFailure>)[response.status] ?? "failed";
  } catch {
    return "failed";
  }
}

export const book = (wish: BookingWish) => call("", wish);
export const readBooking = (id: string) => call(`/${id}`);
export const sayPaid = (id: string) => call(`/${id}/paid`, null);

/** 754 seconds are "12:34". */
export const clock = (seconds: number) => `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;

export const bookingTexts: Record<Language, {
  book: string; unit: string; guests: string; name: string; phone: string; total: string; submit: string; use: string;
  number: string; deposit: string; account: string; hold: string; paid: string; told: string; confirmed: string; expired: string;
} & Record<BookingFailure, string>> = {
  az: {
    book: "Rezerv et", unit: "Hansı hissə", guests: "Qonaq sayı", name: "Adınız", phone: "Telefon nömrəniz", total: "Cəmi", submit: "Günləri mənim üçün saxla",
    use: "Ad və telefonunuz yalnız ev sahibinə göndərilir.",
    number: "İstəyinizin nömrəsi", deposit: "Beh", account: "Hesab",
    hold: "Behi 15 dəqiqə ərzində göndərin, əks halda günlər yenidən boşalacaq.", paid: "Göndərdim",
    told: "Ev sahibinə xəbər verildi. Behi yoxlayıb təsdiqləyəcək.", confirmed: "Rezervasiyanız təsdiqləndi. Sizi gözləyirik!",
    expired: "Vaxt bitdi, günlər artıq saxlanılmır. Behi göndərmisinizsə, istəyin nömrəsini WhatsApp-da yazın.",
    changed: "Bu günlər və ya qiymət indicə dəyişib. Qubidən yenidən soruşun.", limit: "Bu gün üçün istək sayı bitdi. WhatsApp-da yazın.",
    invalid: "Adı, telefon nömrəsini və qonaq sayını yoxlayın.", failed: "Alınmadı. Bir az sonra yenidən yoxlayın və ya WhatsApp-da yazın.",
  },
  en: {
    book: "Book", unit: "Which part", guests: "Number of guests", name: "Your name", phone: "Your phone number", total: "Total", submit: "Hold the days for me",
    use: "Your name and phone number are sent only to the host.",
    number: "Your request number", deposit: "Deposit", account: "Account",
    hold: "Send the deposit within 15 minutes, otherwise the days become free again.", paid: "I have sent it",
    told: "The host has been told and will check the deposit and confirm.", confirmed: "Your booking is confirmed. We look forward to seeing you!",
    expired: "The time is up and the days are no longer held. If you have sent the deposit, write the request number on WhatsApp.",
    changed: "These days or the price have just changed. Ask Qubi again.", limit: "No more requests can be made today. Write on WhatsApp.",
    invalid: "Check the name, phone number and number of guests.", failed: "It did not work. Try again a little later or write on WhatsApp.",
  },
  ru: {
    book: "Забронировать", unit: "Какая часть", guests: "Количество гостей", name: "Ваше имя", phone: "Ваш номер телефона", total: "Итого", submit: "Сохранить дни за мной",
    use: "Имя и телефон отправляются только хозяину.",
    number: "Номер вашей заявки", deposit: "Задаток", account: "Счёт",
    hold: "Отправьте задаток в течение 15 минут, иначе дни снова станут свободными.", paid: "Я отправил(а)",
    told: "Хозяин получил сообщение. Он проверит задаток и подтвердит бронь.", confirmed: "Ваша бронь подтверждена. Ждём вас!",
    expired: "Время вышло, дни больше не удерживаются. Если вы отправили задаток, напишите номер заявки в WhatsApp.",
    changed: "Эти дни или цена только что изменились. Спросите Qubi ещё раз.", limit: "На сегодня заявки закончились. Напишите в WhatsApp.",
    invalid: "Проверьте имя, номер телефона и количество гостей.", failed: "Не получилось. Попробуйте чуть позже или напишите в WhatsApp.",
  },
  it: {
    book: "Prenota", unit: "Quale parte", guests: "Numero di ospiti", name: "Il vostro nome", phone: "Il vostro numero di telefono", total: "Totale", submit: "Tenete i giorni per me",
    use: "Nome e telefono vengono inviati solo al proprietario.",
    number: "Numero della richiesta", deposit: "Caparra", account: "Conto",
    hold: "Inviate la caparra entro 15 minuti, altrimenti i giorni tornano liberi.", paid: "L’ho inviata",
    told: "Il proprietario è stato avvisato: controllerà la caparra e confermerà.", confirmed: "La prenotazione è confermata. Vi aspettiamo!",
    expired: "Il tempo è scaduto e i giorni non sono più riservati. Se avete inviato la caparra, scrivete il numero della richiesta su WhatsApp.",
    changed: "Questi giorni o il prezzo sono appena cambiati. Chiedete di nuovo a Qubi.", limit: "Per oggi non si possono fare altre richieste. Scrivete su WhatsApp.",
    invalid: "Controllate il nome, il telefono e il numero di ospiti.", failed: "Non ha funzionato. Riprovate tra poco o scrivete su WhatsApp.",
  },
  ar: {
    book: "احجز", unit: "أي قسم", guests: "عدد الضيوف", name: "اسمكم", phone: "رقم هاتفكم", total: "المجموع", submit: "احتفظوا بالأيام لي",
    use: "يُرسل الاسم ورقم الهاتف إلى صاحب البيت فقط.",
    number: "رقم طلبكم", deposit: "العربون", account: "الحساب",
    hold: "أرسلوا العربون خلال 15 دقيقة، وإلا ستصبح الأيام متاحة من جديد.", paid: "أرسلتُ العربون",
    told: "تم إبلاغ صاحب البيت، وسيتحقق من العربون ويؤكد الحجز.", confirmed: "تم تأكيد حجزكم. نحن في انتظاركم!",
    expired: "انتهى الوقت ولم تعد الأيام محجوزة لكم. إذا أرسلتم العربون فاكتبوا رقم الطلب عبر WhatsApp.",
    changed: "تغيّرت هذه الأيام أو السعر للتو. اسألوا Qubi مرة أخرى.", limit: "انتهى عدد الطلبات لهذا اليوم. راسلونا عبر WhatsApp.",
    invalid: "تحققوا من الاسم ورقم الهاتف وعدد الضيوف.", failed: "لم تنجح العملية. حاولوا بعد قليل أو راسلونا عبر WhatsApp.",
  },
};
