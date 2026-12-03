import { describe, expect, it } from "vitest";
import konfiguration from "../vite.config.ts?raw";

/*
 * B-638 AK 9 – die Schrift der Formeln gehört in den Precache der PWA. Rot, wenn `workbox.globPatterns` fehlt oder kein
 * `woff2` nennt. **Absichtserklärung für die Wirkung:** der Fall liest nur die Konfiguration; ob der Service Worker die
 * Schrift wirklich enthält, belegt `vite build` mit einem `woff2`-Treffer in `dist/sw.js` (Verlauf von B-638).
 */
describe("vite.config.ts", () => {
  it("nimmt woff2 in den Precache", () => {
    const muster = /globPatterns:\s*\[([^\]]*)\]/.exec(konfiguration)?.[1] ?? "";
    const endungen = /\{([^}]*)\}/.exec(muster)?.[1].split(",").map((e) => e.trim()) ?? [];
    expect(endungen).toContain("woff2");
    // Die Vorgabe des Plugins (js, css, html) bleibt erhalten – sonst fiele die App selbst aus dem Precache.
    expect(endungen).toEqual(expect.arrayContaining(["js", "css", "html"]));
  });
});
