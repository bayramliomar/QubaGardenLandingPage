import { useEffect, useRef, useState } from "react";
import type { SiteMedia } from "@/media";
import { firstFrame, houseClip, isShownWhole } from "@/firstFrames";
import { VideoFiles } from "@/VideoFiles";

const FADE_MS = 700;
/** On a wide screen an upright video stands whole in the middle, and its edges melt into the blurred picture behind it. */
const WHOLE = "landscape:object-contain landscape:[mask-image:linear-gradient(to_right,transparent_calc(50%-28.1svh),black_calc(50%-18svh),black_calc(50%+18svh),transparent_calc(50%+28.1svh))]";
/** The same for the house cut out of its video, three wide and two high. */
const HOUSE = "[@media(min-aspect-ratio:3/2)]:object-contain [@media(min-aspect-ratio:3/2)]:[mask-image:linear-gradient(to_right,transparent_calc(50%-75svh),black_calc(50%-50svh),black_calc(50%+50svh),transparent_calc(50%+75svh))]";
/** How long the old video may cover for a slow new one before its first frame is shown instead. */
const PATIENCE_MS = 2500;

interface Layer { media: SiteMedia; ready: boolean }

/** The full-screen picture behind the title. The old slide keeps moving until the new one can be shown, then they cross-fade. */
export function HeroBackdrop({ slides, index, play, muted, onBlocked }: {
  slides: readonly SiteMedia[]; index: number; play: boolean; muted: boolean; onBlocked: () => void;
}) {
  const slide = slides[index];
  const [layers, setLayers] = useState<readonly Layer[]>([{ media: slide, ready: true }]);
  const currentReady = layers.some(layer => layer.media.url === slide.url && layer.ready);

  useEffect(() => {
    setLayers(old => {
      const current = old.find(layer => layer.media.url === slide.url) ?? { media: slide, ready: false };
      return [...old.filter(layer => layer.ready && layer !== current).slice(-1), current];
    });
  }, [slide.url]);

  const dropOthers = () => setLayers(old => old.filter(layer => layer.media.url === slide.url));

  // The end of the fade removes the old slide. A slide that was already visible has no fade, hence the timer.
  useEffect(() => {
    if (!currentReady) return;
    const timer = setTimeout(dropOthers, FADE_MS * 10);
    return () => clearTimeout(timer);
  }, [currentReady, slide.url]);

  // Small files; having them at hand makes every change look immediate.
  useEffect(() => {
    for (const { url } of slides) { const frame = houseClip(url, window.innerWidth > window.innerHeight)?.frame ?? firstFrame(url); if (frame) new Image().src = frame; }
  }, [slides]);

  const reveal = (url: string) => setLayers(old => old.map(layer => layer.media.url === url && !layer.ready ? { ...layer, ready: true } : layer));

  return (
    <div className="absolute inset-0 bg-zinc-900">
      {layers.map(({ media, ready }) => (
        <div key={media.url} onTransitionEnd={event => { if (event.target === event.currentTarget && ready && media.url === slide.url) dropOthers(); }}
          className={`absolute inset-0 transition-opacity ease-in-out ${ready ? "opacity-100" : "opacity-0"}`} style={{ transitionDuration: `${FADE_MS}ms` }}>
          {media.kind === "image"
            ? <img src={media.url} alt="" decoding="async" onLoad={() => reveal(media.url)} className="absolute inset-0 h-full w-full object-cover" />
            : <VideoLayer media={media} play={play} muted={muted || media.url !== slide.url} onReady={() => reveal(media.url)} onBlocked={onBlocked} />}
        </div>
      ))}
    </div>
  );
}

function VideoLayer({ media, play, muted, onReady, onBlocked }: {
  media: SiteMedia; play: boolean; muted: boolean; onReady: () => void; onBlocked: () => void;
}) {
  const video = useRef<HTMLVideoElement>(null);
  const [wanted, setWanted] = useState(play);
  const [moving, setMoving] = useState(false);
  // Chosen once: turning the phone must not download another video.
  const [clip] = useState(() => houseClip(media.url, window.innerWidth > window.innerHeight));
  const frame = clip?.frame ?? firstFrame(media.url), whole = isShownWhole(media.url), blurred = whole || clip !== undefined;
  const fit = whole ? WHOLE : clip ? HOUSE : "";

  // Nothing is downloaded before the first play; after that a pause keeps its place.
  useEffect(() => { if (play) setWanted(true); }, [play]);

  useEffect(() => {
    if (!play) { video.current?.pause(); return; }
    // Leaving a slide also ends its play() with an error; only a browser that forbids playing counts.
    video.current?.play().catch((error: DOMException) => { if (error.name === "NotAllowedError") onBlocked(); });
  }, [play, wanted]);

  useEffect(() => {
    const timer = setTimeout(onReady, PATIENCE_MS);
    return () => clearTimeout(timer);
  }, []);

  return (
    <>
      {frame && blurred && <img src={clip?.sides ?? frame} alt="" className="absolute inset-0 hidden h-full w-full scale-110 object-cover blur-2xl landscape:block" />}
      {frame && <img src={frame} alt="" fetchPriority="high" className={`absolute inset-0 h-full w-full object-cover ${fit}`} />}
      {wanted && (
        <video ref={video} muted={muted} loop playsInline preload="auto" aria-hidden="true"
          onPlaying={() => { setMoving(true); onReady(); }}
          className={`absolute inset-0 h-full w-full object-cover ${fit} transition-opacity duration-300 ${moving ? "opacity-100" : "opacity-0"}`}>
          <VideoFiles video={clip?.video ?? media} whole={whole} onFail={onReady} />
        </video>
      )}
    </>
  );
}
