import { render, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { PositionReport } from "../lib/types";
import { NacharbeitReport, PositionReportPanel } from "./PlanPositions";

/*
 * B-1670: der Bericht einer Position zeigt eine Mathe-Karte so, wie das Kind sie sieht – jede Formel gesetzt. Jede Zelle trägt
 * ihre eigene Formel, damit eine einzelne vergessene Stelle an ihrem Quelltext auffällt.
 */
afterEach(() => vi.restoreAllMocks());

async function gesetzt(erwartet: number): Promise<string[]> {
  await waitFor(() => expect(document.querySelectorAll(".katex annotation")).toHaveLength(erwartet));
  return [...document.querySelectorAll(".katex annotation")].map((a) => a.textContent ?? "").sort();
}

const zeile = {
  itemIndex: 0, introduced: true, box: 1, masteryPercent: 10, reviewCount: 1, testsSeen: 0, testsCorrect: 0, accentSlips: 0,
};

describe("Positionsbericht mit Formeln (B-1670)", () => {
  // AK 1 und 2. Rot, wenn „Inhalt“, „Lösung“ oder die Schreibweise-Zeile ihre Formel als Zeichenkette ausgibt.
  it("setzt Inhalt, Lösung und Schreibweise", async () => {
    vi.spyOn(api, "positionReport").mockResolvedValue({
      totalItems: 2, introducedItems: 2, masteredItems: 0, maxBox: 5, build: null, remediation: null, completedOn: null,
      items: [
        { ...zeile, prompt: "$p_1$", answer: "$a_1$" },
        { ...zeile, itemIndex: 1, prompt: "$p_2$", answer: "$a_2$", turnedWhenWritten: true },
      ],
    } as never);
    render(<AuthProvider><PositionReportPanel planId={1} positionId={2} stufenName={(s) => `Stufe ${s}`} /></AuthProvider>);

    // Zeile 2 trägt ihre Formeln doppelt: in den Zellen und in „geschrieben: a_2 → p_2“.
    expect(await gesetzt(6)).toEqual(["a_1", "a_2", "a_2", "p_1", "p_2", "p_2"]);
  });

  // AK 3. Rot, wenn Vorgabe oder Lösung der Nacharbeit roh bleibt.
  it("setzt Vorgabe und Lösung im Nacharbeit-Bericht", async () => {
    const report = {
      totalItems: 1, introducedItems: 1, masteredItems: 0, maxBox: 5, completedOn: null,
      items: [{ ...zeile, prompt: "x", answer: "$l_3$", remediation: { cue: "$v_3$", doneAt: null, solvedByStage: [] } }],
    } as unknown as PositionReport;
    render(<NacharbeitReport report={report} stufenName={(s) => `Stufe ${s}`} />);

    expect(await gesetzt(2)).toEqual(["l_3", "v_3"]);
  });
});
