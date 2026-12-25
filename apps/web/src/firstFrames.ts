/** Videos whose first frame is kept as a small picture in public/hero, shown until the video moves. */
const NAMES = ["Winter_1", "Winter_2", "cover"];

/** The snow videos lose their subject when a wide screen cuts off their top and bottom, so there they are shown whole. */
export const isShownWhole = (url: string) => /\/videos\/Winter_[12]\.mp4$/.test(url);

/** A video added from the panel has none; the dark backdrop shows until it starts. */
export function firstFrame(url: string): string | undefined {
  const name = NAMES.find(known => url.endsWith(`/videos/${known}.mp4`));
  return name && `/hero/${name}.jpg`;
}
