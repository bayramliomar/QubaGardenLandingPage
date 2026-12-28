/**
 * Counts the visit on our own server: how long the page was on screen, which
 * of the actions below were used, and the way through the page step by step.
 * Nothing is stored on the visitor's device, and no third party is involved.
 *
 * Buttons are marked with `data-action`; links are recognised by address.
 * `data-floor` around a button tells which floor it was about.
 * The names are fixed on the server (`VisitActions`, `VisitStep`), others are ignored.
 */
const LINK_ACTIONS: [prefix: string, action: string][] = [
  ["https://wa.me/", "whatsapp"],
  ["tel:", "phone"],
  ["https://www.airbnb.", "airbnb"],
  ["https://www.instagram.com/", "instagram"],
  ["https://www.google.com/maps/", "map"],
];

/** The server keeps no more. */
const MAX_STEPS = 60;
const LOOK_EVERY_MS = 1_000;

function actionOf(target: EventTarget | null): string | undefined {
  if (!(target instanceof Element)) return undefined;
  const marked = target.closest<HTMLElement>("[data-action]");
  if (marked) return marked.dataset.action;
  const href = target.closest("a")?.getAttribute("href");
  return href ? LINK_ACTIONS.find(([prefix]) => href.startsWith(prefix))?.[1] : undefined;
}

/** Pages with one subject, counted like a section. */
const PAGES = ["partnership", "privacy"];

/** The section in the middle of the screen, or the page itself. */
function sectionNow(): string | undefined {
  const page = PAGES.find(name => location.pathname.endsWith(`/${name}`));
  if (page) return page;
  const middle = innerHeight / 2;
  return [...document.querySelectorAll("section[id]")].find(section => {
    const { top, bottom } = section.getBoundingClientRect();
    return top <= middle && bottom > middle;
  })?.id;
}

/** For what is not a plain click, such as turning the model. */
export let countAction: (action: string, floor?: string) => void = () => {};

/** What was open over the page (video, photos, chat) is closed: from here the time belongs to the section again. */
export let countReturn: () => void = () => {};

export function countVisit() {
  // Missing in browsers from before 2022.
  if (navigator.webdriver || !crypto.randomUUID) return;

  const id = crypto.randomUUID();
  const actions = new Set<string>();
  /** "12 floors", "40 photos:floor2": the second and what the guest came to or pressed. */
  const steps: string[] = [];
  let shownMs = 0;
  let shownSince = document.hidden ? null : performance.now();

  const secondsNow = () => Math.round((shownMs + (shownSince === null ? 0 : performance.now() - shownSince)) / 1000);

  // Totals every time, so a lost or repeated message does no harm.
  const send = () => {
    const body = JSON.stringify({ id, seconds: secondsNow(), actions: [...actions], steps });
    navigator.sendBeacon(`${import.meta.env.BASE_URL}api/visit`, new Blob([body], { type: "application/json" }));
  };

  const addStep = (second: number, name: string) => {
    if (steps.length < MAX_STEPS && steps.at(-1)?.split(" ")[1] !== name) steps.push(`${second} ${name}`);
  };

  // A section counts when it is still there at the next look: the ones only passed on the way do not.
  let seen: { section?: string; second: number } = { second: 0 };
  let recorded: string | undefined;

  /** The section on screen, written at once: before a press in it, and before leaving. */
  const arrive = () => {
    const section = sectionNow();
    if (!section || section === recorded) return;
    recorded = section;
    addStep(section === seen.section ? seen.second : secondsNow(), section);
  };

  // A page opened in a background tab counts once it is looked at.
  if (shownSince !== null) send();

  document.addEventListener("visibilitychange", () => {
    if (document.hidden) {
      arrive();
      send();
      if (shownSince !== null) shownMs += performance.now() - shownSince;
      shownSince = null;
    } else {
      shownSince = performance.now();
      if (shownMs === 0) send();
    }
  });

  setInterval(() => {
    if (document.hidden) return;
    const section = sectionNow();
    if (section !== seen.section) {
      seen = { section, second: secondsNow() };
    } else {
      arrive();
    }
  }, LOOK_EVERY_MS);

  countReturn = () => {
    recorded = undefined;
    seen = { section: sectionNow(), second: secondsNow() };
    arrive();
  };

  countAction = (action, floor) => {
    arrive();
    addStep(secondsNow(), floor ? `${action}:${floor}` : action);
    if (actions.has(action)) return;
    actions.add(action);
    send();
  };
  document.addEventListener("click", event => {
    const action = actionOf(event.target);
    if (action) countAction(action, (event.target as Element).closest<HTMLElement>("[data-floor]")?.dataset.floor);
  }, { capture: true });
}
