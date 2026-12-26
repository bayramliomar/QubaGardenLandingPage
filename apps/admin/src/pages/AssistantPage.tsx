import { useCallback, useEffect, useState } from "react";
import { ChevronDown } from "lucide-react";
import { api, messageOf, type Assistant } from "../api";
import { formatMoment } from "../dates";
import { t } from "../i18n";
import { Button, Notice } from "../ui";

const MAX_LENGTH = 8000;

/** What the site's chat knows from the owner, what it cost, and what guests asked it. */
export function AssistantPage({ onUnsavedChange }: { onUnsavedChange: (unsaved: boolean) => void }) {
  const [assistant, setAssistant] = useState<Assistant | null>(null);
  const [draft, setDraft] = useState("");
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<{ tone: "error" | "success"; text: string } | null>(null);

  const load = useCallback(() => api.assistant().then(loaded => {
    setAssistant(loaded);
    setDraft(loaded.notes.text);
  }, reason => setMessage({ tone: "error", text: messageOf(reason) })), []);
  useEffect(() => { void load(); }, [load]);

  const isDirty = assistant !== null && draft !== assistant.notes.text;
  useEffect(() => onUnsavedChange(isDirty), [isDirty, onUnsavedChange]);

  const save = async () => {
    setSaving(true);
    setMessage(null);
    try {
      await api.saveAssistantNotes(assistant!.notes.version, draft);
      await load();
      setMessage({ tone: "success", text: t("Yadda saxlandı. Bot növbəti sualdan bunu bilir.") });
    } catch (reason) {
      setMessage({ tone: "error", text: messageOf(reason) });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <section className="space-y-3">
        <div>
          <h1 className="font-serif text-2xl">{t("Söhbət botu")}</h1>
          <p className="mt-1 text-sm text-soft">{t("Otaqları, yolu və boş günləri bot özü bilir. Qalan qaydaları bura sadə sözlərlə yazın: giriş saatı, heyvan, siqaret, ləğv. Burada olmayan sualı WhatsApp-a yönləndirir.")}</p>
        </div>
        {assistant && (
          <>
            <textarea value={draft} onChange={event => { setMessage(null); setDraft(event.target.value); }} rows={12} maxLength={MAX_LENGTH}
              aria-label={t("Bot üçün qaydalar")} className="w-full rounded-xl border border-line bg-white p-4 text-base leading-relaxed" />
            <div className="flex flex-wrap items-center gap-2">
              <span className="mr-auto text-sm text-soft">{t("Qonaqlar bu mətni görmür, amma bot onu cavablarında danışa bilər: sirr yazmayın.")}</span>
              {isDirty && <Button disabled={saving} onClick={() => setDraft(assistant.notes.text)}>{t("Ləğv et")}</Button>}
              <Button tone="primary" disabled={saving || !isDirty} onClick={() => void save()}>{saving ? t("Saxlanır…") : t("Yadda saxla")}</Button>
            </div>
          </>
        )}
        {message && <Notice tone={message.tone}>{message.text}</Notice>}
      </section>

      {assistant && (
        <section className="space-y-3">
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <h2 className="font-serif text-xl">{t("Son söhbətlər")}</h2>
            <p className="text-sm text-soft">{t("Son 30 günün xərci: {cost} $", { cost: assistant.cost.toFixed(2) })}</p>
          </div>
          {assistant.conversations.length === 0 && <p className="text-sm text-soft">{t("Hələ heç kim sual verməyib.")}</p>}
          <ul className="space-y-2">
            {assistant.conversations.map(({ id, startedAt, messages }) => (
              <li key={id}>
                <details className="group rounded-xl border border-line bg-white">
                  <summary className="flex min-h-12 cursor-pointer list-none items-center gap-3 px-4 py-2 text-sm [&::-webkit-details-marker]:hidden">
                    <time className="shrink-0 text-soft tabular-nums">{formatMoment(startedAt)}</time>
                    <span className="mr-auto min-w-0 truncate">{messages[0]?.text}</span>
                    <ChevronDown className="size-4 shrink-0 text-soft transition-transform group-open:rotate-180" aria-hidden />
                  </summary>
                  <ol className="space-y-3 border-t border-line p-4 text-sm">
                    {messages.map(({ isGuest, text }, index) => (
                      <li key={index}>
                        <span className="block text-soft">{isGuest ? t("Qonaq") : t("Bot")}</span>
                        <span className="whitespace-pre-wrap break-words">{text}</span>
                      </li>
                    ))}
                  </ol>
                </details>
              </li>
            ))}
          </ul>
          <p className="text-sm text-soft">{t("Söhbətlər 30 gündən sonra silinir.")}</p>
        </section>
      )}
    </div>
  );
}
