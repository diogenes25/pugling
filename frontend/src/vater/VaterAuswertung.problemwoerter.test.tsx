import { render, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ProblemWord } from "../lib/types";
import { Problemwoerter } from "./VaterAuswertung";

/*
 * B-1673: die Problemwörter der Auswertung zeigen eine Formel-Karte so, wie das Kind sie sieht – Wort, Übersetzung und die
 * letzte falsche Antwort gesetzt. Jede Zelle trägt ihre eigene Formel, damit eine einzelne vergessene Stelle an ihrem
 * Quelltext auffällt. Gefälscht ist der eine Abruf des Bausteins, kein Bildschirm.
 */
afterEach(() => vi.restoreAllMocks());

describe("Problemwörter mit Formeln (B-1673)", () => {
  // AK 1–3. Rot, wenn `front`, `back` oder `lastWrongAnswer` als Zeichenkette ausgegeben wird (dann fehlt ihr Quelltext).
  it("setzt Wort, Übersetzung und letzte falsche Antwort", async () => {
    const wort: ProblemWord = {
      vocabularyId: 4, subjectId: 2, subjectName: "Mathe", front: "$f_1$", back: "$b_1$", wrongAnswers: 2, correctAnswers: 1,
      errorKinds: {}, lastWrongAnswer: "$x_1$", lastWrongAt: "2026-12-10T15:00:00Z", box: 1, masteryPercent: 20,
    } satisfies ProblemWord;
    vi.spyOn(api, "childProblemWords").mockResolvedValue({ items: [wort], total: 1 });
    render(<AuthProvider><Problemwoerter childId={7} /></AuthProvider>);

    await waitFor(() => expect(document.querySelectorAll(".katex annotation")).toHaveLength(3));
    const formeln = [...document.querySelectorAll(".katex annotation")].map((a) => a.textContent ?? "").sort();
    expect(formeln).toEqual(["b_1", "f_1", "x_1"]);
  });
});
