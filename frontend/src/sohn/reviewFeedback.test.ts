import { describe, expect, it } from "vitest";
import { reviewFeedback } from "./SohnPractice";

/**
 * Die Regel, welches Feedback eine Review-Antwort auslöst – als reine Funktion geprüft (Muster
 * `SelfAssessAnswer.test.tsx`), damit sie ohne Bildschirm und `fetch` testbar bleibt.
 *
 * Der Fehler, den dieser Test verhindert (gefunden im Review zu B-96): eine ShowBoth-Karte
 * ("Kennenlernen") wird vom Server nie gewertet – `wasCorrect` steht dort schlicht auf `false`, weil
 * kein `wasKnown` mitgeschickt wird. Ohne die `displayOnly`-Sonderregel läse das Kind nach jeder
 * betrachteten Karte ein „Leider nicht." – ein Urteil, das die Stufe per Story-Vorgabe (B-96,
 * Akzeptanzkriterium 2) gerade NICHT fällen darf.
 */
describe("reviewFeedback", () => {
  const outcome = (overrides: Partial<Parameters<typeof reviewFeedback>[0]> = {}) => ({
    wasCorrect: false, expected: null, awarded: 0, box: 1, combo: 0, comboBonus: 0, speedBonus: 0, done: false,
    ...overrides,
  });

  it("zeigt kein Urteil auf einer Anzeigenurstufe (ShowBoth) - selbst wenn wasCorrect zufällig true wäre", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false }), true)).toEqual({ kind: "none" });
    expect(reviewFeedback(outcome({ wasCorrect: true, awarded: 5 }), true)).toEqual({ kind: "none" });
  });

  it("zeigt kein Urteil ohne Outcome (Netzwerkfehler, idempotent weiterlaufend)", () => {
    expect(reviewFeedback(null, false)).toEqual({ kind: "none" });
    expect(reviewFeedback(undefined, false)).toEqual({ kind: "none" });
  });

  it("meldet einen Treffer auf einer normalen (gewerteten) Stufe", () => {
    const result = reviewFeedback(outcome({ wasCorrect: true, awarded: 10, box: 2, combo: 3, comboBonus: 5 }), false);
    expect(result).toEqual({ kind: "correct", awarded: 10, combo: 3, comboBonus: 5, speedBonus: 0, box: 2 });
  });

  it("meldet einen Fehlschlag mit Lösung auf einer normalen Stufe", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false, expected: "hallo" }), false))
      .toEqual({ kind: "wrong", expected: "hallo", misspelled: false, accentSlip: false, partlyRight: false, fieldResults: null });
  });

  // B-422 AK 4. Rot, wenn `reviewFeedback` das Kennzeichen des Servers nicht durchreicht.
  it("reicht das Kennzeichen falsch geschrieben durch", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false, expected: "clinic", misspelled: true }), false))
      .toEqual({ kind: "wrong", expected: "clinic", misspelled: true, accentSlip: false, partlyRight: false, fieldResults: null });
  });

  // B-624 AK 1. Rot, wenn `reviewFeedback` das Kennzeichen des Servers nicht durchreicht – das Blatt zeigte dann
  // „Fast.“ in Rot statt „Fast! Achte auf den Akzent“.
  it("reicht das Kennzeichen Akzentfehler durch", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false, expected: "école", misspelled: true, accentSlip: true }), false))
      .toEqual({ kind: "wrong", expected: "école", misspelled: true, accentSlip: true, partlyRight: false, fieldResults: null });
  });

  // B-625 AK 3/7. Rot, wenn `reviewFeedback` Teilwertung oder Feldergebnisse des Servers nicht durchreicht – das Blatt
  // zeigte dann rot statt halb und keine Haken je Feld.
  it("reicht Teilwertung und Ergebnis je Feld durch", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false, expected: "quel / quelle", partlyRight: true,
      fieldResults: [true, false] }), false))
      .toEqual({ kind: "wrong", expected: "quel / quelle", misspelled: false, accentSlip: false, partlyRight: true,
        fieldResults: [true, false] });
  });

  it("meldet einen Fehlschlag ohne Lösung (Mengen-Modus: keine Zuordnung möglich)", () => {
    expect(reviewFeedback(outcome({ wasCorrect: false, expected: null }), false))
      .toEqual({ kind: "wrong", expected: null, misspelled: false, accentSlip: false, partlyRight: false, fieldResults: null });
  });
});
