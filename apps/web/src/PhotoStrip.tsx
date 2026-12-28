import { useEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, X } from "lucide-react";
import { tryAlternateImageFormat } from "@/media";
import { SWIPE_ITEM, SWIPE_ROW, useSwipeRow } from "@/useSwipeRow";
import { countAction, countReturn } from "@/visits";

const SHOWN = 3;
/** The next picture is to the right, in Arabic to the left. */
const forward = () => (document.documentElement.dir === "rtl" ? -1 : 1);

/** Small pictures under a room's things; a click opens them large. */
export function PhotoStrip({ name, photos }: { name: string; photos: readonly string[] }) {
  const [opened, setOpened] = useState<number | null>(null);
  if (photos.length === 0) return null;
  const hidden = photos.length - SHOWN;
  return (
    <>
      <div className="grid max-w-58 grid-cols-3 gap-2">
        {photos.slice(0, SHOWN).map((url, index) => (
          <button key={url} type="button" data-action="roomPhotos" onClick={() => setOpened(index)} aria-label={`${name} ${index + 1}/${photos.length}`}
            className="relative aspect-square overflow-hidden rounded-lg ring-primary transition hover:ring-2 focus-visible:ring-2">
            <img src={url} alt="" loading="lazy" decoding="async" onError={tryAlternateImageFormat} className="h-full w-full object-cover" />
            {hidden > 0 && index === SHOWN - 1 && (
              <span dir="ltr" className="absolute inset-0 flex items-center justify-center bg-black/50 text-sm font-medium text-white">+{hidden}</span>
            )}
          </button>
        ))}
      </div>
      {opened !== null && <Viewer name={name} photos={photos} start={opened} onClose={() => { setOpened(null); countReturn(); }} />}
    </>
  );
}

function Viewer({ name, photos, start, onClose }: { name: string; photos: readonly string[]; start: number; onClose: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null);
  const { row, index, onScroll, show, step } = useSwipeRow(photos.length, () => countAction("roomPhotos"));

  useEffect(() => {
    const page = document.documentElement;
    const overflow = page.style.overflow;
    dialog.current?.showModal();
    show(start, true);
    page.style.overflow = "hidden";
    return () => { page.style.overflow = overflow; };
  }, []);

  const arrow = "absolute top-1/2 flex h-11 w-11 -translate-y-1/2 items-center justify-center rounded-full bg-black/50 text-white transition-colors hover:bg-black/70";
  return (
    <dialog ref={dialog} aria-label={name} onClose={onClose}
      onClick={event => { if (event.target instanceof Element && !event.target.closest("button, img")) dialog.current?.close(); }}
      onKeyDown={event => {
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
        event.preventDefault();
        step(event.key === "ArrowRight" ? forward() : -forward());
      }}
      className="fixed inset-0 m-0 h-dvh max-h-none w-screen max-w-none bg-black/90 p-0 text-white">
      <div className="flex h-full flex-col">
        <div className="flex items-center justify-between gap-4 p-4">
          <p className="font-medium">{name} <span className="ms-2 text-white/70">{index + 1} / {photos.length}</span></p>
          <button type="button" onClick={() => dialog.current?.close()} aria-label="close"
            className="flex h-11 w-11 items-center justify-center rounded-full bg-white/20 transition-colors hover:bg-white/40">
            <X className="h-5 w-5" />
          </button>
        </div>
        <div ref={row} onScroll={onScroll} className={`min-h-0 flex-1 ${SWIPE_ROW}`}>
          {photos.map(url => (
            <div key={url} className={`flex items-center justify-center px-4 pb-6 ${SWIPE_ITEM}`}>
              <img src={url} alt={name} loading="lazy" decoding="async" draggable={false} onError={tryAlternateImageFormat} className="max-h-full max-w-full rounded-lg object-contain" />
            </div>
          ))}
        </div>
      </div>
      {photos.length > 1 && (
        <>
          <button type="button" data-action="roomPhotos" onClick={() => step(-1)} aria-label="prev" className={`${arrow} start-3`}><ChevronLeft className="h-6 w-6 rtl:-scale-x-100" /></button>
          <button type="button" data-action="roomPhotos" onClick={() => step(1)} aria-label="next" className={`${arrow} end-3`}><ChevronRight className="h-6 w-6 rtl:-scale-x-100" /></button>
        </>
      )}
    </dialog>
  );
}
