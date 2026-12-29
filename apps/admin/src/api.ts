import type { RoomKey } from "../../web/src/roomPhotos";
import { t, translateServer } from "./i18n";

export type Unit = "floor1" | "floor2" | "wholeHouse";
export type Channel = "airbnb" | "booking" | "vrbo" | "direct";
export type SectionKey = "hero" | "about" | "floor1Gallery" | "floor2Gallery" | "floor1Video" | "floor2Video" | RoomKey;

export interface Media {
  id: string;
  kind: "image" | "video";
  url: string;
  /** A small copy of a video; `null` until the server has made it. */
  preview: string | null;
  /** The sizes of a video that are ready. */
  sizes: number[];
  /** The server could not convert the video; the site shows the original. */
  failed: boolean;
}
export interface Section { key: SectionKey; version: number; media: Media[] }
export interface PreviousSection { replacedAt: string; media: Media[] }
export type TextGroup = "nav" | "hero" | "booking" | "about" | "floors" | "amenities" | "whyUs" | "location" | "footer" | "contact";
/** `az.hero.title` → text; only texts that differ from the site's built-in ones. */
export type TextValues = Record<string, string>;
export interface Texts { group: TextGroup; version: number; values: TextValues }
export interface PreviousTexts { replacedAt: string; values: TextValues }
export interface Block { start: string; end: string; manual: boolean; channel: Channel | null; from: Unit; note: string | null }
/** Days a platform shows as closed without saying whose reservation it is. */
export interface Closure { start: string; end: string; channel: Channel; from: Unit }
export interface UnitCalendar { unit: Unit; blocks: Block[]; closures: Closure[] }
export interface Dates { unit: Unit; start: string; end: string; confirmed?: boolean; note?: string }
export interface Impact {
  nights: number;
  closedUnits: Unit[];
  alreadyOccupied: boolean;
  needsExplicitApproval: boolean;
  closedListings: { channel: Channel; unit: Unit }[];
}
export interface HistoryEntry { occurredAt: string; action: string; unit: Unit | null; actor: string; details: string }

export interface Assistant {
  notes: { version: number; text: string };
  /** Dollars spent in the last 30 days. */
  cost: number;
  conversations: { id: string; startedAt: string; messages: { isGuest: boolean; text: string }[] }[];
}

export interface Booking {
  number: number;
  unit: Unit;
  start: string;
  end: string;
  guests: number;
  name: string;
  phone: string;
  total: number;
  paid: number;
  remaining: number;
  confirmedAt: string;
}
export interface Income { total: number; count: number }
export interface Bookings { coming: Booking[]; past: Booking[]; income: Record<"today" | "week" | "month" | "all", Income> }

export interface VisitTotals { people: number; visits: number; averageSeconds: number }
export interface VisitDay { day: string; people: number }
export interface VisitCount { name: string; count: number }
/** One opening of the site. `address` is deleted after 30 days; `steps` is empty for visits from before they were counted. */
export interface Visit {
  id: string;
  startedAt: string;
  country: string;
  address: string | null;
  seconds: number;
  actions: string[];
  /** `seconds`: the time until the next step; together they make the whole visit. */
  steps: { name: string; floor: "floor1" | "floor2" | "whole" | null; seconds: number; isAction: boolean }[];
}
/** `code` is empty when the country is not known. */
export interface CountryCount extends VisitCount { code: string }
export interface Stats {
  start: string;
  end: string;
  totals: VisitTotals;
  /** `null`: nothing was counted that long ago. */
  previous: VisitTotals | null;
  changePercent: number | null;
  /** Set when counting began inside the period. */
  countedSince: string | null;
  /** The owner's own visits in the period; no other number contains them. */
  ownerVisits: number;
  countries: CountryCount[];
  actions: VisitCount[];
  days: VisitDay[];
  previousDays: VisitDay[];
}

export class ApiError extends Error {
  constructor(readonly status: number, message: string) {
    super(message);
  }
}

const unknownError = () => t("Alınmadı. İnterneti yoxlayıb yenidən cəhd edin.");
/** How long a change waits before guests and platforms see it: ChangeHold on the server, and 2 s for the answer to travel. */
export const HOLD_MS = 62_000;

const HEADERS = { "X-Admin-Request": "1" };

/** Called when the server no longer accepts the session. */
let onSignedOut: () => void = () => {};
export function setSignedOutHandler(handler: () => void) {
  onSignedOut = handler;
}

function toError(status: number, body: string): ApiError {
  let message = unknownError();
  try {
    const { detail } = JSON.parse(body) as { detail?: string };
    if (detail) message = translateServer(detail);
  } catch {
    // Not a ProblemDetails answer.
  }
  return new ApiError(status, message);
}

async function send<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`/api/v1/${path}`, {
      method,
      headers: body === undefined ? HEADERS : { ...HEADERS, "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(0, unknownError());
  }

  const text = await response.text();
  if (!response.ok) {
    if (response.status === 401 && path !== "session") onSignedOut();
    throw toError(response.status, text);
  }
  return (text ? JSON.parse(text) : undefined) as T;
}

/** Raw upload; XHR because fetch does not report upload progress. */
function upload(file: Blob, onProgress: (percent: number) => void): Promise<Media> {
  return new Promise((resolve, reject) => {
    const request = new XMLHttpRequest();
    request.open("POST", "/api/v1/media");
    request.setRequestHeader("X-Admin-Request", "1");
    request.upload.onprogress = event => onProgress(Math.round((event.loaded / event.total) * 100));
    request.onerror = () => reject(new ApiError(0, unknownError()));
    request.onload = () => {
      if (request.status === 200) {
        resolve(JSON.parse(request.responseText) as Media);
        return;
      }
      if (request.status === 401) onSignedOut();
      reject(toError(request.status, request.responseText));
    };
    request.send(file);
  });
}

export const api = {
  isSignedIn: () => send<void>("GET", "session"),
  signIn: (password: string, code: string) => send<void>("POST", "session", { password, code }),
  signOut: () => send<void>("DELETE", "session"),
  signOutEverywhere: () => send<void>("DELETE", "sessions"),
  beginSetup: (token: string) => send<{ secret: string }>("POST", "setup", { token }),
  completeSetup: (token: string, password: string, code: string) =>
    send<{ recoveryCodes: string[] }>("POST", "setup/complete", { token, password, code }),
  content: () => send<Section[]>("GET", "content"),
  previousContent: (key: SectionKey) => send<PreviousSection[]>("GET", `content/${key}/previous`),
  saveSection: (key: SectionKey, version: number, mediaIds: string[]) =>
    send<void>("PUT", `content/${key}`, { version, mediaIds }),
  upload,
  texts: () => send<Texts[]>("GET", "texts"),
  previousTexts: (group: TextGroup) => send<PreviousTexts[]>("GET", `texts/${group}/previous`),
  saveTexts: (group: TextGroup, version: number, values: TextValues) => send<void>("PUT", `texts/${group}`, { version, values }),
  calendar: (from: string, to: string) => send<UnitCalendar[]>("GET", `calendar?from=${from}&to=${to}`),
  preview: (dates: Dates) => send<Impact>("POST", "calendar/preview", dates),
  close: (dates: Dates) => send<void>("POST", "calendar/close", dates),
  /** `waiting`: the days open after the hold; otherwise they are open already. */
  open: (dates: Dates) => send<{ waiting: true } | undefined>("POST", "calendar/open", dates),
  undo: (dates: Dates) => send<void>("POST", "calendar/undo", dates),
  assistant: () => send<Assistant>("GET", "assistant"),
  saveAssistantNotes: (version: number, text: string) => send<void>("PUT", "assistant/notes", { version, text }),
  bookings: () => send<Bookings>("GET", "bookings"),
  history: () => send<HistoryEntry[]>("GET", "history"),
  stats: (days: number) => send<Stats>("GET", `stats?days=${days}`),
  visits: (days: number, country: string | null) => send<Visit[]>("GET", `stats/visits?days=${days}${country === null ? "" : `&country=${country}`}`),
};

export const messageOf = (error: unknown) => (error instanceof Error ? error.message : unknownError());
