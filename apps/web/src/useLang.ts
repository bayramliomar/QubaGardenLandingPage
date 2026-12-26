import { useCallback, useEffect, useState } from "react";
import { firstLanguage } from "@/firstLanguage";
import { directionOf, LANG_KEY, type Language } from "@/i18n";

/** The language of the page, and the guest's choice kept for the next visit. */
export function useLang() {
  const [lang, setLangState] = useState(firstLanguage);
  useEffect(() => { document.documentElement.lang = lang; document.documentElement.dir = directionOf(lang); }, [lang]);
  const setLang = useCallback((l: Language) => { localStorage.setItem(LANG_KEY, l); setLangState(l); }, []);
  return { lang, setLang };
}
