import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { chatTexts, isChatOpen } from "@/chat";
import { ChatFace } from "@/ChatFace";
import type { ChatWindowProps } from "@/ChatWindow";

/** The page settles first, then Qubi greets, once each time the site is opened. */
const GREETING_AFTER_MS = 2_000;
const GREETING_MS = 7_000;

/** The greeting is written in a cloud of the chimney's smoke: its middle, the round tops and bottoms, and two puffs down to the chimney. */
const CLOUD = [
  "inset-x-0 inset-y-1.5", "left-[12%] -top-1 size-9", "left-[34%] -top-3 size-12", "right-[14%] -top-1.5 size-10", "left-[22%] -bottom-1 size-8", "right-[26%] -bottom-1.5 size-9",
  "right-6 -bottom-4 size-3 md:right-auto md:left-5", "right-4 -bottom-7 size-2 md:right-auto md:left-6",
];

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
        className="fixed bottom-20 right-4 z-40 flex h-12 min-w-12 items-center justify-center gap-2 rounded-full bg-primary text-primary-foreground shadow-xl transition-opacity hover:opacity-90 md:bottom-6 md:right-6 md:pl-2.5 md:pr-5">
        {greets && <span className="qubi-glow absolute inset-0 rounded-full" />}
        <ChatFace className="relative size-9" isGreeting={greets} />
        {greets && (
          <span className="qubi-cloud absolute bottom-full right-0 mb-6 whitespace-nowrap px-6 py-3.5 text-sm font-medium text-foreground md:right-auto md:left-3" data-testid="text-chat-greeting">
            {CLOUD.map((place, index) => <span key={index} aria-hidden className={`absolute rounded-full bg-card ${place}`} />)}
            <span className="relative">{greeting}</span>
          </span>
        )}
        <span className="hidden text-sm font-medium md:inline">{open}</span>
      </button>
      {wasOpened && (
        <Suspense fallback={null}>
          <ChatWindow {...props} isOpen={isOpen} onClose={() => { setIsOpen(false); button.current?.focus(); }} />
        </Suspense>
      )}
    </>
  );
}
