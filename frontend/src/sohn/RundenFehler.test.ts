import { describe, expect, it } from "vitest";
import { ApiError } from "../lib/api";
import { istVoruebergehend } from "./RundenFehler";

/* B-1790 Entscheidung 1: welcher Fehler einen neuen Versuch lohnt. Rot je Zeile, wenn die Grenze kippt. */
describe("istVoruebergehend", () => {
  it("nennt Netzfehler, 5xx, 408 und 429 vorübergehend", () => {
    expect(istVoruebergehend(new TypeError("Failed to fetch"))).toBe(true);
    expect(istVoruebergehend(new ApiError(500, "boom"))).toBe(true);
    expect(istVoruebergehend(new ApiError(503, "down"))).toBe(true);
    expect(istVoruebergehend(new ApiError(408, "timeout"))).toBe(true);
    expect(istVoruebergehend(new ApiError(429, "slow down"))).toBe(true);
  });

  it("nennt fachliche Absagen endgültig", () => {
    expect(istVoruebergehend(new ApiError(400, "x", undefined, "no_checkable_content"))).toBe(false);
    expect(istVoruebergehend(new ApiError(403, "x"))).toBe(false);
    expect(istVoruebergehend(new ApiError(404, "x"))).toBe(false);
    expect(istVoruebergehend(new ApiError(409, "x", undefined, "probe_stale"))).toBe(false);
    expect(istVoruebergehend(new ApiError(499, "x"))).toBe(false);
  });
});
