import { useEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, X } from "lucide-react";
import { tryAlternateImageFormat } from "@/media";

const SHOWN = 3;
const SWIPE_PX = 40;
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
      {opened !== null && <Viewer name={name} photos={photos} start={opened} onClose={() => setOpened(null)} />}
    </>
  );
}

function Viewer({ name, photos, start, onClose }: { name: string; photos: readonly string[]; start: number; onClose: () => void }) {
  const [index, setIndex] = useState(start);
  const dialog = useRef<HTMLDialogElement>(null);
  const touchX = useRef(0);
  const move = (step: number) => setIndex(current => (current + step + photos.length) % photos.length);

  useEffect(() => {
    const page = document.documentElement;
    const overflow = page.style.overflow;
    dialog.current?.showModal();
    page.style.overflow = "hidden";
    return () => { page.style.overflow = overflow; };
  }, []);

  const arrow = "absolute top-1/2 flex h-11 w-11 -translate-y-1/2 items-center justify-center rounded-full bg-black/50 text-white transition-colors hover:bg-black/70";
  return (
    <dialog ref={dialog} aria-label={name} onClose={onClose}
      onClick={event => { if (event.target === event.currentTarget) dialog.current?.close(); }}
      onKeyDown={event => { if (event.key === "ArrowLeft") move(-forward()); if (event.key === "ArrowRight") move(forward()); }}
      onTouchStart={event => { touchX.current = event.touches[0].clientX; }}
      onTouchEnd={event => {
        const distance = event.changedTouches[0].clientX - touchX.current;
        if (photos.length > 1 && Math.abs(distance) > SWIPE_PX) move(distance > 0 ? -forward() : forward());
      }}
      className="fixed inset-0 m-0 h-dvh max-h-none w-screen max-w-none bg-black/90 p-0 text-white">
      <div className="pointer-events-none flex h-full flex-col">
        <div className="pointer-events-auto flex items-center justify-between gap-4 p-4">
          <p className="font-medium">{name} <span className="ms-2 text-white/70">{index + 1} / {photos.length}</span></p>
          <button type="button" onClick={() => dialog.current?.close()} aria-label="close"
            className="flex h-11 w-11 items-center justify-center rounded-full bg-white/20 transition-colors hover:bg-white/40">
            <X className="h-5 w-5" />
          </button>
        </div>
        <div className="flex min-h-0 flex-1 items-center justify-center px-4 pb-6">
          <img key={photos[index]} src={photos[index]} alt={name} onError={tryAlternateImageFormat}
            className="pointer-events-auto max-h-full max-w-full rounded-lg object-contain" />
        </div>
      </div>
      {photos.length > 1 && (
        <>
          <button type="button" data-action="roomPhotos" onClick={() => move(-1)} aria-label="prev" className={`${arrow} start-3`}><ChevronLeft className="h-6 w-6 rtl:-scale-x-100" /></button>
          <button type="button" data-action="roomPhotos" onClick={() => move(1)} aria-label="next" className={`${arrow} end-3`}><ChevronRight className="h-6 w-6 rtl:-scale-x-100" /></button>
        </>
      )}
    </dialog>
  );
}
