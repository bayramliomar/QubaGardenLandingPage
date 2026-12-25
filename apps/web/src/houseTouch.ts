/** Two fingers on the 3D yard, as on a map: turning them turns it, spreading them brings it nearer, and sliding both turns and tilts it. */
export interface Finger { x: number; y: number }
/** What one move of two fingers asks for: `turn` is in radians clockwise on the screen, `right` and `down` in pixels. */
export interface PairMove { zoom: number; turn: number; right: number; down: number }

/** The fingers travel this many pixels before it is clear what they do. */
const DECIDE = 10;
/** A pinch is never quite straight: a turn smaller than this is not meant. */
const TURN_FROM = 0.1;

export const NO_MOVE: PairMove = { zoom: 1, turn: 0, right: 0, down: 0 };

/** Follows two fingers from where they came down; feed it their places after every move. */
export function followPair(downA: Finger, downB: Finger): (a: Finger, b: Finger) => PairMove {
  // Copies, because the caller moves its own fingers on.
  const [firstA, firstB] = [{ ...downA }, { ...downB }];
  let [lastA, lastB] = [firstA, firstB], sliding: boolean | undefined, turned = 0;
  return (a, b) => {
    if (sliding === undefined) {
      const [ax, ay, bx, by] = [a.x - firstA.x, a.y - firstA.y, b.x - firstB.x, b.y - firstB.y], [wayA, wayB] = [Math.hypot(ax, ay), Math.hypot(bx, by)];
      if (Math.max(wayA, wayB) < DECIDE) return NO_MOVE;
      sliding = Math.min(wayA, wayB) > DECIDE * 0.4 && ax * bx + ay * by > 0.6 * wayA * wayB;
    }
    const before = [lastB.x - lastA.x, lastB.y - lastA.y], after = [b.x - a.x, b.y - a.y];
    const right = (a.x + b.x - lastA.x - lastB.x) / 2, down = (a.y + b.y - lastA.y - lastB.y) / 2;
    lastA = { ...a };
    lastB = { ...b };
    if (sliding) return { zoom: 1, turn: 0, right, down };
    const step = Math.atan2(before[0] * after[1] - before[1] * after[0], before[0] * after[0] + before[1] * after[1]);
    const meant = Math.abs(turned) > TURN_FROM;
    turned += step;
    return { zoom: Math.hypot(...after) / (Math.hypot(...before) || 1) || 1, turn: meant ? step : 0, right: 0, down: 0 };
  };
}
