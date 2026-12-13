import { describe, expect, it } from "vitest";
import type { ChildGlance } from "../lib/types";
import {
  AUSSICHT, TAGESAUSGANG, chanceText, drohtText, hausaufgabenText, hausaufgabenWarnung, klassenarbeitText, kursText, letzterTagText,
  lernstandText, terminText, zieleText,
} from "./blick";

const duty = (d: Partial<ChildGlance["duty"]>): ChildGlance["duty"] => ({
  track: "OnTrack", dutyDaysLastWeek: 6, missedDaysLastWeek: 0, goalsMetLastWeek: 20, goalsTotalLastWeek: 24, goalsTotalToday: 4, goalsMetToday: 1, dutyDoneToday: false,
  answersToday: 0, dailyGoalsTotalToday: 3, dailyGoalsMetToday: 1, weeklyGoalsTotalToday: 1, weeklyGoalsMetToday: 0,
  penaltyCoinsToday: 0, penaltyCoinsThisWeek: null, ...d,
});

describe("Ziele heute und Woche: eine Regel für Startseite und Kind-Hub (B-1636, B-1640)", () => {
  // Rot, wenn ein leerer Teil als „heute 0/0" erscheint, die Woche fehlt oder ein Tag ohne Ziel eine Zahl nennt.
  it("nennt nur die Teile mit Zielen", () => {
    expect(zieleText({ total: 15, dailyTotal: 11, dailyMet: 0, weeklyTotal: 4, weeklyMet: 0 })).toBe("Ziele heute 0/11 · Woche 0/4");
    expect(zieleText({ total: 1, dailyTotal: 0, dailyMet: 0, weeklyTotal: 1, weeklyMet: 1 })).toBe("Ziele Woche 1/1");
    expect(zieleText({ total: 2, dailyTotal: 2, dailyMet: 2, weeklyTotal: 0, weeklyMet: 0 })).toBe("Ziele heute 2/2");
    expect(zieleText({ total: 0, dailyTotal: 0, dailyMet: 0, weeklyTotal: 0, weeklyMet: 0 })).toBe("Ziele –");
  });
});

describe("Vater-Startseite: die drei Zeilen je Kind", () => {
  // Rot, wenn ein Plan von heute „0 von 0" sagt, der Zielanteil bei verpassten Tagen fehlt (bzw. bei vollem Kurs Lärm
  // macht) oder zwischen Zahl und Prozentzeichen umbrechen darf.
  it("nennt den Kurs mit den Pflichttagen der Woche", () => {
    expect(kursText(duty({}))).toBe("Auf Kurs · 6 von 6 Tagen geschafft");
    expect(kursText(duty({ track: "Slipping", missedDaysLastWeek: 1 }))).toBe("1 von 6 Tagen verpasst · 83\u00a0% der Ziele");
    expect(kursText(duty({ track: "Behind", missedDaysLastWeek: 3 }))).toBe("3 von 6 Tagen verpasst · 83\u00a0% der Ziele");
    expect(kursText(duty({ dutyDaysLastWeek: 0 }))).toBe("Auf Kurs");
    expect(kursText(duty({ track: "Slipping", dutyDaysLastWeek: 1, missedDaysLastWeek: 1, goalsTotalLastWeek: 0 }))).toBe("1 von 1 Tag verpasst");
    expect(kursText(duty({ track: "NoDuty", dutyDaysLastWeek: 0 }))).toBe("Keine Pflicht");
  });

  // Rot, wenn Versäumtes nicht vorne steht, eine Null mitgenannt wird oder „nichts offen" fehlt.
  it("fasst die Hausaufgaben zusammen, Versäumtes zuerst", () => {
    expect(hausaufgabenText({ open: 2, doneToday: 1, missed: 1, awaitingReview: 0 })).toBe("1 versäumt · 2 offen · 1 heute erledigt");
    expect(hausaufgabenText({ open: 0, doneToday: 0, missed: 0, awaitingReview: 2 })).toBe("2 zum Abnehmen");
    expect(hausaufgabenText({ open: 0, doneToday: 0, missed: 0, awaitingReview: 0 })).toBe("nichts offen");
    expect(hausaufgabenWarnung({ open: 3, doneToday: 0, missed: 0, awaitingReview: 0 })).toBe(false);
    expect(hausaufgabenWarnung({ open: 0, doneToday: 0, missed: 1, awaitingReview: 0 })).toBe(true);
  });

  // Rot, wenn der Wochentag aus UTC-Mitternacht kommt (westlich von UTC ein Tag zu früh) oder heute/morgen fehlen.
  it("nennt den Termin relativ und mit Wochentag", () => {
    expect(terminText("2026-12-04", 1)).toBe("morgen, Fr 04.12.2026");
    expect(terminText("2026-12-03", 0)).toBe("heute, Do 03.12.2026");
    expect(terminText("2026-12-16", 13)).toBe("in 13 Tagen, Mi 16.12.2026");
  });

  // Rot, wenn der Wortstand ohne Vokabeln „0 von 0" sagt oder eine fehlende Arbeit Text erzeugt.
  it("zeigt den Wortstand nur, wenn es einen gibt", () => {
    const test = { id: 1, title: "Englisch", subjectName: "Englisch", scheduledDate: "2026-12-04", daysUntil: 1, totalItems: 30, secureItems: 12 };
    expect(klassenarbeitText(test)).toBe("Englisch · morgen, Fr 04.12.2026 · 12 von 30 Wörtern sicher");
    expect(klassenarbeitText({ ...test, totalItems: null, secureItems: null })).toBe("Englisch · morgen, Fr 04.12.2026");
    expect(klassenarbeitText(null)).toBeNull();
  });
});

describe("Morgenblick: letzter Pflichttag, Notenstufe, Chance (B-748)", () => {
  // Entscheidung 1: Montag zeigt Samstag mit Datum, ohne „Gestern“; Pause neutral. Rot, wenn jeder Tag „Gestern“ heißt oder
  // eine Pause als verpasst liest.
  it("nennt den Tag mit Datum und nur den Vortag „Gestern“", () => {
    expect(letzterTagText({ date: "2026-11-28", outcome: "Pause" }, "2026-11-30")).toBe("Sa 28.11.: Pause, keine Pflicht");
    expect(letzterTagText({ date: "2026-11-27", outcome: "Done" }, "2026-11-28")).toBe("Gestern (Fr 27.11.): Tagesmission geschafft");
    expect(letzterTagText({ date: "2026-11-27", outcome: "Missed" }, "2026-11-28")).toBe("Gestern (Fr 27.11.): Tagesmission verpasst");
    expect(TAGESAUSGANG.Pause.ton).toBe("neutral");
  });

  // AK 5: ohne Stufe kein Platzhalter-Wert. Rot, wenn „0“ oder „undefined“ erscheint.
  it("sagt ohne Stufe ehrlich „noch keine Einschätzung“", () => {
    expect(lernstandText(null, null)).toBe("Notenstufe: noch keine Einschätzung");
    expect(lernstandText({ subjectId: 1, subjectName: "Latein", level: 3 }, null)).toBe("Notenstufe Latein: 3");
  });

  // Entscheidung 3 und AK 4: die Chance steht als Wort auf der Notenstufen-Zeile (die Stufe ist ihre Quelle), Ampel als Wort
  // und Form, nicht nur als Farbe; ohne Schätzung keine Zahl. Rot, wenn das Wort fehlt oder eine geschätzte
  // Arbeit die Note ein zweites Mal nennt.
  it("beschriftet die Chance mit Wort und Form auf der Notenstufe", () => {
    const test = { id: 1, title: "Latein", subjectName: "Latein", scheduledDate: "2026-12-01", daysUntil: 1, totalItems: null, secureItems: null };
    const latein = { subjectId: 1, subjectName: "Latein", level: 4 };
    expect(lernstandText(latein, { ...test, expectedGrade: 4, outlook: "Shaky", expectedGradeSource: "SubjectLevel" }))
      .toBe("Notenstufe Latein: 4 · nächste Arbeit wackelig");
    expect(lernstandText({ ...latein, level: 2 }, { ...test, expectedGrade: 2, outlook: "Good", expectedGradeSource: "SubjectLevel" }))
      .toBe("Notenstufe Latein: 2 · nächste Arbeit gut");
    expect(chanceText({ ...test, expectedGrade: 4, outlook: "Shaky", expectedGradeSource: "SubjectLevel" }, latein)).toBeNull();
    expect(new Set(Object.values(AUSSICHT).map((a) => a.symbol)).size).toBe(3);
  });

  // B-1851: „noch keine Einschätzung“ steht auf der Karte höchstens einmal. Rot, wenn die Arbeit ohne Stufe es ein zweites Mal
  // sagt (Bedingung `level != null` fällt), oder wenn eine Arbeit ohne Fach neben der Stufe eines anderen Fachs schweigt.
  it("nennt die fehlende Einschätzung an der Arbeit nur, wenn die Stufe-Zeile ein anderes Fach zeigt", () => {
    const test = { id: 1, title: "Mathe", subjectName: null, scheduledDate: "2026-12-01", daysUntil: 1, totalItems: null, secureItems: null,
      expectedGrade: null, outlook: null, expectedGradeSource: null };
    expect(chanceText(test, null)).toBeNull();
    expect(lernstandText(null, test)).toBe("Notenstufe: noch keine Einschätzung");
    expect(chanceText(test, { subjectId: 1, subjectName: "Englisch", level: 3 })).toBe("noch keine Einschätzung");
  });

  // Die Zeitzone des Rechners entscheidet hier nichts: lokal (MEZ) und in CI (UTC) liest `new Date(iso)` denselben Tag. Der
  // Fall hält darum nur die Absicht fest (westlich von UTC kippte der Wochentag); rot wird er erst unter einer solchen Zone.
  it("liest den Kalendertag ohne Zeitzonen-Verschiebung (Absichtserklärung)", () => {
    expect(letzterTagText({ date: "2026-11-28", outcome: "Done" }, "2026-11-29")).toBe("Gestern (Sa 28.11.): Tagesmission geschafft");
  });
});

describe("Was heute noch droht (B-592)", () => {
  // AK 2: Rot, wenn eine 0 als Drohung erscheint, die Woche vor Freitag (null) mitgezählt wird oder der Text nur die Woche kennt.
  it("nennt Tag und Woche nur, wenn sie etwas kosten", () => {
    expect(drohtText(duty({ penaltyCoinsToday: 5, penaltyCoinsThisWeek: null }))).toBe("offen · heute droht −5 Münzen");
    expect(drohtText(duty({ penaltyCoinsToday: 5, penaltyCoinsThisWeek: 4 }))).toBe("offen · heute droht −5 Münzen · bis Sonntag −4");
    expect(drohtText(duty({ penaltyCoinsToday: 0, penaltyCoinsThisWeek: 4 }))).toBe("offen · bis Sonntag droht −4 Münzen");
    expect(drohtText(duty({ penaltyCoinsToday: 0, penaltyCoinsThisWeek: 0 }))).toBeNull();
    expect(drohtText(duty({ penaltyCoinsToday: 0, penaltyCoinsThisWeek: null }))).toBeNull();
  });
});
