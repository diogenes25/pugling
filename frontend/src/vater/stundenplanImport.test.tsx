import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { TimetableEntry, TimetableImport } from "../lib/types";

/**
 * B-1445: der Stundenplan aus WebUntis. Der Knopf ruft den Import, meldet die übernommenen Einträge und die Fächer
 * ohne Gegenstück, und die Liste zeigt, welcher Eintrag aus WebUntis stammt.
 */
const importSchoolTimetable = vi.fn();
const childTimetable = vi.fn();

vi.mock("../lib/auth", () => ({ useAuth: () => ({ session: { id: 1 } }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      childTimetable: (...a: unknown[]) => childTimetable(...a),
      importSchoolTimetable: (...a: unknown[]) => importSchoolTimetable(...a),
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

  // Rot, wenn das Thema der Schule nur im Tooltip steht oder fehlt: am Handy und per Tastatur wäre es unerreichbar.
  it("zeigt das Thema der Schule sichtbar", async () => {
    childTimetable.mockResolvedValue([entry({ id: 2, source: "WebUntis", topic: "Unit 3 Grammar" })]);
    render(<TimetableSection childId={7} subjects={[]} />);
    await settle();

    expect(screen.getByText("Englisch").closest(".token")?.textContent).toContain("Unit 3 Grammar");
  });
});
