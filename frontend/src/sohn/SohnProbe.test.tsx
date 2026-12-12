import { act, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { ApiError } from "../lib/api";
import { DEFAULT_SKIN } from "../lib/skins";
import { ProbeErgebnis, SohnProbe } from "./SohnProbe";
import type { ProbeResult } from "../lib/types";

const startProbe = vi.hoisted(() => vi.fn());
vi.mock("./SohnApp", async () => {
  const { DEFAULT_SKIN: skin } = await import("../lib/skins");
  return { useSohn: () => ({ childId: 7, skin }) };
});
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return { ...original, api: { ...original.api, startProbe } };
});

const ergebnis = (over: Partial<ProbeResult>): ProbeResult => ({
  runId: 1, classTestId: 2, day: "2026-12-12", total: 4, correct: 3, percent: 75, forecastGrade: 3, countsForDay: true,
  outcomes: [
    { cardId: 1, exerciseTitle: "Unit 1", prompt: "Apfel", expected: "apple", givenAnswer: "aple", wasCorrect: false, gapIndex: null },
    { cardId: 2, exerciseTitle: "Unit 1", prompt: "Birne", expected: "pear", givenAnswer: "pear", wasCorrect: true, gapIndex: null },
  ],
  ...over,
});

/*
 * B-1751 – das Ergebnis der Probeklausur. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Probeklausur-Ergebnis", () => {
  it("nennt die Note ausdrücklich als Prognose, dazu Treffer und Prozent", () => {
    // AK 3. Rot, wenn die Note ohne „Prognose“ steht (sie sähe aus wie eine echte) oder Prozent/Treffer fehlen.
    render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("Prognose: Note 3")).toBeTruthy();
    expect(screen.getByText("3 von 4 richtig (75 %)")).toBeTruthy();
  });

  it("zeigt jede Frage mit der Lösung", () => {
    // AK 3. Rot, wenn falsche Antworten ohne die erwartete Lösung erscheinen.
    const { container } = render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("apple");
    expect(container.textContent).toContain("aple");
  });

  it("sagt, ob die Runde die Prognose des Tages ist oder freies Üben", () => {
    // B-249: nur die erste Runde des Tages zählt. Rot, wenn beide Fälle denselben Satz zeigen.
    const { rerender, container } = render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("Das ist deine Prognose für heute");
    rerender(<ProbeErgebnis result={ergebnis({ countsForDay: false })} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("diese hier war zum Üben");
    expect(container.textContent).not.toContain("Das ist deine Prognose für heute");
  });

  it("zeigt ohne gewertete Frage keine Note, auch keine Sechs", () => {
    // B-1750 Review 2: alle Übungen seit dem Start geändert → percent/forecastGrade null. Rot, wenn der Titel dann
    // „Prognose: Note …“ zeigt oder ein Prozentwert erscheint.
    const { container } = render(<ProbeErgebnis onZurueck={() => {}} skin={DEFAULT_SKIN}
      result={ergebnis({ total: 0, correct: 0, percent: null, forecastGrade: null, countsForDay: false, outcomes: [] })} />);
    expect(screen.getByText("Diese Probe ließ sich nicht werten – die Aufgaben wurden inzwischen geändert. Schreib einfach eine neue.")).toBeTruthy();
    expect(container.textContent).not.toContain("Prognose: Note");
    expect(container.textContent).not.toContain("%");
  });

  it("sagt bei einer Arbeit ohne prüfbaren Stoff einen Satz über die Klassenarbeit", async () => {
    // B-1751 AK 4 und Review 1: `no_checkable_content` spricht sonst von „dieser Übung“. Rot, wenn der geteilte Text steht.
    startProbe.mockRejectedValue(new ApiError(400, "no checkable", undefined, "no_checkable_content"));
    render(<MemoryRouter initialEntries={["/sohn/probe/11"]}>
      <Routes><Route path="/sohn/probe/:classTestId" element={<SohnProbe />} /></Routes>
    </MemoryRouter>);
    await act(async () => {});
    expect(startProbe).toHaveBeenCalledWith(7, 11);
    expect(screen.getByRole("alert").textContent).toBe("In dieser Klassenarbeit gibt es nichts, was sich als Probe abfragen lässt.");
  });
});
