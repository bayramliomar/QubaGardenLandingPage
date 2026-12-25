import assert from "node:assert/strict";
import test from "node:test";
import { translations } from "./i18n.ts";
import { defaultContent } from "./media.ts";
import { roomPhotos } from "./roomPhotos.ts";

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
