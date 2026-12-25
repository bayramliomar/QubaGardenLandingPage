import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";
import test from "node:test";
import { translateServer } from "./i18n.ts";
import { MESSAGES } from "./messages.ts";

const placeholders = (text: string) => [...text.matchAll(/\{\w+\}/g)].map(String).sort();

test("every translation keeps the values of its text", () => {
  for (const [text, { en, ru }] of Object.entries(MESSAGES)) {
    assert.deepEqual(placeholders(en), placeholders(text), en);
    assert.deepEqual(placeholders(ru), placeholders(text), ru);
  }
});

test("numbers in a server message survive", () => {
  assert.equal(translateServer("5 səhv cəhd oldu. 15 dəqiqə sonra yenidən yoxlayın.", "en"), "5 wrong attempts. Try again in 15 minutes.");
  assert.equal(translateServer("Yeni mesaj", "ru"), "Yeni mesaj");
});

test("the messages the panel's server answers with are translated", () => {
  const folder = "apps/api/src/QubaGarden.Admin/Endpoints";
  const source = readdirSync(folder).map(name => readFileSync(`${folder}/${name}`, "utf8")).join("\n");
  const messages = [...source.matchAll(/(?:Problem|WithMessage)\(\s*"([^"]+)"/g)].map(match => match[1]);

  assert.ok(messages.length > 10);
  for (const message of messages) assert.notEqual(translateServer(message, "en"), message);
});
