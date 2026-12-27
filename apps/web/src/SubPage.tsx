import { useEffect, type ReactNode } from "react";
import { Link } from "wouter";
import { ChevronLeft } from "lucide-react";
import type { Language } from "@/i18n";
import { LanguageSelect } from "@/LanguageSelect";

/** The frame of every page but the main one: the bar, the way back and the heading. */
export function SubPage({ lang, onLang, path, title, lead, back, children }: {
  lang: Language; onLang: (lang: Language) => void; path: string; title: string; lead: string; back: string; children: ReactNode;
}) {
  useEffect(() => {
    const canonical = document.querySelector<HTMLLinkElement>("link[rel=canonical]");
    const before = { title: document.title, address: canonical?.href };
    document.title = `${title} | Quba Garden Resort`;
    if (canonical) canonical.href = `https://www.qubagarden.com${path}`;
    return () => {
      document.title = before.title;
      if (canonical && before.address) canonical.href = before.address;
    };
  }, [title, path]);

  return (
    <div className="min-h-screen bg-background">
      <header className="border-b border-border/60 bg-white">
        <div className="container mx-auto flex h-16 items-center justify-between gap-2 px-4">
          <Link href="/" className="font-serif text-[clamp(1rem,3.2vw,1.25rem)] font-semibold text-primary">Quba Garden Resort</Link>
          <LanguageSelect lang={lang} onChange={onLang} isOnVideo={false} />
        </div>
      </header>

      <main className="container mx-auto max-w-5xl px-4 pb-16 pt-6 sm:pb-24">
        <Link href="/" data-testid="link-home" className="inline-flex min-h-11 items-center gap-1 text-sm text-muted-foreground transition-colors hover:text-foreground">
          <ChevronLeft className="size-4 rtl:-scale-x-100" aria-hidden />{back}
        </Link>
        <div className="mb-10 mt-4 text-center">
          <h1 className="mb-4 font-serif text-3xl sm:text-4xl md:text-5xl">{title}</h1>
          <div className="mx-auto mb-5 h-1 w-16 bg-secondary" />
          <p className="mx-auto max-w-2xl text-muted-foreground">{lead}</p>
        </div>
        {children}
      </main>
    </div>
  );
}
