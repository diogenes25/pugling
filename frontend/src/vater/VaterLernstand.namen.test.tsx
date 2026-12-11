import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ChildResponse, WordMastery } from "../lib/types";
import { VaterLernstand, WeakWords } from "./VaterLernstand";

/*
 * B-1603 und B-1480: der Lernstand des Vaters zeigt die Antwort des Kindes so, wie das Kind sie sah (Formel gesetzt), und
 * jeder Aufklapp-Knopf nennt seinen Gegenstand – sonst hört ein Screenreader in der Elementliste fünfmal „Einzelheiten“.
 */
beforeEach(() => { vi.spyOn(api, "plans").mockResolvedValue([]); });
afterEach(() => vi.restoreAllMocks());

const word = (id: number): WordMastery => ({
  vocabularyId: id, word: `w${id}`, translation: `t${id}`, avgMasteryPercent: 10, minBox: 1, itemCount: 1,
  seenCount: 1, correctCount: 0,
} as WordMastery);

/** Die Quelltexte aller gesetzten Formeln, sortiert (Vorbild `ExercisePreviewModal.test.tsx`). */
async function gesetzt(erwartet: number): Promise<string[]> {
  await waitFor(() => expect(document.querySelectorAll(".katex annotation")).toHaveLength(erwartet));
  return [...document.querySelectorAll(".katex annotation")].map((a) => a.textContent ?? "").sort();
}

describe("Lernstand – Wortliste (B-1480, B-1603)", () => {
  function zeigeZweiWoerter() {
    vi.spyOn(api, "childWordMastery").mockResolvedValue({ items: [word(1), word(2)], total: 2 });
    vi.spyOn(api, "childItemProgress").mockResolvedValue({
      items: [{ itemId: 40, vocabularyId: 1, exerciseId: 12, box: 1, maxBox: 5, masteryPercent: 10, seenCount: 1,
        correctCount: 0, introducedAt: "2026-12-01T10:00:00Z", lastAnswerAt: null, lastCorrect: null }],
      total: 1,
    } as never);
    render(<AuthProvider><WeakWords childId={1} /></AuthProvider>);
  }

  // B-1480 AK 1. Rot, wenn der Knopf ohne Wort heißt: zwei Zeilen trügen denselben Namen.
  it("nennt das Wort im Namen von „Einzelheiten“ und „Schließen“", async () => {
    zeigeZweiWoerter();
    expect(await screen.findByRole("button", { name: "Einzelheiten: w1" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Einzelheiten: w2" }));
    expect(screen.getByRole("button", { name: "Schließen: w2" })).toBeTruthy();
  });

  // B-1480 Entscheidung 3. Rot, wenn der Name den Quelltext einer Formel vorliest statt „Formel“.
  it("nennt eine Formel im Knopfnamen als „Formel“", async () => {
    vi.spyOn(api, "childWordMastery").mockResolvedValue({ items: [{ ...word(3), word: "Löse $x_3$" }], total: 1 });
    render(<AuthProvider><WeakWords childId={1} /></AuthProvider>);
    expect(await screen.findByRole("button", { name: "Einzelheiten: Löse Formel" })).toBeTruthy();
  });

  // B-1480 AK 2. Rot, wenn „Verlauf“ die Übung des Vorkommens nicht nennt.
  it("nennt die Übung im Namen von „Verlauf“", async () => {
    zeigeZweiWoerter();
    fireEvent.click(await screen.findByRole("button", { name: "Einzelheiten: w1" }));
    expect(await screen.findByRole("button", { name: "Verlauf: Übung #12" })).toBeTruthy();
  });

  // B-1603 AK 1. Rot, wenn die Antwort wieder als Zeichenkette in den Satz geht (`$g_7$` stünde roh da). Die Antwort ohne `$`
  // steht als Text daneben – sie darf sich nicht ändern.
  it("setzt eine Formel-Antwort im Verlauf und lässt eine Wort-Antwort stehen", async () => {
    zeigeZweiWoerter();
    vi.spyOn(api, "childItemHistory").mockResolvedValue({
      items: [
        { at: "2026-12-02T10:00:00Z", source: "Practice", wasCorrect: false, givenAnswer: "$g_7$" },
        { at: "2026-12-01T10:00:00Z", source: "Test", wasCorrect: false, givenAnswer: "haus" },
      ],
      total: 2,
    } as never);
    fireEvent.click(await screen.findByRole("button", { name: "Einzelheiten: w1" }));
    fireEvent.click(await screen.findByRole("button", { name: "Verlauf: Übung #12" }));

    expect(await gesetzt(1)).toEqual(["g_7"]);
    expect(screen.getByText(/geantwortet „haus/)).toBeTruthy();
  });
});

// Review-Fund zu B-1480 (🟡): der Knopf sagt „Formel“, also muss die Zelle daneben sie auch setzen. Rot, wenn Wort oder
// Übersetzung der Wortliste roh bleibt.
describe("Lernstand – Wortzellen mit Formel", () => {
  it("setzt Wort und Übersetzung in der Wortliste", async () => {
    vi.spyOn(api, "childWordMastery").mockResolvedValue({ items: [{ ...word(4), word: "$w_4$", translation: "$t_4$" }], total: 1 });
    render(<AuthProvider><WeakWords childId={1} /></AuthProvider>);
    expect(await gesetzt(2)).toEqual(["t_4", "w_4"]);
  });
});

describe("Lernstand – Katalog (B-1480 AK 3)", () => {
  // Rot, wenn „Units“, „Übungen“ oder „Wörter“ den Gegenstand nicht nennt.
  it("nennt Fach, Unit und Übung im Namen der Aufklapp-Knöpfe", async () => {
    vi.spyOn(api, "child").mockResolvedValue({ id: 1, name: "Anna" } as ChildResponse);
    vi.spyOn(api, "childWordMastery").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childLearnSubjects").mockResolvedValue(
      [{ subjectId: 5, name: "Englisch", active: true, seriesUnitCount: 1, exerciseCount: 1, progress: {} }] as never);
    vi.spyOn(api, "childLearnSeriesUnits").mockResolvedValue(
      [{ seriesUnitId: 7, name: "Unit 1", active: true, exerciseCount: 1, progress: {} }] as never);
    vi.spyOn(api, "childLearnExercises").mockResolvedValue(
      [{ exerciseId: 9, title: "Vokabeln A", active: true, progress: {} }] as never);
    vi.spyOn(api, "childLearnItems").mockResolvedValue([{ itemId: 1, front: "$f_9$", back: "$b_9$", box: 1, maxBox: 5,
      masteryPercent: 0, seenCount: 0, correctCount: 0, introducedAt: null, lastAnswerAt: null }] as never);
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/kind/1/lernstand"]}>
      <Routes><Route path="/vater/kind/:childId/lernstand" element={<VaterLernstand />} /></Routes>
    </MemoryRouter></AuthProvider>);

    fireEvent.click(screen.getByRole("radio", { name: /Nach Katalog/ }));
    fireEvent.click(await screen.findByRole("button", { name: "Units: Englisch" }));
    expect(screen.getByRole("button", { name: "Schließen: Englisch" })).toBeTruthy();
    fireEvent.click(await screen.findByRole("button", { name: "Übungen: Unit 1" }));
    expect(await screen.findByRole("button", { name: "Wörter: Vokabeln A" })).toBeTruthy();
  });

  // Review-Fund zu B-1480 (🟡). Rot, wenn Vorder- oder Rückseite der Wortliste einer Übung roh bleibt.
  it("setzt Vorder- und Rückseite in den Wörtern einer Übung", async () => {
    vi.spyOn(api, "child").mockResolvedValue({ id: 1, name: "Anna" } as ChildResponse);
    vi.spyOn(api, "childWordMastery").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childLearnSubjects").mockResolvedValue(
      [{ subjectId: 5, name: "Mathe", active: true, seriesUnitCount: 1, exerciseCount: 1, progress: {} }] as never);
    vi.spyOn(api, "childLearnSeriesUnits").mockResolvedValue(
      [{ seriesUnitId: 7, name: "Kapitel 1", active: true, exerciseCount: 1, progress: {} }] as never);
    vi.spyOn(api, "childLearnExercises").mockResolvedValue([{ exerciseId: 9, title: "Brüche", active: true, progress: {} }] as never);
    vi.spyOn(api, "childLearnItems").mockResolvedValue([{ itemId: 1, front: "$f_9$", back: "$b_9$", box: 1, maxBox: 5,
      masteryPercent: 0, seenCount: 0, correctCount: 0, introducedAt: null, lastAnswerAt: null }] as never);
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/kind/1/lernstand"]}>
      <Routes><Route path="/vater/kind/:childId/lernstand" element={<VaterLernstand />} /></Routes>
    </MemoryRouter></AuthProvider>);
    fireEvent.click(screen.getByRole("radio", { name: /Nach Katalog/ }));
    fireEvent.click(await screen.findByRole("button", { name: "Units: Mathe" }));
    fireEvent.click(await screen.findByRole("button", { name: "Übungen: Kapitel 1" }));
    fireEvent.click(await screen.findByRole("button", { name: "Wörter: Brüche" }));
    expect(await gesetzt(2)).toEqual(["b_9", "f_9"]);
  });
});
