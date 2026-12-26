import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { MessageCircleQuestion } from "lucide-react";
import { chatTexts, isChatOpen } from "@/chat";
import type { ChatWindowProps } from "@/ChatWindow";

const ChatWindow = lazy(() => import("@/ChatWindow"));

/** The button that opens the chat. Nothing is shown while the owner has the chat turned off. */
export function ChatBox(props: Omit<ChatWindowProps, "isOpen" | "onClose">) {
  const [isAvailable, setIsAvailable] = useState(false);
  const [isOpen, setIsOpen] = useState(false);
  /** Kept after closing, so that the conversation is still there. */
  const [wasOpened, setWasOpened] = useState(false);
  const button = useRef<HTMLButtonElement>(null);

  useEffect(() => { void isChatOpen().then(setIsAvailable); }, []);

  if (!isAvailable) return null;
  const { open } = chatTexts[props.lang];
  return (
    <>
      <button ref={button} type="button" onClick={() => { setWasOpened(true); setIsOpen(true); }} aria-label={open} aria-expanded={isOpen} data-testid="button-chat"
        className="fixed bottom-20 right-4 z-40 flex h-12 min-w-12 items-center justify-center gap-2 rounded-full bg-primary text-primary-foreground shadow-xl transition-opacity hover:opacity-90 md:bottom-6 md:right-6 md:px-5">
        <MessageCircleQuestion className="size-6" aria-hidden />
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
