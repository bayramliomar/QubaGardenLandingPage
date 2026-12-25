import type { SiteMedia } from "./media.ts";

/** A smaller copy of a video. `size` is the shorter side of its picture. */
export interface VideoCopy { size: number; url: string }

export interface Screen {
  /** The place the video fills, in CSS pixels. */
  width: number; height: number;
  /** Real pixels per CSS pixel. */
  density: number;
  /** A slow connection, or a guest who asked the browser to save data. */
  saving: boolean;
  /** The video is shown from top to bottom instead of filling the width. */
  whole?: boolean;
}

/** The videos are filmed upright: 9 wide, 16 high. */
const UPRIGHT = 9 / 16;
/** Above two real pixels per CSS pixel nobody sees the difference in a moving picture. */
const MAX_DENSITY = 2;
/** A video stretched by a third still looks sharp, and it is half the download. */
const STRETCH = 0.75;

const isWebm = (copy: VideoCopy) => copy.url.endsWith(".webm");

/** The files to offer the browser, best first. It plays the first one it can, so the original comes last. */
export function videoSources(video: SiteMedia, screen: Screen): string[] {
  const copies = [...video.sources ?? []].sort((a, b) => a.size - b.size);
  const webm = copies.filter(isWebm);
  const needed = (screen.whole ? Math.min : Math.max)(screen.width, screen.height * UPRIGHT) * Math.min(screen.density, MAX_DENSITY) * STRETCH;
  const chosen = screen.saving ? webm[0] : webm.find(copy => copy.size >= needed) ?? webm.at(-1);
  const others = copies.filter(copy => !isWebm(copy));
  return [...new Set([...chosen ? [chosen.url] : [], ...others.map(copy => copy.url), video.url])];
}

export const videoType = (url: string) => url.endsWith(".webm") ? 'video/webm; codecs="vp9,opus"' : undefined;

interface Connection { saveData?: boolean; effectiveType?: string }

export function currentScreen(): Screen {
  // Safari and Firefox do not tell the speed; they are treated as fast.
  const { connection } = navigator as Navigator & { connection?: Connection };
  return {
    width: window.innerWidth,
    height: window.innerHeight,
    density: window.devicePixelRatio || 1,
    saving: connection?.saveData === true || /^(slow-2g|2g|3g)$/.test(connection?.effectiveType ?? ""),
  };
}
