import { contactFrom } from "@/contact";
import { PARTS, privacyTexts, UPDATED } from "@/privacy";
import { SubPage } from "@/SubPage";
import { useLang } from "@/useLang";
import { useSiteContent } from "@/useSiteContent";
import { WhatsAppIcon } from "@/WhatsAppIcon";

/** What the site keeps about a guest, in plain words. */
export default function PrivacyPage() {
  const { lang, setLang } = useLang();
  const whatsappUrl = `https://wa.me/${contactFrom(useSiteContent().texts).whatsapp.slice(1)}`;
  const t = privacyTexts[lang];
  return (
    <SubPage lang={lang} onLang={setLang} path="/privacy" title={t.title} lead={t.lead} back={t.back}>
      <div className="mx-auto max-w-2xl rounded-3xl bg-card p-5 shadow-[0_4px_30px_rgb(0_0_0/0.05)] sm:p-8">
        {PARTS.map(part => (
          <section key={part} data-testid={`privacy-${part}`} className="border-b border-border/60 py-6 first:pt-0">
            <h2 className="font-sans text-lg font-medium leading-snug">{t.parts[part].title}</h2>
            <div className="mt-2 space-y-2 leading-relaxed text-muted-foreground">
              {t.parts[part].items.map(item => <p key={item}>{item}</p>)}
            </div>
          </section>
        ))}
        <div className="flex flex-wrap items-center justify-between gap-4 pt-6">
          <a href={whatsappUrl} target="_blank" rel="noopener noreferrer" data-testid="link-privacy-whatsapp"
            className="inline-flex min-h-11 items-center gap-2 rounded-full border border-primary/40 px-5 text-sm font-medium text-primary transition-colors hover:bg-primary/10">
            <WhatsAppIcon className="size-4" />{t.ask}
          </a>
          <p className="text-xs text-muted-foreground">{t.updated}: <span dir="ltr">{UPDATED}</span></p>
        </div>
      </div>
    </SubPage>
  );
}
