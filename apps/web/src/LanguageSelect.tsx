import { useEffect, useRef, useState } from "react";
import { Check, ChevronDown, Globe } from "lucide-react";
import { LANGUAGE_NAMES, type Language } from "@/i18n";

const LANGUAGES = Object.keys(LANGUAGE_NAMES) as Language[];

/** The short code, and under it a list with the full names. `isOnVideo`: the bar has no background yet, so the list is dark glass like the other things on the video. */
export function LanguageSelect({ lang, onChange, isOnVideo }: { lang: Language; onChange: (lang: Language) => void; isOnVideo: boolean }) {
  const [isOpen, setIsOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const button = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!isOpen) return;
    box.current?.querySelector<HTMLElement>("[aria-checked=true]")?.focus();
    const onPress = (event: PointerEvent) => { if (!box.current?.contains(event.target as Node)) setIsOpen(false); };
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") { setIsOpen(false); button.current?.focus(); }
      if (event.key !== "ArrowDown" && event.key !== "ArrowUp") return;
      event.preventDefault();
      const items = [...box.current!.querySelectorAll<HTMLElement>("[role=menuitemradio]")];
      const now = items.indexOf(document.activeElement as HTMLElement);
      items[(now + (event.key === "ArrowDown" ? 1 : -1) + items.length) % items.length].focus();
    };
    document.addEventListener("pointerdown", onPress);
    document.addEventListener("keydown", onKey);
    return () => { document.removeEventListener("pointerdown", onPress); document.removeEventListener("keydown", onKey); };
  }, [isOpen]);

  return (
    <div ref={box} className="relative">
      <button ref={button} type="button" onClick={() => setIsOpen(value => !value)} aria-haspopup="menu" aria-expanded={isOpen}
        aria-label={`Language: ${LANGUAGE_NAMES[lang]}`} data-testid="button-language"
        className={`flex h-9 items-center gap-1 rounded-md px-1.5 text-xs font-medium transition-colors ${isOnVideo ? "text-white hover:bg-white/15" : "text-foreground hover:bg-primary/10"}`}>
        <Globe className="h-4 w-4" aria-hidden />
        {lang.toUpperCase()}
        <ChevronDown className={`h-3.5 w-3.5 transition-transform ${isOpen ? "rotate-180" : ""}`} aria-hidden />
      </button>
      {isOpen && (
        <div role="menu" aria-label="Language" data-testid="menu-language"
          className={`language-menu absolute right-0 top-full mt-2 w-44 rounded-2xl border p-1.5 shadow-xl backdrop-blur-xl ${isOnVideo ? "border-white/20 bg-black/60 text-white" : "border-border bg-background text-foreground"}`}>
          {LANGUAGES.map(id => (
            <button key={id} type="button" role="menuitemradio" aria-checked={id === lang} lang={id} data-testid={`language-${id}`}
              onClick={() => { onChange(id); setIsOpen(false); button.current?.focus(); }}
              className={`flex min-h-11 w-full items-center justify-between rounded-xl px-3 text-left text-sm outline-none transition-colors ${id === lang ? "font-medium" : isOnVideo ? "text-white/80" : "text-muted-foreground"} ${isOnVideo ? "hover:bg-white/15 focus-visible:bg-white/15" : "hover:bg-primary/10 focus-visible:bg-primary/10"}`}>
              {LANGUAGE_NAMES[id]}
              {id === lang && <Check className="h-4 w-4 text-secondary" aria-hidden />}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
