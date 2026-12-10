import { describe, expect, it } from "vitest";
import type { ChildGlance } from "../lib/types";
import { hausaufgabenText, hausaufgabenWarnung, klassenarbeitText, kursText, terminText, zieleText } from "./blick";

const duty = (d: Partial<ChildGlance["duty"]>): ChildGlance["duty"] => ({
  track: "OnTrack", dutyDaysLastWeek: 6, missedDaysLastWeek: 0, goalsMetLastWeek: 20, goalsTotalLastWeek: 24, goalsTotalToday: 4, goalsMetToday: 1, dutyDoneToday: false,
  answersToday: 0, dailyGoalsTotalToday: 3, dailyGoalsMetToday: 1, weeklyGoalsTotalToday: 1, weeklyGoalsMetToday: 0, ...d,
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
