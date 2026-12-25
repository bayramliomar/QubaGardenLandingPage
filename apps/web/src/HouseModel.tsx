import { useEffect, useRef, useState, type ReactNode } from "react";
import { Bath, BedDouble, CookingPot, Flower2, Leaf, MapPin, Minus, Plus, Rotate3d, Snowflake, Sofa, Sun, type LucideIcon } from "lucide-react";
import { DOORS, FLOOR_COLOR, ROOMS, type Label } from "@/houseLabels";
import type { Scene } from "@/houseScene";
import { camera, createPainter, project, projectFar, valleyCamera } from "@/housePainter";
import type { Point } from "@/houseSolids";
import type { Language } from "@/i18n";
import type { PlaceId } from "@/neighbourhood";
import { KIND_COUNT, palette, seasonOf, SEASONS, type Season } from "@/seasons";

type FloorId = "floor1" | "floor2";

const TEXT: Record<Language, { model: string; turn: string; entrance: string; spare: string; kitchen: string; closer: string; farther: string; seasons: Record<Season, string>; places: Record<PlaceId | "road", string> }> = {
  az: { model: "Evin fırlanan maketi", turn: "Evi fırladın", entrance: "Giriş", spare: "Əlavə qapı", kitchen: "Mətbəx", closer: "Yaxınlaşdır", farther: "Uzaqlaşdır",
    seasons: { winter: "Qış", spring: "Yaz", summer: "Yay", autumn: "Payız" },
    places: { gazebo: "Besedka", stream: "Arx", road: "Xınalıq yolu", yard: "Həyətin girişi", park: "Heydər Əliyev parkı", resort: "Məstdərgah", waterfall: "Afurca şəlaləsi" } },
  en: { model: "Model of the house you can turn", turn: "Turn the house", entrance: "Entrance", spare: "Side door", kitchen: "Kitchen", closer: "Zoom in", farther: "Zoom out",
    seasons: { winter: "Winter", spring: "Spring", summer: "Summer", autumn: "Autumn" },
    places: { gazebo: "Gazebo", stream: "Stream", road: "Khinalig road", yard: "Yard gate", park: "Heydar Aliyev Park", resort: "Mastdargah", waterfall: "Afurja waterfall" } },
  ru: { model: "Вращающийся макет дома", turn: "Поверните дом", entrance: "Вход", spare: "Запасная дверь", kitchen: "Кухня", closer: "Приблизить", farther: "Отдалить",
    seasons: { winter: "Зима", spring: "Весна", summer: "Лето", autumn: "Осень" },
    places: { gazebo: "Беседка", stream: "Ручей", road: "Хыналыгская дорога", yard: "Вход во двор", park: "Парк Гейдара Алиева", resort: "Мастдаргях", waterfall: "Водопад Афурджа" } },
};

/** The house up to its attic, for names that must not stand on it. */
const HOUSE_CORNERS: readonly Point[] = [-5, 5].flatMap(x => [-5, 5.7].map((z): Point => [x, 8, z]));
const PLACE_IDS = (Object.keys(TEXT.az.places) as (PlaceId | "road")[]).filter(id => id !== "road");
/** The roof is not worth looking at from above, nor the wall from the ground. */
const TILT = { lowest: 0.14, highest: 0.48 };
const START = { yaw: -0.5, pitch: 0.3 };
/** Radians per millisecond: a hard flick makes a bit over half a turn. */
const TOP_SPEED = 0.006;
const CLOSEST = 2.2;
const FARTHEST = 0.7;
/** Leaves room for the road and the yard's gate. */
const FIRST_ZOOM = 0.88;
const SEASON_MS = 12_000;
const SEASON_ICON: Record<Season, LucideIcon> = { winter: Snowflake, spring: Flower2, summer: Sun, autumn: Leaf };
const PALETTES = Object.fromEntries(SEASONS.map(season => [season, palette(season)])) as Record<Season, Float32Array>;

const DOOR_COUNT = Object.keys(DOORS).length;
/** A device that needs longer than this for a frame gets a coarser picture while it moves, and the full one when it stops. */
const SLOW_FRAME_MS = 24;
const FADE_FRAME_MS = 30;
const HANGING = "pointer-events-none absolute left-0 top-0 -translate-x-1/2 -translate-y-1/2 whitespace-nowrap transition-opacity duration-300";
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
export function HouseModel({ lang, floors, onSelect, still, fallback }: {
  lang: Language;
  floors: Record<FloorId, { title: string; guests: string; rooms: readonly { name: string }[] }>;
  onSelect: (id: FloorId) => void;
  /** The seasons do not change on their own, for people who asked their device for less motion. */
  still: boolean;
  fallback: ReactNode;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const labels = useRef<(HTMLElement | null)[]>([]);
  const angle = useRef({ ...START, speed: 0, touchedAt: -Infinity, dragging: false, x: 0, y: 0, zoom: FIRST_ZOOM, zoomTo: FIRST_ZOOM });
  const signs = useRef<(HTMLElement | null)[]>([]);
  const redraw = useRef(() => {});
  const [supported, setSupported] = useState(true);
  const [touched, setTouched] = useState(false);
  const [zoom, setZoom] = useState(FIRST_ZOOM);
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
    let wide = canvas.clientWidth, high = canvas.clientHeight;
    let paintedSky = "", detail = 1, pace = 16, settle: ReturnType<typeof setTimeout> | undefined;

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
      state.zoom += (state.zoomTo - state.zoom) * (1 - Math.exp(-passed / 120));
      if (Math.abs(state.zoomTo - state.zoom) <= 0.002) state.zoom = state.zoomTo;
      const moving = state.zoom !== state.zoomTo || (state.dragging ? now - state.touchedAt < 120 : state.speed !== 0);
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
        if (pace > SLOW_FRAME_MS && detail > 0.5) { detail -= 0.25; pace = 16; }
      }
      const ratio = Math.min(2, window.devicePixelRatio || 1) * (moving ? detail : 1);
      const width = Math.round(wide * ratio), height = Math.round(high * ratio);
      // Coming back to the full picture waits until the hand rests, so that a slow drag does not flicker between the two.
      if (canvas.width !== width || canvas.height !== height) {
        if (moving || detail === 1 || now - state.touchedAt > 200) { canvas.width = width; canvas.height = height; }
        else {
          clearTimeout(settle);
          settle = setTimeout(() => redraw.current(), 220);
        }
      }
      if (width && height) {
        const { matrix, back } = camera(state.yaw, state.pitch, state.zoom, wide, high);
        const valley = valleyCamera(state.yaw, state.pitch, state.zoom, wide / high).matrix;
        painter(matrix, back, valley, shown);
        const taken: [number, number][] = [], phone = wide < 600;
        const put = (element: HTMLElement, left: number, top: number, shows: boolean) => {
          element.style.transform = `translate3d(${(left * wide / 100).toFixed(1)}px, ${(top * high / 100).toFixed(1)}px, 0)`;
          element.style.opacity = shows ? "1" : "0";
        };
        LABELS.forEach(({ at, faces: side }, index) => {
          const element = labels.current[index];
          if (!element) return;
          const { left, top } = project(matrix, at);
          const shows = !side || side[0] * back[0] + side[2] * back[2] > 0.2;
          if (shows) taken.push([left, top]);
          put(element, left, top, shows);
        });
        const walls = HOUSE_CORNERS.map(corner => project(matrix, corner));
        const [wallLeft, wallRight, wallTop] = [Math.min(...walls.map(w => w.left)), Math.max(...walls.map(w => w.left)), Math.min(...walls.map(w => w.top))];
        // Names of places give way to the names of rooms and to the frame.
        const spotFor = (at: Point) => {
          const { left, top } = projectFar(matrix, valley, at);
          const x = left * wide / 100, y = top * high / 100;
          const reach = Math.hypot(at[0], at[2]), towards = (at[0] * back[0] + at[2] * back[2]) / reach;
          const beside = left < wallLeft || left > wallRight;
          // What is near shows wherever the house does not hide it, what is far only from the opposite side.
          const free = (reach < 30 ? towards > 0.05 || beside : towards < -0.5) && x > 62 && x < wide - 62 && y > 70 && y < high - (phone ? 90 : 20)
            && (reach < 20 || beside || top < wallTop)
            // The floors' names at the left and the buttons in the corner stay free.
            && (phone || x > 240 || top < 34 || top > 66) && (x < wide - 115 || y > 110)
            && taken.every(([a, b]) => Math.abs(a - left) * wide > 11_500 || Math.abs(b - top) * high > 2_200);
          return { left, top, free };
        };
        const write = (element: HTMLElement | null, { left, top, free }: ReturnType<typeof spotFor>) => {
          if (!element) return;
          if (free) taken.push([left, top]);
          put(element, left, top, free);
        };
        for (const [index, id] of PLACE_IDS.entries()) write(signs.current[index], spotFor(scene.places[id]));
        const spots = scene.road.map(spotFor);
        if (!spots[roadSign].free) roadSign = Math.max(0, spots.findIndex(({ free }) => free));
        write(signs.current[PLACE_IDS.length], spots[roadSign]);
      }
      if (visible && (moving || changing)) frame = requestAnimationFrame(draw);
      else { last = 0; fading = false; }
    };
    redraw.current = () => { if (visible && !frame) frame = requestAnimationFrame(draw); };

    // The model is prepared only when the guest comes near.
    const near = new IntersectionObserver(([entry]) => {
      if (!entry.isIntersecting) return;
      near.disconnect();
      stopLoading = loadScene(loaded => {
        scene = loaded;
        painter = createPainter(canvas, loaded);
        if (painter) redraw.current(); else setSupported(false);
      }, () => setSupported(false));
    }, { rootMargin: "800px" });
    const seen = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; redraw.current(); });
    const resized = new ResizeObserver(() => { wide = canvas.clientWidth; high = canvas.clientHeight; redraw.current(); });
    const lost = () => setSupported(false);
    near.observe(canvas);
    seen.observe(canvas);
    resized.observe(canvas);
    canvas.addEventListener("webglcontextlost", lost);
    return () => {
      cancelAnimationFrame(frame);
      clearTimeout(settle);
      stopLoading?.();
      near.disconnect();
      seen.disconnect();
      resized.disconnect();
      canvas.removeEventListener("webglcontextlost", lost);
      redraw.current = () => {};
    };
  }, []);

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

  const turn = (yaw: number, pitch: number) => {
    const state = angle.current;
    state.yaw += yaw;
    state.pitch = Math.min(TILT.highest, Math.max(TILT.lowest, state.pitch + pitch));
    state.touchedAt = performance.now();
    setTouched(true);
    redraw.current();
  };

  const zoomBy = (factor: number) => {
    const next = Math.min(CLOSEST, Math.max(FARTHEST, zoom * factor));
    setZoom(next);
    Object.assign(angle.current, { zoomTo: next, touchedAt: performance.now() });
    redraw.current();
  };

  if (!supported) return fallback;
  const text = TEXT[lang];
  return (
    <div ref={frameRef} className="relative mx-auto aspect-[5/6] max-w-4xl select-none overflow-hidden rounded-2xl shadow-lg sm:aspect-[3/2]" data-testid="house-model">
      <div className="absolute inset-0">
        {/* Sideways drags turn the house; up and down still scrolls the page on a phone. */}
        <canvas ref={canvasRef} tabIndex={0} role="img" aria-label={text.model}
          className="h-full w-full cursor-grab touch-pan-y outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary active:cursor-grabbing"
          onPointerDown={event => {
            event.currentTarget.setPointerCapture(event.pointerId);
            Object.assign(angle.current, { dragging: true, speed: 0, x: event.clientX, y: event.clientY });
          }}
          onPointerMove={event => {
            const state = angle.current;
            if (!state.dragging) return;
            const yaw = (state.x - event.clientX) * 0.008, pitch = (event.clientY - state.y) * 0.005;
            const speed = yaw / Math.max(8, performance.now() - state.touchedAt);
            Object.assign(state, { x: event.clientX, y: event.clientY, speed: Math.max(-TOP_SPEED, Math.min(TOP_SPEED, speed)) });
            turn(yaw, event.pointerType === "mouse" ? pitch : 0);
          }}
          onLostPointerCapture={() => {
            const state = angle.current;
            state.dragging = false;
            // Held still before letting go: the house stays where it was left.
            if (performance.now() - state.touchedAt > 60) state.speed = 0;
            redraw.current();
          }}
          onKeyDown={event => {
            const step = { ArrowLeft: [0.2, 0], ArrowRight: [-0.2, 0], ArrowUp: [0, 0.1], ArrowDown: [0, -0.1] }[event.key];
            if (!step) return;
            event.preventDefault();
            turn(step[0], step[1]);
          }} />
        {([...PLACE_IDS, "road"] as const).map((id, index) => (
          <span key={id} ref={element => { signs.current[index] = element; }} aria-hidden
            className={`${HANGING} flex items-center gap-1 rounded-full bg-black/45 px-2 py-0.5 text-xs text-white`}>
            <MapPin className="h-3 w-3" />{text.places[id]}
          </span>
        ))}
        {([["entrance1", "floor1"], ["spare", "floor1"], ["entrance2", "floor2"]] as const).map(([id, floor], index) => (
          <span key={id} ref={element => { labels.current[index] = element; }} aria-hidden
            className={`${HANGING} z-10 rounded-full px-2.5 py-1 text-xs font-medium shadow-md ${id === "spare" ? "bg-white/90" : "text-white"}`}
            style={id === "spare" ? { color: FLOOR_COLOR[floor] } : { backgroundColor: FLOOR_COLOR[floor] }}>
            {id === "spare" ? text.spare : text.entrance}
          </span>
        ))}
        {ROOMS.map(({ floor, room }, index) => {
          const Icon = room === "kitchen" ? CookingPot : ROOM_ICON[floor][room];
          return (
            <span key={index} ref={element => { labels.current[DOOR_COUNT + index] = element; }} aria-hidden
              className={`${HANGING} flex items-center gap-1.5 rounded-full bg-white/85 p-1 text-xs text-foreground/80 shadow-sm sm:px-2.5`}>
              <Icon className="h-3.5 w-3.5" style={{ color: FLOOR_COLOR[floor] }} />
              <span className="hidden sm:inline">{room === "kitchen" ? text.kitchen : floors[floor].rooms[room]?.name}</span>
            </span>
          );
        })}
      </div>
      {/* The upper floor's name stands above the lower one's, clear of the house. */}
      <div className="absolute inset-x-4 bottom-4 grid grid-cols-2 gap-4 sm:inset-x-auto sm:bottom-auto sm:left-7 sm:top-1/2 sm:-translate-y-1/2 sm:grid-cols-1 sm:gap-6">
        {(["floor2", "floor1"] as const).map(id => (
          <button key={id} type="button" onClick={() => onSelect(id)} data-testid={`house-model-${id}`}
            className={"rounded-r-lg border-l-2 bg-white/80 py-1 pl-3 pr-3 text-left transition hover:bg-white/90"} style={{ borderColor: FLOOR_COLOR[id] }}>
            <span className="block font-serif text-xl leading-tight tracking-tight lining-nums text-foreground/80 sm:text-2xl">{floors[id].title}</span>
            <span className="block text-xs text-foreground/70">{floors[id].guests}</span>
          </button>
        ))}
      </div>
      <div className="absolute left-3 top-3 flex gap-0.5 rounded-full bg-white/80 p-1">
        {SEASONS.map(id => {
          const Icon = SEASON_ICON[id];
          return (
            <button key={id} type="button" aria-label={text.seasons[id]} aria-pressed={season === id} data-testid={`season-${id}`}
              onClick={() => { setSeason(id); setPicked(true); }}
              className={`flex h-8 items-center gap-1.5 rounded-full px-2 text-xs transition-colors sm:px-3 ${season === id ? "bg-primary text-primary-foreground" : "text-foreground/70 hover:bg-white"}`}>
              <Icon className="h-4 w-4" aria-hidden /><span className="hidden sm:inline">{text.seasons[id]}</span>
            </button>
          );
        })}
      </div>
      <div className="absolute right-3 top-3 flex flex-col gap-1.5">
        {([[Plus, text.closer, 1.3, zoom >= CLOSEST], [Minus, text.farther, 1 / 1.3, zoom <= FARTHEST]] as const).map(([Icon, label, factor, disabled]) => (
          <button key={label} type="button" aria-label={label} disabled={disabled} onClick={() => zoomBy(factor)}
            className="flex h-9 w-9 items-center justify-center rounded-full bg-white/80 text-foreground/70 shadow-sm transition-colors hover:bg-white disabled:opacity-40">
            <Icon className="h-4 w-4" />
          </button>
        ))}
      </div>
      <span aria-hidden className={`pointer-events-none absolute bottom-20 left-1/2 flex -translate-x-1/2 sm:bottom-4 sm:left-auto sm:right-4 sm:translate-x-0 items-center gap-2 whitespace-nowrap rounded-full bg-black/45 px-3.5 py-1.5 text-sm text-white transition-opacity duration-500 ${touched ? "opacity-0" : ""}`}>
        <Rotate3d className="h-5 w-5" />{text.turn}
      </span>
    </div>
  );
}
