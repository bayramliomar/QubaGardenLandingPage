import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";
import { chatTexts, splitLinks } from "./chat.ts";
import { translations } from "./i18n.ts";

const count = (text: string) => Number(text.match(/\d+/)![0]);

test("the assistant is told the same numbers as the guests read on the site", () => {
  const facts = readFileSync("apps/api/src/QubaGarden.Application/Chat/assistant-facts.md", "utf8");
  const { floor1, floor2, whole } = translations.en.floors;
  for (const [name, { guests, summary }] of [["First floor", floor1], ["Second floor", floor2], ["Whole house", whole]] as const) {
    assert.match(facts, new RegExp(`${name}: ${count(guests)} guests, ${count(summary[0])} bedrooms?, ${count(summary[1])} living rooms?, ${count(summary[2])} bathrooms?`));
  }
});

test("each language has six ready questions", () => {
  for (const { questions } of Object.values(chatTexts)) assert.equal(questions.length, 6);
});

test("only the map becomes a link", () => {
  const links = (text: string) => splitLinks(text).filter(({ isLink }) => isLink).map(({ part }) => part);
  assert.deepEqual(links("Xəritə: https://www.google.com/maps?q=41.2389011,48.3042423."), ["https://www.google.com/maps?q=41.2389011,48.3042423"]);
  assert.deepEqual(links("https://evil.example/www.google.com/maps javascript:alert(1)"), []);
});
