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
        {greets && <Smoke text={greeting} />}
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

/** The smoke rises from the chimney and gathers above it into a mist with the greeting in it. The noise in the filter tears the edges, as in real smoke. */
function Smoke({ text }: { text: string }) {
  return (
    <span className="pointer-events-none absolute right-4 top-3 size-0 md:left-9 md:right-auto">
      {[0, 1, 2, 3, 4, 5].map(puff => <span key={puff} aria-hidden className="qubi-puff absolute -left-2 -top-3 size-4 rounded-full" style={{ animationDelay: `${puff * 0.55}s` }} />)}
      <span className="qubi-cloud absolute -right-6 bottom-9 whitespace-nowrap px-7 py-4 text-sm font-medium text-foreground md:-left-8 md:right-auto" data-testid="text-chat-greeting">
        {["qubi-mist", "qubi-mist qubi-mist-back"].map(layer => (
          <svg key={layer} aria-hidden viewBox="0 0 240 90" preserveAspectRatio="none" className={`${layer} absolute -inset-x-4 -inset-y-5 h-[calc(100%+2.5rem)] w-[calc(100%+2rem)] overflow-visible`}>
            <filter id={layer.replace(" ", "-")} x="-20%" y="-40%" width="140%" height="180%">
              <feTurbulence type="fractalNoise" baseFrequency="0.02 0.035" numOctaves="4" seed={layer.length} />
              <feDisplacementMap in="SourceGraphic" scale="46" xChannelSelector="R" yChannelSelector="G" />
              <feGaussianBlur stdDeviation="8" />
            </filter>
            <g filter={`url(#${layer.replace(" ", "-")})`} fill="#f7f5f0">
              <ellipse cx="120" cy="46" rx="98" ry="23" opacity="0.5" />
              <ellipse cx="78" cy="38" rx="46" ry="25" opacity="0.3" />
              <ellipse cx="158" cy="50" rx="52" ry="26" opacity="0.3" />
            </g>
          </svg>
        ))}
        <span className="relative">{text}</span>
      </span>
    </span>
  );
}
