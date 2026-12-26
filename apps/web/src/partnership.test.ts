import assert from "node:assert/strict";
import test from "node:test";
import { LANGUAGE_NAMES, type Language } from "./i18n.ts";
import { partnershipLink, partnershipTexts, TOPICS } from "./partnership.ts";

test("the message carries the chosen topic, the name and the offer to the host", () => {
  const link = new URL(partnershipLink("https://wa.me/994500000000", "az", "together", " Aysel ", "Qonaq & qrup gətirirəm\n10 nəfər"));
  assert.equal(link.origin + link.pathname, "https://wa.me/994500000000");
  assert.equal(link.searchParams.get("text"),
    "Salam! Əməkdaşlıq barədə yazıram.\nMövzu: Bizim evlə əməkdaşlıq\nAdınız: Aysel\nTəklifiniz: Qonaq & qrup gətirirəm\n10 nəfər");
});

test("every language has the same topics with as many points", () => {
  for (const lang of Object.keys(LANGUAGE_NAMES) as Language[]) {
    for (const topic of TOPICS) assert.equal(partnershipTexts[lang].topics[topic].items.length, partnershipTexts.az.topics[topic].items.length, `${lang} ${topic}`);
  }
});
