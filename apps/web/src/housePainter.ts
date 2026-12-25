/** Draws the house and the valley around it with the browser's own 3D. */
import { LAWN } from "@/houseShape";
import { cross, faces, unit, type Face, type Point } from "@/houseSolids";
import { buildLandscape, KIND_COUNT, kindIndex, LANDSCAPE_FLOATS, type Kind } from "@/landscape";

const VERTEX = `
attribute vec3 position; attribute vec3 normal; attribute vec4 color;
uniform mat4 view; varying vec4 shade;
void main() {
  gl_Position = view * vec4(position, 1.0);
  float light = 0.8 + 0.2 * dot(normal, normalize(vec3(-0.35, 0.8, 0.5)));
  shade = vec4(color.rgb * light * color.a, color.a);
}`;
/** Up to the first distance the ground belongs to the house's picture, from the second on to the valley's; between them one passes into the other. */
const BLEND = [13, 58] as const;
/** Colours come from the season; the far away fades into the sky. */
const VALLEY_VERTEX = `
attribute vec3 position; attribute vec3 normal; attribute vec2 paint;
uniform mat4 view; uniform mat4 houseView; uniform vec3 palette[${KIND_COUNT}]; uniform vec3 sky; uniform vec2 haze; varying vec4 shade;
void main() {
  float far = smoothstep(${BLEND[0].toFixed(1)}, ${BLEND[1].toFixed(1)}, length(position.xz));
  gl_Position = mix(houseView * vec4(position, 1.0), view * vec4(position, 1.0), far);
  float light = 0.8 + 0.2 * dot(normal, normalize(vec3(-0.35, 0.8, 0.5)));
  vec3 color = palette[int(paint.x + 0.5)] * min(1.12, light * paint.y);
  shade = vec4(mix(color, sky, clamp((gl_Position.w - haze.x) / haze.y, 0.0, 0.55)), 1.0);
}`;
const FRAGMENT = "precision mediump float; varying vec4 shade; void main() { gl_FragColor = shade; }";

const FIELD = 0.5;
const CENTER: Point = [0, 3.6, 0];
const FLOATS = 10;
/** The part of the picture kept for the floors' names: at the left on a wide one, at the bottom on a narrow one. */
const namesRoom = (width: number) => width >= 600 ? { left: width * 0.16, bottom: 0 } : { left: 0, bottom: 72 };

function look(yaw: number, pitch: number, distance: number, field: number, aspect: number, shiftX: number, shiftY: number) {
  const back: Point = [Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const right = unit(cross([0, 1, 0], back));
  const up = cross(back, right);
  const eye: Point = [CENTER[0] + back[0] * distance, CENTER[1] + back[1] * distance, CENTER[2] + back[2] * distance];
  const shift = (axis: Point) => -(axis[0] * eye[0] + axis[1] * eye[1] + axis[2] * eye[2]);
  const scale = 1 / Math.tan(field / 2);
  // The same for both pictures, so that what is nearer always covers what is farther.
  const near = 2, far = 260;
  const depth = (far + near) / (near - far), offset = 2 * far * near / (near - far);
  const column = (x: number, y: number, z: number, w: number) => [x * scale / aspect - z * shiftX, y * scale - z * shiftY, z * depth + w, -z];
  const matrix = [
    ...column(right[0], up[0], back[0], 0), ...column(right[1], up[1], back[1], 0), ...column(right[2], up[2], back[2], 0),
    ...column(shift(right), shift(up), shift(back), offset),
  ];
  return { matrix, back };
}

/** Turns the world to the camera: `yaw` 0 looks at the front, half a turn at the outside stairs. */
export function camera(yaw: number, pitch: number, zoom: number, width: number, height: number) {
  const { left, bottom } = namesRoom(width);
  const distance = Math.max(8 * height / (height - bottom), 9.4 * height / (width - left)) / Math.tan(FIELD / 2) / zoom;
  return look(yaw, pitch, distance, FIELD, width / height, left / width, bottom / height);
}

export function project(matrix: number[], [x, y, z]: Point) {
  const row = (i: number) => matrix[i] * x + matrix[4 + i] * y + matrix[8 + i] * z + matrix[12 + i];
  return { left: 50 + 50 * row(0) / row(3), top: 50 - 50 * row(1) / row(3) };
}

/** Where a place of the valley is drawn, by the same passage as in the shader. */
export function projectFar(house: number[], valley: number[], point: Point) {
  const t = Math.min(1, Math.max(0, (Math.hypot(point[0], point[2]) - BLEND[0]) / (BLEND[1] - BLEND[0]))), far = t * t * (3 - 2 * t);
  return project(house.map((value, i) => value + (valley[i] - value) * far), point);
}

/** The valley is seen from lower and wider than the house, so that the mountains stand above it. */
export function valleyCamera(yaw: number, pitch: number, zoom: number, aspect: number) {
  const field = 0.86 / (1 + (zoom - 1) * 0.3), tilt = 0.13 + (pitch - 0.3) * 0.3, distance = 36;
  return look(yaw, tilt, distance, field, aspect, 0, 0);
}

function vertices({ points, color, alpha }: Face): number[] {
  const [a, b, c] = points;
  const normal = unit(cross([b[0] - a[0], b[1] - a[1], b[2] - a[2]], [c[0] - a[0], c[1] - a[1], c[2] - a[2]]));
  return points.slice(2).flatMap((point, i) => [a, points[i + 1], point].flatMap(p => [...p, ...normal, ...color, alpha]));
}

/** The yard changes with the season, like the valley. */
const isGround = ({ color }: Face) => color === LAWN;

function createProgram(gl: WebGLRenderingContext, vertex: string) {
  const program = gl.createProgram();
  for (const [type, source] of [[gl.VERTEX_SHADER, vertex], [gl.FRAGMENT_SHADER, FRAGMENT]] as const) {
    const shader = gl.createShader(type);
    if (!shader) return null;
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.linkProgram(program);
  return gl.getProgramParameter(program, gl.LINK_STATUS) ? program : null;
}

const SECTORS = 24;

const FLAT: readonly Kind[] = ["meadow", "road", "dirt"];
const FLAT_KINDS = new Set(FLAT.map(kindIndex));

/** Puts the triangles of one direction side by side, so that what is behind the viewer need not be drawn. */
function bySector(data: Float32Array) {
  const size = LANDSCAPE_FLOATS * 3;
  // The last group is the ground around the house, which is always in sight.
  const groups = Array.from({ length: SECTORS + 1 }, (): number[] => []);
  for (let i = 0; i < data.length; i += size) {
    const middle = (axis: number) => (data[i + axis] + data[i + LANDSCAPE_FLOATS + axis] + data[i + 2 * LANDSCAPE_FLOATS + axis]) / 3;
    const x = middle(0), z = middle(2), turn = (Math.atan2(x, z) / (2 * Math.PI) + 1) % 1;
    groups[Math.hypot(x, z) < 42 && FLAT_KINDS.has(data[i + 6]) ? SECTORS : Math.floor(turn * SECTORS) % SECTORS].push(i);
  }
  const sorted = new Float32Array(data.length);
  let offset = 0;
  const ranges = groups.map(group => {
    const first = offset / LANDSCAPE_FLOATS;
    for (const i of group) { sorted.set(data.subarray(i, i + size), offset); offset += size; }
    return { first, count: group.length * 3 };
  });
  return { sorted, ranges };
}

/** Whether a direction from the house is opposite the viewer, within what the picture can hold. */
const inSight = (sector: number, back: Point) => {
  const angle = (sector + 0.5) / SECTORS * 2 * Math.PI;
  return -(Math.sin(angle) * back[0] + Math.cos(angle) * back[2]) / Math.hypot(back[0], back[2]) > 0.1;
};

/** Draws the house, or answers `null` where the browser has no 3D. */
export function createPainter(canvas: HTMLCanvasElement) {
  const gl = canvas.getContext("webgl", { antialias: true, alpha: true });
  if (!gl) return null;
  const program = createProgram(gl, VERTEX), valley = createProgram(gl, VALLEY_VERTEX);
  if (!program || !valley) return null;

  const solid = new Float32Array(faces.filter(face => face.alpha === 1 && !isGround(face)).flatMap(vertices));
  const clear = faces.filter(face => face.alpha < 1).map(face => ({
    data: vertices(face),
    middle: [0, 1, 2].map(i => face.points.reduce((sum, point) => sum + point[i], 0) / face.points.length),
    depth: 0,
  }));
  const clearData = new Float32Array(clear.reduce((sum, face) => sum + face.data.length, 0));
  const solidBuffer = gl.createBuffer(), clearBuffer = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, solid, gl.STATIC_DRAW);
  const upload = (data: Float32Array) => {
    const buffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW);
    return { buffer, count: data.length / LANDSCAPE_FLOATS };
  };
  const { sorted, ranges } = bySector(buildLandscape());
  const land = upload(sorted);
  const yard = upload(new Float32Array(faces.filter(isGround).flatMap(face => {
    const corners = vertices(face), kind = kindIndex("lawn");
    return Array.from({ length: corners.length / FLOATS }, (_, i) => [...corners.slice(i * FLOATS, i * FLOATS + 6), kind, 1]).flat();
  })));
  gl.enable(gl.DEPTH_TEST);
  gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  const uniforms = {
    view: gl.getUniformLocation(program, "view"), valleyView: gl.getUniformLocation(valley, "view"), houseView: gl.getUniformLocation(valley, "houseView"),
    palette: gl.getUniformLocation(valley, "palette[0]"), sky: gl.getUniformLocation(valley, "sky"), haze: gl.getUniformLocation(valley, "haze"),
  };
  const reader = (owner: WebGLProgram, floats: number, parts: readonly (readonly [string, number, number])[]) => {
    const attributes = parts.map(([name, size, offset]) => ({ place: gl.getAttribLocation(owner, name), size, offset }));
    return () => attributes.forEach(({ place, size, offset }) => {
      gl.enableVertexAttribArray(place);
      gl.vertexAttribPointer(place, size, gl.FLOAT, false, floats * 4, offset * 4);
    });
  };
  const point = reader(program, FLOATS, [["position", 3, 0], ["normal", 3, 3], ["color", 4, 6]]);
  const pointValley = reader(valley, LANDSCAPE_FLOATS, [["position", 3, 0], ["normal", 3, 3], ["paint", 2, 6]]);

  return (matrix: number[], back: Point, valleyMatrix: number[], colors: Float32Array) => {
    gl.viewport(0, 0, canvas.width, canvas.height);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.disable(gl.BLEND);
    // From the nearest to the farthest, so that nothing is painted where something already stands.
    gl.useProgram(program);
    gl.uniformMatrix4fv(uniforms.view, false, matrix);
    gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
    point();
    gl.drawArrays(gl.TRIANGLES, 0, solid.length / FLOATS);

    gl.useProgram(valley);
    gl.uniform3fv(uniforms.palette, colors.subarray(0, KIND_COUNT * 3));
    gl.uniform3fv(uniforms.sky, colors.subarray(KIND_COUNT * 3 + 3));
    gl.uniformMatrix4fv(uniforms.houseView, false, matrix);
    gl.uniformMatrix4fv(uniforms.valleyView, false, valleyMatrix);
    gl.uniform2f(uniforms.haze, 62, 190);
    for (const part of [yard, land]) {
      gl.bindBuffer(gl.ARRAY_BUFFER, part.buffer);
      pointValley();
      if (part === land) {
        const { first, count } = ranges[SECTORS];
        gl.drawArrays(gl.TRIANGLES, first, count);
        ranges.slice(0, SECTORS).forEach((range, sector) => { if (inSight(sector, back)) gl.drawArrays(gl.TRIANGLES, range.first, range.count); });
      } else gl.drawArrays(gl.TRIANGLES, 0, part.count);
    }

    gl.useProgram(program);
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

