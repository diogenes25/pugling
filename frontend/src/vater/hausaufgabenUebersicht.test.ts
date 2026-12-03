import { describe, expect, it } from "vitest";
import type { SchoolHomework } from "../lib/types";
import { gruppiere, mitHaken, ohneHaken } from "./hausaufgabenUebersicht";

const aufgabe = (h: Partial<SchoolHomework>): SchoolHomework => ({
  id: 1, subject: "Mathe", subjectId: null, teacher: null, assignedOn: "2026-12-01", dueOn: "2026-12-03",
  text: "S. 12", remark: null, completed: false, missed: false, checkedAt: null, checkedBy: null, childConfirmedAt: null,
  ...h,
});

describe("Hausaufgaben-Übersicht", () => {
  // Rot, wenn eine vom Vater abgehakte, in WebUntis offene Aufgabe unter „aktuell“ statt „erledigt“ landet, wenn „verpasst“
  // nicht vor „aktuell“ sortiert, oder wenn eine Aufgabe in zwei Gruppen steht.
  it("sortiert verpasst, aktuell und erledigt – der Vater-Haken zählt als erledigt", () => {
    const rows = [
      aufgabe({ id: 1, dueOn: "2026-11-30", missed: true }),
      aufgabe({ id: 2, dueOn: "2026-12-05" }),
      aufgabe({ id: 3, dueOn: "2026-11-28", checkedAt: "2026-12-01T10:00:00Z" }),
      aufgabe({ id: 4, dueOn: "2026-11-29", completed: true }),
      aufgabe({ id: 5, dueOn: "2026-11-25", missed: true }),
    ];
    const g = gruppiere(rows);
    expect(g.nichtErledigt.map((h) => h.id)).toEqual([5, 1]);
    expect(g.aktuell.map((h) => h.id)).toEqual([2]);
    expect(g.erledigt.map((h) => h.id)).toEqual([4, 3]);
  });

  // Rot, wenn das Zurücknehmen eine vergangene, in WebUntis offene Aufgabe nicht wieder „verpasst“ macht, oder eine in
  // WebUntis erledigte doch.
  it("Haken setzen und zurücknehmen rechnet verpasst wie der Server", () => {
    const vorbei = aufgabe({ id: 1, dueOn: "2026-12-01", missed: true });
    const gehakt = mitHaken(vorbei, { webUntisId: 1, checkedAt: "2026-12-03T09:00:00Z", checkedBy: "Papa" });
    expect(gehakt).toMatchObject({ missed: false, checkedBy: "Papa" });
    expect(ohneHaken(gehakt, "2026-12-03").missed).toBe(true);
    expect(ohneHaken(aufgabe({ dueOn: "2026-12-05" }), "2026-12-03").missed).toBe(false);
    expect(ohneHaken(aufgabe({ dueOn: "2026-12-01", completed: true }), "2026-12-03").missed).toBe(false);
  });
});
