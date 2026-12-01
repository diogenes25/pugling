import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import type { PositionStatus, QueueEntry, QueueResponse } from "../lib/types";

vi.mock("./SohnApp", () => ({ useSohn: () => ({ setPlanId: () => {} }) }));

const { Warteschlange } = await import("./Warteschlange");
const { bekannteEintraege, queueFrist } = await import("./tagessicht");

const TAG = "2026-11-18"; // ein Mittwoch

const eintrag = (over: Partial<QueueEntry>): QueueEntry => ({
  kind: "duty", title: "Wörter 1", subjectName: "Englisch", dueBy: TAG, duty: true, penaltyCoins: 0, count: 0,
  cadence: "Daily", positionId: null, planId: null, missionId: null, objectiveId: null, ...over,
} as QueueEntry);

const queue = (over: Partial<QueueResponse>): QueueResponse =>
  ({ childId: 7, day: TAG, today: [], thisWeek: [], overdue: [], ...over } as QueueResponse);

const position = (positionId: number): PositionStatus => ({
  positionId, exerciseId: 1, exerciseTitle: "Wörter 1", exerciseType: "Vocabulary", renderer: "flashcards", order: 1,
  cadence: "Daily", checkMode: "StudyPlanTest", useLeitner: true, testable: true, goalMet: false, goalProgress: 0,
  dueCount: 3, poolSize: 10, pointsGoalMet: 20, introducedCount: 4, imprintedCount: 4, penaltyCoins: 20, owesDuty: true,
  seriesUnitId: 1, seriesUnitLabel: "Unit 1", planId: 3,
} as PositionStatus);

const zeige = (q: QueueResponse, positions: PositionStatus[] = []) =>
  render(<MemoryRouter><Warteschlange queue={q} positions={positions} /></MemoryRouter>);

const gruppe = (titel: string) => screen.getByRole("heading", { name: titel }).parentElement!;

/*
 * B-220 AK 10 – der Block „Was steht an?“ auf der Startseite. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Warteschlange auf der Startseite", () => {
  it("zeigt die drei Gruppen mit ihren Einträgen", () => {
    // Rot, wenn der Block fehlt oder eine Gruppe nicht rendert.
    zeige(queue({
      today: [eintrag({ title: "Tagespflicht", penaltyCoins: 20 })],
      thisWeek: [eintrag({ title: "Wochenpflicht", dueBy: "2026-11-22", cadence: "Weekly" })],
      overdue: [eintrag({ kind: "cards", title: "Alte Karten", count: 4, cadence: "None", duty: false })],
    }));
    expect(screen.getByRole("heading", { name: "Was steht an?" })).toBeTruthy();
    expect(within(gruppe("Heute")).getByText("Tagespflicht")).toBeTruthy();
    expect(within(gruppe("Diese Woche")).getByText("Wochenpflicht")).toBeTruthy();
    expect(within(gruppe("Überfällig")).getByText("Alte Karten")).toBeTruthy();
  });

  it("überspringt eine unbekannte Art still und zeigt den Rest", () => {
    // Rot, wenn der Block bei einer neuen `kind` bricht oder sie mit leerem Symbol anzeigt.
    zeige(queue({ today: [eintrag({ kind: "classTest", title: "Klassenarbeit Mathe" }), eintrag({ title: "Bekannt" })] }));
    expect(screen.queryByText("Klassenarbeit Mathe")).toBeNull();
    expect(screen.getByText("Bekannt")).toBeTruthy();
  });

  it("nennt den Preis einer Pflicht und kennzeichnet Kür als freiwillig", () => {
    // Entscheidung 6. Rot, wenn die Kür ohne Kennzeichen wie eine Pflicht aussieht oder der Preis fehlt.
    zeige(queue({
      today: [
        eintrag({ title: "Pflicht", penaltyCoins: 20 }),
        eintrag({ kind: "cards", title: "Kür", duty: false, count: 2, cadence: "None" }),
      ],
    }));
    const zeilen = within(gruppe("Heute")).getAllByRole("listitem");
    expect(zeilen[0].textContent).toContain("sonst −20 Münzen");
    expect(zeilen[1].textContent).toContain("freiwillig");
    expect(zeilen[1].textContent).toContain("2 Karten fällig");
  });

  it("führt Pflicht und Karten in den Weg ihrer Position", () => {
    // Rot, wenn der Eintrag kein Link ist oder an der falschen Position hängt.
    zeige(queue({ today: [eintrag({ title: "Mit Weg", positionId: 5, planId: 3 })] }), [position(5)]);
    expect(screen.getByRole("link", { name: /Mit Weg/ }).getAttribute("href")).toBe("/sohn/practice/5");
  });

  it("sagt, wenn nichts offen ist", () => {
    // Rot, wenn der leere Block stumm bleibt oder Gruppen ohne Einträge zeigt.
    zeige(queue({ today: [eintrag({ kind: "unbekannt" })] }));
    expect(screen.getByText("Nichts offen – alles erledigt.")).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Heute" })).toBeNull();
  });
});

describe("Frist eines Eintrags", () => {
  it("liest heute, Sonntag, Datum, bis erledigt und ohne Frist aus dueBy", () => {
    // Rot je Zeile, wenn eine Regel kippt: Wochenpflicht als Datum, null-Pflicht als „ohne Frist“, Mission als „bis erledigt“.
    expect(queueFrist(eintrag({}), TAG, "heute")).toEqual({ art: "heute" });
    expect(queueFrist(eintrag({ dueBy: "2026-11-22", cadence: "Weekly" }), TAG, "woche")).toEqual({ art: "sonntag" });
    expect(queueFrist(eintrag({ kind: "mission", dueBy: "2026-11-20" }), TAG, "woche")).toEqual({ art: "datum", datum: "2026-11-20" });
    expect(queueFrist(eintrag({ dueBy: null, cadence: "UntilDone" }), TAG, "heute")).toEqual({ art: "erledigt" });
    expect(queueFrist(eintrag({ kind: "mission", dueBy: null }), TAG, "heute")).toEqual({ art: "ohne" });
  });

  it("nennt unter überfällig den Tag eines Ziels und bei Karten keinen", () => {
    // Rot, wenn überfällige Karten „heute“ sagen oder das Ziel seinen Fälligkeitstag verliert.
    expect(queueFrist(eintrag({ kind: "objective", dueBy: "2026-11-17" }), TAG, "ueberfaellig"))
      .toEqual({ art: "warFaellig", datum: "2026-11-17" });
    expect(queueFrist(eintrag({ kind: "cards", dueBy: TAG }), TAG, "ueberfaellig")).toBeNull();
  });

  it("behält die Reihenfolge des Servers", () => {
    // Rot, wenn der Client neu sortiert – die Reihenfolge nach Preis gehört dem Server (Entscheidung 5).
    const liste = [eintrag({ title: "B", penaltyCoins: 5 }), eintrag({ title: "A", penaltyCoins: 20 })];
    expect(bekannteEintraege(liste).map((e) => e.title)).toEqual(["B", "A"]);
  });
});
