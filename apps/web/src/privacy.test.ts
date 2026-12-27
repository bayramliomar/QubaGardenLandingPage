import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { LANGUAGE_NAMES, type Language } from "./i18n.ts";
import { KEPT_DAYS, PARTS, privacyTexts } from "./privacy.ts";

const source = (path: string) => readFileSync(new URL(`../../api/src/${path}`, import.meta.url), "utf8");

test("every language says the same things", () => {
  for (const lang of Object.keys(LANGUAGE_NAMES) as Language[]) {
    const { parts } = privacyTexts[lang];
    for (const part of PARTS) assert.equal(parts[part].items.length, privacyTexts.az.parts[part].items.length, `${lang} ${part}`);
    assert.match(parts.chat.items.join(" "), /Claude/);
    assert.match(parts.chat.items.join(" "), /Anthropic/);
  }
});

test("the days in the text are the days the server really keeps", () => {
  assert.match(source("QubaGarden.Domain/Chat/Conversation.cs"), new RegExp(`Lifetime = TimeSpan.FromDays\\(${KEPT_DAYS}\\)`));
  assert.match(source("QubaGarden.Domain/Visits/SiteVisit.cs"), new RegExp(`AddressLifetime = TimeSpan.FromDays\\(${KEPT_DAYS}\\)`));
  for (const { parts } of Object.values(privacyTexts)) {
    for (const part of ["chat", "visits"] as const) assert.match(parts[part].items.join(" "), new RegExp(`\\b${KEPT_DAYS}\\b`));
  }
});
