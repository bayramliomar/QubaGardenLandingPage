import { useEffect, useRef, useState, type ReactNode } from "react";
import { ArrowDown, ArrowRight, Bath, BedDouble, CookingPot, Flower2, Hand, Hotel, Leaf, MapPin, Maximize, Minimize, Minus, PersonStanding, Plus, Rotate3d, Snowflake, Sofa, Sun, type LucideIcon } from "lucide-react";
import { DOORS, FLOOR_COLOR, ROOMS, type Label } from "@/houseLabels";
import type { Scene } from "@/houseScene";
import { clearPitch, createPainter, farthestZoom, groundUnder, heightAt, project, viewOf, type Gaze } from "@/housePainter";
import type { Point } from "@/houseSolids";
import type { Language } from "@/i18n";
import type { SiteTranslation } from "@/siteTexts";
import { countAction } from "@/visits";
import { followPair } from "@/houseTouch";
import { GAZEBO, type PlaceId } from "@/neighbourhood";
import { KIND_COUNT, palette, seasonOf, SEASONS, type Season } from "@/seasons";

interface Point2 { x: number; y: number }
type FloorId = "floor1" | "floor2";
type StopId = "house" | "yard" | "gazebo" | "door1" | "door2";

/** What only a screen reader or a resting mouse tells; the words on the picture are in `i18n.ts`, where the panel can change them. */
const TEXT: Record<Language, { model: string; closer: string; farther: string; full: string; small: string }> = {
  az: { model: "Evin fırlanan maketi", closer: "Yaxınlaşdır", farther: "Uzaqlaşdır", full: "Tam ekran", small: "Tam ekrandan çıx" },
  en: { model: "Model of the house you can turn", closer: "Zoom in", farther: "Zoom out", full: "Full screen", small: "Exit full screen" },
  ru: { model: "Вращающийся макет дома", closer: "Приблизить", farther: "Отдалить", full: "Во весь экран", small: "Выйти из полного экрана" },
};

/** The house up to its attic, for names that must not stand on it. */
const HOUSE_CORNERS: readonly Point[] = [-5, 5].flatMap(x => [-5, 5.7].map((z): Point => [x, 8, z]));
const PLACE_IDS: readonly PlaceId[] = ["resort", "gazebo", "table", "stream", "yard", "park", "waterfall"];
/** The roof is not worth looking at from above, nor the wall from the ground. */
const TILT = { lowest: 0.14, highest: 0.48 };
/** The places a button leads to; the first is where the guest starts, facing the entrance with room for the road and the gate. */
const STOPS: Record<StopId, Gaze> = {
  house: { x: -1, z: 1, yaw: -0.5, pitch: 0.19, zoom: 0.76 },
  yard: { x: 12, z: 9, yaw: 0.3, pitch: 0.31, zoom: 0.48 },
  gazebo: { x: GAZEBO[0] - 4, z: GAZEBO[1] - 6, yaw: 1.2, pitch: 0.2, zoom: 0.8 },
  door1: { x: -2, z: 3.5, yaw: -0.6, pitch: 0.18, zoom: 1.3 },
  door2: { x: 0, z: -4, yaw: 2.6, pitch: 0.22, zoom: 1.15 },
};
/** A wide picture has room for the whole yard: the house, the wall, the gazebo and the stream. */
const WIDE_YARD: Gaze = { x: 15, z: 14, yaw: 0.3, pitch: 0.42, zoom: 0.36 };
/** On a phone the waterfall stands whole between the buttons above the roof. */
const PHONE_HOUSE: Gaze = { x: -1, z: 1, yaw: -0.64, pitch: 0.14, zoom: 0.7 };
const stopFor = (id: StopId, phone: boolean) => id === "house" && phone ? PHONE_HOUSE : id === "yard" && !phone ? WIDE_YARD : STOPS[id];
const BUTTON_IDS = ["house", "yard", "gazebo"] as const;
const STOP_NAME = { house: "toHouse", yard: "toYard", gazebo: "toGazebo" } as const;
/** A floor's card leads to its entrance first, and from there to its rooms on the page. */
const ENTRANCE = { floor1: "door1", floor2: "door2" } as const satisfies Record<FloorId, StopId>;
/** The floors' colours, dark enough for small white letters. */
const FLOOR_INK: Record<FloorId, string> = { floor1: "#5b35a8", floor2: "#8a5a06" };
/** How far from the house one can walk. */
const REACH = { left: -16, right: 34, back: -18, front: 32 };
/** A touch this many metres past the end of the walk still leads to its end; farther off are the hills and the sky. */
const BEYOND = 25;
/** A finger that stayed this short and moved this little touched a place and did not turn the house. */
const TAP = { ms: 350, pixels: 9 };
const FIGURE_MS = 1800;
/** Radians per millisecond: a hard flick makes a bit over half a turn. */
const TOP_SPEED = 0.006;
/** How long the yard goes on after the hand lets go, at the speed it had. */
const GLIDE_MS = 150;
/** How long a way to a chosen place takes to reach its speed. */
const SET_OFF_MS = 320;
const CLOSEST = 2.2;
const SEASON_MS = 12_000;
const SEASON_ICON: Record<Season, LucideIcon> = { winter: Snowflake, spring: Flower2, summer: Sun, autumn: Leaf };
const PALETTES = Object.fromEntries(SEASONS.map(season => [season, palette(season)])) as Record<Season, Float32Array>;

/** Where the buttons in the right corner end, in pixels from the top. */
const BUTTONS_FOOT = 230;

const TOUCH = window.matchMedia("(pointer: coarse)").matches;
const DOOR_COUNT = Object.keys(DOORS).length;
/** A device that needs longer than this for a frame gets a coarser picture while it moves, and the full one when it stops. */
const SLOW_FRAME_MS = 21;
/** The most dots a phone's picture may have: a bigger one takes so much memory that the phone may stop the 3D. */
const PHONE_DOTS = 1_500_000;
/** A phone short of memory stops the 3D, often while the guest is in another app. The model then starts again; the photo takes its place only after this many failures close together. */
const TRIES = 4;
const LASTED_MS = 30_000;
const RETRY_MS = 700;
/** So many frames in motion are timed before the picture gets coarser or finer. */
const TIMED_FRAMES = 15;
const FADE_FRAME_MS = 30;
/** Dots of the picture for each pixel of the page. At rest it is as sharp as the screen of a phone; in motion nobody sees the difference, but a phone feels it. */
const SHARPNESS = { still: 3, moving: 2 };
const HANGING = "pointer-events-none absolute left-0 top-0 -translate-x-1/2 -translate-y-1/2 whitespace-nowrap transition-opacity duration-300 will-change-transform";
const LABELS: readonly Label[] = [...Object.values(DOORS), ...ROOMS];
/** The attic is a bedroom too. */
const ROOM_ICON: Record<FloorId, readonly LucideIcon[]> = { floor1: [BedDouble, Sofa, Bath], floor2: [BedDouble, BedDouble, Sofa, Bath] };

const skyColor = (colors: Float32Array, part: 0 | 1) =>
  `rgb(${Array.from(colors.subarray((KIND_COUNT + part) * 3, (KIND_COUNT + part + 1) * 3), value => Math.round(value * 255)).join(" ")})`;

/** Puts the model together in the background, so that the page never stops for it; a browser that cannot does it in place. */
function loadScene(done: (scene: Scene) => void, failed: () => void): () => void {
  let worker: Worker | undefined, stopped = false;
  const inPlace = () => {
    worker?.terminate();
    if (!stopped) import("@/houseScene").then(({ buildScene }) => { if (!stopped) done(buildScene()); }).catch(failed);
  };
  try {
    worker = new Worker(new URL("./houseWorker.ts", import.meta.url), { type: "module" });
    worker.onmessage = ({ data }: MessageEvent<Scene>) => { worker?.terminate(); if (!stopped) done(data); };
    worker.onerror = inPlace;
  } catch {
    inPlace();
  }
  return () => { stopped = true; worker?.terminate(); };
}

/** The house as a see-through model: dragging turns it, each floor has its colour, and pressing a floor's name leads to it. */
export function HouseModel({ lang, names, floors, onSelect, still, fallback }: {
  lang: Language;
  names: SiteTranslation["floors"]["model"];
  floors: Record<FloorId, { title: string; guests: string; rooms: readonly { name: string }[] }>;
  onSelect: (id: FloorId) => void;
  /** The seasons do not change on their own, for people who asked their device for less motion. */
  still: boolean;
  fallback: ReactNode;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const labels = useRef<(HTMLElement | null)[]>([]);
  const [firstLook] = useState(() => stopFor("house", window.innerWidth < 640));
  const angle = useRef({ ...firstLook, goal: firstLook, speed: 0, tilt: firstLook.pitch, walked: false, fling: [0, 0], touchedAt: -Infinity, leftAt: -Infinity, dragging: false });
  const signs = useRef<(HTMLElement | null)[]>([]);
  const redraw = useRef(() => {});
  const [supported, setSupported] = useState(true);
  /** Each start of the 3D gets a new canvas: a stopped one cannot be relied on to come back. */
  const [start, setStart] = useState(0);
  const past3d = useRef<{ failures: number; startedAt: number; dots: number; scene?: Scene }>({ failures: 0, startedAt: 0, dots: PHONE_DOTS });
  const [touched, setTouched] = useState(false);
  const figure = useRef<{ at?: Point; timer?: ReturnType<typeof setTimeout> }>({}), figureRef = useRef<HTMLSpanElement>(null);
  /** Where and when the only finger came down; nothing once it cannot be a touch any more. */
  const tap = useRef<{ x: number; y: number; time: number }>(undefined);
  /** The floor whose entrance the guest was led to and still looks at. */
  const [door, setDoor] = useState<FloorId>();
  const [zoom, setZoom] = useState(firstLook.zoom);
  /** On a touch screen one finger always turns and two walk, so there is nothing to choose. */
  const [walking, setWalking] = useState(!TOUCH);
  /** Until the guest takes hold of the model, a finger going up or down over it scrolls the page. */
  const [held, setHeld] = useState(false);
  const [full, setFull] = useState(false);
  /** What waits until the full screen is closed. */
  const afterFull = useRef<() => void>(undefined);
  const pair = useRef<{ follow: ReturnType<typeof followPair>; middle: Point2 }>(undefined);
  const fingers = useRef(new Map<number, { x: number; y: number }>());
  const [season, setSeason] = useState<Season>(() => seasonOf(new Date().getMonth()));
  const [picked, setPicked] = useState(false);
  const frameRef = useRef<HTMLDivElement>(null);
  const colors = useRef({ now: PALETTES[season].slice(), goal: PALETTES[season] });

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    let painter: ReturnType<typeof createPainter> = null;
    let scene: Scene | undefined, stopLoading: (() => void) | undefined, roadSign = 0;
    let frame = 0, last = 0, visible = false, fading = false;
    let retry: ReturnType<typeof setTimeout> | undefined, stopped = false, cancelRestart = () => {};
    const past = past3d.current;
    let wide = canvas.clientWidth, high = canvas.clientHeight;
    let paintedSky = "", detail = 1, pace = 16, timed = 0, paceBefore = 0, decided = false, settle: ReturnType<typeof setTimeout> | undefined;

    /** Which names are showing; the hidden ones are left alone. */
    const shown3d = new WeakMap<HTMLElement, boolean>();

    /** Draws once, and goes on only while something moves: a house left alone costs nothing. */
    const draw = (now: number) => {
      frame = 0;
      if (!painter || !scene) return;
      if (fading && last && now - last < FADE_FRAME_MS) { frame = requestAnimationFrame(draw); return; }
      const sinceLast = now - (last || now), passed = Math.min(50, sinceLast);
      last = now;
      const state = angle.current;
      if (!state.dragging) {
        state.yaw += state.speed * passed;
        state.speed = Math.abs(state.speed) > 2e-5 ? state.speed * Math.exp(-passed / 350) : 0;
      }
      // Glides to where a button or the hand leads; turning by hand has its own speed. It sets off as gently as it arrives, except under the hand, which it keeps up with.
      const setOff = state.walked ? 1 : Math.min(1, 0.08 + (now - state.leftAt) / SET_OFF_MS);
      const glide = 1 - Math.exp(-passed * setOff / (state.walked ? 70 : 220));
      let gliding = false;
      for (const key of ["x", "z", "yaw", "pitch", "zoom"] as const) {
        const left = state.goal[key] - state[key];
        if (key === "yaw" && state.speed) { state.goal = { ...state.goal, yaw: state.yaw }; continue; }
        if (Math.abs(left) > 0.002) { state[key] += left * glide; gliding = true; } else state[key] = state.goal[key];
      }
      // Over a hill the viewer rises little by little.
      const tilt = Math.max(state.pitch, clearPitch(state, wide, high, scene.heights)), rise = tilt - state.tilt;
      if (Math.abs(rise) > 0.001) { state.tilt = Math.max(tilt - 0.12, state.tilt + rise * (1 - Math.exp(-passed / 120))); gliding = true; } else state.tilt = tilt;
      const moving = gliding || (state.dragging ? now - state.touchedAt < 120 : state.speed !== 0);
      const { now: shown, goal } = colors.current;
      const step = 1 - Math.exp(-sinceLast / 300);
      let changing = false;
      shown.forEach((value, i) => {
        const left = goal[i] - value;
        if (Math.abs(left) > 0.004) { shown[i] = value + left * step; changing = true; } else shown[i] = goal[i];
      });
      fading = changing && !moving;
      const sky = `linear-gradient(${skyColor(shown, 0)}, ${skyColor(shown, 1)} 62%)`;
      if (frameRef.current && sky !== paintedSky) frameRef.current.style.background = paintedSky = sky;
      if (moving && sinceLast > 0 && sinceLast < 250) {
        pace += (sinceLast - pace) * 0.15;
        if (!decided && ++timed >= TIMED_FRAMES) {
          timed = 0;
          // A phone that saves its battery shows 30 frames a second whatever is drawn: a coarser picture would only look worse.
          if (paceBefore && pace > paceBefore * 0.85) { detail += 0.25; decided = true; }
          else if (pace > SLOW_FRAME_MS && detail > 0.5) { detail -= 0.25; paceBefore = pace; }
        }
      }
      const dots = window.devicePixelRatio || 1, most = wide < 600 ? SHARPNESS.still : 2;
      const room = TOUCH ? Math.sqrt(past.dots / Math.max(1, wide * high)) : Infinity;
      const ratio = moving ? Math.min(SHARPNESS.moving, dots, room) * detail : Math.min(most, dots, room);
      const width = Math.round(wide * ratio), height = Math.round(high * ratio);
      // Coming back to the full picture waits until the hand rests, so that a slow drag does not flicker between the two.
      if (canvas.width !== width || canvas.height !== height) {
        if (moving || (detail === 1 && dots <= SHARPNESS.moving) || now - state.touchedAt > 380) { canvas.width = width; canvas.height = height; }
        else {
          clearTimeout(settle);
          settle = setTimeout(() => redraw.current(), 400);
        }
      }
      if (width && height) {
        const view = viewOf({ ...state, pitch: state.tilt }, wide, high, scene.heights), { back } = view;
        painter(view, shown);
        const taken: [number, number][] = [], phone = wide < 600;
        /** The names already on the picture: middle and half the width, in pixels. */
        const written: [x: number, y: number, half: number][] = [];
        const put = (element: HTMLElement, left: number, top: number, shows: boolean) => {
          const was = shown3d.get(element);
          if (!shows && was === false) return;
          element.style.transform = `translate3d(${(left * wide / 100).toFixed(1)}px, ${(top * high / 100).toFixed(1)}px, 0)`;
          if (was !== shows) { element.style.opacity = shows ? "1" : "0"; shown3d.set(element, shows); }
        };
        const walls = HOUSE_CORNERS.map(corner => project(view, corner));
        const [wallLeft, wallRight, wallTop, wallFoot] = [Math.min(...walls.map(w => w.left)), Math.max(...walls.map(w => w.left)), Math.min(...walls.map(w => w.top)), Math.max(...walls.map(w => w.top))];
        // From afar the rooms' names would cover the house.
        const close = (wallRight - wallLeft) * wide / 100 > (phone ? 120 : 270);
        // The doors first, then the rooms from the nearest: a name that would lie on another one waits until the house is turned.
        const nearness = LABELS.map(({ at }, index) => index < DOOR_COUNT ? Infinity : at[0] * back[0] + at[2] * back[2]);
        LABELS.map((_, index) => index).sort((a, b) => nearness[a] === nearness[b] ? a - b : nearness[b] - nearness[a]).forEach(index => {
          const { at, faces: side } = LABELS[index], element = labels.current[index];
          if (!element) return;
          const { left, top, ahead } = project(view, at);
          // The buttons in the corner stay free.
          const corner = left * wide / 100 > wide - (phone ? 60 : 130) && top * high / 100 < BUTTONS_FOOT;
          const x = left * wide / 100, y = top * high / 100, half = phone && index >= DOOR_COUNT ? 12 : (element.textContent?.length ?? 0) * 3.3 + 15;
          const shows = close && ahead && !corner && (!side || side[0] * back[0] + side[2] * back[2] > 0.2)
            && written.every(([a, b, other]) => Math.abs(a - x) > half + other || Math.abs(b - y) > 25);
          if (shows) { taken.push([left, top]); written.push([x, y, half]); }
          put(element, left, top, shows);
        });
        // Names of places give way to the names of rooms and to the frame.
        const spotFor = (at: Point) => {
          const { left, top: exact, ahead } = project(view, at);
          // A low picture has the far roofs right under the seasons' buttons: the name comes down onto them.
          const top = exact > 0 ? Math.max(exact, Math.min(exact + 5000 / high, 7200 / high)) : exact;
          const x = left * wide / 100, y = top * high / 100;
          const reach = Math.hypot(at[0], at[2]), towards = (at[0] * back[0] + at[2] * back[2]) / reach;
          const beside = left < wallLeft || left > wallRight;
          // What is near shows wherever the house does not hide it, what is far only from the opposite side.
          const free = ahead && (reach < 40 ? towards > 0.05 || beside : towards < -0.5) && x > 62 && x < wide - 62 && y > 70 && y < high - (phone ? 170 : 60)
            && (reach < 20 || beside || top < wallTop || top > wallFoot)
            // The floors' names at the left and the buttons in the corner stay free.
            && (phone || x > 240 || top < 34 || top > 66) && (x < wide - (phone ? 115 : 150) || y > BUTTONS_FOOT)
            && taken.every(([a, b]) => Math.abs(a - left) * wide > 11_500 || Math.abs(b - top) * high > 2_200);
          return { left, top, free };
        };
        const write = (element: HTMLElement | null, { left, top, free }: ReturnType<typeof spotFor>) => {
          if (!element) return;
          if (free) taken.push([left, top]);
          put(element, left, top, free);
        };
        for (const [index, id] of PLACE_IDS.entries()) write(signs.current[index], spotFor(scene.places[id]));
        if (figureRef.current) {
          const at = figure.current.at, { left, top } = at ? project(view, at) : { left: 0, top: 0 };
          put(figureRef.current, left, top, Boolean(at));
        }
        const spots = scene.road.map(spotFor);
        if (!spots[roadSign].free) roadSign = Math.max(0, spots.findIndex(({ free }) => free));
        write(signs.current[PLACE_IDS.length], spots[roadSign]);
      }
      if (visible && (moving || changing)) frame = requestAnimationFrame(draw);
      else { last = 0; fading = false; }
    };
    redraw.current = () => { if (visible && !frame) frame = requestAnimationFrame(draw); };

    /** Starts the 3D anew, once the guest is back on the page. */
    const again = () => {
      if (stopped) return;
      stopped = true;
      painter = null;
      if (past.startedAt && performance.now() - past.startedAt > LASTED_MS) past.failures = 0;
      past.startedAt = 0;
      if (++past.failures >= TRIES) { setSupported(false); return; }
      const restart = () => {
        if (document.hidden) { document.addEventListener("visibilitychange", restart, { once: true }); return; }
        retry = setTimeout(() => setStart(count => count + 1), RETRY_MS * past.failures);
      };
      restart();
      cancelRestart = () => { clearTimeout(retry); document.removeEventListener("visibilitychange", restart); };
    };

    // The model is prepared only when the guest comes near.
    const near = new IntersectionObserver(([entry]) => {
      if (!entry.isIntersecting) return;
      near.disconnect();
      const begin = (loaded: Scene) => {
        past.scene = scene = loaded;
        painter = createPainter(canvas, loaded);
        if (!painter) { again(); return; }
        past.startedAt = performance.now();
        redraw.current();
      };
      if (past.scene) begin(past.scene); else stopLoading = loadScene(begin, again);
    }, { rootMargin: "800px" });
    const seen = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; if (!visible) setHeld(false); redraw.current(); });
    const resized = new ResizeObserver(() => { wide = canvas.clientWidth; high = canvas.clientHeight; redraw.current(); });
    const lost = () => { past.dots = Math.max(400_000, past.dots / 2); again(); };
    // Two fingers always belong to the model, and so does the pinch of a laptop's touchpad.
    const twoFingers = (event: TouchEvent) => { if (event.touches.length > 1 && event.cancelable) event.preventDefault(); };
    const pinch = (event: WheelEvent) => {
      if (!event.ctrlKey) return;
      event.preventDefault();
      zoomRef.current(angle.current.goal.zoom * Math.exp(-event.deltaY * 0.01));
    };
    const outside = (event: PointerEvent) => { if (!frameRef.current?.contains(event.target as Node)) setHeld(false); };
    // Said as soon as the second finger comes down, or the page would take both for scrolling.
    canvas.addEventListener("touchstart", twoFingers, { passive: false });
    canvas.addEventListener("touchmove", twoFingers, { passive: false });
    canvas.addEventListener("wheel", pinch, { passive: false });
    document.addEventListener("pointerdown", outside);
    near.observe(canvas);
    seen.observe(canvas);
    resized.observe(canvas);
    canvas.addEventListener("webglcontextlost", lost);
    return () => {
      cancelAnimationFrame(frame);
      clearTimeout(settle);
      stopped = true;
      cancelRestart();
      stopLoading?.();
      near.disconnect();
      seen.disconnect();
      resized.disconnect();
      canvas.removeEventListener("webglcontextlost", lost);
      canvas.removeEventListener("touchstart", twoFingers);
      canvas.removeEventListener("touchmove", twoFingers);
      canvas.removeEventListener("wheel", pinch);
      document.removeEventListener("pointerdown", outside);
      redraw.current = () => {};
    };
  }, [start]);

  useEffect(() => {
    colors.current.goal = PALETTES[season];
    redraw.current();
  }, [season]);

  // The seasons follow one another until the guest picks one.
  useEffect(() => {
    if (still || picked) return;
    const timer = setInterval(() => setSeason(now => SEASONS[(SEASONS.indexOf(now) + 1) % SEASONS.length]), SEASON_MS);
    return () => clearInterval(timer);
  }, [still, picked]);

  /** Over the whole screen. Where a browser does not give an element the screen, as on an iPhone, the model covers the page. */
  const openFull = () => {
    countAction("modelFullScreen");
    // The phone's "back" button closes it instead of leaving the site.
    history.pushState({ houseModel: true }, "");
    frameRef.current?.requestFullscreen?.().catch(() => {});
    setFull(true);
  };
  const closeFull = (then?: () => void) => {
    afterFull.current = then;
    if (history.state?.houseModel) history.back(); else setFull(false);
  };

  useEffect(() => {
    if (!full) return;
    const page = document.documentElement, overflow = page.style.overflow;
    page.style.overflow = "hidden";
    const back = () => setFull(false);
    const key = (event: KeyboardEvent) => { if (event.key === "Escape") closeFull(); };
    const changed = () => { if (!document.fullscreenElement) closeFull(); };
    window.addEventListener("popstate", back);
    document.addEventListener("keydown", key);
    document.addEventListener("fullscreenchange", changed);
    return () => {
      page.style.overflow = overflow;
      window.removeEventListener("popstate", back);
      document.removeEventListener("keydown", key);
      document.removeEventListener("fullscreenchange", changed);
    };
  }, [full]);

  useEffect(() => {
    if (full) return;
    if (document.fullscreenElement) void document.exitFullscreen();
    // The page gets its size back first.
    const then = afterFull.current;
    afterFull.current = undefined;
    if (then) setTimeout(then, 300);
  }, [full]);

  const moved = () => {
    if (!touched) countAction("model");
    angle.current.touchedAt = performance.now();
    setTouched(true);
    redraw.current();
  };

  /** Where a finger touched the ground the picture goes, and a little figure stands there meanwhile. */
  const walkTo = (touch: Point2) => {
    const state = angle.current, canvas = canvasRef.current, heights = past3d.current.scene?.heights;
    if (!canvas || !heights) return;
    const { left, top, width, height } = canvas.getBoundingClientRect(), gaze = { ...state, pitch: state.tilt }, view = viewOf(gaze, width, height, heights);
    const ground = groundUnder(gaze, touch.x - left, touch.y - top, width, height, heights);
    // Behind a finger on the house there is ground too, but the house is what was meant: the way from the eye to the ground goes through it.
    const floor = heightAt(heights, ...ground), { stand } = view;
    const onHouse = Array.from({ length: 200 }, (_, i) => i / 200).some(part => {
      const [x, y, z] = [ground[0] + (stand[0] - ground[0]) * part, floor + (stand[1] - floor) * part, ground[1] + (stand[2] - ground[1]) * part];
      return Math.abs(x) < 4.3 && z > -4.8 && z < 5.4 && y < 7.6;
    });
    const [x, z] = onHouse ? [0, 1] : ground;
    if (x < REACH.left - BEYOND || x > REACH.right + BEYOND || z < REACH.back - BEYOND || z > REACH.front + BEYOND) return;
    state.goal = { ...state.goal, x: Math.min(REACH.right, Math.max(REACH.left, x)), z: Math.min(REACH.front, Math.max(REACH.back, z)) };
    Object.assign(state, { speed: 0, walked: false, leftAt: performance.now() });
    clearTimeout(figure.current.timer);
    figure.current = {
      at: onHouse ? undefined : [x, heightAt(heights, x, z) + 0.2, z],
      timer: setTimeout(() => { figure.current.at = undefined; redraw.current(); }, FIGURE_MS),
    };
    moved();
  };

  const turn = (yaw: number, pitch: number) => {
    const state = angle.current;
    state.yaw += yaw;
    state.pitch = Math.min(TILT.highest, Math.max(TILT.lowest, state.pitch + pitch));
    state.goal = { ...state.goal, yaw: state.yaw, pitch: state.pitch };
    moved();
  };

  const keptZoom = (zoom: number) => {
    const { clientWidth, clientHeight } = canvasRef.current ?? { clientWidth: 1, clientHeight: 1 };
    return Math.min(CLOSEST, Math.max(farthestZoom(clientWidth, clientHeight), zoom));
  };

  /** Moves over the yard as over a map: the place that was under the hand comes under its new place, nearer when two fingers ask for it. */
  const drag = (from: Point2, to: Point2, factor = 1) => {
    const state = angle.current, canvas = canvasRef.current, heights = past3d.current.scene?.heights;
    if (!canvas || !heights) return;
    const { left, top, width, height } = canvas.getBoundingClientRect(), before = state.goal;
    const floor = heightAt(heights, before.x, before.z);
    const under = (gaze: Gaze, { x, y }: Point2) =>
      groundUnder({ ...gaze, pitch: Math.max(gaze.pitch, clearPitch(gaze, width, height, heights)) }, x - left, y - top, width, height, heights, floor);
    // The hand moves the goal and the picture follows within a few frames, so that uneven touches do not show.
    const [heldX, heldZ] = under(before, from), next = { ...before, zoom: keptZoom(before.zoom * factor) };
    // The viewer rises and sinks with the ground on the way, so the first answer is only close; a few more bring it under the hand.
    for (let i = 0; i < 4; i++) {
      const [x, z] = under(next, to);
      next.x = Math.min(REACH.right, Math.max(REACH.left, next.x + heldX - x));
      next.z = Math.min(REACH.front, Math.max(REACH.back, next.z + heldZ - z));
    }
    state.goal = next;
    Object.assign(state, { walked: true, speed: 0 });
    // How fast the hand goes, for the glide after it lets go.
    const time = Math.max(8, performance.now() - state.touchedAt);
    state.fling = factor === 1
      ? [state.fling[0] * 0.7 + (state.goal.x - before.x) / time * 0.3, state.fling[1] * 0.7 + (state.goal.z - before.z) / time * 0.3] : [0, 0];
    moved();
  };

  /** How far down the page the place in the middle of the picture lies. */
  const lookedAt = () => {
    const canvas = canvasRef.current, heights = past3d.current.scene?.heights, { goal } = angle.current;
    if (!canvas || !heights) return 0;
    const { top, width, height } = canvas.getBoundingClientRect(), gaze = { ...goal, pitch: Math.max(goal.pitch, clearPitch(goal, width, height, heights)) };
    return top + project(viewOf(gaze, width, height, heights), [goal.x, heightAt(heights, goal.x, goal.z), goal.z]).top * height / 100;
  };

  const zoomTo = (next: number) => {
    setHeld(true);
    const kept = keptZoom(next);
    setZoom(kept);
    angle.current.goal = { ...angle.current.goal, zoom: kept };
    moved();
  };

  const zoomRef = useRef(zoomTo);
  zoomRef.current = zoomTo;

  const goTo = (id: StopId) => {
    setDoor(id === "door1" ? "floor1" : id === "door2" ? "floor2" : undefined);
    setHeld(true);
    const state = angle.current;
    // The shorter way round.
    const phone = (canvasRef.current?.clientWidth ?? 0) < 600, stop = stopFor(id, phone);
    const yaw = state.yaw + Math.atan2(Math.sin(stop.yaw - state.yaw), Math.cos(stop.yaw - state.yaw));
    // A narrow picture shows the same width from farther away.
    const narrow = id !== "house" && id !== "gazebo" && phone ? 0.75 : 1, next = keptZoom(stop.zoom * narrow);
    Object.assign(state, { goal: { ...stop, yaw, zoom: next }, speed: 0, walked: false, leftAt: performance.now() });
    setZoom(next);
    moved();
  };

  if (!supported) return fallback;
  const text = TEXT[lang];
  return (
    // The outer box keeps the model's place on the page while it fills the screen.
    <div className="relative mx-auto aspect-[5/6] max-w-4xl sm:aspect-[3/2]" data-testid="house-model">
    <div ref={frameRef} className={`select-none overflow-hidden ${full ? "fixed inset-0 z-[300] bg-background" : "absolute inset-0 rounded-2xl shadow-lg"}`}>
      <div className="absolute inset-0">
        {/* One finger turns the house and leads to the place it touches; two either bring the yard nearer or slide it. With a mouse the right button does what the chosen button does not. */}
        <canvas key={start} ref={canvasRef} tabIndex={0} role="img" aria-label={text.model}
          className={`h-full w-full cursor-grab outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary active:cursor-grabbing ${held || full ? "touch-none" : "touch-pan-y"}`}
          onContextMenu={event => event.preventDefault()}
          onPointerDown={event => {
            setDoor(undefined);
            event.currentTarget.setPointerCapture(event.pointerId);
            fingers.current.set(event.pointerId, { x: event.clientX, y: event.clientY });
            Object.assign(angle.current, { dragging: true, speed: 0, fling: [0, 0] });
            const [first, second] = fingers.current.values();
            pair.current = second && { follow: followPair(first, second), middle: { x: (first.x + second.x) / 2, y: (first.y + second.y) / 2 } };
            tap.current = second || event.pointerType === "mouse" ? undefined : { x: event.clientX, y: event.clientY, time: performance.now() };
          }}
          onPointerMove={event => {
            const state = angle.current, finger = fingers.current.get(event.pointerId);
            if (!finger) return;
            const right = event.clientX - finger.x, down = event.clientY - finger.y;
            Object.assign(finger, { x: event.clientX, y: event.clientY });
            const [first, second] = fingers.current.values();
            if (second) {
              if (!pair.current) return;
              // Hands on the house or the hills would hold ground far behind them, and the yard would rush by: they hold what is looked at.
              const { follow } = pair.current, middle = { x: pair.current.middle.x, y: Math.max(pair.current.middle.y, lookedAt()) }, { zoom: factor, right, down } = follow(first, second);
              // What lay between the fingers at first stays in its place while the yard comes nearer.
              if (right || down || factor !== 1) drag(middle, { x: middle.x + right, y: middle.y + down }, factor);
              pair.current.middle = { x: pair.current.middle.x + right, y: pair.current.middle.y + down };
              return;
            }
            if (walking !== (event.shiftKey || event.buttons === 2)) { drag({ x: event.clientX - right, y: event.clientY - down }, finger); return; }
            if (tap.current && Math.hypot(event.clientX - tap.current.x, event.clientY - tap.current.y) < TAP.pixels) return;
            tap.current = undefined;
            const yaw = -right * 0.008, speed = yaw / Math.max(8, performance.now() - state.touchedAt);
            state.speed = Math.max(-TOP_SPEED, Math.min(TOP_SPEED, speed));
            turn(yaw, event.pointerType === "mouse" ? down * 0.005 : 0);
          }}
          onPointerUp={() => {
            setHeld(true);
            const touch = tap.current;
            tap.current = undefined;
            if (touch && performance.now() - touch.time < TAP.ms) walkTo(touch);
          }}
          onLostPointerCapture={event => {
            const state = angle.current;
            fingers.current.delete(event.pointerId);
            pair.current = undefined;
            setZoom(state.goal.zoom);
            state.dragging = fingers.current.size > 0;
            // Let go in the middle of a move, the yard glides on a little, as a map does.
            if (!state.dragging && state.walked && performance.now() - state.touchedAt < 60) {
              state.goal = {
                ...state.goal,
                x: Math.min(REACH.right, Math.max(REACH.left, state.goal.x + state.fling[0] * GLIDE_MS)),
                z: Math.min(REACH.front, Math.max(REACH.back, state.goal.z + state.fling[1] * GLIDE_MS)),
              };
              state.walked = false;
            }
            state.fling = [0, 0];
            // Held still before letting go: the house stays where it was left.
            if (state.dragging || performance.now() - state.touchedAt > 60) state.speed = 0;
            redraw.current();
          }}
          onKeyDown={event => {
            const step = { ArrowLeft: [0.2, 0], ArrowRight: [-0.2, 0], ArrowUp: [0, 0.1], ArrowDown: [0, -0.1] }[event.key];
            if (!step) return;
            event.preventDefault();
            if (!walking) { turn(step[0], step[1]); return; }
            const { left, top, width, height } = event.currentTarget.getBoundingClientRect(), middle = { x: left + width / 2, y: top + height / 2 };
            drag(middle, { x: middle.x + step[0] * 200, y: middle.y - step[1] * 400 });
          }} />
        {([...PLACE_IDS, "road"] as const).map((id, index) => (
          <span key={id} ref={element => { signs.current[index] = element; }} aria-hidden
            className={`${HANGING} flex items-center gap-1 rounded-full px-2 py-0.5 text-xs text-white ${id === "resort" ? "bg-primary shadow-md" : "bg-black/45"}`}>
            {id === "resort" ? <Hotel className="h-3.5 w-3.5" /> : <MapPin className="h-3 w-3" />}{names[id]}
          </span>
        ))}
        <span ref={figureRef} aria-hidden className={`${HANGING} z-10 flex h-8 w-8 items-center justify-center rounded-full bg-primary text-primary-foreground shadow-lg ring-2 ring-white`}><PersonStanding className="h-5 w-5" /></span>
        {([["entrance1", "floor1"], ["spare", "floor1"], ["entrance2", "floor2"]] as const).map(([id, floor], index) => (
          <span key={id} ref={element => { labels.current[index] = element; }} aria-hidden
            className={`${HANGING} z-10 rounded-full px-2.5 py-1 text-xs font-medium shadow-md ${id === "spare" ? "bg-white/90" : "text-white"}`}
            style={id === "spare" ? { color: FLOOR_COLOR[floor] } : { backgroundColor: FLOOR_COLOR[floor] }}>
            {id === "spare" ? names.spare : names.entrance}
          </span>
        ))}
        {ROOMS.map(({ floor, room }, index) => {
          const Icon = room === "kitchen" ? CookingPot : ROOM_ICON[floor][room];
          return (
            <span key={index} ref={element => { labels.current[DOOR_COUNT + index] = element; }} aria-hidden
              className={`${HANGING} flex items-center gap-1.5 rounded-full bg-white/85 p-1 text-xs text-foreground/80 shadow-sm sm:px-2.5`}>
              <Icon className="h-3.5 w-3.5" style={{ color: FLOOR_COLOR[floor] }} />
              <span className="hidden sm:inline">{room === "kitchen" ? names.kitchen : floors[floor].rooms[room]?.name}</span>
            </span>
          );
        })}
      </div>
      {/* The upper floor's name stands above the lower one's, clear of the house. */}
      <div className="absolute inset-x-3 bottom-3 grid grid-cols-2 gap-2 sm:inset-x-auto sm:bottom-auto sm:left-7 sm:top-1/2 sm:-translate-y-1/2 sm:grid-cols-1 sm:gap-6">
        {(["floor2", "floor1"] as const).map(id => {
          const there = door === id, Arrow = there ? ArrowDown : ArrowRight;
          return (
            <button key={id} type="button" data-action="floor" data-testid={`house-model-${id}`}
              onClick={() => !there ? goTo(ENTRANCE[id]) : full ? closeFull(() => onSelect(id)) : onSelect(id)}
              className="cursor-pointer rounded-lg border-l-[6px] bg-white/90 py-1.5 pl-2 pr-1.5 text-left shadow-md transition hover:bg-white hover:shadow-lg active:scale-[0.98] sm:min-w-40 sm:pl-3" style={{ borderColor: FLOOR_COLOR[id] }}>
              <span className="block font-serif text-xl leading-tight tracking-tight lining-nums text-foreground/80 sm:text-2xl">{floors[id].title}</span>
              <span className="mt-0.5 flex items-center justify-between gap-1 whitespace-nowrap text-xs text-foreground/70">
                {floors[id].guests}
                <span className="flex items-center gap-1 rounded-full px-2 py-0.5 font-medium sm:pl-2.5 sm:pr-1.5 text-white" style={{ backgroundColor: FLOOR_INK[id] }}>{there ? names.toRooms : names.entrance}<Arrow aria-hidden className="hidden h-3.5 w-3.5 min-[400px]:block" /></span>
              </span>
            </button>
          );
        })}
      </div>
      <div className="absolute left-3 top-3 flex gap-0.5 rounded-full bg-white/80 p-1">
        {SEASONS.map(id => {
          const Icon = SEASON_ICON[id];
          return (
            <button key={id} type="button" aria-label={names[id]} aria-pressed={season === id} data-testid={`season-${id}`}
              onClick={() => { setSeason(id); setPicked(true); }}
              className={`flex h-8 items-center gap-1.5 rounded-full px-2 text-xs transition-colors sm:px-3 ${season === id ? "bg-primary text-primary-foreground" : "text-foreground/70 hover:bg-white"}`}>
              <Icon className="h-4 w-4" aria-hidden /><span className="hidden sm:inline">{names[id]}</span>
            </button>
          );
        })}
      </div>
      <div className="absolute right-3 top-3 flex flex-col items-end gap-1.5">
        {([[Plus, text.closer, 1.3, zoom >= CLOSEST], [Minus, text.farther, 1 / 1.3, zoom <= keptZoom(0)]] as const).map(([Icon, label, factor, disabled]) => (
          <button key={label} type="button" aria-label={label} disabled={disabled} onClick={() => zoomTo(zoom * factor)}
            className="flex h-9 w-9 items-center justify-center rounded-full bg-white/80 text-foreground/70 shadow-sm transition-colors hover:bg-white disabled:opacity-40">
            <Icon className="h-4 w-4" />
          </button>
        ))}
        <button type="button" aria-label={full ? text.small : text.full} title={full ? text.small : text.full} onClick={() => full ? closeFull() : openFull()} data-testid="house-full"
          className={`flex h-9 w-9 items-center justify-center rounded-full shadow-sm transition-colors ${full ? "bg-primary text-primary-foreground" : "bg-white/80 text-foreground/70 hover:bg-white"}`}>
          {full ? <Minimize className="h-4 w-4" /> : <Maximize className="h-4 w-4" />}
        </button>
      {!TOUCH && <div className="mt-0.5 flex flex-col gap-0.5 rounded-full bg-white/80 p-1 sm:rounded-2xl" role="group">
        {([[false, Rotate3d, names.rotate], [true, Hand, names.walk]] as const).map(([value, Icon, label]) => (
          <button key={label} type="button" aria-label={label} aria-pressed={walking === value} data-testid={value ? "house-walk" : "house-turn"}
            onClick={() => { setWalking(value); setHeld(true); angle.current.speed = 0; }}
            className={`flex h-8 min-w-8 items-center justify-center gap-1.5 rounded-full px-1.5 text-xs transition-colors sm:justify-start sm:rounded-xl sm:px-2.5 ${walking === value ? "bg-primary text-primary-foreground" : "text-foreground/70 hover:bg-white"}`}>
            <Icon className="h-4 w-4" aria-hidden /><span className="hidden sm:inline">{label}</span>
          </button>
        ))}
      </div>}
      </div>
      <div className="absolute bottom-20 left-1/2 flex -translate-x-1/2 gap-0.5 rounded-full bg-white/80 p-1 sm:bottom-4">
        {BUTTON_IDS.map(id => (
          <button key={id} type="button" onClick={() => goTo(id)} data-testid={`house-stop-${id}`}
            className="h-7 whitespace-nowrap rounded-full px-2.5 text-xs text-foreground/80 transition-colors hover:bg-white sm:h-8 sm:px-3.5">
            {names[STOP_NAME[id]]}
          </button>
        ))}
      </div>
      <span aria-hidden className={`pointer-events-none absolute bottom-32 left-1/2 flex -translate-x-1/2 items-center sm:bottom-16 gap-2 whitespace-nowrap rounded-full bg-black/45 px-3.5 py-1.5 text-xs text-white transition-opacity duration-500 sm:text-sm ${touched ? "opacity-0" : ""}`}>
        <Hand className="h-4 w-4" />{TOUCH ? names.touchHint : names.mouseHint}
      </span>
    </div>
    </div>
  );
}
