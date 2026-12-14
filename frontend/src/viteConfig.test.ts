import { describe, expect, it } from "vitest";
import konfiguration from "../vite.config.ts?raw";
import handler from "../public/push-sw.js?raw";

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

  /*
   * B-3205 – der Push-Handler hängt per `importScripts` am generierten Worker. Rot, wenn die Zeile fehlt oder die Datei in `public/`
   * fehlt (dann lüde der Worker ein 404 und fiele ganz aus). **Absichtserklärung für die Wirkung:** ob der Browser den Handler
   * wirklich ausführt, belegt `vite build` (Treffer `push-sw.js` in `dist/sw.js`) und das Handy.
   */
  it("lädt den Push-Handler in den Service Worker, und die Datei gibt es", () => {
    expect(/importScripts:\s*\["push-sw\.js"\]/.test(konfiguration)).toBe(true);
    expect(handler).toContain('addEventListener("push"');
    expect(handler).toContain('addEventListener("notificationclick"');
  });
});
