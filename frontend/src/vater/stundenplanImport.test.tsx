import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { TimetableEntry, TimetableImport } from "../lib/types";

/**
 * B-1445: der Stundenplan aus WebUntis. Der Knopf ruft den Import, meldet die übernommenen Einträge und die Fächer
 * ohne Gegenstück, und die Liste zeigt, welcher Eintrag aus WebUntis stammt.
 */
const importSchoolTimetable = vi.fn();
const importTimetableFile = vi.fn();
const childTimetable = vi.fn();
const dayPreview = vi.fn();

vi.mock("../lib/auth", () => ({ useAuth: () => ({ session: { id: 1 } }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      childTimetable: (...a: unknown[]) => childTimetable(...a),
      importSchoolTimetable: (...a: unknown[]) => importSchoolTimetable(...a),
      importTimetableFile: (...a: unknown[]) => importTimetableFile(...a),
      dayPreview: (...a: unknown[]) => dayPreview(...a),
    },
  };
});

const { TimetableSection } = await import("./ChildCarePanels");

const settle = () => act(async () => {});

const entry = (over: Partial<TimetableEntry>): TimetableEntry => ({
  id: 1, childId: 7, subjectId: 3, subjectName: "Englisch", dayOfWeek: "Monday", timeOfDay: null, source: "Manual", topic: null,
  ...over,
} as TimetableEntry);

beforeEach(() => {
  childTimetable.mockReset().mockResolvedValue([]);
  importSchoolTimetable.mockReset();
  importTimetableFile.mockReset();
  dayPreview.mockReset().mockResolvedValue({ day: "2026-12-04", lessons: [] });
});

describe("Stundenplan aus WebUntis", () => {
  // Rot, wenn der Knopf fehlt, den Import nicht ruft oder die ausgelassenen Fächer verschweigt.
  it("übernimmt und meldet ausgelassene Fächer", async () => {
    const result: TimetableImport = {
      entries: [entry({ id: 2, source: "WebUntis", topic: "Unit 3" }), entry({ id: 3, subjectName: "Kunst" })],
      unmatchedSubjects: ["Physik"],
    } as TimetableImport;
    importSchoolTimetable.mockResolvedValue(result);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    fireEvent.click(screen.getByRole("button", { name: "Aus WebUntis übernehmen" }));
    await settle();

    expect(importSchoolTimetable).toHaveBeenCalledWith(7);
    expect(screen.getByText(/Aus WebUntis übernommen: 1 Eintrag\. Ohne passendes Fach ausgelassen: Physik\./)).toBeTruthy();
    expect(childTimetable).toHaveBeenCalledTimes(2);
  });

  // Rot, wenn die Herkunft nicht angezeigt wird: der Vater könnte einen WebUntis-Eintrag nicht von seinem eigenen unterscheiden.
  it("kennzeichnet Einträge aus WebUntis", async () => {
    childTimetable.mockResolvedValue([entry({ id: 1 }), entry({ id: 2, subjectName: "Mathe", source: "WebUntis" })]);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    expect(screen.getByText("Mathe").closest(".token")?.textContent).toContain("WebUntis");
    expect(screen.getByText("Englisch").closest(".token")?.textContent).not.toContain("WebUntis");
  });

  // Rot, wenn die Rückmeldung wieder hinter der Wochenliste steht: der Klick-Rollengang (2026-12-16) fand sie dort außerhalb des Bildschirms.
  it("meldet das Ergebnis direkt unter den Import-Knöpfen, vor der Wochenliste", async () => {
    childTimetable.mockResolvedValue([entry({ id: 1 })]);
    importSchoolTimetable.mockResolvedValue({ entries: [entry({ id: 2, source: "WebUntis" })], unmatchedSubjects: [] } as TimetableImport);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();
    fireEvent.click(screen.getByRole("button", { name: "Aus WebUntis übernehmen" }));
    await settle();

    const meldung = screen.getByText(/Aus WebUntis übernommen: 1 Eintrag\./);
    const liste = screen.getByText("Montag");
    expect(meldung.compareDocumentPosition(liste) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  // Rot, wenn das Thema der Schule nur im Tooltip steht oder fehlt: am Handy und per Tastatur wäre es unerreichbar.
  it("zeigt das Thema der Schule sichtbar", async () => {
    childTimetable.mockResolvedValue([entry({ id: 2, source: "WebUntis", topic: "Unit 3 Grammar" })]);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    expect(screen.getByText("Englisch").closest(".token")?.textContent).toContain("Unit 3 Grammar");
  });

  // B-1447: Rot, wenn die Vater-Sicht das Thema oder seine Herkunft verschweigt oder nach einem Import nicht neu liest.
  it("zeigt morgen in der Schule mit Thema und Herkunft und liest nach dem Import neu", async () => {
    // Jeder Abruf bringt ein neues Array wie ein echter Server – erst daran erkennt die Vorschau den neuen Stand.
    childTimetable.mockImplementation(async () => [entry({ id: 1 })]);
    dayPreview.mockResolvedValue({ day: "2026-12-04", lessons: [
      { subjectId: 3, subjectName: "Englisch", timeOfDay: null, topic: "Simple past", topicSource: "School", unitId: null, unitLabel: null, unitTopics: [] },
      { subjectId: 4, subjectName: "Latein", timeOfDay: "3. Stunde", topic: "Lektion 7", topicSource: "Unit", unitId: 9, unitLabel: "Lektion 7", unitTopics: [] },
      { subjectId: 5, subjectName: "Mathe", timeOfDay: null, topic: null, topicSource: "None", unitId: null, unitLabel: null, unitTopics: [] },
    ] });
    importSchoolTimetable.mockResolvedValue({ entries: [entry({ id: 1 })], unmatchedSubjects: [] });
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    const block = screen.getByRole("group", { name: "Morgen in der Schule" });
    expect(block.textContent).toContain("Englisch: Simple past (Schule)");
    expect(block.textContent).toContain("Latein · 3. Stunde: Lektion 7 (Buch)");
    expect(block.textContent).toContain("Mathe: kein Thema bekannt");
    expect(dayPreview).toHaveBeenCalledWith(7);
    const vorher = dayPreview.mock.calls.length;

    fireEvent.click(screen.getByRole("button", { name: "Aus WebUntis übernehmen" }));
    await settle();
    await settle();

    expect(dayPreview.mock.calls.length).toBeGreaterThan(vorher);
  });

  // B-1447: Rot, wenn ein gescheitertes Lesen die Vater-Sicht stumm verschwinden lässt statt „Erneut laden“ anzubieten.
  it("meldet ein gescheitertes Lesen der Vorschau", async () => {
    childTimetable.mockImplementation(async () => [entry({ id: 1 })]);
    dayPreview.mockRejectedValue(new Error("kaputt"));
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    const block = screen.getByRole("group", { name: "Morgen in der Schule" });
    expect(block.textContent).toContain("Die Vorschau auf morgen");
  });

  // B-1447: Rot, wenn die Vater-Sicht während des Neu-Lesens nach einer Änderung ausgeblendet wird.
  it("lässt die alte Vorschau stehen, bis die neue da ist", async () => {
    childTimetable.mockImplementation(async () => [entry({ id: 1 })]);
    dayPreview.mockResolvedValueOnce({ day: "2026-12-04", lessons: [
      { subjectId: 3, subjectName: "Englisch", timeOfDay: null, topic: "Simple past", topicSource: "School", unitId: null, unitLabel: null, unitTopics: [] },
    ] }).mockReturnValue(new Promise(() => {}));
    importSchoolTimetable.mockResolvedValue({ entries: [entry({ id: 1 })], unmatchedSubjects: [] });
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    fireEvent.click(screen.getByRole("button", { name: "Aus WebUntis übernehmen" }));
    await settle();
    await settle();

    expect(dayPreview.mock.calls.length).toBeGreaterThan(1);
    expect(screen.getByRole("group", { name: "Morgen in der Schule" }).textContent).toContain("Simple past");
  });
});

describe("Stundenplan aus Datei", () => {
  // Rot, wenn der Dateitext nicht an den Server geht (Aufruf mit anderem Text), die Herkunft „Datei“ fehlt oder die
  // ausgelassenen Fächer verschwiegen werden.
  it("liest die gewählte .ics-Datei, meldet Treffer und ausgelassene Fächer", async () => {
    importTimetableFile.mockResolvedValue({
      entries: [entry({ id: 2, source: "File" }), entry({ id: 3, subjectName: "Kunst" })], unmatchedSubjects: ["Physik"],
    } as TimetableImport);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();
    const datei = new File(["x"], "plan.ics", { type: "text/calendar" });
    Object.defineProperty(datei, "text", { value: () => Promise.resolve("BEGIN:VCALENDAR") });

    fireEvent.change(screen.getByLabelText("Stundenplan-Datei (.ics) wählen"), { target: { files: [datei] } });
    await settle();

    expect(importTimetableFile).toHaveBeenCalledWith(7, "BEGIN:VCALENDAR");
    expect(screen.getByText(/Aus der Datei übernommen: 1 Eintrag\. Ohne passendes Fach ausgelassen: Physik\./)).toBeTruthy();
  });

  // Rot, wenn eine zu große Datei trotzdem gelesen und gesendet wird (Aufruf mit 1 statt 0) oder ohne Meldung verworfen wird.
  it("lehnt eine zu große Datei ab, ohne sie zu senden", async () => {
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();
    const gross = new File(["x"], "foto.ics");
    Object.defineProperty(gross, "size", { value: 600_000 });

    fireEvent.change(screen.getByLabelText("Stundenplan-Datei (.ics) wählen"), { target: { files: [gross] } });
    await settle();

    expect(importTimetableFile).not.toHaveBeenCalled();
    expect(screen.getByText(/zu groß für einen Stundenplan/)).toBeTruthy();
  });

  it("kennzeichnet Datei-Einträge", async () => {
    childTimetable.mockResolvedValue([entry({ id: 1, source: "File" }), entry({ id: 2, subjectName: "Mathe" })]);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    expect(screen.getByText("Englisch").closest(".token")?.textContent).toContain("Datei");
    expect(screen.getByText("Mathe").closest(".token")?.textContent).not.toContain("Datei");
  });
});
