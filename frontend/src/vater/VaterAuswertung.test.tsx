import { describe, expect, it } from "vitest";
import {
  VERLAUF_OHNE_FILTER, fehlerartText, linienPfad, pflichtText, sollZeile, stoffFaecher, stoffZeile, tagesziel, tagesZusammenfassung, tagesplanText, verlaufFenster,
  verlaufFiltern, verlaufLinien, verlaufTage,
} from "./VaterAuswertung";
import type { ClassTestReadiness, DailyEvaluation, UpcomingClassTest } from "../lib/types";

const row = (day: string, subjectId: number | null, extra: Partial<DailyEvaluation> = {}): DailyEvaluation => ({
  day, subjectId, subjectName: subjectId ? "Französisch" : "", newWords: 0, consolidatedWords: 0, fellBackWords: 0,
  correctAnswers: 1, wrongAnswers: 0, practicedSeconds: 0, errorKinds: {}, dutiesMet: 0, dutiesMissed: 0, live: false,
  tasksPlanned: null, tasksStruck: null, penaltyDormant: false, summary: null, summaryStale: false, ...extra,
});

describe("verlaufTage (B-733, AK 7)", () => {
  // Rot, wenn ein Tag ohne Zeile aus dem Verlauf fällt (dann sähe der Vater keine Lücke) oder Zeilen eines Tages verloren gehen.
  it("führt jeden Tag des Zeitraums, Tage ohne Zeile als Lücke mit leerer Liste", () => {
    const tage = verlaufTage([row("2026-11-30", 1), row("2026-11-27", 1), row("2026-11-27", null)], "2026-11-27", "2026-11-30");
    expect(tage.map((t) => [t.day, t.rows.length])).toEqual([
      ["2026-11-30", 1], ["2026-11-29", 0], ["2026-11-28", 0], ["2026-11-27", 2],
    ]);
  });
});

describe("verlaufFenster (B-733, Review: Mitternacht)", () => {
  // Rot mit `toISOString()` als „heute": um 00:30 deutscher Zeit ist der UTC-Tag noch gestern.
  it("endet am Lerntag in deutscher Zeit, auch kurz nach Mitternacht", () => {
    expect(verlaufFenster(new Date("2026-11-26T23:30:00Z"))).toEqual({ from: "2026-10-31", to: "2026-11-27" });
    expect(verlaufFenster(new Date("2026-11-26T12:00:00Z"))).toEqual({ from: "2026-10-30", to: "2026-11-26" });
  });
});

describe("verlaufTage – keine Zeile geht verloren", () => {
  // Rot, wenn eine Zeile hinter dem Fensterende still wegfällt.
  it("wächst bis zur jüngsten Zeile des Servers", () => {
    const tage = verlaufTage([row("2026-11-28", 1)], "2026-11-26", "2026-11-27");
    expect(tage.map((t) => [t.day, t.rows.length])).toEqual([["2026-11-28", 1], ["2026-11-27", 0], ["2026-11-26", 0]]);
  });
});

describe("fehlerartText (B-733)", () => {
  // Rot, wenn eine Art unübersetzt bleibt, ein unbekannter Schlüssel verschwindet oder die Reihenfolge nicht nach Häufigkeit geht.
  it("nennt die Arten deutsch, häufigste zuerst, Unbekanntes roh", () => {
    expect(fehlerartText({ Typo: 1, Accent: 3, Neu: 2 })).toBe("Akzent 3×, Neu 2×, Tippfehler 1×");
    expect(fehlerartText({ WrongWord: 1, Synonym: 1 })).toBe("Synonym 1×, falsches Wort 1×");
    expect(fehlerartText({})).toBe("");
  });
});

describe("tagesplanText (B-1203 AK 3)", () => {
  // Rot, wenn ein Tag ohne Plan wie ein Plan ohne Aufgaben aussähe oder der Eingriff des Vaters in der Auswertung fehlte.
  it("nennt Planer-Aufgaben und gestrichene getrennt, ohne Plan einen Strich", () => {
    expect(tagesplanText(row("2026-11-30", 1))).toBe("–");
    expect(tagesplanText(row("2026-11-30", 1, { tasksPlanned: 1, tasksStruck: 0 }))).toBe("1 Aufgabe");
    expect(tagesplanText(row("2026-11-30", 1, { tasksPlanned: 3, tasksStruck: 1 }))).toBe("3 Aufgaben, 1 gestrichen");
  });
});

describe("pflichtText (B-1247 AK 5)", () => {
  // Rot, wenn „Malus ruht“ fehlt (Z. 1 und 3), ohne Markierung erschiene (Z. 2), nur an abgeschlossenen Tagen stünde (Z. 3)
  // oder an einer erfüllten Pflicht (Z. 4). Z. 5 ist Absichtserklärung: der Strich ohne Pflicht galt schon vor B-1247.
  it("sagt an einer verpassten Pflicht ohne Malus „Malus ruht“, sonst nicht", () => {
    expect(pflichtText(row("2026-11-27", 2, { dutiesMissed: 1, penaltyDormant: true }))).toBe("❌ verpasst 1 · Malus ruht");
    expect(pflichtText(row("2026-11-27", 1, { dutiesMissed: 2 }))).toBe("❌ verpasst 2");
    expect(pflichtText(row("2026-11-30", 2, { dutiesMissed: 1, live: true, penaltyDormant: true }))).toBe("offen 1 · Malus ruht");
    expect(pflichtText(row("2026-11-27", 2, { dutiesMet: 1, penaltyDormant: true }))).toBe("✅ 1");
    expect(pflichtText(row("2026-11-29", 2))).toBe("–");
  });
});

describe("tagesZusammenfassung (B-739 AK 4, B-1432 AK 3)", () => {
  // Rot, wenn die Zusammenfassung nicht gelesen wird (Z. 1), nur an der ersten Fachzeile gesucht wird (Z. 2), ein laufender Tag
  // eine zeigt (Z. 3) oder das Flag „veraltet“ verloren geht (Z. 5). Z. 4 ist Absichtserklärung: ohne Text keine Zeile.
  it("nimmt den Text des abgeschlossenen Tages einmal, egal an welcher Fachzeile, samt Veraltet-Flag", () => {
    expect(tagesZusammenfassung([row("2026-11-27", 1, { summary: "Ein guter Tag." })])).toEqual({ text: "Ein guter Tag.", veraltet: false });
    expect(tagesZusammenfassung([row("2026-11-27", 1), row("2026-11-27", 2, { summary: "Zwei Fächer." })])?.text).toBe("Zwei Fächer.");
    expect(tagesZusammenfassung([row("2026-11-30", 1, { live: true, summary: "zu früh" })])).toBeNull();
    expect(tagesZusammenfassung([row("2026-11-27", 1)])).toBeNull();
    expect(tagesZusammenfassung([row("2026-11-27", 1, { summary: "Alt.", summaryStale: true })])).toEqual({ text: "Alt.", veraltet: true });
  });
});

describe("verlaufLinien", () => {
  // Rot, wenn ein Fach fremde Antworten zählt, das 7-Tage-Fenster Tag 8 noch mitnimmt oder ein leeres Fenster als 0 % statt Lücke läuft.
  it("rechnet je Fach gleitend über 7 und 28 Tage und lässt leere Fenster als null", () => {
    const rows = [
      row("2026-11-01", 1, { correctAnswers: 1, wrongAnswers: 3 }),
      row("2026-11-09", 1, { correctAnswers: 3, wrongAnswers: 1 }),
      row("2026-11-09", 2, { correctAnswers: 0, wrongAnswers: 9 }),
    ];
    const p = verlaufLinien(rows, 1, "2026-11-01", "2026-11-09");
    const at = (d: string) => p.find((x) => x.day === d)!;
    expect(at("2026-11-01")).toMatchObject({ p7: 25, p28: 25 });
    // 11-01 liegt am 11-08 gerade noch im 7-Tage-Fenster (02..08 nicht), am 11-07 noch drin
    expect(at("2026-11-07").p7).toBe(25);
    expect(at("2026-11-08").p7).toBeNull();
    // am 11-09: 7 Tage = nur 11-09 (75 %), 28 Tage = beide Tage (4 von 8 = 50 %); Fach 2 zählt nicht mit
    expect(at("2026-11-09")).toMatchObject({ p7: 75, p28: 50 });
  });
});

describe("linienPfad", () => {
  // Rot, wenn eine Lücke überbrückt statt unterbrochen wird.
  it("beginnt nach einer Lücke ein neues Segment", () => {
    expect(linienPfad([10, 20, null, 30], (i) => i, (v) => v)).toBe("M0.0 10.0 L1.0 20.0 M3.0 30.0");
  });
});

describe("verlaufFiltern", () => {
  const tage = verlaufTage([
    row("2026-11-30", 1, { dutiesMissed: 1 }),
    row("2026-11-30", 2, { dutiesMet: 1 }),
    row("2026-11-28", 1, { dutiesMet: 1 }),
  ], "2026-11-24", "2026-11-30"); // 30, 29(Lücke), 28, 27(L), 26(L), 25(L), 24(L)
  const tagesliste = (f: Partial<typeof VERLAUF_OHNE_FILTER>) => verlaufFiltern(tage, { ...VERLAUF_OHNE_FILTER, ...f }).map((t) => t.day);

  // Rot, wenn „7 Tage" nicht an den neuesten Tagen zählt oder ein Filter die Lückenzeilen stehen lässt.
  it("zeigt ohne Filter alle Tage, kürzt auf die neuesten und blendet Lücken auf Wunsch aus", () => {
    expect(tagesliste({})).toHaveLength(7);
    expect(tagesliste({ tage: 7 })).toHaveLength(7);
    expect(tagesliste({ luecken: false })).toEqual(["2026-11-30", "2026-11-28"]);
  });

  // Rot, wenn der Fachfilter fremde Fächer durchlässt oder die Lücken unter einem Filter bleiben.
  it("filtert nach Fach und Pflicht und lässt unter einem Filter keine Lücke stehen", () => {
    expect(tagesliste({ fach: "2" })).toEqual(["2026-11-30"]);
    expect(tagesliste({ pflicht: "verpasst" })).toEqual(["2026-11-30"]);
    const erfuellt = verlaufFiltern(tage, { ...VERLAUF_OHNE_FILTER, pflicht: "erfuellt" });
    expect(erfuellt.map((t) => [t.day, t.rows.map((r) => r.subjectId)])).toEqual([["2026-11-30", [2]], ["2026-11-28", [1]]]);
  });
});

describe("sollZeile", () => {
  const test: UpcomingClassTest = { id: 1, title: "Vokabeltest Unit 1", subjectId: 1, subjectName: "Englisch", scheduledDate: "2026-12-13", daysUntil: 7 };
  const stand = (over: Partial<ClassTestReadiness>): ClassTestReadiness =>
    ({ classTestId: 1, exerciseCount: 1, vocabularyExerciseCount: 1, totalItems: 100, secureItems: 30, weakBelowPercent: 50,
      hasCheckableCards: true, ...over });

  // Rot, wenn der Anteil nicht vom Soll (alle Wörter) gerechnet wird oder ein Test ohne Vokabeln als 0 % läuft.
  it("nennt sichere von allen Wörtern des Tests, nicht von den geübten", () => {
    expect(sollZeile(test, stand({}))).toContain("30 von 100 Wörtern sicher (30 %)");
    expect(sollZeile(test, stand({ totalItems: null, secureItems: null }))).toContain("keine Messung");
    expect(sollZeile(test, null)).toContain("nicht lesbar");
  });
});

describe("stoffZeile", () => {
  // Rot, wenn „x von y“ vertauscht ist, die Quote des Stoffs statt der Zähler steht oder ein Fach ohne Stoff eine Zahl bekommt.
  it("nennt sichere von allen Wörtern des bestätigten Stoffs und sonst „kein Soll bekannt“", () => {
    expect(stoffZeile("Englisch", { subjectId: 1, subjectName: "Englisch", totalWords: 100, secureWords: 31, weakBelowPercent: 50 }))
      .toBe("Englisch: 31 von 100 Wörtern sicher (Stoff bis heute)");
    expect(stoffZeile("Latein", undefined)).toBe("Latein: kein Soll bekannt");
  });
});

describe("tagesziel", () => {
  const basis = { subjectId: 1, subjectName: "Englisch", totalWords: 100, secureWords: 60, weakBelowPercent: 50 };
  // Rot, wenn ohne Klassenarbeit ein Ziel erfunden wird, ein erfülltes Soll als „0 Wörter je Lerntag“ steht oder die Lerntage fehlen.
  it("nennt das Ziel nur mit Klassenarbeit und sagt „Soll erfüllt“ bei nichts mehr offen", () => {
    expect(tagesziel(basis)).toBe("");
    expect(tagesziel({ ...basis, nextClassTestOn: "2026-12-20", learningDaysLeft: 4, dailyTarget: 10 }))
      .toBe("Ziel 10 Wörter je Lerntag (4 Lerntage bis 20.12.2026)");
    expect(tagesziel({ ...basis, nextClassTestOn: "2026-12-20", learningDaysLeft: 4, dailyTarget: 0 })).toBe("Soll erfüllt");
    expect(tagesziel({ ...basis, nextClassTestOn: "2026-12-20", learningDaysLeft: 1, dailyTarget: 1 }))
      .toBe("Ziel 1 Wort je Lerntag (1 Lerntag bis 20.12.2026)");
    expect(stoffZeile("Englisch", { ...basis, nextClassTestOn: "2026-12-20", learningDaysLeft: 4, dailyTarget: 10 })).toContain("Ziel 10");
  });
});

describe("stoffFaecher", () => {
  const stoff = { subjectId: 5, subjectName: "Englisch", totalWords: 4, secureWords: 0, weakBelowPercent: 50 };
  // Rot, wenn ein Fach mit Stoff bei leerem Profil fehlt oder ein Profil-Fach mit Stoff doppelt erscheint.
  it("nimmt Fächer mit Stoff auch ohne Profil auf und führt keines doppelt", () => {
    expect(stoffFaecher([], [stoff])).toEqual([{ id: 5, name: "Englisch" }]);
    expect(stoffFaecher([{ id: 5, name: "Englisch" }, { id: 6, name: "Latein" }], [stoff]).map((f) => f.id)).toEqual([5, 6]);
    expect(stoffFaecher([{ id: null, name: "ohne" }], null)).toEqual([]);
  });
});
