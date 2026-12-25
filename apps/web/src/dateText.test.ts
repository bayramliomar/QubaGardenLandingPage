import assert from "node:assert/strict";
import test from "node:test";
import { dateText, maskDateText, parseDateText } from "./dateText.ts";

test("a date reads the same way back", () => {
  assert.equal(dateText("2026-12-25"), "25.12.2026");
  assert.equal(parseDateText("25.12.2026"), "2026-12-25");
  assert.equal(dateText(""), "");
});

test("the dots come by themselves while typing, and can be deleted", () => {
  assert.equal(maskDateText("25"), "25");
  assert.equal(maskDateText("251"), "25.1");
  assert.equal(maskDateText("25122026"), "25.12.2026");
  assert.equal(maskDateText("25.12."), "25.12");
  assert.equal(maskDateText("25/12/2026 abc"), "25.12.2026");
});

test("a single digit followed by a dot gets its zero", () => {
  assert.equal(maskDateText("5."), "05");
  assert.equal(maskDateText("05.3."), "05.03");
  assert.equal(maskDateText("5.3.2027"), "05.03.2027");
});

test("an unfinished or impossible date is not a date", () => {
  for (const text of ["", "25.12", "25.12.202", "31.02.2027", "10.13.2027", "00.01.2027"]) assert.equal(parseDateText(text), null);
});
