import { fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import type { PositionStatus, QueueEntry, QueueResponse } from "../lib/types";

const setPlanId = vi.fn();
vi.mock("./SohnApp", () => ({ useSohn: () => ({ setPlanId }) }));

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

  it("führt Pflicht und Karten in den Weg ihrer Position und merkt deren Plan", () => {
    // B-1413. Rot, wenn nur eine der beiden Arten ein Link ist, eine Zeile an der falschen Position hängt oder der Tipp den
    // Plan der Position nicht merkt (Üben spielte dann den bisher gemerkten Plan).
    zeige(queue({
      today: [
        eintrag({ title: "Pflicht mit Weg", positionId: 5, planId: 3 }),
        eintrag({ kind: "cards", title: "Karten mit Weg", positionId: 6, planId: 4, duty: false, count: 2, cadence: "None" }),
      ],
    }), [position(5), { ...position(6), planId: 4 }]);
    expect(screen.getByRole("link", { name: /^Pflicht mit Weg/ }).getAttribute("href")).toBe("/sohn/practice/5");
    const karten = screen.getByRole("link", { name: /^Karten mit Weg/ });
    expect(karten.getAttribute("href")).toBe("/sohn/practice/6");
    setPlanId.mockClear();
    fireEvent.click(karten);
    expect(setPlanId).toHaveBeenCalledWith(4);
  });

  it("zeigt die Reihenfolge des Servers, ohne neu zu sortieren", () => {
    // B-1413. Rot, wenn der Block die Zeilen selbst ordnet – nach Preis, Titel oder Fach: die Zeilen kommen hier absichtlich
    // in keiner dieser Ordnungen an (Entscheidung 5, die Reihenfolge gehört dem Server).
    zeige(queue({
      today: [
        eintrag({ title: "Zebra", subjectName: "Mathe", penaltyCoins: 5 }),
        eintrag({ title: "Apfel", subjectName: "Englisch", penaltyCoins: 20 }),
        eintrag({ title: "Mango", subjectName: "Biologie", penaltyCoins: 10 }),
      ],
    }));
    const titel = within(gruppe("Heute")).getAllByRole("listitem").map((z) => z.querySelector("b")?.textContent);
    expect(titel).toEqual(["Zebra", "Apfel", "Mango"]);
  });

  it("trägt an der Pflicht ihre Karten und den Hinweis auf überfällige Karten (B-1414)", () => {
    // AK 4 von B-1414. Rot, wenn der Client die Kartenzahl an der Pflicht oder den Überfällig-Hinweis nicht zeigt.
    zeige(queue({ today: [eintrag({ title: "Pflicht", penaltyCoins: 10, count: 3, cardsOverdue: true })] }));
    const zeile = within(gruppe("Heute")).getByRole("listitem");
    expect(zeile.textContent).toContain("+ 3 Karten fällig");
    expect(zeile.textContent).toContain("davon welche schon überfällig");
    expect(zeile.textContent).not.toContain("freiwillig");
  });

  it("nennt eine Kartenzeile freiwillig, auch die einer erfüllten Pflicht (B-1414)", () => {
    // Rot, wenn die Kartenzeile einer erfüllten Pflicht (duty = true, ohne Preis) wieder unbeschriftet bleibt.
    zeige(queue({ today: [eintrag({ kind: "cards", title: "Nach dem Ziel", duty: true, count: 2, cadence: "None" })] }));
    expect(within(gruppe("Heute")).getByRole("listitem").textContent).toContain("freiwillig");
  });

  it("gibt dem Link einen Vorlesenamen mit Trennern (B-1412)", () => {
    // Rot, wenn der Name wieder aus den Kindern zusammenklebt („Wörter 1Englisch …“) oder der Preis fehlt.
    zeige(queue({ today: [eintrag({ title: "Wörter 1", positionId: 5, planId: 3, penaltyCoins: 20, count: 3 })] }), [position(5)]);
    expect(screen.getByRole("link", { name: "Wörter 1, Englisch · + 3 Karten fällig · heute, sonst −20 Münzen" })).toBeTruthy();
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

  it("filtert unbekannte Arten, ohne die Reihenfolge zu ändern", () => {
    // Absichtserklärung (B-1413): ein reiner Filter kann nicht umordnen; die Reihenfolge prüft der Fall „zeigt die
    // Reihenfolge des Servers“ oben am gerenderten Block. Rot hier nur, wenn der Filter eine bekannte Art verliert.
    const liste = [eintrag({ title: "B" }), eintrag({ kind: "neu", title: "X" }), eintrag({ kind: "cards", title: "A" })];
    expect(bekannteEintraege(liste).map((e) => e.title)).toEqual(["B", "A"]);
  });
});
