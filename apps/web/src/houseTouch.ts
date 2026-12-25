/** Two fingers on the 3D yard, as on any map: the ground follows them, spreading them brings it nearer and turning them turns it, all at once. */
export interface Finger { x: number; y: number }
/** What one move of two fingers asks for: `turn` is in radians clockwise on the screen, `right` and `down` in pixels. */
export interface PairMove { zoom: number; turn: number; right: number; down: number }

/** Fingers are never quite still or parallel: what stays below these is not meant. In pixels, as a share of their distance, in radians. */
const SLIDE_FROM = 5, SPREAD_FROM = 0.14, TURN_FROM = 0.22;

/** Follows two fingers from where they came down; feed it their places after every move. */
export function followPair(downA: Finger, downB: Finger): (a: Finger, b: Finger) => PairMove {
  const between = (a: Finger, b: Finger) => ({
    x: (a.x + b.x) / 2, y: (a.y + b.y) / 2, reach: Math.hypot(b.x - a.x, b.y - a.y) || 1, angle: Math.atan2(b.y - a.y, b.x - a.x),
  });
  const first = between(downA, downB);
  let last = first, slides = false, spreads = false, turns = false, turned = 0;
  return (a, b) => {
    const now = between(a, b), step = Math.atan2(Math.sin(now.angle - last.angle), Math.cos(now.angle - last.angle));
    // Each of the three starts from where it became clear, so that nothing jumps.
    const move: PairMove = {
      zoom: spreads ? now.reach / last.reach : 1, turn: turns ? step : 0,
      right: slides ? now.x - last.x : 0, down: slides ? now.y - last.y : 0,
    };
    turned += step;
    slides ||= Math.hypot(now.x - first.x, now.y - first.y) > SLIDE_FROM;
    spreads ||= Math.abs(Math.log(now.reach / first.reach)) > SPREAD_FROM;
    turns ||= Math.abs(turned) > TURN_FROM;
    last = now;
    return move;
  };
}
