import type { Language } from "./i18n.ts";

export const PARTS = ["chat", "visits", "booking", "browser", "companies", "rights"] as const;
export type Part = (typeof PARTS)[number];

interface PrivacyTexts {
  title: string; lead: string; back: string;
  parts: Record<Part, { title: string; items: readonly string[] }>;
  ask: string;
  updated: string;
}

/** The server deletes chats and addresses after this many days: `Conversation.Lifetime` and `SiteVisit.AddressLifetime`. */
export const KEPT_DAYS = 30;
/** Change it together with the texts. */
export const UPDATED = "27.12.2026";

/** Only what the code really does. Something new that is kept or sent to another company must be written here first. */
export const privacyTexts: Record<Language, PrivacyTexts> = {
  az: {
    title: "Məxfilik",
    lead: "Saytdan istifadə edəndə haqqınızda nə saxlanılır, nə qədər qalır və kim görür.",
    back: "Ana səhifə",
    parts: {
      chat: {
        title: "Qubi ilə yazışma",
        items: [
          "Qubinin cavablarını süni intellekt hazırlayır: Anthropic şirkətinin Claude modeli.",
          "Cavab vermək üçün yazışmanız Anthropic-ə göndərilir. Orada bu şirkətin öz məxfilik qaydaları keçərlidir.",
          "Yazışma və IP ünvanınız serverimizdə 30 gün saxlanılır, sonra silinir. Yazışmanı ev sahibi oxuya bilər.",
          "Çatda kart, sənəd və sağlamlıq məlumatı yazmayın.",
        ],
      },
      visits: {
        title: "Saytın statistikası",
        items: [
          "Hansı ölkədən girildiyini, hansı bölmələrə baxıldığını, hansı düymələrə basıldığını və saytda keçən vaxtı sayırıq.",
          "Adınızı bilmirik. IP ünvanınız 30 gündən sonra silinir, rəqəmlər qalır.",
          "Statistikanı reklam şirkətlərinə vermirik.",
        ],
      },
      booking: {
        title: "Rezervasiya və təkliflər",
        items: [
          "Formaya yazdıqlarınız saytda saxlanılmır. Onlar WhatsApp mesajına çevrilir və yalnız siz göndərəndə ev sahibinə çatır.",
          "Airbnb, Booking.com və VRBO-dan edilən rezervasiyada həmin saytların qaydaları keçərlidir.",
        ],
      },
      browser: {
        title: "Brauzerinizdə saxlanılanlar",
        items: ["Yalnız seçdiyiniz dil və saytın şəkil siyahısı saxlanılır ki, sayt növbəti dəfə tez açılsın. Bunları brauzerin ayarlarından silə bilərsiniz."],
      },
      companies: {
        title: "Saytın işləməsinə kömək edən şirkətlər",
        items: ["Sayt Vercel və Cloudflare üzərindən açılır, şriftlər və xəritə Google-dan yüklənir. Səhifə açılanda bu şirkətlər IP ünvanınızı görür. Xəritə Google-un öz qaydaları ilə işləyir."],
      },
      rights: {
        title: "Məlumatınızı görmək və ya silmək",
        items: ["Haqqınızda nə saxladığımızı soruşa və ya silinməsini istəyə bilərsiniz. Bizə WhatsApp-da yazın."],
      },
    },
    ask: "WhatsApp-da yazın",
    updated: "Son dəyişiklik",
  },
  en: {
    title: "Privacy",
    lead: "What is kept about you when you use this site, for how long, and who sees it.",
    back: "Home",
    parts: {
      chat: {
        title: "Chatting with Qubi",
        items: [
          "Qubi's answers are written by artificial intelligence: the Claude model made by Anthropic.",
          "To get an answer, your chat is sent to Anthropic, where that company's own privacy rules apply.",
          "The chat and your IP address are kept on our server for 30 days and then deleted. The host can read the chat.",
          "Please do not write card, document or health details in the chat.",
        ],
      },
      visits: {
        title: "Site statistics",
        items: [
          "We count which country a visit comes from, which sections are viewed, which buttons are pressed and how long the visit lasts.",
          "We do not know your name. Your IP address is deleted after 30 days; the numbers stay.",
          "We do not give the statistics to advertising companies.",
        ],
      },
      booking: {
        title: "Bookings and offers",
        items: [
          "What you write in a form is not kept on the site. It becomes a WhatsApp message and reaches the host only when you send it.",
          "Bookings made on Airbnb, Booking.com or VRBO follow the rules of those sites.",
        ],
      },
      browser: {
        title: "Kept in your browser",
        items: ["Only the language you chose and the site's list of pictures, so that the site opens faster next time. You can delete them in your browser settings."],
      },
      companies: {
        title: "Companies that help run the site",
        items: ["The site is delivered through Vercel and Cloudflare, and the fonts and the map are loaded from Google. These companies see your IP address when a page opens. The map works under Google's own rules."],
      },
      rights: {
        title: "See or delete your data",
        items: ["You can ask what we keep about you, or ask us to delete it. Write to us on WhatsApp."],
      },
    },
    ask: "Write on WhatsApp",
    updated: "Last changed",
  },
  ru: {
    title: "Конфиденциальность",
    lead: "Что сохраняется о вас, когда вы пользуетесь сайтом, как долго и кто это видит.",
    back: "Главная",
    parts: {
      chat: {
        title: "Переписка с Qubi",
        items: [
          "Ответы Qubi пишет искусственный интеллект: модель Claude компании Anthropic.",
          "Чтобы получить ответ, ваша переписка отправляется в Anthropic. Там действуют собственные правила конфиденциальности этой компании.",
          "Переписка и ваш IP-адрес хранятся на нашем сервере 30 дней, затем удаляются. Переписку может прочитать хозяин дома.",
          "Не пишите в чате данные карт, документов и сведения о здоровье.",
        ],
      },
      visits: {
        title: "Статистика сайта",
        items: [
          "Мы считаем, из какой страны зашли на сайт, какие разделы смотрели, какие кнопки нажимали и сколько времени провели.",
          "Вашего имени мы не знаем. IP-адрес удаляется через 30 дней, цифры остаются.",
          "Мы не передаём статистику рекламным компаниям.",
        ],
      },
      booking: {
        title: "Бронирование и предложения",
        items: [
          "То, что вы пишете в форме, на сайте не сохраняется. Это становится сообщением WhatsApp и доходит до хозяина, только когда вы его отправите.",
          "Для бронирований через Airbnb, Booking.com и VRBO действуют правила этих сайтов.",
        ],
      },
      browser: {
        title: "Что хранится в вашем браузере",
        items: ["Только выбранный язык и список фотографий сайта, чтобы в следующий раз он открылся быстрее. Их можно удалить в настройках браузера."],
      },
      companies: {
        title: "Компании, которые помогают сайту работать",
        items: ["Сайт открывается через Vercel и Cloudflare, шрифты и карта загружаются с Google. При открытии страницы эти компании видят ваш IP-адрес. Карта работает по правилам Google."],
      },
      rights: {
        title: "Посмотреть или удалить свои данные",
        items: ["Вы можете спросить, что мы храним о вас, или попросить это удалить. Напишите нам в WhatsApp."],
      },
    },
    ask: "Написать в WhatsApp",
    updated: "Последнее изменение",
  },
  it: {
    title: "Privacy",
    lead: "Che cosa viene conservato su di voi quando usate il sito, per quanto tempo e chi lo vede.",
    back: "Pagina iniziale",
    parts: {
      chat: {
        title: "La chat con Qubi",
        items: [
          "Le risposte di Qubi sono scritte dall'intelligenza artificiale: il modello Claude della società Anthropic.",
          "Per avere una risposta, la vostra chat viene inviata ad Anthropic, dove valgono le regole sulla privacy di quella società.",
          "La chat e il vostro indirizzo IP restano sul nostro server per 30 giorni, poi vengono cancellati. Il proprietario può leggere la chat.",
          "Non scrivete nella chat dati di carte, documenti o salute.",
        ],
      },
      visits: {
        title: "Statistiche del sito",
        items: [
          "Contiamo da quale paese arriva una visita, quali sezioni vengono viste, quali pulsanti vengono premuti e quanto dura la visita.",
          "Non conosciamo il vostro nome. L'indirizzo IP viene cancellato dopo 30 giorni, i numeri restano.",
          "Non diamo le statistiche a società pubblicitarie.",
        ],
      },
      booking: {
        title: "Prenotazioni e proposte",
        items: [
          "Ciò che scrivete in un modulo non viene conservato sul sito. Diventa un messaggio WhatsApp e arriva al proprietario solo quando lo inviate.",
          "Per le prenotazioni su Airbnb, Booking.com e VRBO valgono le regole di quei siti.",
        ],
      },
      browser: {
        title: "Che cosa resta nel vostro browser",
        items: ["Solo la lingua scelta e l'elenco delle foto del sito, così la prossima volta si apre più in fretta. Potete cancellarli dalle impostazioni del browser."],
      },
      companies: {
        title: "Le società che fanno funzionare il sito",
        items: ["Il sito passa attraverso Vercel e Cloudflare, i caratteri e la mappa vengono caricati da Google. Quando si apre una pagina, queste società vedono il vostro indirizzo IP. La mappa funziona secondo le regole di Google."],
      },
      rights: {
        title: "Vedere o cancellare i vostri dati",
        items: ["Potete chiederci che cosa conserviamo su di voi o chiederne la cancellazione. Scriveteci su WhatsApp."],
      },
    },
    ask: "Scrivete su WhatsApp",
    updated: "Ultima modifica",
  },
  ar: {
    title: "الخصوصية",
    lead: "ما الذي يُحفظ عنكم عند استخدام الموقع، وإلى متى، ومن يراه.",
    back: "الرئيسية",
    parts: {
      chat: {
        title: "المحادثة مع Qubi",
        items: [
          "يكتب الذكاء الاصطناعي إجابات Qubi، وهو نموذج Claude من شركة Anthropic.",
          "للحصول على الإجابة تُرسل محادثتكم إلى Anthropic، وهناك تسري قواعد الخصوصية الخاصة بهذه الشركة.",
          "تُحفظ المحادثة وعنوان IP الخاص بكم على خادمنا 30 يومًا ثم يُحذفان. ويمكن لصاحب البيت قراءة المحادثة.",
          "لا تكتبوا في المحادثة بيانات البطاقات أو الوثائق أو الصحة.",
        ],
      },
      visits: {
        title: "إحصاءات الموقع",
        items: [
          "نحسب البلد الذي جاءت منه الزيارة، والأقسام التي شوهدت، والأزرار التي ضُغطت، ومدة الزيارة.",
          "لا نعرف اسمكم. يُحذف عنوان IP بعد 30 يومًا وتبقى الأرقام.",
          "لا نعطي الإحصاءات لشركات الإعلانات.",
        ],
      },
      booking: {
        title: "الحجز والعروض",
        items: [
          "ما تكتبونه في النموذج لا يُحفظ في الموقع، بل يصبح رسالة WhatsApp ولا يصل إلى صاحب البيت إلا عندما ترسلونه.",
          "الحجوزات عبر Airbnb وBooking.com وVRBO تخضع لقواعد تلك المواقع.",
        ],
      },
      browser: {
        title: "ما يُحفظ في متصفحكم",
        items: ["اللغة التي اخترتموها وقائمة صور الموقع فقط، ليفتح الموقع أسرع في المرة القادمة. يمكنكم حذفها من إعدادات المتصفح."],
      },
      companies: {
        title: "الشركات التي تساعد على تشغيل الموقع",
        items: ["يُفتح الموقع عبر Vercel وCloudflare، وتُحمَّل الخطوط والخريطة من Google. ترى هذه الشركات عنوان IP الخاص بكم عند فتح الصفحة. وتعمل الخريطة وفق قواعد Google."],
      },
      rights: {
        title: "الاطلاع على بياناتكم أو حذفها",
        items: ["يمكنكم أن تسألوا عمّا نحفظه عنكم أو أن تطلبوا حذفه. اكتبوا لنا عبر WhatsApp."],
      },
    },
    ask: "اكتبوا عبر WhatsApp",
    updated: "آخر تعديل",
  },
};
