import { useEffect, useLayoutEffect, useRef, useState, type FormEvent } from "react";
import { Check, SendHorizontal, X } from "lucide-react";
import { ask, chatTexts, MAX_QUESTION, splitLinks, type Failure, type Stay } from "@/chat";
import { BookingCard } from "@/BookingCard";
import { ChatFace } from "@/ChatFace";
import { dateText } from "@/dateText";
import type { Language } from "@/i18n";
import { privacyTexts } from "@/privacy";
import { countAction } from "@/visits";

export interface ChatWindowProps {
  lang: Language;
  names: Record<keyof Stay["free"], string>;
  whatsappUrl: string;
  isOpen: boolean;
  onClose: () => void;
}
interface Message { isGuest: boolean; text: string; stay?: Stay | null }

/** From the top of the chat to the ground under Qubi in the bar: the house ends a little above the edge of its picture. */
const FACE_FOOT = 40;
const UNITS = ["floor1", "floor2", "wholeHouse"] as const;

export default function ChatWindow({ lang, names, whatsappUrl, isOpen, onClose }: ChatWindowProps) {
  const t = chatTexts[lang];
  const [messages, setMessages] = useState<Message[]>([]);
  const [draft, setDraft] = useState("");
  const [isWaiting, setIsWaiting] = useState(false);
  const [failure, setFailure] = useState<Failure | null>(null);
  /** Lives only as long as the page. */
  const conversation = useRef<string | undefined>(undefined);
  const panel = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const end = useRef<HTMLDivElement>(null);
  const hello = useRef<HTMLDivElement>(null);
  const fall = useRef<HTMLSpanElement>(null);
  const [isFalling, setIsFalling] = useState(false);

  // Qubi lands on the empty place to the left of its first message. In a conversation already scrolled on, other words stand there, so it stays in the bar.
  useLayoutEffect(() => {
    if (!isOpen || !fall.current || !hello.current || hello.current.parentElement!.scrollTop > 0) return;
    fall.current.style.setProperty("--fall", `${hello.current.offsetTop + hello.current.offsetHeight - FACE_FOOT}px`);
    // Only now: Chrome draws a fall that began before its distance was known as a wobble in the bar.
    setIsFalling(true);
    return () => setIsFalling(false);
  }, [isOpen]);

  useEffect(() => {
    if (!isOpen) return;
    // On a phone the keyboard would cover the ready questions at once.
    if (window.matchMedia("(pointer: fine)").matches) input.current?.focus();
    else panel.current?.focus();
    const close = (event: KeyboardEvent) => { if (event.key === "Escape") onClose(); };
    document.addEventListener("keydown", close);
    return () => document.removeEventListener("keydown", close);
    // The page makes a new onClose on each render; focus must move only on opening.
  }, [isOpen]);

  // A phone's keyboard covers the page instead of shrinking it, so the window follows what is left visible.
  useEffect(() => {
    const visible = window.visualViewport;
    if (!isOpen || !visible) return;
    const fit = () => {
      document.documentElement.style.setProperty("--chat-top", `${visible.offsetTop}px`);
      panel.current?.style.setProperty("--chat-height", `${visible.height}px`);
    };
    fit();
    visible.addEventListener("resize", fit);
    visible.addEventListener("scroll", fit);
    return () => { visible.removeEventListener("resize", fit); visible.removeEventListener("scroll", fit); };
  }, [isOpen]);

  useEffect(() => { if (messages.length > 0) end.current?.scrollIntoView({ block: "nearest" }); }, [messages, isWaiting, failure]);

  const send = async (question: string) => {
    const text = question.trim();
    if (!text || isWaiting) return;
    countAction("chat");
    setIsFalling(false);
    setMessages(current => [...current, { isGuest: true, text }]);
    setDraft("");
    setFailure(null);
    setIsWaiting(true);
    const answer = await ask(conversation.current, text);
    setIsWaiting(false);
    if (typeof answer === "string") {
      setFailure(answer);
      // The question goes back to the box, to be sent again.
      setMessages(current => current.slice(0, -1));
      setDraft(current => current || text);
      return;
    }
    conversation.current = answer.id;
    setMessages(current => [...current, { isGuest: false, text: answer.text ?? t.held, stay: answer.stay }]);
  };

  const submit = (event: FormEvent) => { event.preventDefault(); void send(draft); };

  // Next to the page the chat stays below the top bar and one layer under it, so that the language list opens over it. On a phone it covers everything.
  return (
    <div ref={panel} role="dialog" aria-label={t.title} tabIndex={-1} hidden={!isOpen} data-testid="chat-window"
      className={`fixed inset-x-0 top-[var(--chat-top,0px)] z-[60] h-[var(--chat-height,100dvh)] flex-col bg-background text-foreground shadow-2xl outline-none md:inset-x-auto md:bottom-6 md:end-6 md:top-auto md:z-[45] md:h-[min(40rem,calc(100dvh-6rem))] md:w-96 md:overflow-hidden md:rounded-2xl md:border md:border-border ${isOpen ? "flex" : "hidden"}`}>
      <div className="flex items-center justify-between bg-primary py-1 ps-4 pe-1 text-primary-foreground">
        <span ref={fall} aria-hidden onAnimationEnd={event => { if (event.animationName === "qubi-fall") setIsFalling(false); }}
          className={`pointer-events-none absolute start-4 top-2 z-10 ${isFalling ? "qubi-fall" : ""}`}><ChatFace className="size-9" isFalling={isFalling} /></span>
        <p className="flex h-11 items-center ps-11 font-medium">
          {t.title}
        </p>
        <button type="button" onClick={onClose} aria-label={t.close} data-testid="button-chat-close" className="flex size-11 items-center justify-center"><X className="size-5" aria-hidden /></button>
      </div>

      <div className="flex-1 space-y-3 overflow-y-auto overscroll-contain p-4 text-[15px] leading-relaxed" aria-live="polite">
        {/* Moved by a transform, so that the words keep their lines when it slides back. */}
        <div ref={hello} className={`max-w-[calc(100%-2.75rem)] transition-transform duration-700 ease-in-out ${isFalling ? "motion-safe:translate-x-11 motion-safe:rtl:-translate-x-11" : ""}`}>
          <Bubble isGuest={false} text={t.hello} isWide />
        </div>
        {messages.length === 0 && !isWaiting && (
          <div className="flex flex-wrap gap-2">
            {t.questions.map(question => (
              <button key={question} type="button" onClick={() => void send(question)} data-testid="chat-question"
                className="min-h-11 rounded-full border border-primary/30 bg-card px-4 py-2 text-start text-sm hover:border-primary">{question}</button>
            ))}
          </div>
        )}
        {messages.map((message, index) => (
          <div key={index} className="space-y-2">
            <Bubble {...message} />
            {message.stay && <StayCard stay={message.stay} conversation={conversation.current!} lang={lang} names={names} whatsappUrl={whatsappUrl} />}
          </div>
        ))}
        {isWaiting && (
          <p className="flex w-fit gap-1 rounded-2xl bg-card px-4 py-3" role="status">
            <span className="sr-only">{t.writing}</span>
            {[0, 150, 300].map(delay => <span key={delay} aria-hidden className="size-2 animate-pulse rounded-full bg-muted-foreground" style={{ animationDelay: `${delay}ms` }} />)}
          </p>
        )}
        {failure && <p role="alert" className="rounded-xl border border-destructive/30 px-4 py-3 text-sm">{t[failure]}</p>}
        <div ref={end} />
      </div>

      <div className="space-y-2 border-t border-border bg-card p-3">
        <form onSubmit={submit} className="flex items-end gap-2">
          <textarea ref={input} value={draft} onChange={event => setDraft(event.target.value)} rows={1} maxLength={MAX_QUESTION}
            onKeyDown={event => { if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) submit(event); }}
            placeholder={t.placeholder} aria-label={t.placeholder} data-testid="input-chat"
            className="max-h-32 min-h-11 flex-1 resize-none rounded-xl border border-border bg-background px-3 py-2.5 text-base leading-normal [field-sizing:content]" />
          <button type="submit" disabled={isWaiting || !draft.trim()} aria-label={t.send} data-testid="button-chat-send"
            className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-primary text-primary-foreground disabled:opacity-40"><SendHorizontal className="size-5 rtl:-scale-x-100" aria-hidden /></button>
        </form>
        <a href={whatsappUrl} target="_blank" rel="noopener noreferrer" data-testid="link-chat-whatsapp"
          className="flex min-h-11 items-center justify-center rounded-xl border border-border text-sm font-medium hover:bg-background">{t.whatsapp}</a>
        <p className="text-xs leading-snug text-muted-foreground">
          {/* In a new tab: the conversation lives only as long as this page. */}
          {t.privacy} <a href={`${import.meta.env.BASE_URL}privacy`} target="_blank" rel="noopener" data-testid="link-chat-privacy" className="underline underline-offset-2">{privacyTexts[lang].title}</a>
        </p>
      </div>
    </div>
  );
}

function Bubble({ isGuest, text, isWide = false }: Message & { isWide?: boolean }) {
  return (
    <p className={`w-fit ${isWide ? "" : "max-w-[88%]"} whitespace-pre-wrap break-words rounded-2xl px-4 py-2.5 ${isGuest ? "ms-auto bg-primary text-primary-foreground" : "bg-card"}`}>
      {isGuest ? text : splitLinks(text).map(({ part, isLink }, index) =>
        isLink ? <a key={index} href={part} target="_blank" rel="noopener noreferrer" className="underline">{part}</a> : part)}
    </p>
  );
}

function StayCard({ stay, conversation, lang, names, whatsappUrl }: { stay: Stay; conversation: string } & Pick<ChatWindowProps, "lang" | "names" | "whatsappUrl">) {
  const t = chatTexts[lang];
  const days = `${t.arrival}: ${dateText(stay.checkIn)}, ${t.leaving}: ${dateText(stay.checkOut)}`;
  const free = UNITS.filter(unit => stay.free[unit]);
  return (
    <div className="max-w-[88%] rounded-2xl border border-border bg-card p-4 text-sm" data-testid="chat-stay">
      <p className="mb-2 font-medium tabular-nums">{days}</p>
      <ul className="space-y-1">
        {UNITS.map(unit => (
          <li key={unit} className={`flex items-center justify-between gap-3 ${stay.free[unit] ? "" : "text-muted-foreground"}`}>
            <span>{names[unit]}</span>
            <span className="flex items-center gap-1">{stay.free[unit] && <Check className="size-4" aria-hidden />}{stay.free[unit] ? t.free : t.taken}{stay.prices?.[unit] !== undefined && <span dir="ltr" className="ms-1 font-medium tabular-nums">{stay.prices[unit]} AZN</span>}</span>
          </li>
        ))}
      </ul>
      <BookingCard stay={stay} conversation={conversation} lang={lang} names={names} />
      {free.length > 0 && (
        <a href={`${whatsappUrl}?text=${encodeURIComponent(days)}`} target="_blank" rel="noopener noreferrer" className="mt-3 inline-flex min-h-11 items-center underline">{t.whatsappDays}</a>
      )}
    </div>
  );
}
