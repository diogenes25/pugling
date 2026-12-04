import { readFileSync } from "node:fs";
import { describe, expect, it, vi } from "vitest";
import {
  alsUtcText, arcadeDatum, augenblick, beginnDesLerntags, formatDate, formatDateIn, formatDateRange, formatDateTime, heuteImLerntag,
  istServerSonntag, LERNTAG_ZONE, lerntagIn, stundenBisServerTagesende, wochentagImLerntag,
} from "./datum";

/**
 * B-427. Ein Datum hat im Vater-Web eine deutsche Schreibweise, egal welche Sprache der Browser meldet.
 */
describe("formatDate", () => {
  // AK 3. Rot, wenn ein DateOnly über `new Date()` läuft: in einer Zone westlich von UTC stünde dann der Vortag da. Die Zone
  // ist Parameter (B-449) – die Probe greift damit auf jeder Maschine, nicht nur unter TZ=America/New_York.
  it("zeigt einen DateOnly als deutschen Kalendertag, ohne Zeitzonen-Umweg", () => {
    expect(formatDate("2026-11-08")).toBe("08.11.2026");
    expect(formatDateIn("2026-11-08", "America/New_York")).toBe("08.11.2026");
    expect(formatDateIn("2026-01-01", "America/New_York")).toBe("01.01.2026");
    // B-517: auch östlich von UTC+11 derselbe Tag – rot, wenn ein DateOnly in der Gerätezone formatiert wird.
    expect(formatDateIn("2026-11-08", "Pacific/Kiritimati")).toBe("08.11.2026");
  });

  // Rot, wenn ein Zeitstempel roh oder im Browser-Format erscheint.
  it("zeigt einen Zeitstempel als Kalendertag", () => {
    // 06:00 UTC: derselbe Tag in jeder bewohnten Zone (−12 bis +14) – 12:00 war östlich von UTC+12 schon der Folgetag (B-520).
    expect(formatDate("2026-11-08T06:00:00Z")).toBe("08.11.2026");
  });

  // Rot, wenn ein unlesbarer Wert „Invalid Date" wird.
  it("lässt Unlesbares stehen", () => { expect(formatDate("kein Datum")).toBe("kein Datum"); });

  // Review-Fund (Sprint 27): der Server liefert gelesene Zeitstempel ohne Offset, oft mit sieben Nachkommastellen. Rot,
  // wenn sie als Ortszeit gelesen werden. In einer UTC-Umgebung (der CI) ist „als Ortszeit" derselbe Augenblick – darum
  // läuft dieser Fall in New York (B-517, Review): die Zone wird für ihn gesetzt, Node liest `TZ` zur Laufzeit.
  it("liest einen Zeitstempel ohne Offset als UTC", () => {
    inZone("America/New_York", () =>
      expect(augenblick("2026-11-08T23:30:00").toISOString()).toBe("2026-11-08T23:30:00.000Z"));
    expect(augenblick("2026-11-08T23:30:00").toISOString()).toBe("2026-11-08T23:30:00.000Z");
    expect(augenblick("2026-11-08T23:30:00.1234567").toISOString()).toBe("2026-11-08T23:30:00.123Z");
    expect(augenblick("2026-11-08T23:30").toISOString()).toBe("2026-11-08T23:30:00.000Z");
    expect(augenblick("2026-11-08T23:30:00+01:00").toISOString()).toBe("2026-11-08T22:30:00.000Z");
    expect(formatDateIn("2026-11-08T23:30:00", "Europe/Berlin")).toBe("09.11.2026");
  });

  // B-517: die Text-Regel, als Text geprüft – auf jeder Maschine, auch in der UTC-CI. Rot, wenn kein `Z` angehängt wird,
  // wenn der Bruchteil (bis zu sieben Stellen vom Server) nicht als „ohne Offset" zählt, oder wenn ein Offset doppelt wird.
  it("hängt einem Zeitstempel ohne Offset ein Z an, nur dort", () => {
    expect(alsUtcText("2026-11-08T23:30:00")).toBe("2026-11-08T23:30:00Z");
    expect(alsUtcText("2026-11-08T23:30:00.1234567")).toBe("2026-11-08T23:30:00.1234567Z");
    expect(alsUtcText("2026-11-08T23:30")).toBe("2026-11-08T23:30Z");
    expect(alsUtcText("2026-11-08T23:30:00Z")).toBe("2026-11-08T23:30:00Z");
    expect(alsUtcText("2026-11-08T23:30:00+01:00")).toBe("2026-11-08T23:30:00+01:00");
  });

  it("zeigt einen Zeitpunkt mit Uhrzeit", () => {
    expect(formatDateTime("2026-11-08T06:00:00Z")).toMatch(/^08\.11\.2026, \d{2}:\d{2}$/);
  });

  // AK 2. Rot, wenn der Zeitraum ISO bleibt.
  it("zeigt einen Zeitraum", () => {
    expect(formatDateRange("2026-11-08", "2026-11-21")).toBe("08.11.2026 – 21.11.2026");
  });
});

/**
 * AK 1, Wächter: kein `toLocaleDateString()`/`toLocaleString()`/`toLocaleTimeString()` **ohne** Locale in `src` – dort entschiede
 * der Browser die Schreibweise. Wer formatiert, nimmt `formatDate`/`formatDateTime`; eine Zahl mit fester Locale
 * (`toLocaleString("de-DE", …)`) ist erlaubt. Rot, wenn ein solcher Aufruf neu entsteht.
 */
const QUELLEN = import.meta.glob(["../**/*.tsx", "../**/*.ts", "!../**/*.test.tsx", "!../**/*.test.ts"], {
  query: "?raw", import: "default", eager: true,
}) as Record<string, string>;

const OHNE_LOCALE = /\.toLocale(?:Date|Time)?String\(\s*(?:\)|undefined\b|\[\s*\])|\bIntl\.DateTimeFormat\(\s*(?:\)|undefined\b)/g;

function funde(datei: string, text: string): string[] {
  return [...text.matchAll(OHNE_LOCALE)].map((m) =>
    `${datei}:${text.slice(0, m.index).split("\n").length}: ${m[0]} ohne Locale – im Vater-Web formatDate/formatDateTime aus lib/datum.ts, `
    + `in der Arcade mit i18n.language formatieren`);
}

describe("Kein Datum ohne Locale (B-427)", () => {
  it("keine Quelle formatiert ohne Locale", () => {
    expect(Object.keys(QUELLEN).length).toBeGreaterThan(50);
    expect(Object.entries(QUELLEN).flatMap(([d, t]) => funde(d, t))).toEqual([]);
  });

  it.each([
    ["Datum ohne Locale", "new Date(x).toLocaleDateString()", 1],
    ["Zeitpunkt ohne Locale", "new Date(x).toLocaleString()", 1],
    ["Uhrzeit ohne Locale", "d.toLocaleTimeString( )", 1],
    ["Locale ausdrücklich offen", "d.toLocaleDateString(undefined, { weekday: \"short\" })", 1],
    ["leere Locale-Liste", "d.toLocaleDateString([])", 1],
    ["Intl ohne Locale", "new Intl.DateTimeFormat()", 1],
    ["Intl mit fester Locale", "new Intl.DateTimeFormat(\"de-DE\", { day: \"2-digit\" })", 0],
    ["Zahl mit fester Locale", `n.toLocaleString("de-DE", { minimumFractionDigits: 1 })`, 0],
    ["Datum mit Sprache", "new Date(iso).toLocaleDateString(i18n.language)", 0],
  ])("%s", (_name, quelle, erwartet) => {
    expect(funde("x.tsx", quelle)).toHaveLength(erwartet as number);
  });
});

/**
 * B-447: die Arcade zeigt Daten in ihrer Sprache – nie als ISO-Text, nie als deutscher Tag in der englischen Arcade, und mit
 * derselben Lese-Hälfte wie das Vater-Web.
 */
describe("arcadeDatum", () => {
  // Die Fälle über Zonen zeigen die volle Jahreszahl: ihr Lernjahr liegt woanders (B-1417 kürzt nur das laufende Jahr).
  const ANDERES_JAHR = "2030-06-01";

  // Rot, wenn ein DateOnly über die Ortszeit läuft (westlich von Greenwich stünde der Vortag) oder roh bleibt.
  it("zeigt einen DateOnly als genau diesen Tag in der Sprache der Arcade", () => {
    expect(arcadeDatum("2026-11-08", "de", undefined, ANDERES_JAHR)).toBe("8.11.2026");
    expect(arcadeDatum("2026-11-08", "en-US", undefined, ANDERES_JAHR)).toBe("11/8/2026");
    // B-517 (Review): auch östlich von UTC+11 derselbe Tag – rot, wenn ein DateOnly in der übergebenen Zone formatiert wird.
    expect(arcadeDatum("2026-11-08", "de", "Pacific/Kiritimati", ANDERES_JAHR)).toBe("8.11.2026");
    // … und auf einem Gerät dort (Zone zur Laufzeit gesetzt): rot, wenn ein DateOnly in der Gerätezone formatiert wird.
    // (`formatDate` gehört nicht hierher: sein Formatierer ist beim Import gebaut und hält dessen Zone – B-520; die Regel
    // für das Vater-Web hält `formatDateIn(…, "Pacific/Kiritimati")` oben.)
    inZone("Pacific/Kiritimati", () => expect(arcadeDatum("2026-11-08", "de", undefined, ANDERES_JAHR)).toBe("8.11.2026"));
  });

  // Die Lese-Hälfte teilt sich die Arcade mit dem Vater-Web (`lies` → `augenblick`): ob ein Zeitstempel ohne Offset als
  // UTC gelesen wird, prüft zonenunabhängig der `augenblick`-Test oben. Hier nur, dass die Zone ankommt.
  it("zeigt einen Zeitstempel in der Zone, die man ihm gibt", () => {
    expect(arcadeDatum("2026-11-08T23:30:00Z", "de", "Europe/Berlin", ANDERES_JAHR)).toBe("9.11.2026");
    expect(arcadeDatum("2026-11-08T23:30:00Z", "de", "UTC", ANDERES_JAHR)).toBe("8.11.2026");
  });

  // B-1417 AK 1. Rot, wenn das Jahr immer steht (keine Kürzung) oder nie (dann läse „5.1.“ sich wie dieses Jahr).
  it("lässt das Jahr im laufenden Lernjahr weg und zeigt es sonst", () => {
    expect(arcadeDatum("2026-11-20", "de", undefined, "2026-03-01")).toBe("20.11.");
    expect(arcadeDatum("2026-11-20", "en-US", undefined, "2026-03-01")).toBe("11/20");
    expect(arcadeDatum("2027-01-05", "de", undefined, "2026-12-02")).toBe("5.1.2027");
    expect(arcadeDatum("2025-12-31", "de", undefined, "2026-01-02")).toBe("31.12.2025");
  });

  // B-1417 AK 2. Silvester 23:30 UTC ist in Berlin schon der 1.1. – das Lernjahr ist das neue. Rot, wenn das laufende Jahr aus
  // der UTC-Uhr kommt (dann „5.1.2027“) oder aus der Gerätezone (in Los Angeles ist noch der 31.12.).
  it("nimmt das laufende Jahr aus dem Lerntag, nicht aus der UTC-Uhr oder der Gerätezone", () => {
    vi.useFakeTimers({ toFake: ["Date"] });
    try {
      vi.setSystemTime(new Date("2026-12-31T23:30:00Z"));
      expect(arcadeDatum("2027-01-05", "de")).toBe("5.1.");
      inZone("America/Los_Angeles", () => expect(arcadeDatum("2027-01-05", "de")).toBe("5.1."));
      expect(arcadeDatum("2026-12-30", "de")).toBe("30.12.2026");
    } finally {
      vi.useRealTimers();
    }
  });

  // B-1417 AK 3. Ein Zeitstempel folgt derselben Regel, und sein Jahr ist das der Anzeige: 31.12. 23:30 UTC ist in Berlin der
  // 1.1. – im Lernjahr 2027 ohne Jahr, in UTC angezeigt der 31.12.2026 mit. Rot, wenn das Jahr aus einer anderen Zone kommt.
  it("kürzt auch einen Zeitstempel, nach dem Jahr, das er anzeigt", () => {
    expect(arcadeDatum("2026-12-31T23:30:00Z", "de", "Europe/Berlin", "2027-01-01")).toBe("1.1.");
    expect(arcadeDatum("2026-12-31T23:30:00Z", "de", "UTC", "2027-01-01")).toBe("31.12.2026");
  });

  it("lässt Unlesbares stehen", () => { expect(arcadeDatum("kein Datum", "de")).toBe("kein Datum"); });
});

/**
 * B-447, Wächter: die Arcade formatiert Daten nur über `arcadeDatum` – ein eigenes `new Date(iso)` liest einen Zeitstempel
 * ohne Offset als Ortszeit, ein `toLocaleDateString` daneben zeigt ISO-Text oder die falsche Sprache. Rot, wenn eine
 * Arcade-Quelle wieder selbst ein Datum baut oder formatiert.
 */
describe("Die Arcade formatiert Daten nur über arcadeDatum (B-447)", () => {
  const ARCADE = Object.entries(QUELLEN).filter(([datei]) => datei.startsWith("../sohn/"));
  // `new Date(` auch ohne Argument und `toLocaleString` auch für Zahlen sind bewusst Funde: in der Arcade gibt es heute
  // keins, und wer eins braucht, schreibt es in lib/ – dort, wo die Lese-Regel steht.
  const SELBST = /new Date\(|\bDate\.parse\(|\bIntl\.DateTimeFormat\(|\.toLocale(?:Date|Time)?String\(/g;

  // B-517: auch kein rohes Datum – ein Wert, der als `date` in einen Satz oder als Titel ins Bild geht, läuft durch
  // `arcadeDatum`. Rot, wenn `{ date: o.dueDate }` oder `title={d.day}` zurückkehrt (die drei Stellen von B-447).
  it("keine Arcade-Quelle gibt ein Datum roh in Satz oder Titel", () => {
    const ROH = /\bdate:\s*(?!arcadeDatum\(|\()[A-Za-z_$][\w$.?]*|title=\{\s*[A-Za-z_$][\w$.?]*\.(?:day|dueDate|dueOn|date)\s*\}/g;
    const funde = ARCADE.flatMap(([datei, text]) => [...text.matchAll(ROH)]
      .map((m) => `${datei}:${text.slice(0, m.index).split("\n").length}: ${m[0]} – arcadeDatum aus lib/datum.ts nehmen`));
    expect(funde).toEqual([]);
    // Selbsttest: die alten Formen sind Funde, die neuen nicht.
    expect("{ date: o.dueDate }".match(ROH)).not.toBeNull();
    expect("title={d.day}".match(ROH)).not.toBeNull();
    expect("{ date: arcadeDatum(o.dueDate, l) }".match(ROH)).toBeNull();
    expect("date: (iso: string) =>".match(ROH)).toBeNull();
  });

  // B-1417: Zone und `heute` sind Testhebel. Eine Arcade-Quelle, die sie setzt, entschiede selbst über Tag oder Lernjahr –
  // genau das, was die eine Stelle in lib/datum.ts hält. Rot, wenn ein Aufruf mehr als Wert und Sprache übergibt.
  it("keine Arcade-Quelle gibt arcadeDatum eine eigene Zone oder ein eigenes Heute", () => {
    const zuViele = (text: string) => {
      const funde: number[] = [];
      for (let i = text.indexOf("arcadeDatum("); i >= 0; i = text.indexOf("arcadeDatum(", i + 1)) {
        let tiefe = 0;
        let kommas = 0;
        for (let j = i + "arcadeDatum".length; j < text.length; j++) {
          const c = text[j];
          if (c === "(" || c === "[" || c === "{") tiefe++;
          else if (c === ")" || c === "]" || c === "}") { if (--tiefe === 0) break; }
          else if (c === "," && tiefe === 1) kommas++;
        }
        if (kommas > 1) funde.push(i);
      }
      return funde;
    };
    // Selbsttest: drei Argumente sind ein Fund, ein Komma in einem verschachtelten Ausdruck nicht.
    expect(zuViele("arcadeDatum(x, l, z)")).toHaveLength(1);
    expect(zuViele("arcadeDatum(f(a, b), i18n.language)")).toHaveLength(0);
    const funde = ARCADE.flatMap(([datei, text]) => zuViele(text)
      .map((i) => `${datei}:${text.slice(0, i).split("\n").length}: arcadeDatum mit mehr als zwei Argumenten`));
    expect(funde).toEqual([]);
  });

  it("keine Arcade-Quelle baut oder formatiert ein Datum selbst", () => {
    // Selbsttest (B-517): jede genannte Form ist ein Fund – ein Steuerzeichen im Muster ließ zwei davon nie greifen.
    for (const form of ["new Date(x)", "Date.parse(x)", "new Intl.DateTimeFormat(l)", "d.toLocaleDateString(l)"])
      expect(form.match(SELBST), form).not.toBeNull();
    expect(ARCADE.length).toBeGreaterThan(5);
    const funde = ARCADE.flatMap(([datei, text]) => [...text.matchAll(SELBST)]
      .map((m) => `${datei}:${text.slice(0, m.index).split("\n").length}: ${m[0]} – arcadeDatum aus lib/datum.ts nehmen`));
    expect(funde).toEqual([]);
  });
});

/**
 * Führt `fn` in einer Zone aus und stellt die vorige wieder her (B-520, B-521): war `TZ` vorher nicht gesetzt, wird es gelöscht –
 * eine Zuweisung von `undefined` schriebe den Text „undefined", und Node rechnete den Rest der Datei in `Etc/Unknown`.
 */
function inZone(zone: string, fn: () => void): void {
  const vorher = process.env.TZ;
  // Die wirksame Zone vorher merken: ein bloßes `delete` setzt Node unter Windows nicht zurück, es rechnet in der zuletzt
  // gesetzten weiter (B-521, gemessen). Erst die alte Zone setzen – das leert den Zwischenspeicher –, dann löschen.
  const wirksam = Intl.DateTimeFormat().resolvedOptions().timeZone;
  process.env.TZ = zone;
  try {
    fn();
  } finally {
    process.env.TZ = vorher ?? wirksam;
    if (vorher === undefined) delete process.env.TZ;
  }
}

// B-521: nach `inZone` rechnet die Datei wieder in der Zone von vorher. Rot, wenn die Wiederherstellung die Zone stehen lässt.
describe("inZone stellt die Zone wieder her", () => {
  it("rechnet danach in derselben Zone wie davor", () => {
    const davor = Intl.DateTimeFormat().resolvedOptions().timeZone;
    inZone(davor === "Pacific/Kiritimati" ? "America/New_York" : "Pacific/Kiritimati", () => {});
    expect(Intl.DateTimeFormat().resolvedOptions().timeZone).toBe(davor);
  });
});

/**
 * B-730: „heute" und die Fristen der Arcade folgen dem Lerntag des Servers – Mitternacht deutscher Zeit, nicht UTC und nicht
 * die Zone des Geräts. Jeder Fall liegt so, dass die UTC-Regel ein anderes Ergebnis gäbe.
 */
describe("Lerntag in deutscher Zeit", () => {
  it("belegt um 00:30 Ortszeit schon den neuen Tag vor – im Winter und im Sommer", () => {
    // Rot mit `toISOString().slice(0, 10)`: dort wäre es noch der Vortag.
    expect(heuteImLerntag(new Date(Date.UTC(2027, 0, 14, 23, 30)))).toBe("2027-01-15");
    expect(heuteImLerntag(new Date(Date.UTC(2027, 6, 14, 22, 30)))).toBe("2027-07-15");
    // Um 23:30 Ortszeit noch der alte.
    expect(heuteImLerntag(new Date(Date.UTC(2027, 0, 15, 22, 30)))).toBe("2027-01-15");
  });

  it("zählt die Stunden bis Mitternacht auch über die Zeitumstellung richtig", () => {
    // Herbst (31.10.2027, 25 Stunden): 00:30 MESZ bis Mitternacht MEZ sind 24 1/2 Stunden – angefangen 25.
    expect(stundenBisServerTagesende(new Date(Date.UTC(2027, 9, 30, 22, 30)))).toBe(25);
    // Frühling (28.3.2027, 23 Stunden): 00:30 MEZ bis Mitternacht MESZ sind 22 1/2 Stunden – angefangen 23.
    expect(stundenBisServerTagesende(new Date(Date.UTC(2027, 2, 27, 23, 30)))).toBe(23);
  });

  it("kennt den Sonntag der Lernwoche", () => {
    // Sonntag 23:30 UTC ist Montag in deutscher Zeit; Samstag 23:30 UTC schon Sonntag.
    expect(istServerSonntag(new Date(Date.UTC(2027, 6, 18, 23, 30)))).toBe(false);
    expect(istServerSonntag(new Date(Date.UTC(2027, 6, 17, 23, 30)))).toBe(true);
  });

  it("zählt „heute + n“ vom Lerntag aus, auch zwischen 0 und 1 Uhr deutscher Zeit (B-1470)", () => {
    // 03.12.2026 23:30 UTC ist der 04.12. um 00:30 deutscher Zeit. Rot mit `Date.now() + n·24 h` und `toISOString()`:
    // dort wäre heute noch der 03.12. und morgen der 04.12.
    // In New York gerechnet, damit auch eine Fassung über die lokale Uhr (`getDate()`) rot wird, nicht nur die UTC-Rechnung.
    inZone("America/New_York", () => {
      const nachMitternacht = new Date(Date.UTC(2026, 11, 3, 23, 30));
      expect(lerntagIn(0, nachMitternacht)).toBe("2026-12-04");
      expect(lerntagIn(1, nachMitternacht)).toBe("2026-12-05");
      // Sommerzeit (22:30 UTC = 00:30 MESZ) und rückwärts über ein Monatsende, wie `auswertung-verlauf` es mit -1 nutzt.
      expect(lerntagIn(-1, new Date(Date.UTC(2027, 6, 31, 22, 30)))).toBe("2027-07-31");
      // Über ein Jahresende und mitten am Tag (beide Kalender gleich).
      expect(lerntagIn(30, new Date(Date.UTC(2026, 11, 3, 12, 0)))).toBe("2027-01-02");
    });
  });

  it("nennt den Wochentag der Lernwoche, nicht den der UTC (B-1470)", () => {
    // Sonntag, 18.07.2027 23:30 UTC ist Montag in deutscher Zeit. Rot mit `getUTCDay()`: das wäre 0.
    inZone("America/New_York", () => {
      expect(wochentagImLerntag(new Date(Date.UTC(2027, 6, 18, 23, 30)))).toBe(1);
      expect(wochentagImLerntag(new Date(Date.UTC(2027, 6, 18, 12, 0)))).toBe(0);
    });
  });

  it("schickt den Beginn eines Tags als Mitternacht deutscher Zeit", () => {
    // Rot mit `${tag}T00:00:00Z` – das wäre 1 bzw. 2 Uhr deutscher Zeit.
    expect(beginnDesLerntags("2026-11-20")).toBe("2026-11-19T23:00:00Z");
    expect(beginnDesLerntags("2027-07-15")).toBe("2027-07-14T22:00:00Z");
    // Am Umstellungstag im Frühling beginnt der Tag noch in MEZ.
    expect(beginnDesLerntags("2027-03-28")).toBe("2027-03-27T23:00:00Z");
  });

  it("spiegelt die Zone des Servers", () => {
    // Zwei Orte für eine Einstellung (B-730, Entscheidung 6): rot, sobald `LearningDay:TimeZone` in appsettings.json und
    // `LERNTAG_ZONE` auseinanderlaufen – dann widersprächen die Fristen der Arcade der Buchung.
    const settings = JSON.parse(readFileSync("../backend/Pugling.Api/appsettings.json", "utf-8"));
    expect(settings.LearningDay.TimeZone).toBe(LERNTAG_ZONE);
  });
});
