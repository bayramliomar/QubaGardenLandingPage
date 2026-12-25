import { useEffect, useRef, useState, type ReactNode } from "react";
import { Bath, BedDouble, CookingPot, Flower2, Leaf, MapPin, Minus, Plus, Rotate3d, Snowflake, Sofa, Sun, type LucideIcon } from "lucide-react";
import { DOORS, FLOOR_COLOR, ROOMS, type Label } from "@/houseShape";
import { camera, createPainter, project, projectFar, valleyCamera } from "@/housePainter";
import type { Point } from "@/houseSolids";
import type { Language } from "@/i18n";
import { above, KIND_COUNT, palette, seasonOf, SEASONS, type Season } from "@/landscape";
import { PLACES, ROAD_SIGNS, type PlaceId } from "@/neighbourhood";

type FloorId = "floor1" | "floor2";

const TEXT: Record<Language, { model: string; turn: string; entrance: string; spare: string; kitchen: string; closer: string; farther: string; seasons: Record<Season, string>; places: Record<PlaceId | "road", string> }> = {
  az: { model: "Evin fırlanan maketi", turn: "Evi fırladın", entrance: "Giriş", spare: "Əlavə qapı", kitchen: "Mətbəx", closer: "Yaxınlaşdır", farther: "Uzaqlaşdır",
    seasons: { winter: "Qış", spring: "Yaz", summer: "Yay", autumn: "Payız" },
    places: { road: "Xınalıq yolu", yard: "Həyətin girişi", park: "Heydər Əliyev parkı", resort: "Məstdərgah", waterfall: "Afurca şəlaləsi" } },
  en: { model: "Model of the house you can turn", turn: "Turn the house", entrance: "Entrance", spare: "Side door", kitchen: "Kitchen", closer: "Zoom in", farther: "Zoom out",
    seasons: { winter: "Winter", spring: "Spring", summer: "Summer", autumn: "Autumn" },
    places: { road: "Khinalig road", yard: "Yard gate", park: "Heydar Aliyev Park", resort: "Mastdargah", waterfall: "Afurja waterfall" } },
  ru: { model: "Вращающийся макет дома", turn: "Поверните дом", entrance: "Вход", spare: "Запасная дверь", kitchen: "Кухня", closer: "Приблизить", farther: "Отдалить",
    seasons: { winter: "Зима", spring: "Весна", summer: "Лето", autumn: "Осень" },
    places: { road: "Хыналыгская дорога", yard: "Вход во двор", park: "Парк Гейдара Алиева", resort: "Мастдаргях", waterfall: "Водопад Афурджа" } },
};

/** The house up to its attic, for names that must not stand on it. */
const HOUSE_CORNERS: readonly Point[] = [-5, 5].flatMap(x => [-5, 5.7].map((z): Point => [x, 8, z]));
const PLACE_IDS = Object.keys(PLACES) as PlaceId[];
/** The roof is not worth looking at from above, nor the wall from the ground. */
const TILT = { lowest: 0.14, highest: 0.48 };
const START = { yaw: -0.5, pitch: 0.3 };
const FULL_TURN_MS = 32_000;
const REST_MS = 5_000;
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
const HANGING = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 whitespace-nowrap transition-opacity duration-300";
const LABELS: readonly Label[] = [...Object.values(DOORS), ...ROOMS];
/** The attic is a bedroom too. */
const ROOM_ICON: Record<FloorId, readonly LucideIcon[]> = { floor1: [BedDouble, Sofa, Bath], floor2: [BedDouble, BedDouble, Sofa, Bath] };

const skyColor = (colors: Float32Array, part: 0 | 1) =>
  `rgb(${Array.from(colors.subarray((KIND_COUNT + part) * 3, (KIND_COUNT + part + 1) * 3), value => Math.round(value * 255)).join(" ")})`;

/** The house as a see-through model: dragging turns it, each floor has its colour, and pressing a floor's name leads to it. */
export function HouseModel({ lang, floors, onSelect, still, fallback }: {
  lang: Language;
  floors: Record<FloorId, { title: string; guests: string; rooms: readonly { name: string }[] }>;
  onSelect: (id: FloorId) => void;
  /** No turning on its own, for people who asked their device for less motion. */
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
    let places: Point[] | undefined, roadSigns: Point[] | undefined, roadSign = 0;
    let frame = 0, last = 0, visible = false;

    const draw = (now: number) => {
      frame = 0;
      if (!painter) return;
      const sinceLast = now - (last || now), passed = Math.min(50, sinceLast);
      last = now;
      const state = angle.current;
      const resting = now - state.touchedAt > REST_MS;
      if (!state.dragging) {
        state.yaw += state.speed * passed;
        state.speed *= Math.exp(-passed / 350);
        if (!still && resting) state.yaw -= passed * 2 * Math.PI / FULL_TURN_MS;
      }
      state.zoom += (state.zoomTo - state.zoom) * (1 - Math.exp(-passed / 120));
      const zooming = Math.abs(state.zoomTo - state.zoom) > 0.002;
      const { now: shown, goal } = colors.current;
      const step = 1 - Math.exp(-sinceLast / 450);
      let changing = false;
      shown.forEach((value, i) => {
        const left = goal[i] - value;
        if (Math.abs(left) > 0.002) { shown[i] = value + left * step; changing = true; } else shown[i] = goal[i];
      });
      if (frameRef.current) frameRef.current.style.background = `linear-gradient(${skyColor(shown, 0)}, ${skyColor(shown, 1)} 62%)`;
      const ratio = Math.min(2, window.devicePixelRatio || 1);
      const width = Math.round(canvas.clientWidth * ratio), height = Math.round(canvas.clientHeight * ratio);
      if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
      if (width && height) {
        const { matrix, back } = camera(state.yaw, state.pitch, state.zoom, canvas.clientWidth, canvas.clientHeight);
        const valley = valleyCamera(state.yaw, state.pitch, state.zoom, width / height).matrix;
        painter(matrix, back, valley, shown);
        const taken: [number, number][] = [], wide = canvas.clientWidth, high = canvas.clientHeight, phone = wide < 600;
        LABELS.forEach(({ at, faces: side }, index) => {
          const element = labels.current[index];
          if (!element) return;
          const { left, top } = project(matrix, at);
          const shows = !side || side[0] * back[0] + side[2] * back[2] > 0.2;
          if (shows) taken.push([left, top]);
          element.style.left = `${left}%`;
          element.style.top = `${top}%`;
          element.style.opacity = shows ? "1" : "0";
        });
        const walls = HOUSE_CORNERS.map(corner => project(matrix, corner));
        const [wallLeft, wallRight, wallTop] = [Math.min(...walls.map(w => w.left)), Math.max(...walls.map(w => w.left)), Math.min(...walls.map(w => w.top))];
        // Names of places give way to the names of rooms and to the frame.
        const spotFor = (at: Point) => {
          const { left, top } = projectFar(matrix, valley, at);
          const x = left * wide / 100, y = top * high / 100;
          const reach = Math.hypot(at[0], at[2]), towards = (at[0] * back[0] + at[2] * back[2]) / reach;
          // What is near shows from its own side of the house, what is far from the opposite one.
          const free = (reach < 30 ? towards > 0.05 : towards < -0.5) && x > 62 && x < wide - 62 && y > 70 && y < high - (phone ? 90 : 20)
            && (reach < 20 || left < wallLeft || left > wallRight || top < wallTop)
            // The floors' names at the left and the buttons in the corner stay free.
            && (phone || x > 240 || top < 34 || top > 66) && (x < wide - 115 || y > 110)
            && taken.every(([a, b]) => Math.abs(a - left) * wide > 11_500 || Math.abs(b - top) * high > 2_200);
          return { left, top, free };
        };
        const write = (element: HTMLElement | null, { left, top, free }: ReturnType<typeof spotFor>) => {
          if (!element) return;
          if (free) taken.push([left, top]);
          element.style.left = `${left}%`;
          element.style.top = `${top}%`;
          element.style.opacity = free ? "1" : "0";
        };
        places ??= PLACE_IDS.map(id => above(PLACES[id].at, PLACES[id].height));
        places.forEach((at, index) => write(signs.current[index], spotFor(at)));
        roadSigns ??= ROAD_SIGNS.map(at => above(at, 0.5));
        const spots = roadSigns.map(spotFor);
        if (!spots[roadSign].free) roadSign = Math.max(0, spots.findIndex(({ free }) => free));
        write(signs.current[PLACE_IDS.length], spots[roadSign]);
      }
      if (visible && (state.dragging || zooming || changing || Math.abs(state.speed) > 1e-5 || !still)) frame = requestAnimationFrame(draw);
      else last = 0;
    };
    redraw.current = () => { if (visible && !frame) frame = requestAnimationFrame(draw); };

    // The valley takes a moment to build, so it waits until the guest comes near.
    const near = new IntersectionObserver(([entry]) => {
      if (!entry.isIntersecting) return;
      near.disconnect();
      painter = createPainter(canvas);
      if (painter) redraw.current(); else setSupported(false);
    }, { rootMargin: "800px" });
    const seen = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; redraw.current(); });
    const resized = new ResizeObserver(() => redraw.current());
    const lost = () => setSupported(false);
    near.observe(canvas);
    seen.observe(canvas);
    resized.observe(canvas);
    canvas.addEventListener("webglcontextlost", lost);
    return () => {
      cancelAnimationFrame(frame);
      near.disconnect();
      seen.disconnect();
      resized.disconnect();
      canvas.removeEventListener("webglcontextlost", lost);
      redraw.current = () => {};
    };
  }, [still]);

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
            className={"rounded-r-lg border-l-2 bg-white/75 py-1 pl-3 pr-3 text-left backdrop-blur-sm transition hover:bg-white/90"} style={{ borderColor: FLOOR_COLOR[id] }}>
            <span className="block font-serif text-xl leading-tight tracking-tight lining-nums text-foreground/80 sm:text-2xl">{floors[id].title}</span>
            <span className="block text-xs text-foreground/70">{floors[id].guests}</span>
          </button>
        ))}
      </div>
      <div className="absolute left-3 top-3 flex gap-0.5 rounded-full bg-white/75 p-1 backdrop-blur-sm">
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
