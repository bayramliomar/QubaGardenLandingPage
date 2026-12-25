/**
 * Counts the visit on our own server: how long the page was on screen and
 * which of the actions below were used. Nothing is stored on the visitor's
 * device, and no third party is involved.
 *
 * Buttons are marked with `data-action`; links are recognised by address.
 * The names are fixed on the server (`VisitActions`), others are ignored.
 */
const LINK_ACTIONS: [prefix: string, action: string][] = [
  ["https://wa.me/", "whatsapp"],
  ["tel:", "phone"],
  ["https://www.airbnb.", "airbnb"],
  ["https://www.instagram.com/", "instagram"],
  ["https://www.google.com/maps/", "map"],
];

function actionOf(target: EventTarget | null): string | undefined {
  if (!(target instanceof Element)) return undefined;
  const marked = target.closest<HTMLElement>("[data-action]");
  if (marked) return marked.dataset.action;
  const href = target.closest("a")?.getAttribute("href");
  return href ? LINK_ACTIONS.find(([prefix]) => href.startsWith(prefix))?.[1] : undefined;
}

/** For what is not a plain click, such as turning the model. */
export let countAction: (action: string) => void = () => {};

export function countVisit() {
  // Missing in browsers from before 2022.
  if (navigator.webdriver || !crypto.randomUUID) return;

  const id = crypto.randomUUID();
  const actions = new Set<string>();
  let shownMs = 0;
  let shownSince = document.hidden ? null : performance.now();

  // Totals every time, so a lost or repeated message does no harm.
  const send = () => {
    const now = shownSince === null ? 0 : performance.now() - shownSince;
    const body = JSON.stringify({ id, seconds: Math.round((shownMs + now) / 1000), actions: [...actions] });
    navigator.sendBeacon(`${import.meta.env.BASE_URL}api/visit`, new Blob([body], { type: "application/json" }));
  };

  // A page opened in a background tab counts once it is looked at.
  if (shownSince !== null) send();

  document.addEventListener("visibilitychange", () => {
    if (document.hidden) {
      send();
      if (shownSince !== null) shownMs += performance.now() - shownSince;
      shownSince = null;
    } else {
      shownSince = performance.now();
      if (shownMs === 0) send();
    }
  });

  countAction = action => {
    if (actions.has(action)) return;
    actions.add(action);
    send();
  };
  document.addEventListener("click", event => {
    const action = actionOf(event.target);
    if (action) countAction(action);
  }, { capture: true });
}
