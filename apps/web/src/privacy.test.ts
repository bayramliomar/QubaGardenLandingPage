import assert from "node:assert/strict";
import test from "node:test";
import { chatTexts } from "./chat.ts";
import { LANGUAGE_NAMES, type Language } from "./i18n.ts";
import { privacyTexts } from "./privacy.ts";

const AI: Record<Language, RegExp> = {
  az: /süni intellekt/, en: /artificial intelligence/, ru: /искусственн\S+ интеллект/, it: /intelligenza artificiale/, ar: /الاصطناعي/,
};

for (const lang of Object.keys(LANGUAGE_NAMES) as Language[]) {
  test(`${lang}: the page says the same things, without naming the company behind Qubi`, () => {
    const text = privacyTexts[lang].items.join(" ");
    assert.equal(privacyTexts[lang].items.length, privacyTexts.az.items.length);
    assert.match(text, AI[lang]);
    for (const word of ["Quba Garden Resort", "IP", "WhatsApp"]) assert.ok(text.includes(word), word);
    assert.doesNotMatch(text, /Anthropic|Claude|Vercel|Cloudflare|Google/i);
  });

  test(`${lang}: Qubi says at the start of the chat that it is artificial intelligence`, () => {
    assert.match(chatTexts[lang].hello, AI[lang]);
  });
}
