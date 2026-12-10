import { describe, expect, it } from "vitest";
import { hausaufgabeName } from "./hausaufgabe";

/*
 * B-761 – der Name einer Hausaufgabe in Knopfnamen. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("hausaufgabeName", () => {
  it("nimmt das Fach, wenn es eins gibt", () => {
    // Rot, wenn der Text das Fach verdrängt.
    expect(hausaufgabeName({ subjectName: "Englisch", text: "Mathematik:\nS. 86" })).toBe("Englisch");
  });

  it("nimmt ohne Fach die erste Textzeile, ohne den Doppelpunkt des Imports", () => {
    // Rot, wenn fachlose Importe eines Tages gleich heißen (so stehen sie in der echten DB, Nachtlauf c 2026-12-10).
    expect(hausaufgabeName({ subjectName: null, text: "Mathematik:\nS.86 Nr.12 – fällig 10.12." })).toBe("Mathematik");
    expect(hausaufgabeName({ subjectName: null, text: "\n  Deutsch: \nLesen" })).toBe("Deutsch");
  });

  it("kürzt eine lange erste Zeile und gibt bei leerem Text null", () => {
    // Rot, wenn ein ganzer Absatz im Knopfnamen landet oder ein leerer Text einen leeren Namen liefert.
    expect(hausaufgabeName({ subjectName: null, text: "x".repeat(60) })).toBe(`${"x".repeat(40)}…`);
    expect(hausaufgabeName({ subjectName: null, text: " \n " })).toBeNull();
  });
});
