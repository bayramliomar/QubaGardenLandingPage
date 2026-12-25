import { useEffect, useRef, useState, type ReactNode } from "react";
import { Rotate3d } from "lucide-react";
import { cross, FLOOR_COLOR, faces, LABELS, unit, type Face, type Point } from "@/houseShape";
import type { Language } from "@/i18n";

type FloorId = "floor1" | "floor2";
type LabelId = keyof typeof LABELS;

const TEXT: Record<Language, { model: string; turn: string; entrance: string }> = {
  az: { model: "Evin fırlanan maketi", turn: "Evi fırladın", entrance: "Giriş" },
  en: { model: "Model of the house you can turn", turn: "Turn the house", entrance: "Entrance" },
  ru: { model: "Вращающийся макет дома", turn: "Поверните дом", entrance: "Вход" },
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

/** Turns the world to the camera: `yaw` 0 looks at the front, half a turn at the outside stairs. */
function camera(yaw: number, pitch: number, aspect: number) {
  const distance = Math.max(8, 9.4 / aspect) / Math.tan(FIELD / 2);
  const back: Point = [Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const right = unit(cross([0, 1, 0], back));
  const up = cross(back, right);
  const eye: Point = [CENTER[0] + back[0] * distance, CENTER[1] + back[1] * distance, CENTER[2] + back[2] * distance];
  const shift = (axis: Point) => -(axis[0] * eye[0] + axis[1] * eye[1] + axis[2] * eye[2]);
  const scale = 1 / Math.tan(FIELD / 2), near = 4, far = distance + 30;
  const depth = (far + near) / (near - far), offset = 2 * far * near / (near - far);
  const column = (i: 0 | 1 | 2) => [right[i] * scale / aspect, up[i] * scale, back[i] * depth, -back[i]];
  const matrix = [
    ...column(0), ...column(1), ...column(2),
    shift(right) * scale / aspect, shift(up) * scale, shift(back) * depth + offset, -shift(back),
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
  floors: Record<FloorId, { title: string; guests: string }>;
  onSelect: (id: FloorId) => void;
  /** No turning on its own, for people who asked their device for less motion. */
  still: boolean;
  fallback: ReactNode;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const labels = useRef<Partial<Record<LabelId, HTMLElement | null>>>({});
  const angle = useRef({ ...START, speed: 0, touchedAt: -Infinity, dragging: false, x: 0, y: 0 });
  const redraw = useRef(() => {});
  const [supported, setSupported] = useState(true);
  const [touched, setTouched] = useState(false);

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
      const ratio = Math.min(2, window.devicePixelRatio || 1);
      const width = Math.round(canvas.clientWidth * ratio), height = Math.round(canvas.clientHeight * ratio);
      if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
      if (width && height) {
        const { matrix, back } = camera(state.yaw, state.pitch, width / height);
        painter(matrix, back);
        for (const [id, label] of Object.entries(LABELS) as [LabelId, { at: Point; faces: Point }][]) {
          const element = labels.current[id];
          if (!element) continue;
          const { left, top } = project(matrix, label.at);
          element.style.left = `${left}%`;
          element.style.top = `${top}%`;
          element.style.opacity = label.faces[0] * back[0] + label.faces[2] * back[2] > 0.15 ? "1" : "0";
        }
      }
      if (visible && (state.dragging || Math.abs(state.speed) > 1e-5 || !still)) frame = requestAnimationFrame(draw);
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

  if (!supported) return fallback;
  const text = TEXT[lang];
  return (
    <div className="relative mx-auto aspect-[5/6] max-w-4xl select-none overflow-hidden rounded-2xl bg-gradient-to-b from-[#e3edf1] to-[#f6f3ec] shadow-lg sm:aspect-[3/2]" data-testid="house-model">
      <div className="absolute inset-x-0 top-0 h-[calc(100%-4.5rem)] sm:left-[16%] sm:h-full">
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
        {(["door1", "door2"] as const).map((id, i) => (
          <span key={id} ref={element => { labels.current[id] = element; }} aria-hidden
            className="pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 whitespace-nowrap rounded-full px-2.5 py-1 text-xs font-medium text-white shadow-md transition-opacity duration-300 sm:text-sm"
            style={{ backgroundColor: FLOOR_COLOR[i === 0 ? "floor1" : "floor2"] }}>
            {text.entrance}
          </span>
        ))}
      </div>
      {/* The upper floor's name stands above the lower one's, clear of the house. */}
      <div className="absolute inset-x-3 bottom-3 grid grid-cols-2 gap-2 sm:inset-x-auto sm:bottom-auto sm:left-5 sm:top-1/2 sm:-translate-y-1/2 sm:grid-cols-1 sm:gap-3">
        {(["floor2", "floor1"] as const).map(id => (
          <button key={id} type="button" onClick={() => onSelect(id)} data-testid={`house-model-${id}`}
            className="rounded-xl px-3 py-2 text-center text-white shadow-md transition-[filter] hover:brightness-110 sm:px-5 sm:py-3"
            style={{ backgroundColor: FLOOR_COLOR[id] }}>
            <span className="block font-serif text-xl leading-tight lining-nums sm:text-3xl">{floors[id].title}</span>
            <span className="block text-xs sm:text-sm">{floors[id].guests}</span>
          </button>
        ))}
      </div>
      <span aria-hidden className={`pointer-events-none absolute left-1/2 top-3 flex -translate-x-1/2 items-center gap-2 whitespace-nowrap rounded-full bg-black/45 px-3.5 py-1.5 text-sm text-white transition-opacity duration-500 ${touched ? "opacity-0" : ""}`}>
        <Rotate3d className="h-5 w-5" />{text.turn}
      </span>
    </div>
  );
}
