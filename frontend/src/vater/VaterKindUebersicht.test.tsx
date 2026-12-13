import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ChildGlance, ChildResponse, ChildrenGlance, LearnLevel } from "../lib/types";
import { VaterKindUebersicht } from "./VaterKindUebersicht";

/*
 * B-1640: der Kind-Hub nennt die Ziele des Tages getrennt nach heute und Woche – dieselben Zahlen wie die Startseite und der
 * Sohn. Vorher stand die Summe (Wochenziele eingerechnet) als „Tagesziel heute". Gefälscht werden die Abrufe der Seite.
 */
const blick = (duty: Partial<ChildGlance["duty"]>) => ({
  date: "2026-12-10",
  children: [{
    childId: 2, name: "Friedrich", ungradedClassTests: 0, nextClassTest: null,
    homework: { open: 0, doneToday: 0, missed: 0, awaitingReview: 0 },
    duty: { track: "OnTrack", dutyDaysLastWeek: 6, missedDaysLastWeek: 0, goalsMetLastWeek: 6, goalsTotalLastWeek: 6,
      dutyDoneToday: false, answersToday: 0, ...duty },
  }],
}) as unknown as ChildrenGlance;

beforeEach(() => {
  localStorage.setItem("pugling.session", JSON.stringify({
    token: "t", role: "Supervisor", id: 1, name: "Papa", expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
  }));
  vi.spyOn(api, "child").mockResolvedValue({ id: 2, name: "Friedrich", coins: 10, gems: 0 } as unknown as ChildResponse);
  vi.spyOn(api, "listFeedback").mockResolvedValue([]);
  vi.spyOn(api, "childLearnSubjects").mockResolvedValue([]);
  vi.spyOn(api, "childLearnLevel").mockResolvedValue({ childId: 2, xp: 140, level: 2, xpIntoLevel: 40, xpForNextLevel: 200,
    correctAnswers: 65, goalsMet: 5, testsPassed: 1, carriedXp: 0 } as LearnLevel);
});
afterEach(() => { vi.restoreAllMocks(); localStorage.removeItem("pugling.session"); });

const zeige = async () => {
  render(<AuthProvider><MemoryRouter initialEntries={["/vater/kind/2"]}>
    <Routes><Route path="/vater/kind/:childId" element={<VaterKindUebersicht />} /></Routes>
  </MemoryRouter></AuthProvider>);
  await act(async () => {});
  return within(screen.getByRole("article", { name: "Pflicht" }));
};

// Ein Ziel-Balken, vor dem Screenreader verborgen: Testing Library gibt ihm darum keinen Namen, das Label bleibt am Element.
const schmuckBalken = (label: string) =>
  screen.getByRole("article", { name: "Pflicht" }).querySelector(`[role="img"][aria-hidden="true"][aria-label="${label}"]`);

describe("Kind-Hub: Ziele heute und diese Woche (B-1640)", () => {
  // Friedrichs Fall: 1 von 3 heute, 0 von 4 diese Woche, zusammen 7. Rot, wenn der Hub die Summe als Tagesziel zeigt, die
  // Teile vertauscht oder die Wochenziele in den Balken von heute rechnet.
  it("zeigt heute und Woche mit den Zahlen des Servers", async () => {
    vi.spyOn(api, "childrenGlance").mockResolvedValue(blick({ goalsTotalToday: 7, goalsMetToday: 1,
      dailyGoalsTotalToday: 3, dailyGoalsMetToday: 1, weeklyGoalsTotalToday: 4, weeklyGoalsMetToday: 0 }));
    const pflicht = await zeige();
    expect(pflicht.getByText("Ziele heute 1/3 · Woche 0/4")).toBeTruthy();
    // Die Balken sind Schmuck neben der Zeile (sonst läse der Screenreader „1/3" und gleich danach „1 / 2"); ihre Teile
    // stehen weiter im Label, damit ein falscher Balken auffällt.
    expect(schmuckBalken("Ziele heute: 1 / 2")).not.toBeNull();
    expect(schmuckBalken("Ziele diese Woche: 4")).not.toBeNull();
    expect(pflicht.queryByRole("img", { name: /^Ziele/ })).toBeNull();
    expect(pflicht.queryByText(/Tagesziel/)).toBeNull();
  });

  // Ein Kind nur mit Wochenziel hat heute nichts: kein Balken für heute. Rot, wenn das Wochenziel als heute gezählt wird.
  it("zeigt ohne Tagesziel nur die Woche", async () => {
    vi.spyOn(api, "childrenGlance").mockResolvedValue(blick({ goalsTotalToday: 1, goalsMetToday: 1,
      dailyGoalsTotalToday: 0, dailyGoalsMetToday: 0, weeklyGoalsTotalToday: 1, weeklyGoalsMetToday: 1 }));
    const pflicht = await zeige();
    expect(pflicht.getByText("Ziele Woche 1/1")).toBeTruthy();
    expect(screen.getByRole("article", { name: "Pflicht" }).querySelector('[aria-label^="Ziele heute"]')).toBeNull();
    expect(schmuckBalken("Ziele diese Woche: 1")).not.toBeNull();
  });
});

describe("Kind-Hub: Lern-Level (B-1156, AK 5)", () => {
  // Rot, wenn der Hub das Level, die XP, den Rest bis zum nächsten Level oder die Herkunft der XP nicht zeigt – oder den
  // Balken vorlesen lässt, obwohl die Zeile darüber die Zahlen schon sagt.
  it("zeigt Level und XP des Kindes nur lesend", async () => {
    vi.spyOn(api, "childrenGlance").mockResolvedValue(blick({}));
    await zeige();
    const karte = within(screen.getByRole("article", { name: "Lern-Level" }));
    expect(karte.getByText("Level 2")).toBeTruthy();
    expect(karte.getByText(/140 XP/)).toBeTruthy();
    expect(karte.getByText("40 von 200 XP bis Level 3")).toBeTruthy();
    expect(karte.getByText(/65 richtigen Antworten, 5 erfüllten Pflichten und 1 bestandenen Tests/)).toBeTruthy();
    expect(screen.getByRole("article", { name: "Lern-Level" }).querySelector('[aria-label="XP im Level: 40 / 160"]')
      ?.getAttribute("aria-hidden")).toBe("true");
    expect(karte.queryByRole("button")).toBeNull();
    expect(api.childLearnLevel).toHaveBeenCalledWith(2);
  });

  // B-1884. Rot, wenn die Karte während „Erneut laden“ nach einem Ausfall den Kasten verliert (Fokus fiele weg) oder „Lade…“
  // und die alte Zahl neben den Ausfall stellt.
  it("lässt den Ausfall stehen, während „Erneut laden“ läuft", async () => {
    vi.spyOn(api, "childrenGlance").mockResolvedValue(blick({}));
    vi.spyOn(api, "childLearnLevel").mockReset()
      .mockRejectedValueOnce(new Error("Netz weg")).mockReturnValue(new Promise(() => {}));
    await zeige();
    const karte = within(screen.getByRole("article", { name: "Lern-Level" }));
    expect(karte.getByRole("alert").textContent).toContain("Das Lern-Level konnten nicht geladen werden: Netz weg");
    fireEvent.click(karte.getByRole("button", { name: "Erneut laden" }));
    await act(async () => {});
    expect(karte.getByRole("alert").textContent).toContain("Netz weg");
    expect(karte.getByRole("button", { name: "Lädt…" })).toBeTruthy();
    expect(karte.queryByText("Lade…")).toBeNull();
    expect(karte.queryByText(/Level \d/)).toBeNull();
  });

  // B-1880. Rot, wenn die Karte die vor dem Stichtag mitgenommenen XP nicht nennt: die Summe stimmte dann mit den drei Zählern nicht.
  it("nennt die vor dem Stichtag mitgenommenen XP", async () => {
    vi.spyOn(api, "childrenGlance").mockResolvedValue(blick({}));
    vi.spyOn(api, "childLearnLevel").mockResolvedValue({ childId: 2, xp: 140, level: 2, xpIntoLevel: 40, xpForNextLevel: 200,
      correctAnswers: 10, goalsMet: 1, testsPassed: 0, carriedXp: 120 } as LearnLevel);
    await zeige();
    const karte = within(screen.getByRole("article", { name: "Lern-Level" }));
    expect(karte.getByText(/120 XP aus der Zeit vor dem Stichtag, dazu 10 richtigen Antworten, 1 erfüllten Pflichten/)).toBeTruthy();
  });
});
