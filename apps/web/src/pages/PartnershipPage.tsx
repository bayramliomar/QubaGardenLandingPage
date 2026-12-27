import { useEffect, useRef, useState } from "react";
import { Check, Mail } from "lucide-react";
import { Button } from "@/components/ui/button";
import { contactFrom } from "@/contact";
import { isMailOpen, mailOffer, partnershipLink, partnershipTexts, TOPICS, type MailResult, type Topic } from "@/partnership";
import { SubPage } from "@/SubPage";
import { useLang } from "@/useLang";
import { useSiteContent } from "@/useSiteContent";
import { WhatsAppIcon } from "@/WhatsAppIcon";

const FIELD = "mt-2 w-full rounded-2xl bg-background px-4 py-3 text-base focus:outline-none focus:ring-2 focus:ring-primary";

/** For people who offer something or need something, not for guests. What they write leaves the page in their own WhatsApp message or as mail from our server. */
export default function PartnershipPage() {
  const { lang, setLang } = useLang();
  const whatsappUrl = `https://wa.me/${contactFrom(useSiteContent().texts).whatsapp.slice(1)}`;
  const t = partnershipTexts[lang];
  const [topic, setTopic] = useState<Topic | null>(null);
  const [name, setName] = useState("");
  const [offer, setOffer] = useState("");
  const [email, setEmail] = useState("");
  const [hasMail, setHasMail] = useState(false);
  const [mailState, setMailState] = useState<MailResult | "sending" | null>(null);
  const emailField = useRef<HTMLInputElement>(null);
  const isReady = topic !== null && name.trim() !== "" && offer.trim() !== "";

  useEffect(() => { void isMailOpen().then(setHasMail); }, []);

  const sendMail = async () => {
    if (!isReady || mailState === "sending" || !emailField.current?.reportValidity()) return;
    setMailState("sending");
    const result = await mailOffer({ topic, name, email, text: offer });
    setMailState(result);
    if (result === "sent") setOffer("");
  };

  return (
    <SubPage lang={lang} onLang={setLang} path="/partnership" title={t.title} lead={t.lead} back={t.back}>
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
          {hasMail && (
            <label className="block text-sm font-medium text-muted-foreground">{t.email}
              <input ref={emailField} form="offer-mail" type="email" required autoComplete="email" maxLength={254} dir="ltr" value={email} onChange={event => setEmail(event.target.value)}
                aria-describedby="email-hint" data-testid="input-partner-email" className={`${FIELD} text-foreground rtl:text-right`} />
              <span id="email-hint" className="mt-1.5 block text-xs font-normal">{t.emailHint}</span>
            </label>
          )}
          <label className="block text-sm font-medium text-muted-foreground">{t.offer}
            <textarea rows={4} maxLength={1000} placeholder={t.offerHint} value={offer} onChange={event => setOffer(event.target.value)} data-testid="input-partner-offer" className={`${FIELD} resize-y text-foreground`} />
          </label>
          <Button type="submit" size="lg" disabled={!isReady} data-action="whatsapp" data-testid="button-partner-send" className="w-full whitespace-normal py-5 text-base">
            <WhatsAppIcon className="size-5" />{t.send}
          </Button>
          <p className="text-center text-xs text-muted-foreground">{t.sendHint}</p>
          {hasMail && (
            <Button type="button" variant="outline" size="lg" disabled={!isReady || mailState === "sending"} onClick={() => void sendMail()} data-testid="button-partner-mail" className="w-full whitespace-normal py-5 text-base">
              <Mail className="size-5" />{mailState === "sending" ? t.sending : t.sendMail}
            </Button>
          )}
          <p role="status" data-testid="text-mail-result" className={`text-center text-sm empty:hidden ${mailState === "sent" ? "text-primary" : "text-destructive"}`}>
            {mailState && mailState !== "sending" ? t[mailState] : null}
          </p>
        </div>
      </form>
      {/* The email field belongs here, so that WhatsApp can be used without it. */}
      <form id="offer-mail" onSubmit={event => { event.preventDefault(); void sendMail(); }} />
    </SubPage>
  );
}
