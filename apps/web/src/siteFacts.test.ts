import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";
import { test } from "node:test";
import { translations } from "./i18n.ts";

const read = (path: string) => readFileSync(new URL(`../${path}`, import.meta.url), "utf8");
const page = read("index.html"), forAssistants = read("public/llms.txt");
const house = JSON.parse(page.match(/<script type="application\/ld\+json">([\s\S]*?)<\/script>/)![1]);
const { floors } = translations.en;
const count = (text: string) => Number(text.match(/\d+/)![0]);

test("assistants and search engines are told the same numbers as the guests", () => {
  const parts = [floors.floor1, floors.floor2, floors.whole];
  house.containsPlace.forEach((place: { occupancy: { maxValue: number }; numberOfBedrooms: number; numberOfBathroomsTotal: number }, i: number) => {
    const { guests, summary } = parts[i];
    assert.equal(place.occupancy.maxValue, count(guests));
    assert.equal(place.numberOfBedrooms, count(summary[0]));
    assert.equal(place.numberOfBathroomsTotal, count(summary[2]));
    assert.ok(forAssistants.includes(`${count(guests)} guests, ${count(summary[0])} bedroom`));
    assert.ok(page.includes(`: ${count(guests)} guests.`));
  });
});

test("every picture named for a shared link, a search engine or an assistant is on the site", () => {
  const named = [page, forAssistants, read("public/sitemap.xml")].map(text => [...text.matchAll(/https:\/\/www\.qubagarden\.com\/([\w/-]+\.jpg)/g)].map(([, path]) => path));
  for (const paths of named) {
    assert.ok(paths.length >= 12);
    for (const path of paths) assert.ok(existsSync(new URL(`../public/${path}`, import.meta.url)), path);
  }
});

test("the opening day is the same everywhere", () => {
  assert.equal(house.foundingDate, "2026-06-28");
  for (const text of [page, forAssistants]) assert.ok(text.includes("since 28 June 2026"));
});

test("no rating or number of reviews is claimed", () => {
  assert.ok(!/aggregateRating|reviewCount/.test(page));
});
