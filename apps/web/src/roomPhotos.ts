type Floor = "floor1" | "floor2";

/** Ends of the picture addresses, in the order of the floor's rooms in `i18n.ts`. */
const PHOTOS: Record<Floor, string[][]> = {
  floor1: [
    numbered("floor1", 8, 9),
    numbered("floor1", 3, 2, 4, 5),
    numbered("floor1", 10, 11),
    numbered("floor1", 1, 6),
    numbered("floor1", 16, 13, 15, 18),
  ],
  floor2: [
    numbered("floor2", 12, 13),
    [
      "/01a2abb396507084ba5d09b774c347c8.jpg", "/01a2abb39a6e72f09fb7204cbb3b4540.jpg", "/01a2abb39db2718fadaa2d242289c801.jpg",
      ...numbered("floor2", 18, 19),
    ],
    numbered("floor2", 9, 7),
    numbered("floor2", 14, 15),
    numbered("floor2", 8),
    numbered("floor2", 16, 11, 10),
  ],
};

function numbered(floor: Floor, ...numbers: number[]): string[] {
  return numbers.map(number => `/${floor}-${number}-optimized.jpg`);
}

/** What only this floor has: the terrace on the grass, the outside stairs to its own door. */
const COVER: Record<Floor, string> = { floor1: "/floor1-18-optimized.jpg", floor2: "/floor2-6-optimized.jpg" };

/** The floor's own view comes first, the rest keep the panel's order. */
export function coverFirst(floor: Floor, gallery: readonly string[]): string[] {
  const isCover = (url: string) => url.endsWith(COVER[floor]);
  return [...gallery.filter(isCover), ...gallery.filter(url => !isCover(url))];
}

/** Pictures of each room, only those the panel still keeps in the floor's gallery. */
export const roomPhotos = (floor: Floor, gallery: readonly string[]): string[][] =>
  PHOTOS[floor].map(room => room.flatMap(end => gallery.find(url => url.endsWith(end)) ?? []));
