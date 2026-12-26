import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { chatTexts, isChatOpen } from "@/chat";
import { ChatFace } from "@/ChatFace";
import type { ChatWindowProps } from "@/ChatWindow";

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
        className="fixed bottom-20 right-4 z-40 flex h-12 min-w-12 items-center justify-center gap-2 rounded-full bg-primary text-primary-foreground shadow-xl transition-opacity hover:opacity-90 md:bottom-6 md:right-6 md:pl-2.5 md:pr-5">
        {greets && <span className="qubi-glow absolute inset-0 rounded-full" />}
        <ChatFace className="relative size-9" isGreeting={greets} />
        {greets && (
          <span className="qubi-bubble absolute bottom-1/2 right-full mr-2.5 whitespace-nowrap rounded-2xl rounded-br-sm bg-card px-3.5 py-2 text-sm font-medium text-foreground shadow-lg" data-testid="text-chat-greeting">
            {greeting}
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
