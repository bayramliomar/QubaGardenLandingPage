import type { Language } from "./i18n.ts";

export const TOPICS = ["rental", "digital", "together"] as const;
export type Topic = (typeof TOPICS)[number];

interface PartnershipTexts {
  /** The strip on the main page. */
  question: string; invitation: string; open: string;
  title: string; lead: string; back: string; choose: string;
  topics: Record<Topic, { title: string; text: string; items: readonly string[] }>;
  name: string; offer: string; offerHint: string; send: string; sendHint: string;
  email: string; emailHint: string; sendMail: string; sending: string; sent: string; limit: string; failed: string;
  /** The words of the WhatsApp message. */
  greeting: string; topic: string;
}

export const partnershipTexts: Record<Language, PartnershipTexts> = {
  az: {
    question: "Əməkdaşlıq etmək istəyirsiniz?",
    invitation: "Kirayə evlər, saytlar və birgə işlər üzrə təkliflərə açığıq.",
    open: "Ətraflı",
    title: "Əməkdaşlıq",
    lead: "Mövzunu seçin və təklifinizi yazın. Mesajınız birbaşa ev sahibinə çatacaq.",
    back: "Ana səhifə",
    choose: "Mövzunu seçin",
    topics: {
      rental: {
        title: "Kirayə evinizi inkişaf etdirək",
        text: "Kirayə evi olan və qazancını artırmaq istəyən ev sahibləri üçün.",
        items: ["Eviniz üçün hədəflər və addım-addım plan", "Airbnb, Booking.com və VRBO elanlarının qurulması", "Qiymət və boş günlər üzrə məsləhət"],
      },
      digital: {
        title: "Sayt və proqramlar",
        text: "Öz saytı və işini asanlaşdıran proqramı olsun istəyənlər üçün.",
        items: ["Saytın hazırlanması", "Platformalarla birləşən rezervasiya təqvimi", "Qonaqların suallarına cavab verən çat köməkçisi"],
      },
      together: {
        title: "Bizim evlə əməkdaşlıq",
        text: "Quba Garden Resort ilə birgə işləmək istəyənlər üçün.",
        items: ["Qonaq gətirin, razılaşdığımız payı alın", "Öz təklifinizi verin"],
      },
    },
    name: "Adınız",
    offer: "Təklifiniz",
    offerHint: "Nə təklif edirsiniz və ya nəyə ehtiyacınız var?",
    send: "WhatsApp-da göndər",
    sendHint: "WhatsApp hazır mesajla açılacaq, göndərməzdən əvvəl ona baxa bilərsiniz.",
    email: "E-poçtunuz",
    emailHint: "Yalnız maillə göndərəndə lazımdır, cavab bu ünvana gələcək.",
    sendMail: "Maillə göndər",
    sending: "Göndərilir",
    sent: "Təklifiniz göndərildi. Cavab e-poçtunuza gələcək.",
    limit: "Bu gün üçün mesaj sayı bitdi. WhatsApp-da yazın.",
    failed: "Göndərmək alınmadı. E-poçtunuzu yoxlayın və ya WhatsApp-da yazın.",
    greeting: "Salam! Əməkdaşlıq barədə yazıram.",
    topic: "Mövzu",
  },
  en: {
    question: "Would you like to work with us?",
    invitation: "We are open to offers about holiday homes, websites and joint work.",
    open: "Learn more",
    title: "Partnership",
    lead: "Choose a topic and write your offer. Your message goes straight to the host.",
    back: "Home page",
    choose: "Choose a topic",
    topics: {
      rental: {
        title: "Let your holiday home grow",
        text: "For owners who rent out a house and want to earn more from it.",
        items: ["Goals and a step-by-step plan for your house", "Listings on Airbnb, Booking.com and VRBO", "Advice on prices and free days"],
      },
      digital: {
        title: "Websites and software",
        text: "For those who want their own website and software that makes the work easier.",
        items: ["A website made for you", "A booking calendar joined with the platforms", "A chat assistant that answers guests"],
      },
      together: {
        title: "Work with our house",
        text: "For those who want to work together with Quba Garden Resort.",
        items: ["Bring guests and receive the share we agree on", "Suggest an idea of your own"],
      },
    },
    name: "Your name",
    offer: "Your offer",
    offerHint: "What do you offer, or what do you need?",
    send: "Send on WhatsApp",
    sendHint: "WhatsApp opens with the message ready, and you can read it before sending.",
    email: "Your email",
    emailHint: "Needed only for sending by email. The reply will come to this address.",
    sendMail: "Send by email",
    sending: "Sending",
    sent: "Your offer has been sent. The reply will come to your email.",
    limit: "No more messages can be sent today. Please write on WhatsApp.",
    failed: "The message was not sent. Check your email address or write on WhatsApp.",
    greeting: "Hello! I am writing about a partnership.",
    topic: "Topic",
  },
  ru: {
    question: "Хотите сотрудничать с нами?",
    invitation: "Мы открыты для предложений по аренде домов, сайтам и совместной работе.",
    open: "Подробнее",
    title: "Сотрудничество",
    lead: "Выберите тему и напишите своё предложение. Сообщение придёт прямо хозяину дома.",
    back: "Главная страница",
    choose: "Выберите тему",
    topics: {
      rental: {
        title: "Развитие вашего дома для аренды",
        text: "Для владельцев, которые сдают дом и хотят зарабатывать на нём больше.",
        items: ["Цели и пошаговый план для вашего дома", "Объявления на Airbnb, Booking.com и VRBO", "Советы по ценам и свободным дням"],
      },
      digital: {
        title: "Сайты и программы",
        text: "Для тех, кому нужен свой сайт и программа, которая облегчает работу.",
        items: ["Создание сайта", "Календарь бронирования, связанный с платформами", "Чат-помощник, который отвечает гостям"],
      },
      together: {
        title: "Сотрудничество с нашим домом",
        text: "Для тех, кто хочет работать вместе с Quba Garden Resort.",
        items: ["Приводите гостей и получайте оговорённую долю", "Предложите свою идею"],
      },
    },
    name: "Ваше имя",
    offer: "Ваше предложение",
    offerHint: "Что вы предлагаете или что вам нужно?",
    send: "Отправить в WhatsApp",
    sendHint: "WhatsApp откроется с готовым сообщением, перед отправкой его можно прочитать.",
    email: "Ваша эл. почта",
    emailHint: "Нужна только для отправки по почте, ответ придёт на этот адрес.",
    sendMail: "Отправить по почте",
    sending: "Отправляется",
    sent: "Ваше предложение отправлено. Ответ придёт на вашу почту.",
    limit: "На сегодня лимит сообщений исчерпан. Напишите в WhatsApp.",
    failed: "Отправить не удалось. Проверьте адрес почты или напишите в WhatsApp.",
    greeting: "Здравствуйте! Пишу по поводу сотрудничества.",
    topic: "Тема",
  },
  it: {
    question: "Volete collaborare con noi?",
    invitation: "Siamo aperti a proposte su case vacanza, siti web e lavori in comune.",
    open: "Scopri di più",
    title: "Collaborazione",
    lead: "Scegliete un argomento e scrivete la vostra proposta. Il messaggio arriva direttamente al proprietario.",
    back: "Pagina principale",
    choose: "Scegliete un argomento",
    topics: {
      rental: {
        title: "Facciamo crescere la vostra casa vacanza",
        text: "Per i proprietari che affittano una casa e vogliono guadagnare di più.",
        items: ["Obiettivi e un piano passo dopo passo per la vostra casa", "Annunci su Airbnb, Booking.com e VRBO", "Consigli su prezzi e giorni liberi"],
      },
      digital: {
        title: "Siti e programmi",
        text: "Per chi desidera un proprio sito e un programma che semplifichi il lavoro.",
        items: ["Creazione del sito", "Calendario delle prenotazioni collegato alle piattaforme", "Un assistente in chat che risponde agli ospiti"],
      },
      together: {
        title: "Collaborare con la nostra casa",
        text: "Per chi vuole lavorare insieme a Quba Garden Resort.",
        items: ["Portate ospiti e ricevete la quota concordata", "Proponete una vostra idea"],
      },
    },
    name: "Il vostro nome",
    offer: "La vostra proposta",
    offerHint: "Che cosa proponete o di che cosa avete bisogno?",
    send: "Invia su WhatsApp",
    sendHint: "WhatsApp si apre con il messaggio pronto: potete leggerlo prima di inviarlo.",
    email: "La vostra e-mail",
    emailHint: "Serve solo per l’invio via e-mail: la risposta arriverà a questo indirizzo.",
    sendMail: "Invia via e-mail",
    sending: "Invio in corso",
    sent: "La vostra proposta è stata inviata. La risposta arriverà alla vostra e-mail.",
    limit: "Per oggi non si possono inviare altri messaggi. Scrivete su WhatsApp.",
    failed: "Invio non riuscito. Controllate l’indirizzo e-mail o scrivete su WhatsApp.",
    greeting: "Buongiorno! Scrivo per una collaborazione.",
    topic: "Argomento",
  },
  ar: {
    question: "هل ترغبون في التعاون معنا؟",
    invitation: "نرحب بالعروض المتعلقة ببيوت العطلات والمواقع الإلكترونية والعمل المشترك.",
    open: "المزيد",
    title: "التعاون",
    lead: "اختاروا الموضوع واكتبوا عرضكم. تصل رسالتكم مباشرة إلى صاحب البيت.",
    back: "الصفحة الرئيسية",
    choose: "اختاروا الموضوع",
    topics: {
      rental: {
        title: "تطوير بيت العطلات الخاص بكم",
        text: "لأصحاب البيوت المؤجَّرة الذين يرغبون في زيادة دخلهم.",
        items: ["أهداف وخطة خطوة بخطوة لبيتكم", "إعداد الإعلانات على Airbnb وBooking.com وVRBO", "نصائح حول الأسعار والأيام المتاحة"],
      },
      digital: {
        title: "المواقع والبرامج",
        text: "لمن يرغب في موقع خاص به وبرنامج يسهّل عمله.",
        items: ["تصميم الموقع الإلكتروني", "تقويم حجوزات مرتبط بالمنصات", "مساعد دردشة يجيب عن أسئلة الضيوف"],
      },
      together: {
        title: "التعاون مع بيتنا",
        text: "لمن يرغب في العمل مع Quba Garden Resort.",
        items: ["أحضروا ضيوفًا واحصلوا على الحصة المتفق عليها", "اقترحوا فكرتكم الخاصة"],
      },
    },
    name: "الاسم",
    offer: "عرضكم",
    offerHint: "ماذا تعرضون أو إلى ماذا تحتاجون؟",
    send: "إرسال عبر WhatsApp",
    sendHint: "سيُفتح WhatsApp والرسالة جاهزة، ويمكنكم قراءتها قبل الإرسال.",
    email: "بريدكم الإلكتروني",
    emailHint: "مطلوب فقط للإرسال بالبريد، وسيصل الرد إلى هذا العنوان.",
    sendMail: "إرسال بالبريد الإلكتروني",
    sending: "جارٍ الإرسال",
    sent: "تم إرسال عرضكم. سيصل الرد إلى بريدكم الإلكتروني.",
    limit: "انتهى عدد الرسائل المتاح لهذا اليوم. اكتبوا عبر WhatsApp.",
    failed: "تعذّر الإرسال. تحققوا من عنوان بريدكم أو اكتبوا عبر WhatsApp.",
    greeting: "السلام عليكم! أكتب إليكم بخصوص التعاون.",
    topic: "الموضوع",
  },
};

/** Nothing is kept: what was written goes only into this link. */
export function partnershipLink(whatsappUrl: string, lang: Language, topic: Topic, name: string, offer: string): string {
  const t = partnershipTexts[lang];
  const lines = [t.greeting, `${t.topic}: ${t.topics[topic].title}`, `${t.name}: ${name.trim()}`, `${t.offer}: ${offer.trim()}`];
  return `${whatsappUrl}?text=${encodeURIComponent(lines.join("\n"))}`;
}

const OFFER_URL = `${import.meta.env?.BASE_URL ?? "/"}api/offer`;

/** Whether the server can send mail. The address it goes to is known only there. */
export async function isMailOpen(): Promise<boolean> {
  try {
    const response = await fetch(OFFER_URL);
    return response.ok && ((await response.json()) as { enabled?: unknown }).enabled === true;
  } catch {
    return false;
  }
}

export type MailResult = "sent" | "limit" | "failed";

export async function mailOffer(offer: { topic: Topic; name: string; email: string; text: string }): Promise<MailResult> {
  try {
    const response = await fetch(OFFER_URL, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(offer),
      signal: AbortSignal.timeout(30_000),
    });
    if (response.status === 429) return "limit";
    return response.ok ? "sent" : "failed";
  } catch {
    return "failed";
  }
}
