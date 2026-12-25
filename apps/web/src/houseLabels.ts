/** Where the names of doors and rooms stand in the house. */
import type { Point } from "./houseSolids.ts";

/** The label of a floor has the same colour as the floor. */
export const FLOOR_COLOR = { floor1: "#7c56c4", floor2: "#c98a12" } as const;

/** Floor levels: the ground is 0. */
export const LEVEL = { floor1: 0.4, floor2: 3.5, attic: 6.6 } as const;
/** The outer walls. */
export const LEFT = -4.6, RIGHT = 4.6, BACK = -3.5, FRONT = 3.5;

export interface Label { at: Point; /** The side it is seen from; without one it always shows. */ faces?: Point }

export const DOORS = {
  entrance1: { at: [-2.9, LEVEL.floor1 + 1.5, 4.7], faces: [-0.6, 0, 0.8] },
  spare: { at: [LEFT - 0.3, LEVEL.floor1 + 2.5, -1], faces: [-1, 0, 0] },
  entrance2: { at: [-1.2, LEVEL.floor2 + 0.75, BACK - 1.2], faces: [0, 0, -1] },
} as const satisfies Record<string, Label>;

/** `room` counts the floor's rooms in `i18n.ts`; the kitchen has a shorter name of its own here. */
export const ROOMS = [
  { floor: "floor1", room: 0, at: [2.1, LEVEL.floor1 + 1.7, -1.8], faces: [0.45, 0, -0.9] },
  { floor: "floor1", room: 1, at: [2, LEVEL.floor1 + 1.9, 1.6], faces: [0.45, 0, 0.9] },
  { floor: "floor1", room: 2, at: [-1.8, LEVEL.floor1 + 1.7, -2.7], faces: [0.1, 0, -1] },
  { floor: "floor1", room: "kitchen", at: [-3.9, LEVEL.floor1 + 1.9, 1.8], faces: [-0.8, 0, 0.6] },
  { floor: "floor2", room: 0, at: [2.1, LEVEL.floor2 + 1.7, -1.8], faces: [0.45, 0, -0.9] },
  { floor: "floor2", room: 1, at: [1, LEVEL.attic + 1.3, 0] },
  { floor: "floor2", room: 2, at: [2, LEVEL.floor2 + 1.9, 1.6], faces: [0.45, 0, 0.9] },
  { floor: "floor2", room: 3, at: [-3.4, LEVEL.floor2 + 1.7, -1.8], faces: [-0.8, 0, -0.6] },
  { floor: "floor2", room: "kitchen", at: [-3.9, LEVEL.floor2 + 1.9, 2.1], faces: [-0.8, 0, 0.6] },
] as const satisfies readonly (Label & { floor: "floor1" | "floor2"; room: number | "kitchen" })[];
