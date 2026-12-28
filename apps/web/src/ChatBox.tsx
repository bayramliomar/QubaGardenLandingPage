import { lazy, Suspense, useEffect, useRef, useState, type ReactNode } from "react";
import { chatTexts, isChatOpen } from "@/chat";
import { ChatFace } from "@/ChatFace";
import type { ChatWindowProps } from "@/ChatWindow";
import { countReturn } from "@/visits";

/** The page settles first, then Qubi greets, once each time the site is opened. */
const GREETING_AFTER_MS = 2_000;
const GREETING_MS = 7_000;

const ChatWindow = lazy(() => import("@/ChatWindow"));

/** The button that opens the chat. Nothing is shown while the owner has the chat turned off. */
export function ChatBox(props: Omit<ChatWindowProps, "isOpen" | "onClose">) {
  const [isAvailable, setIsAvailable] = useState(false);
  const [isOpen, setIsOpen] = useState(false);
  /** Kept after closing, so that the conversation is still there. */
  const [wasOpened, setWasOpened] = useState(false);
  const [isGreeting, setIsGreeting] = useState(false);
  const button = useRef<HTMLButtonElement>(null);

  useEffect(() => { void isChatOpen().then(setIsAvailable); }, []);

  useEffect(() => {
    if (!isAvailable) return;
    const start = setTimeout(() => setIsGreeting(true), GREETING_AFTER_MS);
    const end = setTimeout(() => setIsGreeting(false), GREETING_AFTER_MS + GREETING_MS);
    return () => { clearTimeout(start); clearTimeout(end); };
  }, [isAvailable]);

  if (!isAvailable) return null;
  const greets = isGreeting && !isOpen;
  const { open, greeting } = chatTexts[props.lang];
  return (
    <>
      <button ref={button} type="button" onClick={() => { setWasOpened(true); setIsOpen(true); }} aria-label={open} aria-expanded={isOpen} data-testid="button-chat"
        className="fixed bottom-20 end-4 z-40 flex h-12 min-w-12 items-center justify-center rounded-full px-1.5 bg-primary text-primary-foreground shadow-xl transition-opacity hover:opacity-90 md:bottom-6 md:end-6 md:ps-2.5 md:pe-5">
        {greets && <span className="qubi-glow absolute inset-0 rounded-full" />}
        <span className="relative">
          {greets && (
            <span aria-hidden className="absolute left-6.5 top-1.5 size-0">
              {[0, 1].map(puff => <span key={puff} className="qubi-puff absolute -left-1 -top-2 size-2 rounded-full" style={{ animationDelay: `${0.8 + puff * 1.3}s` }} />)}
            </span>
          )}
          <ChatFace className="relative size-9" isGreeting={greets} />
        </span>
        {/* The greeting takes the place of the button's own words for a while. On a phone the button has none and is round again afterwards. */}
        <Label isShown={greets}>
          <span className="inline-block ps-2 pe-3 md:pe-0" data-testid="text-chat-greeting">
            {piecesOf(greeting).map((letter, index) => <span key={index} className={`inline-block ${greets ? "qubi-letter" : ""}`} style={{ animationDelay: `${0.35 + index * 0.04}s` }}>{letter}</span>)}
          </span>
        </Label>
        <Label isShown={!greets} className="hidden md:grid"><span className="inline-block ps-2">{open}</span></Label>
      </button>
      {wasOpened && (
        <Suspense fallback={null}>
          <ChatWindow {...props} isOpen={isOpen} onClose={() => { setIsOpen(false); countReturn(); button.current?.focus(); }} />
        </Suspense>
      )}
    </>
  );
}

/** Letters that appear one by one. Arabic letters are joined, so there whole words appear. */
const piecesOf = (text: string) => (/\p{Script=Arabic}/u.test(text) ? text.split(/(?= )/) : [...text]);

/** Words in the button that open and close sideways, so that the button grows and shrinks with them. */
function Label({ isShown, className = "", children }: { isShown: boolean; className?: string; children: ReactNode }) {
  return (
    <span className={`grid text-sm font-medium transition-[grid-template-columns,opacity] duration-700 ease-in-out motion-reduce:transition-none ${isShown ? "grid-cols-[1fr] opacity-100" : "grid-cols-[0fr] opacity-0"} ${className}`}>
      <span className="min-w-0 overflow-hidden whitespace-pre">{children}</span>
    </span>
  );
}
