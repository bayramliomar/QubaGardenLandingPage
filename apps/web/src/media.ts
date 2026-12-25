import type { SyntheticEvent } from "react";
import { parseTexts, type TextChanges } from "./siteTexts.ts";
import { roomKeys, type RoomKey } from "./roomPhotos.ts";
import type { VideoCopy } from "./videoSources.ts";

export interface SiteMedia { kind: "image" | "video"; url: string; sources?: VideoCopy[] }

/** Same names as the answer of `GET /v1/site`. */
export type SiteContent = Record<
  "hero" | "about" | "floor1Gallery" | "floor2Gallery" | "floor1Video" | "floor2Video",
  SiteMedia[]
> & { texts: TextChanges; rooms: Partial<Record<RoomKey, string[]>> };

const MEDIA_BASE_URL = "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev";
const UPLOADS_URL = "https://calendar.qubagarden.com/media";
const CACHE_KEY = "qgr_site_content";

/** `id` is the video's number in the server's first list; its smaller copies are kept on our server. */
const video = (name: string, id: number, sizes: number[]): SiteMedia => {
  const copy = `${UPLOADS_URL}/${String(id).padStart(8, "0")}000070008000000000000000`;
  return {
    kind: "video",
    url: `${MEDIA_BASE_URL}/videos/${name}.mp4`,
    sources: [...sizes.map(size => ({ size, url: `${copy}-${size}.webm` })), { size: 720, url: `${copy}-720.mp4` }],
  };
};
const cover = video("cover", 1, [480, 720, 1080]);
const imageUrl = (folder: string, number: number) => `${MEDIA_BASE_URL}/images/${folder}/${folder}-${number}-optimized.jpg`;
const gallery = (folder: string, numbers: number[]): SiteMedia[] =>
  numbers.map(number => ({ kind: "image", url: imageUrl(folder, number) }));
/** Added from the admin panel. */
const uploaded = (name: string): SiteMedia => ({ kind: "image", url: `${UPLOADS_URL}/${name}.jpg` });

/** Shown behind the videos until they load. */
export const BACKDROP_URL = imageUrl("outdoor", 1);

/** The house from outside, both floors and the first floor's door in view. */
export const HOUSE_URL = imageUrl("floor1", 0);

/** Used until the server answers, and whenever it cannot. */
export const defaultContent: SiteContent = {
  hero: [video("Winter_2", 3, [480, 720, 1080]), video("Winter_1", 2, [480, 720]), cover],
  about: [video("waterfall", 4, [480, 720, 1080])],
  floor1Gallery: gallery("floor1", [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 16, 17, 18]),
  floor2Gallery: [
    ...gallery("floor2", [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18]),
    ...["01a2abb396507084ba5d09b774c347c8", "01a2abb39a6e72f09fb7204cbb3b4540", "01a2abb39db2718fadaa2d242289c801"].map(uploaded),
    ...gallery("floor2", [19]),
  ],
  floor1Video: [cover],
  floor2Video: [cover],
  texts: {},
  rooms: {},
};

const isMedia = (item: SiteMedia) => (item?.kind === "image" || item?.kind === "video") && /^https?:\/\//.test(item.url);

const isCopy = (copy: VideoCopy | null) => typeof copy?.size === "number" && /^https?:\/\//.test(copy.url);

/** Copies of the videos the site was built with, for an answer this browser kept from before the copies existed. */
const builtInCopies = (url: string) => [...defaultContent.hero, ...defaultContent.about].find(item => item.url === url)?.sources;

/** The copies only save traffic, so a broken one is left out instead of refusing the whole answer. */
function parseMedia({ kind, url, sources }: SiteMedia): SiteMedia {
  const copies = Array.isArray(sources) ? sources.filter(isCopy) : builtInCopies(url) ?? [];
  return copies.length > 0 ? { kind, url, sources: copies } : { kind, url };
}

/** From the server's answer (`floor1Room1`: pictures) or from this browser's own copy (`rooms`). */
function parseRooms(content: SiteContent & Partial<Record<RoomKey, unknown>>): SiteContent["rooms"] {
  const urlsOf = (list: unknown): string[] => Array.isArray(list)
    ? list.map(item => typeof item === "string" ? item : (item as SiteMedia | null)?.url).filter(url => typeof url === "string") : [];
  return Object.fromEntries([...roomKeys("floor1"), ...roomKeys("floor2")]
    .map(key => [key, urlsOf(content[key] ?? content.rooms?.[key])] as const).filter(([, urls]) => urls.length > 0));
}

/** `null` when any section is missing or malformed: half a site is worse than the default one. */
export function parseContent(value: unknown): SiteContent | null {
  const content = value as SiteContent | null;
  const { texts: _, rooms: __, ...media } = defaultContent;
  const keys = Object.keys(media) as (keyof typeof media)[];
  if (!content || !keys.every(key => Array.isArray(content[key]) && content[key].every(isMedia)) || content.hero.length === 0) return null;
  const sections = Object.fromEntries(keys.map(key => [key, content[key].map(parseMedia)])) as typeof media;
  return { ...sections, texts: parseTexts(content.texts), rooms: parseRooms(content) };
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
