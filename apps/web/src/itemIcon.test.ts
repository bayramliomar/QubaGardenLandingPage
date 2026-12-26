import assert from "node:assert/strict";
import test from "node:test";
import { translations, type Language } from "./i18n.ts";
import { itemIcon } from "./itemIcon.ts";

const iconsOf = (lang: Language, floor: "floor1" | "floor2") => {
  const { rooms, amenities } = translations[lang].floors[floor];
  return [...rooms.map(room => room.items.map(itemIcon)), amenities.map(itemIcon)];
};

test("every item of a floor has its own icon, the same in all languages", () => {
  for (const floor of ["floor1", "floor2"] as const) {
    assert.ok(!iconsOf("az", floor).flat().includes("other"));
    assert.deepEqual(iconsOf("en", floor), iconsOf("az", floor));
    assert.deepEqual(iconsOf("ru", floor), iconsOf("az", floor));
    assert.deepEqual(iconsOf("it", floor), iconsOf("az", floor));
    assert.deepEqual(iconsOf("ar", floor), iconsOf("az", floor));
  }
});

test("the kinds of beds are told apart", () => {
  assert.deepEqual(iconsOf("az", "floor2").slice(0, 3), [["doubleBed"], ["singleBed"], ["singleBed", "sofaBed"]]);
});

test("the whole house is the sum of its floors", () => {
  const count = (texts: readonly string[], icon: string) => texts.filter(text => itemIcon(text) === icon)
    .reduce((sum, text) => sum + Number.parseInt(text, 10), 0);
  for (const lang of ["az", "en", "ru", "it", "ar"] as const) {
    const { floor1, floor2, whole } = translations[lang].floors;
    const beds = [...floor1.rooms, ...floor2.rooms].flatMap(room => [...room.items]);
    for (const icon of ["doubleBed", "singleBed", "sofaBed"]) assert.equal(count(whole.beds, icon), count(beds, icon));
    assert.equal(Number.parseInt(whole.guests, 10), Number.parseInt(floor1.guests, 10) + Number.parseInt(floor2.guests, 10));
    for (const index of [0, 1, 2]) {
      assert.equal(Number.parseInt(whole.summary[index], 10),
        Number.parseInt(floor1.summary[index], 10) + Number.parseInt(floor2.summary[index], 10));
    }
  }
});

test("the bidet shower is not the shower, and an unknown item still gets an icon", () => {
  assert.equal(itemIcon("Gigiyenik duş"), "bidet");
  assert.equal(itemIcon("Duşakabin"), "shower");
  assert.equal(itemIcon("Sauna"), "other");
});
