import { useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import { ChevronDown, RotateCcw, Undo2 } from "lucide-react";
import { api, HOLD_MS, messageOf, type PreviousTexts, type TextGroup, type Texts, type TextValues } from "../api";
import { formatMoment } from "../dates";
import { t } from "../i18n";
import { builtIn, clean, isOnlyOnModel, keyOf, languagesOf, textGroups, type BuiltInText, type TextGroupInfo } from "../siteTexts";
import { Button, Dialog, Notice, UndoNotice } from "../ui";

const MAX_LENGTH = 1000;

export function TextsPage({ onUnsavedChange }: { onUnsavedChange: (unsaved: boolean) => void }) {
  const [texts, setTexts] = useState<Texts[] | null>(null);
  const [error, setError] = useState("");
  const dirty = useRef(new Set<TextGroup>());

  const load = useCallback(() => api.texts().then(setTexts, reason => setError(messageOf(reason))), []);
  useEffect(() => { void load(); }, [load]);

  const markDirty = useCallback((key: TextGroup, isDirty: boolean) => {
    if (isDirty) dirty.current.add(key);
    else dirty.current.delete(key);
    onUnsavedChange(dirty.current.size > 0);
  }, [onUnsavedChange]);

  return (
    <div className="space-y-4">
      <div>
        <h1 className="font-serif text-2xl">{t("Saytdakı mətnlər")}</h1>
        <p className="mt-1 text-sm text-soft">{t("Bölməni açın, mətni dəyişin, yadda saxlayın. Üç dil ayrı-ayrı yazılır, tərcümə avtomatik deyil.")}</p>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {texts && textGroups().map(info => {
        const saved = texts.find(candidate => candidate.group === info.key);
        return saved && <GroupEditor key={info.key} info={info} saved={saved} isShown={path => !isOnlyOnModel(path)} onSaved={load} onDirtyChange={markDirty} />;
      })}
    </div>
  );
}

/** Only what differs from the built-in text; an emptied box means the built-in text again. */
function changesIn(info: TextGroupInfo, draft: TextValues): TextValues {
  const changes: TextValues = {};
  for (const { path } of info.fields) {
    for (const { id } of languagesOf(info.key)) {
      const key = keyOf(id, path);
      const original = builtIn(id, path);
      const text = clean(draft[key] ?? "", original.kind);
      if (text && text !== original.text) changes[key] = text;
    }
  }
  return changes;
}

const sameTexts = (a: TextValues, b: TextValues) =>
  Object.keys(a).length === Object.keys(b).length && Object.keys(a).every(key => a[key] === b[key]);

/** Always saves the whole group, also when only a part of its texts is shown. */
export function GroupEditor({ info, saved, isShown, language: only, preview, onSaved, onDirtyChange }: {
  info: TextGroupInfo; saved: Texts; isShown: (path: string) => boolean;
  /** Shows the boxes of one language only. */
  language?: string;
  /** What stands beside the boxes, given the texts as typed so far. */
  preview?: (values: TextValues) => ReactNode;
  onSaved: () => Promise<void>; onDirtyChange: (key: TextGroup, dirty: boolean) => void;
}) {
  /** What is typed, by key; a missing key shows the built-in text. */
  const [draft, setDraft] = useState<TextValues>(saved.values);
  const [message, setMessage] = useState<{ tone: "error" | "success" | "info"; text: string } | null>(null);
  const [saving, setSaving] = useState(false);
  /** What the site still shows while the last change waits. */
  const [waiting, setWaiting] = useState<{ before: TextValues; until: number } | null>(null);
  const [previous, setPrevious] = useState<PreviousTexts[] | null>(null);
  const changes = changesIn(info, draft);
  const isDirty = !sameTexts(changes, changesIn(info, saved.values));

  useEffect(() => setDraft(saved.values), [saved]);
  useEffect(() => onDirtyChange(info.key, isDirty), [info.key, isDirty, onDirtyChange]);

  const edit = (key: string, text: string | undefined) => {
    setMessage(null);
    setDraft(current => {
      const { [key]: _, ...others } = current;
      return text === undefined ? others : { ...others, [key]: text };
    });
  };

  const save = async (values: TextValues, isUndo = false) => {
    setSaving(true);
    setMessage(null);
    try {
      await api.saveTexts(info.key, saved.version, values);
      // Several changes in a row are taken back together: the site has seen none of them.
      const before = waiting?.before ?? saved.values;
      setWaiting(isUndo ? null : { before, until: Date.now() + HOLD_MS });
      await onSaved();
      if (isUndo) setMessage({ tone: "info", text: t("Geri alındı. Saytda heç nə dəyişmədi.") });
    } catch (reason) {
      setMessage({ tone: "error", text: messageOf(reason) });
    } finally {
      setSaving(false);
    }
  };

  const showPrevious = () => api.previousTexts(info.key).then(setPrevious, reason => setMessage({ tone: "error", text: messageOf(reason) }));

  return (
    <details open={Boolean(preview)} className="group rounded-2xl border border-line bg-white">
      <summary className="flex min-h-14 cursor-pointer list-none items-center gap-3 px-4 py-3 sm:px-5 [&::-webkit-details-marker]:hidden">
        <span className="mr-auto">
          <span className="text-lg font-semibold">{info.title}</span>
          {info.hint && <span className="block text-sm text-soft">{info.hint}</span>}
        </span>
        {isDirty && <span className="text-sm text-gold">{t("saxlanmayıb")}</span>}
        <ChevronDown className="size-5 shrink-0 text-soft transition-transform group-open:rotate-180" aria-hidden />
      </summary>

      <div className={`border-t border-line p-4 sm:p-5 ${preview ? "gap-6 lg:grid lg:grid-cols-[minmax(0,1fr)_19rem]" : ""}`}>
        {preview && <div className="mb-4 lg:sticky lg:top-16 lg:self-start">{preview(changes)}</div>}
        <div>
        <button type="button" onClick={showPrevious} className="mb-2 flex min-h-11 items-center gap-2 text-sm text-soft hover:text-ink">
          <Undo2 className="size-4" aria-hidden />{t("Əvvəlki halları")}
        </button>

        <div className="space-y-6">
          {info.fields.filter(({ path }) => isShown(path)).map(({ path, label }) => (
            <fieldset key={path} data-path={path}>
              <legend className="mb-2 font-medium">
                {label}{builtIn(languagesOf(info.key)[0].id, path).kind === "list" && <span className="font-normal text-soft"> {t("(hər sətirdə biri)")}</span>}
              </legend>
              <div className={`grid gap-3 ${only ? "" : "md:grid-cols-3"}`}>
                {languagesOf(info.key).filter(({ id }) => !only || id === only).map(({ id, name }) => (
                  <TextBox key={id} language={t(name)} lang={id} label={label} original={builtIn(id, path)}
                    changed={keyOf(id, path) in changes} value={draft[keyOf(id, path)]} onChange={text => edit(keyOf(id, path), text)} />
                ))}
              </div>
            </fieldset>
          ))}
        </div>

        {waiting && !isDirty && (
          <div className="sticky bottom-3 mt-4 rounded-lg bg-white shadow-lg">
            <UndoNotice text={t("Yadda saxlandı")} until={waiting.until} onUndo={() => save(waiting.before, true)}
              onElapsed={() => { setWaiting(null); setMessage({ tone: "success", text: t("Yeni mətn artıq saytdadır.") }); }} />
          </div>
        )}
        {message && <div className={`mt-4 rounded-lg bg-white ${isDirty ? "" : "sticky bottom-3 shadow-lg"}`}><Notice tone={message.tone}>{message.text}</Notice></div>}
        {isDirty && (
          <div className="sticky bottom-3 mt-4 flex flex-wrap items-center gap-2 rounded-xl border border-gold/40 bg-white p-3 shadow-lg">
            <span className="mr-auto text-sm">{t("Dəyişiklik hələ saytda deyil.")}</span>
            <Button disabled={saving} onClick={() => { setMessage(null); setDraft(saved.values); }}>{t("Ləğv et")}</Button>
            <Button tone="primary" disabled={saving} onClick={() => save(changes)}>{saving ? t("Saxlanır…") : t("Yadda saxla")}</Button>
          </div>
        )}
        </div>
      </div>

      {previous && (
        <Dialog title={t("{title}: əvvəlki halları", { title: info.title })} onClose={() => setPrevious(null)}>
          {previous.length === 0 && <p className="mb-4 text-soft">{t("Bu mətnlər hələ dəyişdirilməyib.")}</p>}
          <ul className="mb-4 max-h-96 space-y-3 overflow-y-auto">
            {previous.map(revision => (
              <li key={revision.replacedAt} className="flex items-center gap-3 rounded-lg border border-line p-3">
                <span className="mr-auto min-w-0 text-sm">
                  {t("{moment} qədər", { moment: formatMoment(revision.replacedAt) })}
                  <span className="block break-words text-soft">{differenceFrom(info, saved.values, revision.values)}</span>
                </span>
                <Button onClick={() => { setMessage(null); setDraft(revision.values); setPrevious(null); }}>{t("Qaytar")}</Button>
              </li>
            ))}
          </ul>
          <Button className="w-full" onClick={() => setPrevious(null)}>{t("Bağla")}</Button>
        </Dialog>
      )}
    </details>
  );
}

/** Tells the old states apart: the first text that was different then, and how many more. */
function differenceFrom(info: TextGroupInfo, now: TextValues, then: TextValues): string {
  const different = info.fields.flatMap(({ path, label }) => languagesOf(info.key)
    .filter(({ id }) => now[keyOf(id, path)] !== then[keyOf(id, path)])
    .map(({ id }) => `${label} (${id.toUpperCase()}): ${then[keyOf(id, path)] ?? builtIn(id, path).text}`));
  if (different.length === 0) return t("İndiki ilə eynidir");
  const first = different[0].length > 120 ? `${different[0].slice(0, 120)}…` : different[0];
  return different.length === 1 ? first : t("{text} və daha {count} mətn", { text: first, count: different.length - 1 });
}

function TextBox({ language, lang, label, original, changed, value, onChange }: {
  language: string; lang: string; label: string; original: BuiltInText; changed: boolean;
  value: string | undefined; onChange: (text: string | undefined) => void;
}) {
  const text = value ?? original.text;
  return (
    <div>
      <div className="mb-1 flex min-h-6 items-center justify-between gap-2 text-sm text-soft">
        <span>{language}</span>
        {changed && (
          <button type="button" title={t("İlkin mətn: {text}", { text: original.text })} onClick={() => onChange(undefined)}
            className="flex items-center gap-1 text-forest hover:underline">
            <RotateCcw className="size-3.5" aria-hidden />{t("İlkin mətnə qaytar")}
          </button>
        )}
      </div>
      <textarea aria-label={`${label}, ${language}`} lang={lang === "all" ? undefined : lang} dir={lang === "ar" ? "rtl" : undefined} inputMode={original.kind === "phone" ? "tel" : undefined} value={text} maxLength={MAX_LENGTH} placeholder={original.text}
        rows={original.kind === "list" ? Math.min(12, text.split("\n").length + 1) : Math.min(8, Math.ceil(Math.max(text.length, 1) / 34))}
        onChange={event => onChange(event.target.value)}
        className={`w-full rounded-lg border bg-white px-3 py-2 text-base md:text-sm ${changed ? "border-forest" : "border-line"}`} />
    </div>
  );
}
