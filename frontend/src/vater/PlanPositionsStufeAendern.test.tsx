import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ExerciseDetail, ExerciseSummary, ExerciseTypeManifest, Paged, PositionResponse } from "../lib/types";
import { PlanPositions } from "./PlanPositions";
import { geaenderteStufe } from "./StartLevelField";

/*
 * B-3201: das Bearbeiten-Formular einer gestuften Position trägt das Feld „Start-Stufe“ – ohne „ohne Aufbau-Weg“ (der
 * Server kennt kein Zurück, B-882) und mit einer Stufe nur, wenn sie geändert wurde (dieselbe Stufe zu senden ließe einen
 * wartenden Aufstieg sofort gelten). Eigene Datei: der Manifest-Zwischenspeicher gilt modulweit.
 */
const MANIFEST = [
  { type: "Vocabulary", label: "Vokabeln", checkMode: "StudyPlanTest", stages: [], capabilities: [] },
] as unknown as ExerciseTypeManifest[];

const ex = (id: number, buildLevel: number | null, buildTargetExerciseId: number | null) => ({
  id, type: "Vocabulary", title: `Übung ${id}`, seriesUnitId: 1, buildLevel, buildTargetExerciseId, defaultUseLeitner: false,
  defaultRequireTypedTest: false, defaultItemCount: null, gradeMin: null, gradeMax: null, categoryName: null, source: null,
  description: null, averageRating: null, ratingCount: 0, itemCount: 3, canAssign: true,
}) as unknown as ExerciseSummary;

const position = (over: Partial<PositionResponse> = {}) => ({
  id: 9, order: 0, exerciseId: 5, exerciseTitle: "Übung 5", exerciseType: "Vocabulary", stage: 4, scope: "All",
  cadence: "Daily", goalThreshold: null, itemCount: null, orderStrategy: "WeakestFirst", pointsGoalMet: 20,
  penaltyCoins: 0, newContentPoints: 10, comboThreshold: 5, comboBonusPoints: 5, speedThresholdSeconds: 0,
  speedBonusPoints: 0, useLeitner: false, requireTypedTest: false, newItemsPerDay: 0, dailyDoseInForce: 0, maxBox: 5,
  timeSlots: null, currentBuildLevel: 1, ...over,
}) as unknown as PositionResponse;

async function bearbeiten(pos: PositionResponse) {
  vi.spyOn(api, "positions").mockResolvedValue([pos]);
  vi.spyOn(api, "subjects").mockResolvedValue([]);
  vi.spyOn(api, "exerciseTypes").mockResolvedValue(MANIFEST);
  vi.spyOn(api, "textbookSeries").mockResolvedValue([]);
  vi.spyOn(api, "getExercise").mockResolvedValue({ id: 5, seriesUnitId: 1 } as unknown as ExerciseDetail);
  vi.spyOn(api, "searchExercises").mockResolvedValue(
    { items: [ex(5, null, null), ex(6, 1, 5), ex(7, 2, 5)], total: 3 } as unknown as Paged<ExerciseSummary>);
  const update = vi.spyOn(api, "updatePosition").mockResolvedValue(pos);
  render(<AuthProvider><PlanPositions planId={1} /></AuthProvider>);
  fireEvent.click(await screen.findByRole("button", { name: "Bearbeiten" }));
  await act(async () => {});
  return update;
}

describe("Stufe im Bearbeiten-Formular (B-3201)", () => {
  afterEach(() => vi.restoreAllMocks());

  it("bietet nur Stufen des Wegs an, kein „ohne Aufbau-Weg“", async () => {
    // Rot, wenn die Wahl „ohne Aufbau-Weg“ im Bearbeiten steht (der Server lehnte sie ab) oder das Feld fehlt.
    await bearbeiten(position());
    const feld = await screen.findByRole("combobox", { name: "Start-Stufe" });
    const labels = within(feld).getAllByRole("option").map((o) => o.textContent ?? "");
    expect(labels.some((l) => l.startsWith("ohne Aufbau-Weg"))).toBe(false);
    expect(labels).toHaveLength(3);
  });

  it("schickt die Stufe nur, wenn sie geändert wurde", async () => {
    // Rot, wenn jedes Speichern die angezeigte Stufe mitsendet: ein Echo ließe einen wartenden Aufstieg sofort gelten.
    const update = await bearbeiten(position());
    fireEvent.click(screen.getByRole("button", { name: "OK" }));
    await act(async () => {});
    expect(update).toHaveBeenCalledTimes(1);
    expect(update.mock.calls[0][2]).not.toHaveProperty("currentBuildLevel");

    update.mockClear();
    fireEvent.click(await screen.findByRole("button", { name: "Bearbeiten" }));
    await act(async () => {});
    fireEvent.change(await screen.findByRole("combobox", { name: "Start-Stufe" }), { target: { value: "2" } });
    fireEvent.click(screen.getByRole("button", { name: "OK" }));
    await act(async () => {});
    expect(update.mock.calls[0][2]).toMatchObject({ currentBuildLevel: 2 });
  });

  it("zeigt bei einer Position ohne Aufbau-Weg kein Feld", async () => {
    // Rot, wenn das Feld auch an einer Position ohne Weg steht (dort gäbe es nichts zu wählen).
    await bearbeiten(position({ currentBuildLevel: null }));
    expect(screen.queryByRole("combobox", { name: "Start-Stufe" })).toBeNull();
  });

  it("geaenderteStufe sendet nur Änderungen", () => {
    // Rot, wenn die gleiche Stufe oder die leere Wahl gesendet würde.
    expect([geaenderteStufe(1, 1), geaenderteStufe(1, ""), geaenderteStufe(1, 2), geaenderteStufe(null, 1)])
      .toEqual([undefined, undefined, 2, 1]);
  });
});
