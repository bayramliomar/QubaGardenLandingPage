/** The colours of the valley and the yard in the four seasons. */
export const SEASONS = ["winter", "spring", "summer", "autumn"] as const;
export type Season = (typeof SEASONS)[number];

/** What a surface is made of; its colour depends on the season. */
const KINDS = [
  "meadow", "woods", "rock", "heights", "leaf", "paleLeaf", "blossom", "evergreen", "trunk", "wall", "roof", "boulder", "gravel", "brass",
  "road", "dirt", "white", "sand", "stone", "slate", "greenRoof", "redWood", "redBrick", "darkWood", "water", "wood", "stream",
] as const;
export type Kind = (typeof KINDS)[number];
export const KIND_COUNT = KINDS.length;
export const kindIndex = (kind: Kind) => KINDS.indexOf(kind);

type Look = Record<Kind | "skyTop" | "skyLow", number>;
const LOOKS: Record<Season, Look> = {
  winter: {
    meadow: 0xeef3f7, woods: 0xc4cfd7, rock: 0x959ca3, heights: 0xf8fbfe, leaf: 0xdde5eb, paleLeaf: 0xc9d3da, blossom: 0xe9eff3, evergreen: 0x7f9a92,
    trunk: 0x6d6058, wall: 0xe6dccb, roof: 0xf4f7fa, boulder: 0xcfd6dc, gravel: 0xdfe3e6, brass: 0xd9b25a, skyTop: 0xaebfce, skyLow: 0xe8eef3,
    road: 0x9aa3ab, dirt: 0xd3d2cf, white: 0xffffff, sand: 0xe0c9a2, stone: 0x9b948b, slate: 0xe3e9ee, greenRoof: 0xdfe9ea, redWood: 0x9c4a3f, redBrick: 0xb9785c, darkWood: 0x4a3f38, water: 0xe6f3fa, wood: 0xb98a5e, stream: 0xb4cbd8,
  },
  spring: {
    meadow: 0x9ccc62, woods: 0x79ad55, rock: 0xb4b5b0, heights: 0xa4c27c, leaf: 0xa3cd62, paleLeaf: 0xc4dc7c, blossom: 0xf5cbd7, evergreen: 0x4b7d50,
    trunk: 0x7a604c, wall: 0xf0e4d0, roof: 0xb8564a, boulder: 0xb9b9b2, gravel: 0xbdb9ab, brass: 0xdcb14c, skyTop: 0x9fcdf0, skyLow: 0xeaf5f4,
    road: 0x8d9298, dirt: 0xcbb892, white: 0xfbfaf5, sand: 0xe6cf9f, stone: 0xa39a8d, slate: 0x7d8791, greenRoof: 0x5d938b, redWood: 0xa4473b, redBrick: 0xc47e5d, darkWood: 0x4a3b32, water: 0xf3fbff, wood: 0xc68f57, stream: 0x9fc3cc,
  },
  summer: {
    meadow: 0x7fb04d, woods: 0x4b7f3d, rock: 0xa9aba7, heights: 0x82a55e, leaf: 0x4f8f3d, paleLeaf: 0x6ca547, blossom: 0x5f9c42, evergreen: 0x2f5f3c,
    trunk: 0x6f5643, wall: 0xeadfca, roof: 0xb04a3f, boulder: 0xb0b0a9, gravel: 0xb8b4a6, brass: 0xdcb14c, skyTop: 0x7fbcec, skyLow: 0xe2f1f9,
    road: 0x868b90, dirt: 0xcdb98f, white: 0xfbfaf5, sand: 0xe6cd99, stone: 0xa0978a, slate: 0x757f89, greenRoof: 0x4f8780, redWood: 0xa04136, redBrick: 0xc07856, darkWood: 0x45372f, water: 0xeef8fd, wood: 0xc28a52, stream: 0x94bcc6,
  },
  autumn: {
    meadow: 0xbcae62, woods: 0xb27a37, rock: 0xada69d, heights: 0xb6a56c, leaf: 0xd98a2f, paleLeaf: 0xe5b645, blossom: 0xc24f2d, evergreen: 0x4a6a42,
    trunk: 0x6b4f3d, wall: 0xeadcc4, roof: 0xa5483c, boulder: 0xb2aba0, gravel: 0xb5ab97, brass: 0xd6a946, skyTop: 0xa9c4d8, skyLow: 0xf7e9d2,
    road: 0x8b8c8d, dirt: 0xc4a97c, white: 0xf9f5ec, sand: 0xe3c892, stone: 0x9f9484, slate: 0x79808a, greenRoof: 0x55847c, redWood: 0x9a4033, redBrick: 0xb87253, darkWood: 0x46372e, water: 0xeaf4f8, wood: 0xb98250, stream: 0x9ab4b8,
  },
};

/** The colours of all kinds in order, then the top and the foot of the sky: three numbers from 0 to 1 each. */
export const palette = (season: Season): Float32Array =>
  new Float32Array([...KINDS, "skyTop" as const, "skyLow" as const].flatMap(name => {
    const value = LOOKS[season][name];
    return [(value >> 16) / 255, ((value >> 8) & 255) / 255, (value & 255) / 255];
  }));

export const seasonOf = (month: number): Season => SEASONS[Math.floor(((month + 1) % 12) / 3)];
