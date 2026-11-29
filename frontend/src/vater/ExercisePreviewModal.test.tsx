import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiError, api } from "../lib/api";
import { ExercisePreviewModal } from "./ExercisePreviewModal";

/*
 * B-444: der Testmodus öffnet mit dem Fokus auf „×", der Fehler wird erst danach geladen. Gefälscht wird der Abruf, nicht
 * das `fetch` (Vorbild `TextbookForm.test.tsx`).
 */
describe("Testmodus – ein Fehler beim Laden", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn der Fehler in einem Kasten ohne Live-Region steht: eine nachgeladene Meldung sagt dann kein Screenreader an.
  it("steht in einer Live-Region, die schon vor ihm da war", async () => {
    let fail: (e: unknown) => void = () => {};
    vi.spyOn(api, "previewExercise").mockReturnValue(new Promise((_, reject) => { fail = reject; }));
    render(<ExercisePreviewModal exerciseId={1} title="Unit 1" onClose={() => {}} />);
    const region = screen.getByRole("status");

    fail(new ApiError(409, "Exercise has no content.", "t-1", "exercise_empty"));

    expect(await screen.findByText(/keine Inhalte/)).toBeTruthy();
    expect(region.textContent).toContain("keine Inhalte");
  });

  // Rot, wenn der Satz wieder einen Ausweg nennt („Füge erst … hinzu") oder von Wörtern spricht, die ein Lückentext oder
  // eine Liste nicht hat (Meldungsregel 2026-11-07).
  it("sagt bei einer leeren Übung nur, was sperrt", async () => {
    vi.spyOn(api, "previewExercise").mockRejectedValue(new ApiError(409, "x", "t-2", "exercise_empty"));
    render(<ExercisePreviewModal exerciseId={1} title="Unit 1" onClose={() => {}} />);

    const text = (await screen.findByText(/keine Inhalte/)).textContent ?? "";

    expect(text).not.toMatch(/Füge|Wörter/);
  });

  // B-496: eine Übung ohne einzeln prüfbare Aufgaben nennt nur, was sperrt. Rot, wenn der Satz wieder „zuweisen" als
  // Ausweg anbietet – Zuweisen hat eigene Sperren (Meldungsregel 2026-11-07).
  it("nennt bei einer Übung ohne prüfbare Aufgaben keinen Ausweg", async () => {
    vi.spyOn(api, "previewExercise").mockRejectedValue(new ApiError(409, "x", "t-3", "no_checkable_content"));
    render(<ExercisePreviewModal exerciseId={1} title="Unit 1" onClose={() => {}} />);

    const text = (await screen.findByText(/prüfbaren Aufgaben/)).textContent ?? "";

    expect(text).not.toMatch(/zuweisen/);
  });
});

// B-507: die „nur ansehen"-Sicht (ein Aufsatz) nennt nur die Folge. Rot, wenn sie wieder „zuweisen" als Ausweg anbietet –
// derselbe Satz, den B-496 oben entfernt hat.
describe("Testmodus – nur ansehen", () => {
  afterEach(() => vi.restoreAllMocks());

  it("bietet Zuweisen nicht als Ausweg an", async () => {
    vi.spyOn(api, "previewExercise").mockResolvedValue(
      { gradable: false, stages: [], items: [{ itemIndex: 0, prompt: "Schreibe über deinen Tag.", hint: null }] } as never);
    render(<ExercisePreviewModal exerciseId={1} title="Aufsatz" onClose={() => {}} />);

    const text = (await screen.findByText(/nicht automatisch bewerten/)).textContent ?? "";

    expect(text).toMatch(/durchspielen lässt sie sich darum nicht/);
    expect(text).not.toMatch(/zuweisen/);
  });
});

// B-1000: eine Lösungsmenge spielt der Vater mit denselben getrennten Feldern wie das Kind (B-712), nicht in einem Textfeld
// mit Trenner-Regel. Rot, wenn der Testmodus den `setAnswer`-Zweig verliert (dann gibt es kein Feld „Lösung 2“) oder die
// Felder nicht als der eine Text gebunden schickt, den der Server wertet.
describe("Testmodus – Lösungsmenge", () => {
  afterEach(() => vi.restoreAllMocks());

  it("nimmt die Menge in getrennten Feldern und schickt sie als einen Text", async () => {
    vi.spyOn(api, "previewExercise").mockResolvedValue({
      gradable: true, typed: true, stage: 0, stages: [], type: "QuadraticEquation",
      items: [{ itemIndex: 0, prompt: "$x^2 - 6x + 8 = 0$", hint: null, setAnswer: true }],
    } as never);
    const pruefen = vi.spyOn(api, "checkPreviewExercise").mockResolvedValue({ correct: 1, total: 1, items: [] } as never);
    render(<ExercisePreviewModal exerciseId={1} title="Gleichungen" onClose={() => {}} />);

    fireEvent.change(await screen.findByLabelText("Lösung 1"), { target: { value: "4" } });
    fireEvent.change(screen.getByLabelText("Lösung 2"), { target: { value: "2" } });
    fireEvent.keyDown(screen.getByLabelText("Lösung 2"), { key: "Enter" });

    await vi.waitFor(() => expect(pruefen).toHaveBeenCalled());
    expect(pruefen.mock.calls[0][1]).toEqual([{ itemIndex: 0, givenAnswer: "2;4" }]);
  });

  // B-1000: den Trenner-Hinweis lässt der Server auf der Karte weg; ein anderer Hinweis einer Mengen-Karte bleibt sichtbar.
  // Rot, wenn der Testmodus auf `setAnswer`-Karten wieder jeden Hinweis ausblendet.
  it("zeigt einen echten Hinweis auch auf einer Mengen-Karte", async () => {
    vi.spyOn(api, "previewExercise").mockResolvedValue({
      gradable: true, typed: true, stage: 0, stages: [], type: "QuadraticEquation",
      items: [{ itemIndex: 0, prompt: "$x^2 - 6x + 8 = 0$", hint: "Erst ausklammern", setAnswer: true }],
    } as never);
    render(<ExercisePreviewModal exerciseId={1} title="Gleichungen" onClose={() => {}} />);

    expect(await screen.findByText(/Erst ausklammern/)).toBeTruthy();
  });
});
