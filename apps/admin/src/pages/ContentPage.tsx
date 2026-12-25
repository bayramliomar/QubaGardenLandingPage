import { useCallback, useEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, Plus, Undo2, X } from "lucide-react";
import { api, HOLD_MS, messageOf, type Media, type PreviousSection, type Section, type SectionKey } from "../api";
import { formatMoment } from "../dates";
import { t, type Text } from "../i18n";
import { prepareFile } from "../prepareFile";
import { Button, Dialog, Notice, UndoNotice } from "../ui";

interface SectionInfo { key: SectionKey; title: Text; hint?: Text; accept: string; max: number; min: number }

const IMAGES = "image/jpeg,image/png,image/webp,image/heic";
const SECTIONS: SectionInfo[] = [
  { key: "hero", title: "Yuxarı karusel", hint: "Sayt açılanda ilk görünən video və şəkillər.", accept: `${IMAGES},video/mp4`, min: 1, max: 10 },
  { key: "floor1Gallery", title: "1-ci mərtəbə — şəkillər", accept: IMAGES, min: 1, max: 40 },
  { key: "floor1Video", title: "1-ci mərtəbə — video", accept: "video/mp4", min: 0, max: 1 },
  { key: "floor2Gallery", title: "2-ci mərtəbə — şəkillər", accept: IMAGES, min: 1, max: 40 },
  { key: "floor2Video", title: "2-ci mərtəbə — video", accept: "video/mp4", min: 0, max: 1 },
  { key: "about", title: "«Haqqımızda» fon videosu", accept: "video/mp4", min: 1, max: 1 },
];

export function ContentPage({ onUnsavedChange }: { onUnsavedChange: (unsaved: boolean) => void }) {
  const [sections, setSections] = useState<Section[] | null>(null);
  const [error, setError] = useState("");
  const dirty = useRef(new Set<SectionKey>());

  const load = useCallback(() => api.content().then(setSections, reason => setError(messageOf(reason))), []);
  useEffect(() => { void load(); }, [load]);

  const markDirty = useCallback((key: SectionKey, isDirty: boolean) => {
    if (isDirty) dirty.current.add(key);
    else dirty.current.delete(key);
    onUnsavedChange(dirty.current.size > 0);
  }, [onUnsavedChange]);

  return (
    <div className="space-y-6">
      <h1 className="font-serif text-2xl">{t("Saytdakı şəkil və videolar")}</h1>
      {error && <Notice tone="error">{error}</Notice>}
      {sections && SECTIONS.map(info => {
        const section = sections.find(candidate => candidate.key === info.key);
        return section && <SectionEditor key={info.key} info={info} section={section} onSaved={load} onDirtyChange={markDirty} />;
      })}
    </div>
  );
}

const sameOrder = (a: Media[], b: Media[]) => a.length === b.length && a.every((media, index) => media.id === b[index].id);

function SectionEditor({ info, section, onSaved, onDirtyChange }: {
  info: SectionInfo; section: Section; onSaved: () => Promise<void>; onDirtyChange: (key: SectionKey, dirty: boolean) => void;
}) {
  const [media, setMedia] = useState(section.media);
  const [progress, setProgress] = useState<string | null>(null);
  const [message, setMessage] = useState<{ tone: "error" | "success" | "info"; text: string } | null>(null);
  const [saving, setSaving] = useState(false);
  /** What the site still shows while the last change waits. */
  const [waiting, setWaiting] = useState<{ before: Media[]; until: number } | null>(null);
  const [previous, setPrevious] = useState<PreviousSection[] | null>(null);
  const [dragged, setDragged] = useState<number | null>(null);
  const input = useRef<HTMLInputElement>(null);
  const isDirty = !sameOrder(media, section.media);
  const single = info.max === 1;

  useEffect(() => setMedia(section.media), [section]);
  useEffect(() => onDirtyChange(info.key, isDirty), [info.key, isDirty, onDirtyChange]);

  const change = (next: Media[]) => { setMessage(null); setMedia(next); };
  const move = (from: number, to: number) => {
    if (to < 0 || to >= media.length || from === to) return;
    const next = [...media];
    next.splice(to, 0, ...next.splice(from, 1));
    change(next);
  };

  const addFiles = async (files: File[]) => {
    setMessage(null);
    const failures: string[] = [];
    for (const [index, file] of files.entries()) {
      const prefix = files.length > 1 ? `${index + 1}/${files.length}: ` : "";
      try {
        setProgress(prefix + t("hazırlanır…"));
        const uploaded = await api.upload(await prepareFile(file), percent => setProgress(prefix + t("{percent}% yükləndi", { percent })));
        setMedia(current => (single ? [uploaded] : [...current, uploaded]));
      } catch (reason) {
        failures.push(messageOf(reason));
      }
    }
    setProgress(null);
    if (failures.length > 0) setMessage({ tone: "error", text: failures.join(" ") });
  };

  const save = async (next: Media[], isUndo = false) => {
    setSaving(true);
    setMessage(null);
    try {
      await api.saveSection(info.key, section.version, next.map(item => item.id));
      // Several changes in a row are taken back together: the site has seen none of them.
      const before = waiting?.before ?? section.media;
      setWaiting(isUndo ? null : { before, until: Date.now() + HOLD_MS });
      await onSaved();
      if (isUndo) setMessage({ tone: "info", text: t("Geri alındı. Saytda heç nə dəyişmədi.") });
    } catch (reason) {
      setMessage({ tone: "error", text: messageOf(reason) });
    } finally {
      setSaving(false);
    }
  };

  const showPrevious = () => api.previousContent(info.key).then(setPrevious, reason => setMessage({ tone: "error", text: messageOf(reason) }));

  return (
    <section aria-label={t(info.title)} className="rounded-2xl border border-line bg-white p-4 sm:p-5">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="text-lg font-semibold">{t(info.title)} {!single && <span className="font-normal text-soft">({media.length})</span>}</h2>
          {info.hint && <p className="text-sm text-soft">{t(info.hint)}</p>}
        </div>
        <button type="button" onClick={showPrevious} className="flex min-h-11 items-center gap-2 text-sm text-soft hover:text-ink">
          <Undo2 className="size-4" aria-hidden />{t("Əvvəlki halları")}
        </button>
      </div>

      <ol className={`grid gap-3 ${single ? "max-w-sm" : "grid-cols-2 sm:grid-cols-3 lg:grid-cols-4"}`}>
        {media.map((item, index) => (
          <li key={item.id} draggable={!single}
            onDragStart={() => setDragged(index)} onDragEnd={() => setDragged(null)}
            onDragOver={event => { if (dragged !== null) event.preventDefault(); }}
            onDrop={event => { event.preventDefault(); if (dragged !== null) move(dragged, index); }}
            className={`overflow-hidden rounded-xl border border-line bg-paper ${dragged === index ? "opacity-40" : ""}`}>
            <Thumbnail media={item} />
            <div className="flex items-center justify-between">
              {!single && <IconButton label={t("Fayl {number}: irəli çək", { number: index + 1 })} disabled={index === 0} onClick={() => move(index, index - 1)}><ChevronLeft /></IconButton>}
              <span className="px-1 text-center text-sm leading-tight text-soft">{single ? t("Video") : `${index + 1}${item.kind === "video" ? ` · ${t("Video")}` : ""}`}</span>
              {!single && <IconButton label={t("Fayl {number}: geri çək", { number: index + 1 })} disabled={index === media.length - 1} onClick={() => move(index, index + 1)}><ChevronRight /></IconButton>}
              {media.length > info.min && (
                <IconButton label={t("Fayl {number}: çıxar", { number: index + 1 })} onClick={() => change(media.filter(other => other !== item))}><X className="text-danger" /></IconButton>
              )}
            </div>
          </li>
        ))}
        {(single || media.length < info.max) && (
          <li>
            <button type="button" disabled={progress !== null} onClick={() => input.current?.click()}
              className="flex min-h-32 h-full w-full flex-col items-center justify-center gap-2 rounded-xl border-2 border-dashed border-line text-sm text-soft hover:border-forest hover:text-forest">
              <Plus className="size-6" aria-hidden />
              {progress ?? (single && media.length > 0 ? t("Başqa video seç") : t("Əlavə et"))}
            </button>
            <input ref={input} type="file" hidden accept={info.accept} multiple={!single}
              onChange={event => { const files = [...(event.target.files ?? [])]; event.target.value = ""; void addFiles(files); }} />
          </li>
        )}
      </ol>

      {waiting && !isDirty && (
        <div className="mt-4">
          <UndoNotice text={t("Yadda saxlandı")} until={waiting.until} onUndo={() => save(waiting.before, true)}
            onElapsed={() => { setWaiting(null); setMessage({ tone: "success", text: t("Yeni hal artıq saytdadır.") }); }} />
        </div>
      )}
      {message && <div className="mt-4"><Notice tone={message.tone}>{message.text}</Notice></div>}
      {isDirty && (
        <div className="sticky bottom-3 mt-4 flex flex-wrap items-center gap-2 rounded-xl border border-gold/40 bg-white p-3 shadow-lg">
          <span className="mr-auto text-sm">{t("Dəyişiklik hələ saytda deyil.")}</span>
          <Button disabled={saving || progress !== null} onClick={() => change(section.media)}>{t("Ləğv et")}</Button>
          <Button tone="primary" disabled={saving || progress !== null} onClick={() => save(media)}>{saving ? t("Saxlanır…") : t("Yadda saxla")}</Button>
        </div>
      )}

      {previous && (
        <Dialog title={t("{title}: əvvəlki halları", { title: t(info.title) })} onClose={() => setPrevious(null)}>
          {previous.length === 0 && <p className="mb-4 text-soft">{t("Bu bölmə hələ dəyişdirilməyib.")}</p>}
          <ul className="mb-4 max-h-96 space-y-3 overflow-y-auto">
            {previous.map(revision => (
              <li key={revision.replacedAt} className="flex items-center gap-3 rounded-lg border border-line p-2">
                {revision.media[0] && <div className="w-24 shrink-0 overflow-hidden rounded"><Thumbnail media={revision.media[0]} /></div>}
                <span className="mr-auto text-sm">{t("{moment} qədər", { moment: formatMoment(revision.replacedAt) })}<br /><span className="text-soft">{t("{count} fayl", { count: revision.media.length })}</span></span>
                <Button onClick={() => { change(revision.media); setPrevious(null); }}>{t("Qaytar")}</Button>
              </li>
            ))}
          </ul>
          <Button className="w-full" onClick={() => setPrevious(null)}>{t("Bağla")}</Button>
        </Dialog>
      )}
    </section>
  );
}

function Thumbnail({ media }: { media: Media }) {
  return media.kind === "image"
    ? <img src={media.url} alt="" loading="lazy" draggable={false} className="aspect-[4/3] w-full object-cover" />
    : <video src={`${media.url}#t=0.5`} preload="metadata" muted playsInline controls={false} className="aspect-[4/3] w-full bg-black object-cover" />;
}

function IconButton({ label, ...props }: { label: string; disabled?: boolean; onClick: () => void; children: React.ReactNode }) {
  return <button type="button" aria-label={label} title={label} {...props} className="flex size-11 items-center justify-center text-soft hover:text-ink disabled:opacity-25 [&_svg]:size-5" />;
}
