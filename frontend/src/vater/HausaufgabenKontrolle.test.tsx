import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { Homework, SchoolAccount } from "../lib/types";
import { HausaufgabenKontrolle, zustandText } from "./HausaufgabenKontrolle";

const zugang: SchoolAccount = {
  configured: true, server: "nessa.webuntis.com", school: "test-gym", userName: "eltern.test", studentId: 4711,
  updatedAt: "2026-11-29T10:00:00Z", lastFetchAt: null, lastFetchError: null, lastImportOn: "2026-12-01",
};
const hw = (over: Partial<Homework>): Homework => ({
  id: 1, childId: 4, subjectId: 3, subjectName: "Englisch", text: "S. 12 Nr. 3 – fällig 03.12.", dueOn: "2026-12-02",
  createdAt: "2026-12-02T13:00:00Z", status: "Open", reworkNote: null, reviewedAt: null, rewardCoins: 20, penaltyCoins: 2,
  penaltyCharged: false, submissions: [], ...over,
});

function zeige(onImported = () => {}) {
  return render(<AuthProvider><HausaufgabenKontrolle childId={4} account={zugang} onImported={onImported} /></AuthProvider>);
}

/*
 * B-1260 – die Hausaufgaben-Kontrolle des Vaters. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Hausaufgaben-Kontrolle", () => {
  afterEach(() => { vi.restoreAllMocks(); });

  it("unterscheidet offen, Ja vom Kind, angenommen und gebuchten Malus", () => {
    // Rot, wenn zwei dieser Zustände denselben Text bekommen.
    const texte = [hw({}), hw({ status: "Submitted" }), hw({ status: "Accepted" }), hw({ penaltyCharged: true })].map(zustandText);
    expect(new Set(texte).size).toBe(4);
    expect(texte[1]).toContain("„Ja“");
  });

  it("bietet Annehmen nur bei einem Ja und nimmt die Zeile an, deren Knopf gedrückt wurde", async () => {
    // Rot, wenn eine offene Aufgabe einen Annehmen-Knopf trägt oder der Knopf eine fremde Id annimmt.
    vi.spyOn(api, "childHomework").mockResolvedValue([hw({ id: 1 }), hw({ id: 2, subjectName: "Latein", status: "Submitted" })]);
    const annehmen = vi.spyOn(api, "acceptChildHomework").mockResolvedValue(hw({ id: 2, status: "Accepted" }));
    zeige();
    await act(async () => {});
    const knoepfe = screen.getAllByRole("button", { name: /annehmen$/ });
    expect(knoepfe).toHaveLength(1);
    fireEvent.click(knoepfe[0]);
    await act(async () => {});
    expect(annehmen).toHaveBeenCalledWith(4, 2);
  });

  it("„Jetzt übernehmen“ ruft den Import und meldet, was kam", async () => {
    // Rot, wenn der Knopf nicht importiert oder die Meldung bei leerem Ergebnis eine Zahl erfindet.
    vi.spyOn(api, "childHomework").mockResolvedValue([]);
    const importieren = vi.spyOn(api, "importChildSchoolHomework").mockResolvedValue({ taken: 0, created: [] });
    const onImported = vi.fn();
    zeige(onImported);
    await act(async () => {});
    expect(screen.getByText(/zuletzt übernommen am/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Jetzt übernehmen" }));
    await act(async () => {});
    expect(importieren).toHaveBeenCalledWith(4);
    expect(onImported).toHaveBeenCalledOnce();
    expect(screen.getByText("Nichts Neues in WebUntis.")).toBeTruthy();
  });
});
