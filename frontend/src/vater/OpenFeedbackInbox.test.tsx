import { afterEach, describe, expect, it, vi } from "vitest";
import { act, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { OpenFeedbackInbox } from "./ExerciseFeedbackPanel";
import { AuthProvider } from "../lib/auth";
import { api } from "../lib/api";
import type { OpenFeedbackExercise } from "../lib/types";

/*
 * B-1546. Der Posteingang zeigt je Übung Titel, Zahl und Gründe und führt in die Übungsliste der Unit; ohne offene Meldung
 * zeigt er nichts. Bausteintest: die Frage ist, was bei welcher Antwort dasteht. Rot, wenn die Zeile den Titel nicht als Link
 * zur Unit führt, die Gründe nicht nennt oder eine leere Antwort einen leeren Kasten zeichnet.
 */
const row = (over: Partial<OpenFeedbackExercise> = {}): OpenFeedbackExercise => ({
  exerciseId: 7, title: "Unit 3 · Wörter", seriesId: 2, seriesUnitId: 5, openCount: 3, newestAt: "2026-12-04T10:00:00Z",
  reasons: [{ reason: "WrongTranslation", reach: "Everyone", count: 2 }, { reason: "TooHard", reach: "Everyone", count: 1 }],
  ...over,
});

afterEach(() => vi.restoreAllMocks());

describe("OpenFeedbackInbox", () => {
  it("nennt Titel, Zahl und Gründe und führt zur Unit", async () => {
    vi.spyOn(api, "openFeedbackExercises").mockResolvedValue([row()]);
    render(<AuthProvider><MemoryRouter><OpenFeedbackInbox /></MemoryRouter></AuthProvider>);
    const link = await screen.findByRole("link", { name: "Unit 3 · Wörter" });
    expect(link.getAttribute("href")).toBe("/vater/exercises?seriesId=2&seriesUnitId=5");
    expect(screen.getByText(/3 offen/)).toBeTruthy();
    expect(screen.getByText(/×2/)).toBeTruthy();
  });

  it("zeigt ohne offene Meldung nichts", async () => {
    vi.spyOn(api, "openFeedbackExercises").mockResolvedValue([]);
    const { container } = render(<AuthProvider><MemoryRouter><OpenFeedbackInbox /></MemoryRouter></AuthProvider>);
    await vi.waitFor(() => expect(api.openFeedbackExercises).toHaveBeenCalled());
    await act(async () => { await new Promise((r) => setTimeout(r, 20)); }); // die Antwort ist gerendert
    expect(container.querySelector("section")).toBeNull();
  });
});
