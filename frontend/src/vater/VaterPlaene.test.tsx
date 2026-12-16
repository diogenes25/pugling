import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ChildResponse, PlanResponse, SubjectResponse } from "../lib/types";
import { VaterPlaene } from "./VaterPlaene";

/** B-1800: scheitert die Kinder- oder Fächerliste, steht ein Kasten mit „Erneut laden“ statt „#3“ ohne Grund. */
describe("VaterPlaene – gescheiterte Namenslisten (B-1800)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn der Kasten fehlt oder sein „Erneut laden“ die gescheiterte Liste nicht neu abruft.
  it("nennt den Ausfall der Kinderliste und lädt sie erneut", async () => {
    const kinder = vi.spyOn(api, "children").mockRejectedValueOnce(new Error("Server weg")).mockResolvedValue([] as ChildResponse[]);
    vi.spyOn(api, "plans").mockResolvedValue([] as PlanResponse[]);
    vi.spyOn(api, "subjects").mockResolvedValue([] as SubjectResponse[]);
    render(<MemoryRouter><AuthProvider><VaterPlaene /></AuthProvider></MemoryRouter>);

    expect((await screen.findByRole("alert")).textContent).toContain("Die Kinder und Fächer");
    fireEvent.click(screen.getByRole("button", { name: "Erneut laden" }));
    await vi.waitFor(() => expect(kinder).toHaveBeenCalledTimes(2));
  });

  // Rot, wenn „Erneut laden“ auch die gesunde Liste neu abruft (das Gating `if (x.error)` fehlt).
  it("lädt beim Wiederholen nur die gescheiterte Liste neu", async () => {
    const kinder = vi.spyOn(api, "children").mockResolvedValue([] as ChildResponse[]);
    vi.spyOn(api, "plans").mockResolvedValue([] as PlanResponse[]);
    const faecher = vi.spyOn(api, "subjects").mockRejectedValueOnce(new Error("Server weg")).mockResolvedValue([] as SubjectResponse[]);
    render(<MemoryRouter><AuthProvider><VaterPlaene /></AuthProvider></MemoryRouter>);

    await screen.findByRole("alert");
    fireEvent.click(screen.getByRole("button", { name: "Erneut laden" }));
    await vi.waitFor(() => expect(faecher).toHaveBeenCalledTimes(2));
    expect(kinder).toHaveBeenCalledTimes(1);
  });
});
