import assert from "node:assert/strict";
import test from "node:test";
import { languageOf } from "./firstLanguage.ts";

test("the site starts in the language of the guest's country", () => {
  assert.equal(languageOf("Asia/Baku"), "az");
  assert.equal(languageOf("Europe/Rome"), "it");
  for (const zone of ["Europe/Moscow", "Asia/Vladivostok", "Europe/Minsk", "Asia/Almaty", "Asia/Bishkek"]) assert.equal(languageOf(zone), "ru", zone);
  for (const zone of ["Asia/Riyadh", "Asia/Dubai", "Africa/Cairo"]) assert.equal(languageOf(zone), "ar", zone);
  for (const zone of ["America/New_York", "Europe/Berlin", "Asia/Tokyo", "UTC", undefined]) assert.equal(languageOf(zone), "en", zone);
});
