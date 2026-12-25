import { buildScene } from "./houseScene.ts";

const scene = buildScene();
(self as unknown as Worker).postMessage(scene, [scene.solid, scene.yard, scene.land].map(list => list.buffer));
