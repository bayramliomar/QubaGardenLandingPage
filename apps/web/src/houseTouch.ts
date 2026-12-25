/** Two fingers on the 3D yard do one thing at a time: they either bring it nearer or slide it, whichever they began with, until they are lifted. One finger turns it. */
export interface Finger { x: number; y: number }
/** What one move of two fingers asks for: `right` and `down` are in pixels. */
export interface PairMove { zoom: number; right: number; down: number }

/** In pixels. A phone reports the fingers one after the other, so one moving finger means nothing until the other has moved too, or this one has gone far. */
const BOTH_MOVED = 4, ONE_MOVED = 28, CLEAR = 8;

/** Follows two fingers from where they came down; feed it their places after every move. */
export function followPair(downA: Finger, downB: Finger): (a: Finger, b: Finger) => PairMove {
  const between = (a: Finger, b: Finger) => ({ x: (a.x + b.x) / 2, y: (a.y + b.y) / 2, reach: Math.hypot(b.x - a.x, b.y - a.y) || 1 });
  const [startA, startB] = [{ ...downA }, { ...downB }], first = between(downA, downB);
  let last = first, meant: "zoom" | "slide" | undefined;
  return (a, b) => {
    const now = between(a, b), before = last;
    last = now;
    if (meant === "zoom") return { zoom: now.reach / before.reach, right: 0, down: 0 };
    if (meant === "slide") return { zoom: 1, right: now.x - before.x, down: now.y - before.y };
    const [wayA, wayB] = [Math.hypot(a.x - startA.x, a.y - startA.y), Math.hypot(b.x - startB.x, b.y - startB.y)];
    const spread = Math.abs(now.reach - first.reach), slid = Math.hypot(now.x - first.x, now.y - first.y);
    // The move begins from here, so that nothing jumps.
    if ((Math.min(wayA, wayB) > BOTH_MOVED || Math.max(wayA, wayB) > ONE_MOVED) && Math.max(spread, slid) > CLEAR) meant = spread > slid ? "zoom" : "slide";
    return { zoom: 1, right: 0, down: 0 };
  };
}
