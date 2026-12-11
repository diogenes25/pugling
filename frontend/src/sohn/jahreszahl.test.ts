import { describe, expect, it } from "vitest";

/*
 * Wächter für B-1441: ein Arcade-Test prüft kein angezeigtes Datum mit Jahr gegen die echte Uhr.
 *
 * `arcadeDatum` (`src/lib/datum.ts`, B-1417) lässt das Jahr weg, wenn es das Jahr von „heute" ist – ohne Argument die
 * echte Uhr. Ein Test, der „16.11.2026" erwartet, ist darum nur bis Silvester grün; vier solche Tests fielen schon durch
 * die Formatänderung von B-1417 selbst (Nachtlauf b, 2026-12-03). Gemeldet wird jede Zeile eines Tests unter `src/sohn/`
 * mit einem angezeigten Datum samt vierstelligem Jahr – `T.M.JJJJ` oder `M/T/JJJJ`, auch regex-escaped (`1\.8\.2026`) –,
 * es sei denn, die Datei setzt eine feste Uhr (`vi.setSystemTime(` oder `vi.useFakeTimers({ now })`).
 *
 * Bekannte Grenzen: ein `/*` in einem String verschluckt den Code bis zum nächsten `*` + `/`; ein doppelt escaptes Datum
 * im String (`new RegExp("1\\.8\\.2026")`) und lange Formen („16. November 2026") werden nicht erkannt. Ein `//` direkt
 * hinter `;` gilt nicht als Kommentar (Fehlalarm, sichere Richtung).
 * Die feste Uhr gilt je Datei, nicht je Test: setzt ein einziger Test die Uhr, bleibt ein Nachbar ohne feste Uhr, der ein
 * Jahr erwartet, unbemerkt (Review Merge 2026-12-10). Wer in einer solchen Datei ein Jahr prüft, setzt die Uhr im selben Test.
 *
 * Bewusst NICHT gemeldet: ISO-Daten (`2026-11-20`). Sie sind Eingaben oder Rohwerte der API, keine Anzeige, und
 * hängen an keiner Uhr. Kommentare werden vorher entfernt. Ausweg je Fund: nur Tag und Monat prüfen („16.11."), die Uhr
 * festsetzen, oder die Erwartung mit `arcadeDatum(…, heute)` und festem „heute" bilden.
 */

const TESTS = import.meta.glob(["./**/*.test.ts", "./**/*.test.tsx", "!./jahreszahl.test.ts"], {
  query: "?raw", import: "default", eager: true,
}) as Record<string, string>;

/** Bewusst erlaubte Jahreszahlen: Datei, ein Stück der Zeile und der Grund. Jeder Eintrag braucht einen Grund. */
const AUSNAHMEN: { datei: string; stueck: string; grund: string }[] = [];

const ESC = String.raw`\\?`;
const ANZEIGE_DATUM = new RegExp(
  String.raw`(?<![\d.])\d{1,2}${ESC}([.\/])\d{1,2}${ESC}\1(?:19|20)\d{2}(?!\d)`,
);
const FESTE_UHR = /\bvi\.(setSystemTime\(|useFakeTimers\(\s*\{[^}]*\bnow\b)/;

/** Zeilen einer Testquelle mit einem angezeigten Datum samt Jahr: `datei:zeile` und die Zeile. */
export function findeJahreszahlen(datei: string, roh: string): string[] {
  const text = roh.replace(/\r\n/g, "\n");
  // Kommentare durch gleich viele Zeilenumbrüche ersetzen, damit die Zeilennummern stimmen. Ein `//` zählt nur am
  // Zeilenanfang oder nach Leerraum – in `"https://…"` und in Regex-Literalen beginnt kein Kommentar.
  const ohne = text
    .replace(/\/\*[\s\S]*?\*\//g, (k) => k.replace(/[^\n]/g, ""))
    .replace(/(^|\s)\/\/[^\n]*/gm, "$1");
  // Erst nach der Kommentar-Entfernung: ein `vi.setSystemTime(` nur im Kommentar setzt keine Uhr.
  if (FESTE_UHR.test(ohne)) return [];
  return ohne.split("\n").flatMap((zeile, i) =>
    ANZEIGE_DATUM.test(zeile) ? [`${datei}:${i + 1} ${zeile.trim().slice(0, 100)}`] : []);
}

const ausgenommen = (f: string) => AUSNAHMEN.some((a) => f.startsWith(`${a.datei}:`) && f.includes(a.stueck));

describe("Arcade-Tests prüfen kein angezeigtes Jahr gegen die echte Uhr (B-1441)", () => {
  it("kein Arcade-Test erwartet ein Datum mit Jahr ohne feste Uhr", () => {
    expect(Object.keys(TESTS).length, "der Glob muss die Arcade-Tests finden").toBeGreaterThanOrEqual(30);
    const funde = Object.entries(TESTS).flatMap(([datei, quelle]) => findeJahreszahlen(datei, quelle)).filter((f) => !ausgenommen(f));
    expect(funde, "nur Tag und Monat prüfen („16.11.“), vi.setSystemTime setzen oder arcadeDatum(…, heute) nutzen – "
      + "arcadeDatum lässt das laufende Jahr weg (B-1417)").toEqual([]);
  });

  // Rot, wenn eine Ausnahme überholt ist: sie deckte sonst einen künftigen echten Fund mit (B-272).
  it("die Ausnahmeliste nennt nur Funde, die es gibt, und jeden mit Grund", () => {
    const alle = Object.entries(TESTS).flatMap(([d, q]) => findeJahreszahlen(d, q));
    for (const a of AUSNAHMEN) {
      expect(alle.some((f) => f.startsWith(`${a.datei}:`) && f.includes(a.stueck)), `${a.datei}: ${a.stueck} meldet nichts mehr – Eintrag streichen`).toBe(true);
      expect(a.grund.trim().length, `${a.datei} ohne Grund`).toBeGreaterThan(10);
    }
  });

  // Die Erkennung selbst. Die ersten fünf sind die Zeilen vor B-1417 (`git show e2d2663d`): rot, wenn eine davon
  // durchrutscht.
  it.each([
    ["HistoryTab, escaped", String.raw`    expect(screen.getByText(/1\.8\.2026/)).toBeTruthy();`, 1],
    ["HistoryTab, englisch escaped", String.raw`    expect(screen.getByText(/8\/1\/2026/)).toBeTruthy();`, 1],
    ["KlassenarbeitKarte", `    expect(karte.textContent).toContain("28.11.2026");`, 1],
    ["Lektion, im Satz", `    expect(blatt.textContent).toContain("Nächste Fälligkeit: 16.11.2026");`, 1],
    ["MyObjectives", `    expect(view.container.textContent).toContain("20.11.2026");`, 1],
    ["Erwartung eine Zeile tiefer", `    expect(x)\n      .toContain("3.2.2027");`, 1],
    // Rot, wenn ISO als Anzeige gälte – dann wären heute acht Zeilen Fehlalarme.
    ["ISO-Eingabe", `const e = eintrag({ dueBy: "2026-11-22", cadence: "Weekly" });`, 0],
    // Absichtserklärung (trägt nichts über den Fall davor hinaus): die heutige Zeile `MyObjectives.test.tsx:226`.
    ["ISO in einer Erwartung", `expect(view.container.textContent).not.toContain("2026-11-20");`, 0],
    ["ohne Jahr", `expect(karte.textContent).toContain("28.11.");`, 0],
    ["Zeilenkommentar", `    // im laufenden Lernjahr „1.8.", sonst „1.8.2026"`, 0],
    ["Blockkommentar", `/* „16.11.2026" */\nexpect(x).toBe(1);`, 0],
    ["Kommentar hinter Code", `expect(a).toBe(1); // sonst „1.8.2026"`, 0],
    ["URL mit // im String", `const u = "https://x/1.8.2026";`, 1],
    ["Versionsnummer", `expect(v).toBe("1.12.20261");`, 0],
    ["gemischte Trenner", `expect(v).toBe("1.8/2026");`, 0],
    // Rot, wenn die feste Uhr nicht erkannt würde.
    ["feste Uhr", `vi.setSystemTime(new Date("2026-12-02T10:00:00Z"));\nexpect(x).toContain("28.11.2026");`, 0],
    // Rot, wenn die Uhr im Rohtext statt nach der Kommentar-Entfernung gesucht würde.
    ["setSystemTime nur im Kommentar", `// ohne vi.setSystemTime( geht das\nexpect(x).toContain("28.11.2026");`, 1],
    ["useFakeTimers mit now", `vi.useFakeTimers({ now: new Date("2026-12-02") });\nexpect(x).toContain("28.11.2026");`, 0],
  ])("Erkennung: %s", (_, quelle, erwartet) => {
    expect(findeJahreszahlen("x.test.tsx", quelle)).toHaveLength(erwartet);
  });

  it("die Meldung nennt Datei und Zeile", () => {
    expect(findeJahreszahlen("./A.test.tsx", `/* a\n b */\nexpect(x).toContain("28.11.2026");`)[0])
      .toMatch(/^\.\/A\.test\.tsx:3 expect/);
  });
});
