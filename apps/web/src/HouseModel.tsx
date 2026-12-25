import { useEffect, useRef, useState, type ReactNode } from "react";
import { Bath, BedDouble, CookingPot, Minus, Plus, Rotate3d, Sofa, type LucideIcon } from "lucide-react";
import { DOORS, FLOOR_COLOR, ROOMS, type Label } from "@/houseShape";
import { cross, faces, unit, type Face, type Point } from "@/houseSolids";
import type { Language } from "@/i18n";

type FloorId = "floor1" | "floor2";

const TEXT: Record<Language, { model: string; turn: string; entrance: string; spare: string; kitchen: string; closer: string; farther: string }> = {
  az: { model: "Evin fırlanan maketi", turn: "Evi fırladın", entrance: "Giriş", spare: "Əlavə qapı", kitchen: "Mətbəx", closer: "Yaxınlaşdır", farther: "Uzaqlaşdır" },
  en: { model: "Model of the house you can turn", turn: "Turn the house", entrance: "Entrance", spare: "Side door", kitchen: "Kitchen", closer: "Zoom in", farther: "Zoom out" },
  ru: { model: "Вращающийся макет дома", turn: "Поверните дом", entrance: "Вход", spare: "Запасная дверь", kitchen: "Кухня", closer: "Приблизить", farther: "Отдалить" },
};

const VERTEX = `
attribute vec3 position; attribute vec3 normal; attribute vec4 color;
uniform mat4 view; varying vec4 shade;
void main() {
  gl_Position = view * vec4(position, 1.0);
  float light = 0.8 + 0.2 * dot(normal, normalize(vec3(-0.35, 0.8, 0.5)));
  shade = vec4(color.rgb * light * color.a, color.a);
}`;
const FRAGMENT = "precision mediump float; varying vec4 shade; void main() { gl_FragColor = shade; }";

const FIELD = 0.5;
const CENTER: Point = [0, 3.6, 0];
const FLOATS = 10;
const START = { yaw: -0.65, pitch: 0.3 };
const FULL_TURN_MS = 32_000;
const REST_MS = 5_000;
/** Radians per millisecond: a hard flick makes a bit over half a turn. */
const TOP_SPEED = 0.006;
const CLOSEST = 2.2;

const DOOR_COUNT = Object.keys(DOORS).length;
const HANGING = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 whitespace-nowrap transition-opacity duration-300";
const LABELS: readonly Label[] = [...Object.values(DOORS), ...ROOMS];
/** The attic is a bedroom too. */
const ROOM_ICON: Record<FloorId, readonly LucideIcon[]> = { floor1: [BedDouble, Sofa, Bath], floor2: [BedDouble, BedDouble, Sofa, Bath] };

/** The part of the picture kept for the floors' names: at the left on a wide one, at the bottom on a narrow one. */
const namesRoom = (width: number) => width >= 600 ? { left: width * 0.16, bottom: 0 } : { left: 0, bottom: 72 };

/** Turns the world to the camera: `yaw` 0 looks at the front, half a turn at the outside stairs. */
function camera(yaw: number, pitch: number, zoom: number, width: number, height: number) {
  const { left, bottom } = namesRoom(width);
  const aspect = width / height;
  const distance = Math.max(8 * height / (height - bottom), 9.4 * height / (width - left)) / Math.tan(FIELD / 2) / zoom;
  const back: Point = [Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const right = unit(cross([0, 1, 0], back));
  const up = cross(back, right);
  const eye: Point = [CENTER[0] + back[0] * distance, CENTER[1] + back[1] * distance, CENTER[2] + back[2] * distance];
  const shift = (axis: Point) => -(axis[0] * eye[0] + axis[1] * eye[1] + axis[2] * eye[2]);
  const scale = 1 / Math.tan(FIELD / 2), near = 4, far = distance + 30;
  const depth = (far + near) / (near - far), offset = 2 * far * near / (near - far);
  const column = (i: 0 | 1 | 2) =>
    [right[i] * scale / aspect - back[i] * left / width, up[i] * scale - back[i] * bottom / height, back[i] * depth, -back[i]];
  const matrix = [
    ...column(0), ...column(1), ...column(2),
    shift(right) * scale / aspect - shift(back) * left / width, shift(up) * scale - shift(back) * bottom / height, shift(back) * depth + offset, -shift(back),
  ];
  return { matrix, back };
}

function project(matrix: number[], [x, y, z]: Point) {
  const row = (i: number) => matrix[i] * x + matrix[4 + i] * y + matrix[8 + i] * z + matrix[12 + i];
  return { left: 50 + 50 * row(0) / row(3), top: 50 - 50 * row(1) / row(3) };
}

function vertices({ points, color, alpha }: Face): number[] {
  const [a, b, c] = points;
  const normal = unit(cross([b[0] - a[0], b[1] - a[1], b[2] - a[2]], [c[0] - a[0], c[1] - a[1], c[2] - a[2]]));
  return points.slice(2).flatMap((point, i) => [a, points[i + 1], point].flatMap(p => [...p, ...normal, ...color, alpha]));
}

/** Draws the house, or answers `null` where the browser has no 3D. */
function createPainter(canvas: HTMLCanvasElement) {
  const gl = canvas.getContext("webgl", { antialias: true, alpha: true });
  if (!gl) return null;
  const program = gl.createProgram();
  for (const [type, source] of [[gl.VERTEX_SHADER, VERTEX], [gl.FRAGMENT_SHADER, FRAGMENT]] as const) {
    const shader = gl.createShader(type);
    if (!shader) return null;
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) return null;
  gl.useProgram(program);

  const solid = new Float32Array(faces.filter(face => face.alpha === 1).flatMap(vertices));
  const clear = faces.filter(face => face.alpha < 1).map(face => ({
    data: vertices(face),
    middle: [0, 1, 2].map(i => face.points.reduce((sum, point) => sum + point[i], 0) / face.points.length),
    depth: 0,
  }));
  const clearData = new Float32Array(clear.reduce((sum, face) => sum + face.data.length, 0));
  const solidBuffer = gl.createBuffer(), clearBuffer = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, solid, gl.STATIC_DRAW);
  gl.enable(gl.DEPTH_TEST);
  gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  const view = gl.getUniformLocation(program, "view");
  const attributes = ([["position", 3, 0], ["normal", 3, 3], ["color", 4, 6]] as const)
    .map(([name, size, offset]) => ({ place: gl.getAttribLocation(program, name), size, offset }));
  const point = () => attributes.forEach(({ place, size, offset }) => {
    gl.enableVertexAttribArray(place);
    gl.vertexAttribPointer(place, size, gl.FLOAT, false, FLOATS * 4, offset * 4);
  });

  return (matrix: number[], back: Point) => {
    gl.viewport(0, 0, canvas.width, canvas.height);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.uniformMatrix4fv(view, false, matrix);
    gl.disable(gl.BLEND);
    gl.depthMask(true);
    gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
    point();
    gl.drawArrays(gl.TRIANGLES, 0, solid.length / FLOATS);

    // See-through faces go on top from the farthest to the nearest.
    for (const face of clear) face.depth = face.middle[0] * back[0] + face.middle[1] * back[1] + face.middle[2] * back[2];
    clear.sort((a, b) => a.depth - b.depth);
    let offset = 0;
    for (const face of clear) { clearData.set(face.data, offset); offset += face.data.length; }
    gl.enable(gl.BLEND);
    gl.depthMask(false);
    gl.bindBuffer(gl.ARRAY_BUFFER, clearBuffer);
    gl.bufferData(gl.ARRAY_BUFFER, clearData, gl.DYNAMIC_DRAW);
    point();
    gl.drawArrays(gl.TRIANGLES, 0, clearData.length / FLOATS);
    gl.depthMask(true);
  };
}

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
  const angle = useRef({ ...START, speed: 0, touchedAt: -Infinity, dragging: false, x: 0, y: 0, zoom: 1, zoomTo: 1 });
  const redraw = useRef(() => {});
  const [supported, setSupported] = useState(true);
  const [touched, setTouched] = useState(false);
  const [zoom, setZoom] = useState(1);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const painter = createPainter(canvas);
    if (!painter) { setSupported(false); return; }
    let frame = 0, last = 0, visible = false;

    const draw = (now: number) => {
      frame = 0;
      const passed = Math.min(50, now - (last || now));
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
      const ratio = Math.min(2, window.devicePixelRatio || 1);
      const width = Math.round(canvas.clientWidth * ratio), height = Math.round(canvas.clientHeight * ratio);
      if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
      if (width && height) {
        const { matrix, back } = camera(state.yaw, state.pitch, state.zoom, canvas.clientWidth, canvas.clientHeight);
        painter(matrix, back);
        LABELS.forEach(({ at, faces: side }, index) => {
          const element = labels.current[index];
          if (!element) return;
          const { left, top } = project(matrix, at);
          element.style.left = `${left}%`;
          element.style.top = `${top}%`;
          element.style.opacity = !side || side[0] * back[0] + side[2] * back[2] > 0.2 ? "1" : "0";
        });
      }
      if (visible && (state.dragging || zooming || Math.abs(state.speed) > 1e-5 || !still)) frame = requestAnimationFrame(draw);
      else last = 0;
    };
    redraw.current = () => { if (visible && !frame) frame = requestAnimationFrame(draw); };

    const seen = new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; redraw.current(); });
    const resized = new ResizeObserver(() => redraw.current());
    const lost = () => setSupported(false);
    seen.observe(canvas);
    resized.observe(canvas);
    canvas.addEventListener("webglcontextlost", lost);
    return () => {
      cancelAnimationFrame(frame);
      seen.disconnect();
      resized.disconnect();
      canvas.removeEventListener("webglcontextlost", lost);
      redraw.current = () => {};
    };
  }, [still]);

  const turn = (yaw: number, pitch: number) => {
    const state = angle.current;
    state.yaw += yaw;
    state.pitch = Math.min(1.1, Math.max(0.08, state.pitch + pitch));
    state.touchedAt = performance.now();
    setTouched(true);
    redraw.current();
  };

  const zoomBy = (factor: number) => {
    const next = Math.min(CLOSEST, Math.max(1, zoom * factor));
    setZoom(next);
    Object.assign(angle.current, { zoomTo: next, touchedAt: performance.now() });
    redraw.current();
  };

  if (!supported) return fallback;
  const text = TEXT[lang];
  return (
    <div className="relative mx-auto aspect-[5/6] max-w-4xl select-none overflow-hidden rounded-2xl bg-gradient-to-b from-[#e3edf1] to-[#f6f3ec] shadow-lg sm:aspect-[3/2]" data-testid="house-model">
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
            className={`border-l-2 pl-3 pr-2 text-left transition hover:opacity-70 ${zoom > 1 ? "bg-white/80" : ""}`} style={{ borderColor: FLOOR_COLOR[id] }}>
            <span className="block font-serif text-xl leading-tight tracking-tight lining-nums text-foreground/80 sm:text-2xl">{floors[id].title}</span>
            <span className="block text-xs text-muted-foreground">{floors[id].guests}</span>
          </button>
        ))}
      </div>
      <div className="absolute right-3 top-3 flex flex-col gap-1.5">
        {([[Plus, text.closer, 1.3, zoom >= CLOSEST], [Minus, text.farther, 1 / 1.3, zoom <= 1]] as const).map(([Icon, label, factor, disabled]) => (
          <button key={label} type="button" aria-label={label} disabled={disabled} onClick={() => zoomBy(factor)}
            className="flex h-9 w-9 items-center justify-center rounded-full bg-white/80 text-foreground/70 shadow-sm transition-colors hover:bg-white disabled:opacity-40">
            <Icon className="h-4 w-4" />
          </button>
        ))}
      </div>
      <span aria-hidden className={`pointer-events-none absolute left-1/2 top-3 flex -translate-x-1/2 items-center gap-2 whitespace-nowrap rounded-full bg-black/45 px-3.5 py-1.5 text-sm text-white transition-opacity duration-500 ${touched ? "opacity-0" : ""}`}>
        <Rotate3d className="h-5 w-5" />{text.turn}
      </span>
    </div>
  );
}
