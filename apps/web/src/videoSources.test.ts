import assert from "node:assert/strict";
import test from "node:test";
import { parseContent, defaultContent } from "./media.ts";
import { videoSources, type Screen } from "./videoSources.ts";

const copy = (size: number, format: string) => ({ size, url: `https://misal.az/v-${size}.${format}` });
const original = "https://misal.az/v.mp4";
const video = { kind: "video" as const, url: original, sources: [copy(720, "mp4"), copy(1080, "webm"), copy(480, "webm"), copy(720, "webm")] };
const screen = (width: number, height: number, density: number, saving = false): Screen => ({ width, height, density, saving });
const first = (at: Screen) => videoSources(video, at)[0];

test("each screen gets the smallest copy that still looks sharp", () => {
  assert.equal(first(screen(360, 640, 1)), copy(480, "webm").url);
  assert.equal(first(screen(390, 844, 3)), copy(720, "webm").url);
  assert.equal(first(screen(820, 1180, 2)), copy(1080, "webm").url);
  assert.equal(first(screen(1920, 1080, 1)), copy(1080, "webm").url);
});

test("a slow connection gets the smallest copy on any screen", () => {
  assert.equal(first(screen(1920, 1080, 1, true)), copy(480, "webm").url);
});

test("a browser without WebM gets the small MP4 before the original", () => {
  assert.deepEqual(videoSources(video, screen(390, 844, 3)).slice(1), [copy(720, "mp4").url, original]);
});

test("a video that is not converted yet plays from the original", () => {
  assert.deepEqual(videoSources({ kind: "video", url: original }, screen(390, 844, 3)), [original]);
});

test("broken copies in the answer are dropped, the video stays", () => {
  const { texts: _, rooms: __, ...media } = defaultContent;
  const hero = [{ kind: "video", url: original, sources: [copy(480, "webm"), { size: "x", url: 5 }, null] }, { kind: "video", url: original, sources: "no" }];
  const content = parseContent({ ...media, hero, texts: {} });
  assert.deepEqual(content?.hero, [{ kind: "video", url: original, sources: [copy(480, "webm")] }, { kind: "video", url: original }]);
});

test("an answer kept from before the copies existed still gets the small ones", () => {
  const { texts: _, rooms: __, ...media } = defaultContent;
  const old = { ...media, hero: media.hero.map(({ kind, url }) => ({ kind, url })), texts: {} };
  assert.deepEqual(parseContent(old)?.hero, defaultContent.hero);
});

test("a video shown whole on a wide screen needs a smaller copy than one that fills it", () => {
  const video = defaultContent.hero[0], screen = { width: 1536, height: 730, density: 1.25, saving: false };
  assert.match(videoSources(video, screen)[0], /-1080\.webm$/);
  assert.match(videoSources(video, { ...screen, whole: true })[0], /-480\.webm$/);
});
