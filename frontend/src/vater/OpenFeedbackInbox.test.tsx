import { afterEach, describe, expect, it, vi } from "vitest";
import { StrictMode } from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { OpenFeedbackInbox } from "./ExerciseFeedbackPanel";
import { AuthProvider } from "../lib/auth";
import { api } from "../lib/api";
import type { OpenFeedbackExercise } from "../lib/types";

/*
 * B-1546. Der Posteingang zeigt je Übung Titel, Zahl und Gründe und führt in die Übungsliste der Unit; ohne offene Meldung
 * zeigt er nichts, bei einem Lesefehler den Ausfall mit „Erneut laden“. Bausteintest: die Frage ist, was bei welcher Antwort
 * dasteht. Rot, wenn die Zeile den Titel nicht als Link zur Unit führt, die Gründe nicht nennt, eine leere Antwort einen
 * leeren Kasten zeichnet, ein Fehler verschluckt wird oder die Zeilen nicht in Serverreihenfolge stehen.
 */
const row = (over: Partial<OpenFeedbackExercise> = {}): OpenFeedbackExercise => ({
  exerciseId: 7, title: "Unit 3 · Wörter", seriesId: 2, seriesUnitId: 5, openCount: 3, newestAt: "2026-12-04T10:00:00Z",
  reasons: [{ reason: "WrongTranslation", reach: "Everyone", count: 2 }, { reason: "TooHard", reach: "Everyone", count: 1 }],
  ...over,
});

const show = () => render(
  <StrictMode><AuthProvider><MemoryRouter><OpenFeedbackInbox /></MemoryRouter></AuthProvider></StrictMode>);

afterEach(() => vi.restoreAllMocks());

describe("OpenFeedbackInbox", () => {
  it("nennt Titel, Zahl und Gründe und führt zur Unit", async () => {
    vi.spyOn(api, "openFeedbackExercises").mockResolvedValue([row()]);
    show();
    const link = await screen.findByRole("link", { name: "Unit 3 · Wörter, 3 offen" });
    expect(link.getAttribute("href")).toBe("/vater/exercises?seriesId=2&seriesUnitId=5");
    expect(screen.getByText(/3 offen, zuletzt/)).toBeTruthy();
    expect(screen.getByText(/×2/)).toBeTruthy();
    expect(screen.getByRole("heading", { name: /1 Übung\)/ })).toBeTruthy();
  });

  it("zählt mehrere Übungen und behält die Reihenfolge des Servers", async () => {
    vi.spyOn(api, "openFeedbackExercises").mockResolvedValue([
      row({ exerciseId: 1, title: "Neuere", openCount: 1 }), row({ exerciseId: 2, title: "Ältere", openCount: 4 })]);
    show();
    const links = await screen.findAllByRole("link");
    expect(links.map((l) => l.textContent)).toEqual(["Neuere", "Ältere"]);
    expect(screen.getByRole("heading", { name: /2 Übungen\)/ })).toBeTruthy();
  });

  it("zeigt ohne offene Meldung nichts", async () => {
    vi.spyOn(api, "openFeedbackExercises").mockResolvedValue([]);
    const { container } = show();
    await vi.waitFor(() => expect(screen.queryByText(/Lade/)).toBeNull());
    expect(api.openFeedbackExercises).toHaveBeenCalled();
    expect(container.querySelector("section")).toBeNull();
  });

  it("zeigt bei einem Lesefehler den Ausfall und lädt auf Knopfdruck neu", async () => {
    const read = vi.spyOn(api, "openFeedbackExercises").mockRejectedValue(new Error("kaputt"));
    show();
    const retry = await screen.findByRole("button", { name: /erneut laden/i });
    expect(screen.queryByRole("link")).toBeNull();
    read.mockResolvedValue([row()]);
    fireEvent.click(retry);
    await screen.findByRole("link", { name: /Unit 3/ });
  });
});
