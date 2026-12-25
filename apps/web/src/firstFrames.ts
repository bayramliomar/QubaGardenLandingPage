import type { SiteMedia } from "./media.ts";

/** Videos whose first frame is kept as a small picture in public/hero, shown until the video moves. */
const NAMES = ["Winter_1", "Winter_2", "cover"];

/** The night snow loses its subject when a wide screen cuts off its top and bottom, so there it is shown whole. */
export const isShownWhole = (url: string) => /\/videos\/Winter_1\.mp4$/.test(url);

/** `sides` is blurred beside the video on a wide screen. */
export interface Clip { video: SiteMedia; frame: string; sides: string }

/** Of the snow by day only the seconds with the house are shown, slowed down: on a wide screen cut to the house itself, on an upright one as filmed. */
export function houseClip(url: string, wide: boolean): Clip | undefined {
  if (!url.endsWith("/videos/Winter_2.mp4")) return undefined;
  const file = `/hero/house-snow-${wide ? "wide" : "tall"}`;
  return { video: { kind: "video", url: `${file}.mp4`, sources: [{ size: 720, url: `${file}.webm` }] }, frame: `${file}.jpg`, sides: "/hero/house-snow-sides.jpg" };
}

/** A video added from the panel has none; the dark backdrop shows until it starts. */
export function firstFrame(url: string): string | undefined {
  const name = NAMES.find(known => url.endsWith(`/videos/${known}.mp4`));
  return name && `/hero/${name}.jpg`;
}
