import type { SyntheticEvent } from "react";
import { parseTexts, type TextChanges } from "./siteTexts.ts";

export interface SiteMedia { kind: "image" | "video"; url: string }

/** Same names as the answer of `GET /v1/site`. */
export type SiteContent = Record<
  "hero" | "about" | "floor1Gallery" | "floor2Gallery" | "floor1Video" | "floor2Video",
  SiteMedia[]
> & { texts: TextChanges };

const MEDIA_BASE_URL = "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev";
const CACHE_KEY = "qgr_site_content";

const video = (name: string): SiteMedia => ({ kind: "video", url: `${MEDIA_BASE_URL}/videos/${name}.mp4` });
const imageUrl = (folder: string, number: number) => `${MEDIA_BASE_URL}/images/${folder}/${folder}-${number}-optimized.jpg`;
const gallery = (folder: string, numbers: number[]): SiteMedia[] =>
  numbers.map(number => ({ kind: "image", url: imageUrl(folder, number) }));
/** Added from the admin panel. */
const uploaded = (name: string): SiteMedia => ({ kind: "image", url: `https://calendar.qubagarden.com/media/${name}.jpg` });

/** Shown behind the videos until they load. */
export const BACKDROP_URL = imageUrl("outdoor", 1);

/** The house from outside, both floors and the first floor's door in view. */
export const HOUSE_URL = imageUrl("floor1", 0);

/** Used until the server answers, and whenever it cannot. */
export const defaultContent: SiteContent = {
  hero: [video("Winter_2"), video("Winter_1"), video("cover")],
  about: [video("waterfall")],
  floor1Gallery: gallery("floor1", [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 16, 17, 18]),
  floor2Gallery: [
    ...gallery("floor2", [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18]),
    ...["01a2abb396507084ba5d09b774c347c8", "01a2abb39a6e72f09fb7204cbb3b4540", "01a2abb39db2718fadaa2d242289c801"].map(uploaded),
    ...gallery("floor2", [19]),
  ],
  floor1Video: [video("cover")],
  floor2Video: [video("cover")],
  texts: {},
};

const isMedia = (item: SiteMedia) => (item?.kind === "image" || item?.kind === "video") && /^https?:\/\//.test(item.url);

/** `null` when any section is missing or malformed: half a site is worse than the default one. */
function parseContent(value: unknown): SiteContent | null {
  const content = value as SiteContent | null;
  const { texts: _, ...media } = defaultContent;
  const keys = Object.keys(media) as (keyof typeof media)[];
  return content && keys.every(key => Array.isArray(content[key]) && content[key].every(isMedia)) && content.hero.length > 0
    ? { ...content, texts: parseTexts(content.texts) }
    : null;
}

/** The last answer seen by this browser, so a returning guest does not see the old pictures flash. */
export function loadCachedContent(): SiteContent {
  try {
    return parseContent(JSON.parse(localStorage.getItem(CACHE_KEY) ?? "null")) ?? defaultContent;
  } catch {
    return defaultContent;
  }
}

export async function fetchContent(): Promise<SiteContent | null> {
  try {
    const response = await fetch(`${import.meta.env.BASE_URL}api/site`);
    const content = response.ok ? parseContent(await response.json()) : null;
    if (content) localStorage.setItem(CACHE_KEY, JSON.stringify(content));
    return content;
  } catch {
    return null;
  }
}

export function tryAlternateImageFormat(event: SyntheticEvent<HTMLImageElement>): void {
  const img = event.currentTarget;
  if (img.dataset.fallbackTried === "true") return;

  const url = new URL(img.currentSrc || img.src, window.location.origin);
  const nextPath = /\.jpe?g$/.test(url.pathname)
    ? url.pathname.replace(/\.jpe?g$/, ".png")
    : url.pathname.replace(/\.png$/, ".jpg");
  if (nextPath === url.pathname) return;

  img.dataset.fallbackTried = "true";
  img.src = `${url.origin}${nextPath}${url.search}`;
}
