import { useEffect, useState } from "react";
import { Link } from "wouter";
import { Check, ChevronLeft } from "lucide-react";
import { Button } from "@/components/ui/button";
import { contactFrom } from "@/contact";
import { LanguageSelect } from "@/LanguageSelect";
import { partnershipLink, partnershipTexts, TOPICS, type Topic } from "@/partnership";
import { useLang } from "@/useLang";
import { useSiteContent } from "@/useSiteContent";
import { WhatsAppIcon } from "@/WhatsAppIcon";

const FIELD = "mt-2 w-full rounded-2xl bg-background px-4 py-3 text-base focus:outline-none focus:ring-2 focus:ring-primary";

/** For people who offer something or need something, not for guests. What they write leaves the page only in their own WhatsApp message. */
export default function PartnershipPage() {
  const { lang, setLang } = useLang();
  const whatsappUrl = `https://wa.me/${contactFrom(useSiteContent().texts).whatsapp.slice(1)}`;
  const t = partnershipTexts[lang];
  const [topic, setTopic] = useState<Topic | null>(null);
  const [name, setName] = useState("");
  const [offer, setOffer] = useState("");
  const isReady = topic !== null && name.trim() !== "" && offer.trim() !== "";

  useEffect(() => {
    const canonical = document.querySelector<HTMLLinkElement>("link[rel=canonical]");
    const before = { title: document.title, address: canonical?.href };
    document.title = `${t.title} | Quba Garden Resort`;
    if (canonical) canonical.href = "https://www.qubagarden.com/partnership";
    return () => {
      document.title = before.title;
      if (canonical && before.address) canonical.href = before.address;
    };
  }, [t.title]);

  return (
    <div className="min-h-screen bg-background">
      <header className="border-b border-border/60 bg-white">
        <div className="container mx-auto flex h-16 items-center justify-between gap-2 px-4">
          <Link href="/" className="font-serif text-[clamp(1rem,3.2vw,1.25rem)] font-semibold text-primary">Quba Garden Resort</Link>
          <LanguageSelect lang={lang} onChange={setLang} isOnVideo={false} />
        </div>
      </header>

      <main className="container mx-auto max-w-5xl px-4 pb-16 pt-6 sm:pb-24">
        <Link href="/" data-testid="link-home" className="inline-flex min-h-11 items-center gap-1 text-sm text-muted-foreground transition-colors hover:text-foreground">
          <ChevronLeft className="size-4 rtl:-scale-x-100" aria-hidden />{t.back}
        </Link>
        <div className="mb-10 mt-4 text-center">
          <h1 className="mb-4 font-serif text-3xl sm:text-4xl md:text-5xl">{t.title}</h1>
          <div className="mx-auto mb-5 h-1 w-16 bg-secondary" />
          <p className="mx-auto max-w-2xl text-muted-foreground">{t.lead}</p>
        </div>

        <form onSubmit={event => { event.preventDefault(); if (isReady) window.open(partnershipLink(whatsappUrl, lang, topic, name, offer), "_blank", "noopener,noreferrer"); }}>
          <fieldset>
            <legend className="sr-only">{t.choose}</legend>
            <div className="grid gap-4 md:grid-cols-3">
              {TOPICS.map(id => {
                const { title, text, items } = t.topics[id];
                return (
                  <label key={id} data-testid={`topic-${id}`}
                    className="flex cursor-pointer flex-col rounded-3xl border-2 border-transparent bg-card p-6 shadow-[0_4px_30px_rgb(0_0_0/0.05)] transition-colors hover:border-primary/30 has-checked:border-primary has-focus-visible:ring-2 has-focus-visible:ring-primary has-focus-visible:ring-offset-2">
                    <span className="flex items-start justify-between gap-3">
                      <span className="text-lg font-medium leading-snug">{title}</span>
                      <input type="radio" name="topic" value={id} checked={topic === id} onChange={() => setTopic(id)} className="mt-1 size-5 shrink-0 accent-primary focus:outline-none" />
                    </span>
                    <span className="mt-2 text-sm leading-relaxed text-muted-foreground">{text}</span>
                    <ul className="mt-5 space-y-3 text-sm leading-snug">
                      {items.map(item => <li key={item} className="flex gap-2.5"><Check className="size-4 shrink-0 text-secondary" aria-hidden />{item}</li>)}
                    </ul>
                  </label>
                );
              })}
            </div>
          </fieldset>

          <div className="mx-auto mt-6 max-w-2xl space-y-5 rounded-3xl bg-card p-5 shadow-[0_4px_30px_rgb(0_0_0/0.05)] sm:p-8">
            <p className="text-sm font-medium text-primary" data-testid="chosen-topic">{topic ? t.topics[topic].title : t.choose}</p>
            <label className="block text-sm font-medium text-muted-foreground">{t.name}
              <input type="text" autoComplete="name" maxLength={80} value={name} onChange={event => setName(event.target.value)} data-testid="input-partner-name" className={`${FIELD} text-foreground`} />
            </label>
            <label className="block text-sm font-medium text-muted-foreground">{t.offer}
              <textarea rows={4} maxLength={1000} placeholder={t.offerHint} value={offer} onChange={event => setOffer(event.target.value)} data-testid="input-partner-offer" className={`${FIELD} resize-y text-foreground`} />
            </label>
            <Button type="submit" size="lg" disabled={!isReady} data-action="whatsapp" data-testid="button-partner-send" className="w-full whitespace-normal py-5 text-base">
              <WhatsAppIcon className="size-5" />{t.send}
            </Button>
            <p className="text-center text-xs text-muted-foreground">{t.sendHint}</p>
          </div>
        </form>
      </main>
    </div>
  );
}
