import assert from "node:assert/strict";
import test from "node:test";
import { contactFrom, defaultContact } from "./contact.ts";
import { translations } from "./i18n.ts";
import { parseTexts, translate } from "./siteTexts.ts";

test("without changes the built-in texts stay", () => {
  for (const lang of ["az", "en", "ru", "it", "ar"] as const) assert.deepEqual(translate(lang, {}), translations[lang]);
});

test("a change shows only in its own language", () => {
  const changes = { "az.hero.title": "Yeni", "az.whyUs.cards.1.text": "Kart" };

  assert.equal(translate("az", changes).hero.title, "Yeni");
  assert.equal(translate("az", changes).whyUs.cards[1].text, "Kart");
  assert.deepEqual(translate("en", changes), translations.en);
});

test("a list may grow or shrink, one item per line", () => {
  assert.deepEqual(translate("ru", { "ru.amenities.list": "Wi-Fi\n\n Сауна " }).amenities.list, ["Wi-Fi", "Сауна"]);
});

test("month names cannot be changed: the calendar counts on them", () => {
  assert.deepEqual(translate("az", { "az.booking.months": "Yanvar" }).booking.months, translations.az.booking.months);
});

test("phone and WhatsApp change separately, and a broken number is ignored", () => {
  assert.deepEqual(contactFrom({ "all.contact.phone": "+994501234567" }), { ...defaultContact, phone: "+994501234567" });
  assert.deepEqual(contactFrom({ "all.contact.whatsapp": "0501234567" }), defaultContact);
});

test("a malformed answer changes nothing", () => {
  for (const value of [undefined, null, "x", ["x"], { "az.hero.title": 5 }, { "az.hero.title": " " }]) {
    assert.deepEqual(parseTexts(value), {});
  }
});
