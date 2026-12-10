import { act, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { FeedbackEntry } from "../lib/types";
import { VaterRueckmeldungen } from "./VaterRueckmeldungen";

/*
 * B-1611: jeder Knopf einer Meldung nennt Kind und Stichwort – sonst hört ein Screenreader in der Elementliste fünfmal
 * „Antwort senden“. B-1603: Karte und Antwort des Kindes stehen so da, wie das Kind sie sah – eine Formel gesetzt.
 */
afterEach(() => vi.restoreAllMocks());

const basis: FeedbackEntry = {
  id: 11, childId: 2, childName: "Theo", studyPlanId: 5, planPositionId: 8, exerciseId: 9, exerciseTitle: "Unit 1",
  itemIndex: 0, cue: "voyage", solution: "Reise", childAnswer: "Reiße", reason: "WrongTranslation", reach: "Everyone",
  count: 1, text: "stimmt nicht", status: "Open", createdAt: "2026-11-18T20:00:00Z", lastReportedAt: "2026-11-18T20:00:00Z",
  doneAt: null, testItemResultId: null, testAnswerCorrect: null, outcome: null,
  replyText: null, repliedAt: null, repliedByName: null, replySeenAt: null,
  repliedByMe: false,
};

async function zeige(rows: FeedbackEntry[]) {
  vi.spyOn(api, "children").mockResolvedValue([]);
  vi.spyOn(api, "listFeedback").mockResolvedValue(rows);
  render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
  await act(async () => {});
}

describe("Rückmeldungen – Knopfnamen (B-1611)", () => {
  // AK 1. Rot, wenn „Antwort senden“ ohne Kind und Stichwort heißt: zwei Zeilen trügen denselben Namen.
  it("nennt Kind und Stichwort im Namen von „Antwort senden“", async () => {
    await zeige([
      { ...basis, status: "Done" },
      { ...basis, id: 12, childName: "Fritz", cue: "maison", status: "Done", outcome: "Rejected" },
    ]);
    expect(screen.getByRole("button", { name: "Antwort senden: Theo zu „voyage“" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Antwort senden: Fritz zu „maison“" })).toBeTruthy();
  });

  // AK 2. Rot, wenn einer der vier Status-Knöpfe ohne Gegenstand heißt. Ohne Karte gilt der Übungstitel (wie am Antwortfeld).
  it("nennt Kind und Stichwort an Erledigt, Berechtigt, Abgewiesen und Wieder öffnen", async () => {
    await zeige([
      { ...basis },
      { ...basis, id: 12, testItemResultId: 77, testAnswerCorrect: false },
      { ...basis, id: 13, cue: null, itemIndex: null, status: "Done" },
    ]);
    expect(screen.getByRole("button", { name: "Erledigt: Theo zu „voyage“" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Berechtigt: Theo zu „voyage“" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Abgewiesen: Theo zu „voyage“" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Wieder öffnen: Theo zu „Unit 1“" })).toBeTruthy();
  });

  // AK 3 (B-1611) mit B-1603: das Antwortfeld heißt weiter „Antwort an … zu …“, eine Formel darin als „Formel“.
  it("nennt eine Formel im Namen als „Formel“", async () => {
    await zeige([{ ...basis, cue: "Löse $x_1$", status: "Done" }]);
    expect(screen.getByRole("button", { name: "Antwort senden: Theo zu „Löse Formel“" })).toBeTruthy();
    expect(screen.getByLabelText("Antwort an Theo zu „Löse Formel“")).toBeTruthy();
  });
});

describe("Rückmeldungen – Formeln (B-1603)", () => {
  async function gesetzt(erwartet: number): Promise<string[]> {
    await waitFor(() => expect(document.querySelectorAll(".katex annotation")).toHaveLength(erwartet));
    return [...document.querySelectorAll(".katex annotation")].map((a) => a.textContent ?? "").sort();
  }

  // AK 2 und 3. Rot, wenn Stichwort, Lösung oder Antwort des Kindes roh bleibt.
  it("setzt Stichwort, Lösung und Antwort des Kindes", async () => {
    await zeige([{ ...basis, cue: "$c_1$", solution: "$s_1$", childAnswer: "$k_1$" }]);
    expect(await gesetzt(3)).toEqual(["c_1", "k_1", "s_1"]);
  });
});
