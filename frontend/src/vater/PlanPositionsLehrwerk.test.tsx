import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ExerciseTypeManifest, PositionResponse } from "../lib/types";
import { PlanPositions } from "./PlanPositions";

/*
 * B-590: die Positionszeile im Vater-Plan nennt „Reihe · Unit · S. x“ – eigene Datei, der Manifest-Zwischenspeicher gilt modulweit.
 */
const MANIFEST = [
  { type: "Vocabulary", label: "Vokabeln", checkMode: "StudyPlanTest", stages: [], capabilities: [] },
] as unknown as ExerciseTypeManifest[];

const position = (over: Partial<PositionResponse>) => ({
  id: 9, order: 0, exerciseId: 5, exerciseTitle: "Übung 5", exerciseType: "Vocabulary", stage: 4, scope: "All",
  cadence: "Daily", goalThreshold: null, itemCount: null, orderStrategy: "WeakestFirst", pointsGoalMet: 20,
  penaltyCoins: 0, newContentPoints: 10, comboThreshold: 5, comboBonusPoints: 5, speedThresholdSeconds: 0,
  speedBonusPoints: 0, useLeitner: false, requireTypedTest: false, newItemsPerDay: 0, dailyDoseInForce: 0, maxBox: 5,
  timeSlots: null, currentBuildLevel: null, ...over,
}) as unknown as PositionResponse;

async function zeige(pos: PositionResponse) {
  vi.spyOn(api, "positions").mockResolvedValue([pos]);
  vi.spyOn(api, "subjects").mockResolvedValue([]);
  vi.spyOn(api, "exerciseTypes").mockResolvedValue(MANIFEST);
  vi.spyOn(api, "textbookSeries").mockResolvedValue([]);
  render(<AuthProvider><PlanPositions planId={1} /></AuthProvider>);
  await screen.findByText(/Übung 5/);
  await act(async () => {});
}

describe("Lehrwerk-Bezug in der Positionszeile (B-590)", () => {
  afterEach(() => vi.restoreAllMocks());

  it("zeigt Reihe, Unit und Seite der Übung", async () => {
    // Rot, wenn die Zeile den Bezug nicht rendert (Feld ungelesen) oder die Seite weglässt.
    await zeige(position({ seriesName: "Access", seriesUnitLabel: "Unit 4", bookPages: "42–43" }));
    expect(screen.getByTestId("lehrwerk-bezug").textContent).toBe("Access · Unit 4 · S. 42–43");
  });

  it("zeigt nichts, wo der Server keine Angabe liefert", async () => {
    // Rot, wenn ohne Angaben ein leerer Strich oder „null“ stünde.
    await zeige(position({}));
    expect(screen.queryByTestId("lehrwerk-bezug")).toBeNull();
  });
});

describe("Marke „im Schulstoff“ (B-5207)", () => {
  afterEach(() => vi.restoreAllMocks());

  it("zeigt die Marke nur, wo der Server inSchoolStuff meldet", async () => {
    // Rot, wenn die Zeile die Marke nie rendert oder sie ohne das Feld zeigt.
    await zeige(position({ inSchoolStuff: true }));
    expect(screen.getByTestId("im-schulstoff").textContent).toBe("im Schulstoff");
  });

  it("zeigt keine Marke ohne Hausaufgaben-Stoff", async () => {
    await zeige(position({ inSchoolStuff: false }));
    expect(screen.queryByTestId("im-schulstoff")).toBeNull();
  });
});
