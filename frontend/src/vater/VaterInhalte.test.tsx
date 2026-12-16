import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ExerciseSummary, Paged } from "../lib/types";
import { VaterInhalte } from "./VaterInhalte";

/** B-1800: scheitert eine der beiden Zahlen der Werkstatt, steht ein Kasten statt eines „…“ ohne Grund. */
describe("VaterInhalte – gescheiterte Zahlen (B-1800)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn der Kasten fehlt (die Zahl bliebe für immer „…“).
  it("nennt den Ausfall der Fächerliste", async () => {
    vi.spyOn(api, "subjects").mockRejectedValue(new Error("Server weg"));
    vi.spyOn(api, "searchExercises").mockResolvedValue({ total: 3, items: [] } as unknown as Paged<ExerciseSummary>);
    render(<MemoryRouter><AuthProvider><VaterInhalte /></AuthProvider></MemoryRouter>);
    expect((await screen.findByRole("alert")).textContent).toContain("Die Zahlen der Werkstatt");
  });
});
