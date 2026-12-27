import type { Language } from "./i18n.ts";

interface PrivacyTexts {
  title: string; lead: string; back: string;
  items: readonly string[];
  ask: string;
  updated: string;
}

/** Change it together with the texts. */
export const UPDATED = "27.12.2026";

/**
 * Who keeps what, why, who else sees it, and the guest's rights: what article 11.2 of the
 * law on personal data asks to tell. Companies are not named, so changing one does not change the text.
 * Something new that is kept or sent to another company must fit these words, or be added here first.
 */
export const privacyTexts: Record<Language, PrivacyTexts> = {
  az: {
    title: "Məxfilik",
    lead: "Saytdan istifadə edəndə haqqınızda nə saxlanılır və kim görür.",
    back: "Ana səhifə",
    items: [
      "Qubi süni intellektlə işləyir. Yazışmanız cavab hazırlamaq üçün süni intellekt xidmətinə göndərilir, ev sahibi də onu oxuya bilər.",
      "Əməkdaşlıq formasını maillə göndərsəniz, yazdıqlarınız bizə e-poçtla çatır.",
      "Quba Garden Resort saytı yaxşılaşdırmaq və qorumaq üçün ziyarətlərin statistikasını aparır, yazışmanı və IP ünvanını müvəqqəti saxlayır.",
      "Saytın işləməsinə və xəritəyə xidmət edən şirkətlər də IP ünvanınızı görə bilər.",
      "Haqqınızdakı məlumata baxmaq, onu düzəltmək və ya sildirmək üçün WhatsApp-da yazın.",
    ],
    ask: "WhatsApp-da yazın",
    updated: "Son dəyişiklik",
  },
  en: {
    title: "Privacy",
    lead: "What is kept about you when you use this site, and who sees it.",
    back: "Home",
    items: [
      "Qubi works with artificial intelligence. To prepare an answer, your chat is sent to an artificial intelligence service, and the host can read it too.",
      "If you send the partnership form by email, what you write reaches us as an email.",
      "To improve and protect the site, Quba Garden Resort keeps statistics of visits, and keeps the chat and the IP address for a limited time.",
      "The companies that run the site and the map for us can also see your IP address.",
      "To see, correct or delete what we keep about you, write to us on WhatsApp.",
    ],
    ask: "Write on WhatsApp",
    updated: "Last changed",
  },
  ru: {
    title: "Конфиденциальность",
    lead: "Что сохраняется о вас, когда вы пользуетесь сайтом, и кто это видит.",
    back: "Главная",
    items: [
      "Qubi работает на основе искусственного интеллекта. Чтобы подготовить ответ, ваша переписка отправляется в сервис искусственного интеллекта; хозяин дома тоже может её прочитать.",
      "Если вы отправляете форму сотрудничества по почте, написанное приходит нам электронным письмом.",
      "Чтобы улучшать и защищать сайт, Quba Garden Resort ведёт статистику посещений и временно хранит переписку и IP-адрес.",
      "Компании, которые обеспечивают работу сайта и карты, тоже могут видеть ваш IP-адрес.",
      "Чтобы посмотреть, исправить или удалить данные о вас, напишите нам в WhatsApp.",
    ],
    ask: "Написать в WhatsApp",
    updated: "Последнее изменение",
  },
  it: {
    title: "Privacy",
    lead: "Che cosa viene conservato su di voi quando usate il sito e chi lo vede.",
    back: "Pagina iniziale",
    items: [
      "Qubi funziona con l’intelligenza artificiale. Per preparare la risposta, la vostra conversazione viene inviata a un servizio di intelligenza artificiale; anche il proprietario può leggerla.",
      "Se inviate il modulo di collaborazione via e-mail, ciò che scrivete ci arriva per posta elettronica.",
      "Per migliorare e proteggere il sito, Quba Garden Resort tiene statistiche delle visite e conserva temporaneamente la conversazione e l’indirizzo IP.",
      "Anche le aziende che fanno funzionare il sito e la mappa possono vedere il vostro indirizzo IP.",
      "Per vedere, correggere o cancellare i dati che vi riguardano, scriveteci su WhatsApp.",
    ],
    ask: "Scrivete su WhatsApp",
    updated: "Ultima modifica",
  },
  ar: {
    title: "الخصوصية",
    lead: "ما الذي يُحفظ عنكم عند استخدام الموقع، ومن يراه.",
    back: "الرئيسية",
    items: [
      "يعمل Qubi بالذكاء الاصطناعي. لإعداد الرد تُرسل محادثتكم إلى خدمة ذكاء اصطناعي، ويمكن لصاحب البيت أيضًا قراءتها.",
      "إذا أرسلتم نموذج التعاون بالبريد الإلكتروني، يصلنا ما كتبتموه في رسالة بريد إلكتروني.",
      "لتحسين الموقع وحمايته، يحتفظ Quba Garden Resort بإحصاءات الزيارات، ويحفظ المحادثة وعنوان IP مؤقتًا.",
      "يمكن للشركات التي تشغّل الموقع والخريطة أن ترى عنوان IP الخاص بكم أيضًا.",
      "للاطلاع على بياناتكم أو تصحيحها أو حذفها، اكتبوا لنا على WhatsApp.",
    ],
    ask: "اكتبوا عبر WhatsApp",
    updated: "آخر تعديل",
  },
};
