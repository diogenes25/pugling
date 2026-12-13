import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ExerciseSummary, KlassenarbeitResponse, Paged, PositionResponse } from "../lib/types";
import {
  arbeitText, defaultSettings, pflichtBisText, PlanPositions, settingsFrom, settingsToDto, settingsToUpdateDto,
  vorbereitungsAuswahl,
} from "./PlanPositions";

/*
 * B-1694: Eine Position lässt sich an eine Klassenarbeit binden („Vorbereitung auf …“). Danach ist sie nur bis zum Tag vor
 * der Arbeit Pflicht, und die Zeile zeigt „Pflicht bis …“. Geprüft werden die Auswahl (welche Arbeiten), die Bindung an
 * den Vertrag (Wert, Schalter) und die Anzeige. Gefälscht wird der Abruf, nicht das `fetch`.
 */
const arbeit = (over: Partial<KlassenarbeitResponse>) => ({
  id: 1, childId: 3, subjectId: 2, title: "Englischarbeit", scheduledDate: "2026-12-20", status: "Planned", ...over,
}) as unknown as KlassenarbeitResponse;

const HEUTE = "2026-12-13";

const position = (over: Partial<PositionResponse> = {}) => ({
  id: 9, order: 0, exerciseId: 5, exerciseTitle: "Lückentext 1", exerciseType: "Cloze", stage: null, scope: "All",
  cadence: "Weekly", goalThreshold: null, itemCount: null, orderStrategy: "WeakestFirst", pointsGoalMet: 20,
  penaltyCoins: 0, newContentPoints: 10, comboThreshold: 5, comboBonusPoints: 5, speedThresholdSeconds: 0,
  speedBonusPoints: 0, useLeitner: false, requireTypedTest: false, newItemsPerDay: 0, dailyDoseInForce: 0, maxBox: 5,
  timeSlots: null, ...over,
}) as unknown as PositionResponse;

describe("vorbereitungsAuswahl", () => {
  // Rot, wenn die Auswahl vergangene, heutige, abgesagte oder fachfremde Arbeiten anbietet (der Server lehnt fachfremde
  // mit validation_error ab), oder wenn sie nicht nach Datum ordnet.
  it("bietet nur künftige geplante Arbeiten im Fach des Plans an, nach Datum", () => {
    const daten = {
      subjectId: 2,
      arbeiten: [
        arbeit({ id: 1, scheduledDate: "2026-12-20" }),
        arbeit({ id: 2, scheduledDate: "2026-12-15" }),
        arbeit({ id: 3, scheduledDate: HEUTE }),
        arbeit({ id: 4, scheduledDate: "2026-12-10" }),
        arbeit({ id: 5, subjectId: 9 }),
        arbeit({ id: 6, status: "Cancelled" }),
        arbeit({ id: 7, subjectId: null, scheduledDate: "2026-12-18" }),
      ],
    };
    expect(vorbereitungsAuswahl(daten, null, HEUTE).map((k) => k.id)).toEqual([2, 7, 1]);
  });

  // Rot, wenn ein Plan ohne Fach nur Arbeiten ohne Fach zeigt: der Server prüft das Fach nur, wo beide eines tragen.
  it("zeigt bei einem Plan ohne Fach Arbeiten jedes Fachs", () => {
    expect(vorbereitungsAuswahl({ subjectId: null, arbeiten: [arbeit({ id: 5, subjectId: 9 })] }, null, HEUTE)
      .map((k) => k.id)).toEqual([5]);
  });

  // Rot, wenn die gebundene Arbeit nach ihrem Tag aus der Auswahl fällt: das Formular zeigte dann „keine“, und ein
  // Speichern sähe aus wie ein Lösen.
  it("behält die schon gebundene Arbeit, auch wenn sie vorbei ist", () => {
    expect(vorbereitungsAuswahl({ subjectId: 2, arbeiten: [arbeit({ id: 4, scheduledDate: "2026-12-10" })] }, 4, HEUTE)
      .map((k) => k.id)).toEqual([4]);
  });
});

describe("Bindung an den Vertrag", () => {
  const gebunden = settingsFrom(position({ sourceKlassenarbeitId: 4, dutyUntil: "2026-12-19" }));

  // Rot, wenn das Anlegen den Bezug nicht mitschickt.
  it("schickt den Bezug beim Anlegen mit", () => {
    expect(settingsToDto({ ...defaultSettings(), sourceKlassenarbeitId: 4 }).sourceKlassenarbeitId).toBe(4);
  });

  // Rot, wenn „keine“ beim Bearbeiten nur `null` schickt: im PATCH heißt das „nicht angegeben“, der Bezug bliebe.
  it("löst den gespeicherten Bezug mit dem Schalter", () => {
    const dto = settingsToUpdateDto({ ...gebunden, sourceKlassenarbeitId: null });
    expect(dto.clearSourceKlassenarbeit).toBe(true);
    expect(dto.sourceKlassenarbeitId).toBeNull();
  });

  // Rot, wenn jedes Speichern den Schalter schickt: dann löste eine reine Punkte-Änderung den Bezug.
  it("schickt den Schalter nicht, solange der Bezug bleibt oder nie bestand", () => {
    expect(settingsToUpdateDto(gebunden).clearSourceKlassenarbeit).toBe(false);
    expect(settingsToUpdateDto(defaultSettings()).clearSourceKlassenarbeit).toBe(false);
  });

  // Rot ohne die Anzeige oder mit einem Datum im Rohformat.
  it("zeigt „Pflicht bis …“ nur mit einem Ende", () => {
    expect(pflichtBisText({ dutyUntil: "2026-12-19" })).toBe("Pflicht bis 19.12.2026");
    expect(pflichtBisText({ dutyUntil: null })).toBeNull();
    expect(arbeitText({ title: "Englischarbeit", scheduledDate: "2026-12-20" })).toBe("Englischarbeit am 20.12.2026");
  });
});

const EX = {
  id: 5, type: "Cloze", title: "Lückentext 1", defaultUseLeitner: false, defaultRequireTypedTest: false,
  defaultItemCount: null, gradeMin: null, gradeMax: null, categoryName: null, source: null, description: null,
  averageRating: null, ratingCount: 0, itemCount: 3, canAssign: true,
} as unknown as ExerciseSummary;

/** Eine künftige Arbeit, damit der Test nicht am Kalender hängt. */
const KUENFTIG = arbeit({ id: 4, title: "Englischarbeit", scheduledDate: "2099-01-20" });
const KUENFTIG_ANDERE = arbeit({ id: 6, title: "Vokabeltest", scheduledDate: "2099-01-21" });

function rendere(positions: PositionResponse[], arbeiten: KlassenarbeitResponse[] = [KUENFTIG]) {
  vi.spyOn(api, "positions").mockResolvedValue(positions);
  vi.spyOn(api, "subjects").mockResolvedValue([]);
  vi.spyOn(api, "exerciseTypes").mockResolvedValue([]);
  vi.spyOn(api, "textbookSeries").mockResolvedValue([]);
  vi.spyOn(api, "searchExercises").mockResolvedValue({ items: [EX], total: 1 } as unknown as Paged<ExerciseSummary>);
  const tests = vi.spyOn(api, "classTests").mockResolvedValue({ items: arbeiten, total: arbeiten.length });
  render(<AuthProvider><PlanPositions planId={1} plan={{ childId: 3, subjectId: 2 }} /></AuthProvider>);
  return tests;
}

describe("PlanPositions – Vorbereitung auf eine Klassenarbeit (B-1694)", () => {
  afterEach(() => vi.restoreAllMocks());

  // AK 6 (Anlegen). Rot, wenn das Formular keine Auswahl zeigt, die Arbeiten eines anderen Kindes lädt oder den Bezug nicht
  // an den Server gibt.
  it("bindet beim Anlegen an die gewählte Arbeit des Kindes", async () => {
    const tests = rendere([]);
    const add = vi.spyOn(api, "addPosition").mockResolvedValue(position());
    fireEvent.click(await screen.findByRole("radio", { name: /Lückentext 1/ }));
    await act(async () => {});

    const auswahl = await screen.findByRole("combobox", { name: "Vorbereitung auf Klassenarbeit" });
    expect(within(auswahl).getAllByRole("option").map((o) => o.textContent))
      .toEqual(["keine – Pflicht ohne Ende", "Englischarbeit am 20.01.2099"]);
    fireEvent.change(auswahl, { target: { value: "4" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "+ Position hinzufügen" })); });

    expect(tests).toHaveBeenCalledWith(3, expect.anything());
    // B-1860: ohne Statusfilter, sonst fehlt eine gebundene, inzwischen benotete Arbeit (rot mit `status: "Planned"`).
    expect(tests.mock.calls[0][1]).not.toHaveProperty("status");
    expect(add).toHaveBeenCalledWith(1, expect.objectContaining({ exerciseId: 5, sourceKlassenarbeitId: 4 }));
  });

  // AK 6 (Anzeige und Bearbeiten). Rot ohne „Pflicht bis …“ an der Zeile, und rot, wenn „keine“ den Schalter nicht schickt.
  it("zeigt „Pflicht bis …“ und löst den Bezug beim Bearbeiten", async () => {
    rendere([position({ sourceKlassenarbeitId: 4, dutyUntil: "2099-01-19" })]);
    const update = vi.spyOn(api, "updatePosition").mockResolvedValue(position());

    expect(await screen.findByText("Pflicht bis 19.01.2099")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Bearbeiten" }));
    const auswahl = await screen.findByRole("combobox", { name: "Vorbereitung auf Klassenarbeit" });
    expect((auswahl as HTMLSelectElement).value).toBe("4");
    fireEvent.change(auswahl, { target: { value: "" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "OK" })); });

    expect(update).toHaveBeenCalledWith(1, 9, expect.objectContaining({ sourceKlassenarbeitId: null, clearSourceKlassenarbeit: true }));
  });

  // B-1860, Fund 1: eine gebundene, inzwischen benotete Arbeit steht als gewählte Option da, nicht als „keine“. Rot, wenn die
  // Auswahl nur geplante Arbeiten behält.
  it("zeigt eine gebundene, schon geschriebene Arbeit als gewählt", async () => {
    const geschrieben = arbeit({ id: 4, title: "Englischarbeit", scheduledDate: "2020-01-20", status: "Written" });
    rendere([position({ sourceKlassenarbeitId: 4, dutyUntil: "2020-01-19" })], [geschrieben, KUENFTIG_ANDERE]);
    fireEvent.click(await screen.findByRole("button", { name: "Bearbeiten" }));

    const auswahl = await screen.findByRole("combobox", { name: "Vorbereitung auf Klassenarbeit" });
    expect((auswahl as HTMLSelectElement).value).toBe("4");
    expect(within(auswahl).getAllByRole("option").map((o) => o.textContent))
      .toEqual(["keine – Pflicht ohne Ende", "Englischarbeit am 20.01.2020 (geschrieben)", "Vokabeltest am 21.01.2099"]);
  });

  // B-1860, Fund 2 (B-170): nur die Arbeiten des Kindes, dem der Plan gehört – auch wenn die geladene Liste noch die eines
  // anderen Kindes enthält (Ladefenster nach einem Planwechsel). Rot ohne den Filter auf `childId`.
  it("bietet keine Arbeit eines anderen Kindes an", async () => {
    rendere([], [arbeit({ id: 8, childId: 7, title: "Fremde Arbeit", scheduledDate: "2099-01-22" }), KUENFTIG]);
    fireEvent.click(await screen.findByRole("radio", { name: /Lückentext 1/ }));
    await act(async () => {});

    const auswahl = await screen.findByRole("combobox", { name: "Vorbereitung auf Klassenarbeit" });
    expect(within(auswahl).getAllByRole("option").map((o) => o.textContent))
      .toEqual(["keine – Pflicht ohne Ende", "Englischarbeit am 20.01.2099"]);
  });
});
