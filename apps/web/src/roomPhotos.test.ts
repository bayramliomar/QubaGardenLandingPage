import assert from "node:assert/strict";
import test from "node:test";
import { translations } from "./i18n.ts";
import { defaultContent, parseContent } from "./media.ts";
import { coverFirst, roomPhotos } from "./roomPhotos.ts";

const galleryOf = (floor: "floor1" | "floor2") => defaultContent[`${floor}Gallery`].map(image => image.url);

test("every room has its pictures, and no picture belongs to two rooms", () => {
  for (const floor of ["floor1", "floor2"] as const) {
    const photos = roomPhotos(floor, galleryOf(floor));
    assert.equal(photos.length, translations.az.floors[floor].rooms.length);
    assert.ok(photos.every(room => room.length > 0));
    assert.equal(new Set(photos.flat()).size, photos.flat().length);
  }
});

test("a picture taken out of the gallery in the panel leaves the room too", () => {
  const gallery = galleryOf("floor1").filter(url => !url.endsWith("/floor1-8-optimized.jpg"));
  assert.deepEqual(roomPhotos("floor1", gallery)[0], galleryOf("floor1").filter(url => url.endsWith("/floor1-9-optimized.jpg")));
});

test("pictures chosen in the panel replace the built-in ones of that room only", () => {
  const gallery = galleryOf("floor1"), chosen = [gallery[5], gallery[0]];
  const { rooms: _, ...answer } = defaultContent;
  const content = parseContent({ ...answer, floor1Room2: chosen.map(url => ({ kind: "image", url })), floor1Room3: [] });
  assert.deepEqual(content?.rooms, { floor1Room2: chosen });
  // The browser keeps the answer for the next visit.
  assert.deepEqual(parseContent(JSON.parse(JSON.stringify(content)))?.rooms, { floor1Room2: chosen });

  const photos = roomPhotos("floor1", gallery, content?.rooms), builtIn = roomPhotos("floor1", gallery);
  assert.deepEqual(photos[1], chosen);
  assert.deepEqual([photos[0], photos[2]], [builtIn[0], builtIn[2]]);
});

test("each floor opens with its own view, and no picture is lost", () => {
  const first = { floor1: "/floor1-18-optimized.jpg", floor2: "/floor2-6-optimized.jpg" };
  for (const floor of ["floor1", "floor2"] as const) {
    const gallery = galleryOf(floor);
    const ordered = coverFirst(floor, gallery);
    assert.ok(ordered[0].endsWith(first[floor]));
    assert.deepEqual([...ordered].sort(), [...gallery].sort());
    const without = gallery.filter(url => !url.endsWith(first[floor]));
    assert.deepEqual(coverFirst(floor, without), without);
  }
});
