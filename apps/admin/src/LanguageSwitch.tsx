import { LANGUAGES, t, type Language } from "./i18n";

export function LanguageSwitch({ value, onChange }: { value: Language; onChange: (language: Language) => void }) {
  return (
    <div role="group" aria-label={t("Dil")} className="flex">
      {LANGUAGES.map(id => (
        <button key={id} type="button" lang={id} aria-pressed={value === id} onClick={() => onChange(id)}
          className={`min-h-11 min-w-10 text-sm font-medium uppercase ${value === id ? "text-forest underline underline-offset-4" : "text-soft hover:text-ink"}`}>
          {id}
        </button>
      ))}
    </div>
  );
}
