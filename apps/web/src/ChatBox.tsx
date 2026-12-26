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
        {greets && <Greeting text={greeting} />}
        <ChatFace className="relative size-9" isGreeting={greets} />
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

/** A thin smoke from the chimney, and next to the house the greeting, letter by letter. On the video its haze is smoke, on the light sections the green of the button. */
function Greeting({ text }: { text: string }) {
  const [isOnVideo] = useState(() => window.scrollY < window.innerHeight / 3);
  return (
    <>
      <span aria-hidden className="absolute right-4 top-3 size-0 md:left-9 md:right-auto">
        {[0, 1].map(puff => <span key={puff} className="qubi-puff absolute -left-1 -top-2 size-2 rounded-full" style={{ animationDelay: `${0.8 + puff * 1.3}s` }} />)}
      </span>
      <span className={`qubi-hello ${isOnVideo ? "" : "qubi-hello-green"} pointer-events-none absolute inset-y-0 right-full my-auto mr-5 h-fit whitespace-pre rounded-full px-4 py-1.5 text-sm font-medium text-[#fbf8f1]`} data-testid="text-chat-greeting">
        {[...text].map((letter, index) => <span key={index} className="qubi-letter relative inline-block" style={{ animationDelay: `${1.1 + index * 0.04}s` }}>{letter}</span>)}
      </span>
    </>
  );
}
