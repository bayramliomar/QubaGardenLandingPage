/** Draws the house and the valley around it with the browser's own 3D. */
import type { Chunk, Scene } from "./houseScene.ts";
import { cross, unit, type Point } from "./houseSolids.ts";
import { GRID } from "./neighbourhood.ts";
import { KIND_COUNT } from "./seasons.ts";

/** Near the place looked at everything belongs to the house's picture, far from it to the valley's; between them one passes into the other. The ground on the viewer's side always belongs to the house's picture, or it would end up behind the valley's viewer. The mountains belong to the valley wherever one walks, so that they stand still. */
const MOUNTAINS = { from: 48, to: 70 };
const PLACED = `
uniform mat4 houseView; uniform mat4 valleyView; uniform vec4 passage; uniform vec2 toward;
vec4 placed(vec3 point) {
  vec2 way = point.xz - passage.xy;
  way -= max(0.0, dot(way, toward)) * toward;
  float far = max(smoothstep(passage.z, passage.w, length(way)), smoothstep(${MOUNTAINS.from}.0, ${MOUNTAINS.to}.0, length(point.xz)) * smoothstep(0.0, 15.0, -dot(point.xz - passage.xy, toward)));
  return mix(houseView * vec4(point, 1.0), valleyView * vec4(point, 1.0), far);
}`;
const VERTEX = `
attribute vec3 position; attribute vec4 color; varying vec4 shade;${PLACED}
void main() { gl_Position = placed(position); shade = color; }`;
/** Colours come from the season. As in real air, the farther a thing is the paler and bluer it looks: that is what tells the mountains from the trees before them. */
const VALLEY_VERTEX = `
attribute vec3 position; attribute vec2 paint;
uniform vec3 palette[${KIND_COUNT}]; uniform vec3 sky; uniform vec2 haze; varying vec4 shade;${PLACED}
void main() {
  gl_Position = placed(position);
  vec3 color = palette[int(paint.x + 0.5)] * paint.y;
  shade = vec4(mix(color, sky, smoothstep(haze.x, haze.y, gl_Position.w) * 0.62), 1.0);
}`;
const FRAGMENT = "precision mediump float; varying vec4 shade; void main() { gl_FragColor = shade; }";

const FIELD = 0.5;
/** Numbers a corner in the lists of the scene. */
const FLOATS = 7, LAND_FLOATS = 5;
/** The part of the picture kept for the floors' names: at the left on a wide one, at the bottom on a narrow one. */
const namesRoom = (width: number) => width >= 600 ? { left: width * 0.16, bottom: 0 } : { left: 0, bottom: 72 };

function look(center: Point, yaw: number, pitch: number, distance: number, field: number, aspect: number, shiftX: number, shiftY: number) {
  const back: Point = [Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)];
  const right = unit(cross([0, 1, 0], back));
  const up = cross(back, right);
  const eye: Point = [center[0] + back[0] * distance, center[1] + back[1] * distance, center[2] + back[2] * distance];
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
  return { matrix, back, eye };
}

const between = (from: number, to: number, value: number) => {
  const t = Math.min(1, Math.max(0, (value - from) / (to - from)));
  return t * t * (3 - 2 * t);
};

/** Where the viewer looks: `x` and `z` are a place in the yard, `yaw` 0 faces the front of the house and half a turn the outside stairs. */
export interface Gaze { x: number; z: number; yaw: number; pitch: number; zoom: number }

/** Farther than this the viewer would stand behind the mountains. */
const MOST_AWAY = 80;

const distanceOf = (zoom: number, width: number, height: number) => {
  const { left, bottom } = namesRoom(width);
  return Math.min(MOST_AWAY, Math.max(8 * height / (height - bottom), 9.4 * height / (width - left)) / Math.tan(FIELD / 2) / zoom);
};

/** Where on the picture, in pixels, the place looked at stands. */
export const middleOf = (width: number, height: number) => {
  const { left, bottom } = namesRoom(width);
  return { x: (width + left) / 2, y: (height - bottom) / 2 };
};

/** Metres of the yard under one pixel in the middle of the picture. */
export const metresPerPixel = (zoom: number, width: number, height: number) => 2 * Math.tan(FIELD / 2) * distanceOf(zoom, width, height) / height;

export type View = ReturnType<typeof viewOf>;

function heightAt(heights: Float32Array, x: number, z: number) {
  const inside = (value: number) => Math.min(GRID.side - 1.001, Math.max(0, value / GRID.step + GRID.middle));
  const column = inside(x), row = inside(z), left = Math.floor(column), top = Math.floor(row), t = column - left, u = row - top;
  const at = (dx: number, dz: number) => heights[(top + dz) * GRID.side + left + dx];
  return (at(0, 0) * (1 - t) + at(1, 0) * t) * (1 - u) + (at(0, 1) * (1 - t) + at(1, 1) * t) * u;
}

/** The tilt at which no hill comes between the viewer and the place looked at. */
function steepestAt({ x, z, yaw, zoom }: Gaze, width: number, height: number, heights: Float32Array) {
  const level = levelAt(heights, x, z), distance = distanceOf(zoom, width, height);
  let steepest = 0;
  for (let away = 6; away <= distance + 4; away += 4)
    steepest = Math.max(steepest, (heightAt(heights, x + Math.sin(yaw) * away, z + Math.cos(yaw) * away) + 3.5 - level) / away);
  return Math.atan(steepest);
}

/** Metres between the places whose hills are looked at together. */
const EVEN = 4;

/** The same with the hills around taken into account beforehand: a walk raises the viewer slowly instead of up and down over every bump. Never lower than the place itself needs. */
export function clearPitch(gaze: Gaze, width: number, height: number, heights: Float32Array) {
  const around = Array.from({ length: 25 }, (_, i) =>
    steepestAt({ ...gaze, x: gaze.x + (i % 5 - 2) * EVEN, z: gaze.z + (Math.floor(i / 5) - 2) * EVEN }, width, height, heights));
  let sum = 0;
  for (let row = 1; row < 4; row++) for (let column = 1; column < 4; column++) {
    let most = 0;
    for (let i = 0; i < 9; i++) most = Math.max(most, around[(row - 1 + Math.floor(i / 3)) * 5 + column - 1 + i % 3]);
    sum += most;
  }
  return sum / 9;
}

/** The height looked at: the middle of the house, and near the ground farther out. */
const levelAt = (heights: Float32Array, x: number, z: number) => Math.max(3.6 - 3.8 * between(6, 28, Math.hypot(x, z)), heightAt(heights, x, z) + 1);

/** Both pictures of a gaze; `stand` is where the viewer of the house stands. `asked` is the tilt before a hill raised it: the mountains do not move for that. */
export function viewOf({ x, z, yaw, pitch, zoom }: Gaze, width: number, height: number, heights: Float32Array, asked = pitch) {
  const { left, bottom } = namesRoom(width), distance = distanceOf(zoom, width, height);
  // The wider the picture, the more of the yard is shown as it is. Where one stands changes nothing here, or the valley would rise and fall on the way.
  const wide = between(0.85, 0.5, zoom);
  const level = levelAt(heights, x, z);
  const house = look([x, level, z], yaw, pitch, distance, FIELD, width / height, left / width, bottom / height);
  // The valley is seen from lower and wider than the house, so that the mountains stand above it.
  const field = (0.86 + 0.14 * wide) / (1 + (Math.max(1, zoom) - 1) * 0.3), tilt = 0.13 + (asked - 0.3) * 0.3 + 0.08 * wide;
  const valley = look([x * 0.2, 3.6, z * 0.2], yaw, tilt, 36, field, width / height, 0, 0);
  return { house: house.matrix, valley: valley.matrix, back: house.back, eye: valley.eye, stand: house.eye, toward: [Math.sin(yaw), Math.cos(yaw)] as const, passage: [x, z, 13 + 24 * wide, 58 + 14 * wide] as const };
}

/** Where the last point given to `place` landed before the division by its depth. One place for all of them, so that no picture leaves rubbish behind. */
const landed = { x: 0, y: 0, depth: 0 };

/** The same as in the shader. */
function place({ house: h, valley: v, passage, toward }: View, x: number, y: number, z: number) {
  const wayX = x - passage[0], wayZ = z - passage[1], nearer = Math.max(0, wayX * toward[0] + wayZ * toward[1]);
  const restX = wayX - nearer * toward[0], restZ = wayZ - nearer * toward[1];
  const mountain = between(MOUNTAINS.from, MOUNTAINS.to, Math.sqrt(x * x + z * z)) * between(0, 15, -(wayX * toward[0] + wayZ * toward[1]));
  const far = Math.max(between(passage[2], passage[3], Math.sqrt(restX * restX + restZ * restZ)), mountain), near = 1 - far;
  landed.x = (h[0] * x + h[4] * y + h[8] * z + h[12]) * near + (v[0] * x + v[4] * y + v[8] * z + v[12]) * far;
  landed.y = (h[1] * x + h[5] * y + h[9] * z + h[13]) * near + (v[1] * x + v[5] * y + v[9] * z + v[13]) * far;
  landed.depth = (h[3] * x + h[7] * y + h[11] * z + h[15]) * near + (v[3] * x + v[7] * y + v[11] * z + v[15]) * far;
}

/** Where a point is drawn, in hundredths of the picture. */
export function project(view: View, [x, y, z]: Point) {
  place(view, x, y, z);
  const { x: right, y: up, depth } = landed;
  return { left: 50 + 50 * right / depth, top: 50 - 50 * up / depth, ahead: depth > 0 };
}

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

/** Whether any part of a piece of the valley can be in the picture. */
export function inSight(view: View, { low, high, angle }: Chunk) {
  if (angle !== null) {
    // What stands far out on the viewer's side would hide the place looked at.
    const { passage, toward } = view, nearer = ((low[0] + high[0]) / 2 - passage[0]) * toward[0] + ((low[2] + high[2]) / 2 - passage[1]) * toward[1];
    if (nearer > 15) return false;
    const { eye, back } = view, x = Math.sin(angle) * 75 - eye[0], z = Math.cos(angle) * 75 - eye[2];
    if (-(x * back[0] + z * back[2]) / Math.hypot(x, z) / Math.hypot(back[0], back[2]) <= 0.45) return false;
  }
  // Out of the picture only when the whole box lies beyond the same edge. The two pictures bend between its corners, so the edges are a bit wider.
  let left = true, right = true, below = true, above = true, behind = true;
  for (let i = 0; i < 27; i++) {
    const u = i % 3 / 2, v = Math.floor(i / 3) % 3 / 2, w = Math.floor(i / 9) / 2;
    place(view, low[0] + (high[0] - low[0]) * u, low[1] + (high[1] - low[1]) * v, low[2] + (high[2] - low[2]) * w);
    const edge = Math.abs(landed.depth) * 1.1 + 2;
    left &&= landed.x < -edge; right &&= landed.x > edge; below &&= landed.y < -edge; above &&= landed.y > edge; behind &&= landed.depth < 0;
    if (!(left || right || below || above || behind)) return true;
  }
  return false;
}

/** Prepares the drawing of the house, or answers `null` where the browser has no 3D. */
export function createPainter(canvas: HTMLCanvasElement, scene: Scene) {
  const gl = canvas.getContext("webgl", { antialias: true, alpha: true });
  if (!gl) return null;
  const program = createProgram(gl, VERTEX), valley = createProgram(gl, VALLEY_VERTEX);
  if (!program || !valley) return null;

  const { solid, chunks } = scene, corners = scene.clear.reduce((sum, face) => sum + face.data.length / FLOATS, 0);
  // The see-through faces stay on the graphics card; only the order in which they are painted is sent again.
  const clearData = new Float32Array(corners * FLOATS), order = new Uint16Array(corners);
  let filled = 0;
  const clear = scene.clear.map(({ data, middle }) => {
    clearData.set(data, filled * FLOATS);
    const first = filled, count = data.length / FLOATS;
    filled += count;
    return { first, count, middle, depth: 0 };
  });
  const solidBuffer = gl.createBuffer(), clearBuffer = gl.createBuffer(), orderBuffer = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, clearBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, clearData, gl.STATIC_DRAW);
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, orderBuffer);
  gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, order, gl.DYNAMIC_DRAW);
  gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, solid, gl.STATIC_DRAW);
  const landBuffer = gl.createBuffer();
  gl.bindBuffer(gl.ARRAY_BUFFER, landBuffer);
  gl.bufferData(gl.ARRAY_BUFFER, scene.land, gl.STATIC_DRAW);
  gl.enable(gl.DEPTH_TEST);
  gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  const views = [program, valley].map(owner => ({
    owner, house: gl.getUniformLocation(owner, "houseView"), valley: gl.getUniformLocation(owner, "valleyView"), passage: gl.getUniformLocation(owner, "passage"), toward: gl.getUniformLocation(owner, "toward"),
  }));
  const uniforms = {
    palette: gl.getUniformLocation(valley, "palette[0]"), sky: gl.getUniformLocation(valley, "sky"), haze: gl.getUniformLocation(valley, "haze"),
  };
  const reader = (owner: WebGLProgram, floats: number, parts: readonly (readonly [string, number, number])[]) => {
    const attributes = parts.map(([name, size, offset]) => ({ place: gl.getAttribLocation(owner, name), size, offset }));
    return () => attributes.forEach(({ place, size, offset }) => {
      gl.enableVertexAttribArray(place);
      gl.vertexAttribPointer(place, size, gl.FLOAT, false, floats * 4, offset * 4);
    });
  };
  const point = reader(program, FLOATS, [["position", 3, 0], ["color", 4, 3]]);
  const pointValley = reader(valley, LAND_FLOATS, [["position", 3, 0], ["paint", 2, 3]]);

  let sortedFor: Point = [0, 0, 0];

  return (view: View, colors: Float32Array) => {
    const { back } = view;
    gl.viewport(0, 0, canvas.width, canvas.height);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.disable(gl.BLEND);
    for (const { owner, house, valley: far, passage, toward } of views) {
      gl.useProgram(owner);
      gl.uniformMatrix4fv(house, false, view.house);
      gl.uniformMatrix4fv(far, false, view.valley);
      gl.uniform4f(passage, ...view.passage);
      gl.uniform2f(toward, ...view.toward);
    }
    // From the nearest to the farthest, so that nothing is painted where something already stands.
    gl.useProgram(program);
    gl.bindBuffer(gl.ARRAY_BUFFER, solidBuffer);
    point();
    gl.drawArrays(gl.TRIANGLES, 0, solid.length / FLOATS);

    gl.enable(gl.CULL_FACE);
    gl.useProgram(valley);
    gl.uniform3fv(uniforms.palette, colors.subarray(0, KIND_COUNT * 3));
    const sky = colors.subarray(KIND_COUNT * 3);
    gl.uniform3f(uniforms.sky, (sky[0] + sky[3]) / 2, (sky[1] + sky[4]) / 2, (sky[2] + sky[5]) / 2);
    gl.uniform2f(uniforms.haze, 55, 150);
    gl.bindBuffer(gl.ARRAY_BUFFER, landBuffer);
    pointValley();
    // Neighbouring pieces go to the graphics card in one order.
    let first = 0, count = 0;
    for (const chunk of chunks) {
      if (!inSight(view, chunk)) continue;
      if (first + count !== chunk.first) {
        if (count) gl.drawArrays(gl.TRIANGLES, first, count);
        first = chunk.first; count = 0;
      }
      count += chunk.count;
    }
    if (count) gl.drawArrays(gl.TRIANGLES, first, count);

    gl.disable(gl.CULL_FACE);

    gl.useProgram(program);
    // See-through faces go on top from the farthest to the nearest.
    // Their order hardly changes within two degrees.
    if (back[0] * sortedFor[0] + back[1] * sortedFor[1] + back[2] * sortedFor[2] < 0.9994) {
      sortedFor = back;
      for (const face of clear) face.depth = face.middle[0] * back[0] + face.middle[1] * back[1] + face.middle[2] * back[2];
      clear.sort((a, b) => a.depth - b.depth);
      let offset = 0;
      for (const { first: from, count: size } of clear) for (let i = 0; i < size; i++) order[offset++] = from + i;
      gl.bufferSubData(gl.ELEMENT_ARRAY_BUFFER, 0, order);
    }
    gl.enable(gl.BLEND);
    gl.depthMask(false);
    gl.bindBuffer(gl.ARRAY_BUFFER, clearBuffer);
    point();
    gl.drawElements(gl.TRIANGLES, corners, gl.UNSIGNED_SHORT, 0);
    gl.depthMask(true);
  };
}

