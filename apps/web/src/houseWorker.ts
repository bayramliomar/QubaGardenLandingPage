import { buildScene } from "./houseScene.ts";

const scene = buildScene();
(self as unknown as Worker).postMessage(scene, [scene.solid, scene.yard, scene.land, scene.heights].map(list => list.buffer));
