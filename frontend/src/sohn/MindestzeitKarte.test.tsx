import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { StudyTimeResponse } from "../lib/types";
import { MindestzeitKarte } from "./MindestzeitKarte";

vi.mock("./SohnApp", () => ({ useSohn: () => ({ childId: 7 }) }));

/** B-5212 AK 3: die Restzeit der Mindestübungszeit auf der Startseite des Kindes. */
const zeit = (over: Partial<StudyTimeResponse>): StudyTimeResponse =>
  ({ day: "2026-12-16", requiredMinutes: 30, penaltyCoins: 5, doneSeconds: 0, remainingSeconds: 1800, met: false, ...over });

describe("Karte „Mindestzeit heute“ (B-5212)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn die Karte Sekunden statt Minuten zeigt oder die Restzeit nicht vom Server übernimmt (z. B. requiredMinutes − done).
  it("nennt die Restzeit in Minuten aus den Sekunden des Servers", async () => {
    vi.spyOn(api, "myStudyTime").mockResolvedValue(zeit({ doneSeconds: 600, remainingSeconds: 1200 }));
    render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    expect(await screen.findByText("Noch 20 min üben")).toBeTruthy();
  });

  // Rot, wenn die Restzeit abgerundet wird (Math.floor): 90 s Rest heißen „Noch 2 min“, nicht 1 – sonst endet die Pflicht früher als angezeigt.
  it("rundet die Restzeit auf ganze Minuten auf", async () => {
    vi.spyOn(api, "myStudyTime").mockResolvedValue(zeit({ doneSeconds: 1710, remainingSeconds: 90 }));
    render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    expect(await screen.findByText("Noch 2 min üben")).toBeTruthy();
  });

  // Rot, wenn die Untergrenze von einer Minute fehlt: 10 s Rest dürfen nicht „Noch 0 min“ heißen, solange `met` nicht gilt.
  it("nennt unter einer Minute Rest „Noch 1 min“, nie 0", async () => {
    vi.spyOn(api, "myStudyTime").mockResolvedValue(zeit({ doneSeconds: 1790, remainingSeconds: 10 }));
    render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    expect(await screen.findByText("Noch 1 min üben")).toBeTruthy();
  });

  // Rot, wenn `met` nicht ausgewertet wird und die erfüllte Zeit weiter „Noch … min“ zeigt.
  it("meldet die erfüllte Mindestzeit", async () => {
    vi.spyOn(api, "myStudyTime").mockResolvedValue(zeit({ doneSeconds: 1900, remainingSeconds: 0, met: true }));
    render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    expect(await screen.findByText("Mindestzeit geschafft ✓")).toBeTruthy();
    expect(screen.queryByText(/Noch/)).toBeNull();
  });

  // Rot, wenn die Karte auch bei ausgeschalteter Mindestzeit (0) erscheint.
  it("zeigt bei ausgeschalteter Mindestzeit nichts", async () => {
    const lesen = vi.spyOn(api, "myStudyTime").mockResolvedValue(zeit({ requiredMinutes: 0, remainingSeconds: 0, met: true }));
    const { container } = render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    await vi.waitFor(() => expect(lesen).toHaveBeenCalled());
    // Die Antwort ist angekommen, wenn der Abruf gelaufen ist und die Mikrotasks durch sind; erst dann zählt „nichts da“.
    await act(async () => { await new Promise((r) => setTimeout(r, 30)); });
    expect(container.querySelector(".mindestzeit-karte")).toBeNull();
  });

  // Rot, wenn ein Abruffehler (Vater-Vorschau → 403) die Karte oder einen Fehlerkasten zeigt.
  it("bleibt bei einem Abruffehler still", async () => {
    const lesen = vi.spyOn(api, "myStudyTime").mockRejectedValue(new Error("403"));
    const { container } = render(<AuthProvider><MindestzeitKarte /></AuthProvider>);
    await vi.waitFor(() => expect(lesen).toHaveBeenCalled());
    // Die Antwort ist angekommen, wenn der Abruf gelaufen ist und die Mikrotasks durch sind; erst dann zählt „nichts da“.
    await act(async () => { await new Promise((r) => setTimeout(r, 30)); });
    expect(container.querySelector(".mindestzeit-karte")).toBeNull();
    expect(screen.queryByRole("alert")).toBeNull();
  });
});
