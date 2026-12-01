import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { SchoolAccount } from "../lib/types";
import { HausaufgabenKontrolle } from "./HausaufgabenKontrolle";

const zugang: SchoolAccount = {
  configured: true, server: "nessa.webuntis.com", school: "test-gym", userName: "eltern.test", studentId: 4711,
  updatedAt: "2026-11-29T10:00:00Z", lastFetchAt: null, lastFetchError: null, lastImportOn: "2026-12-01",
};

function zeige(onImported = () => {}) {
  return render(<AuthProvider><HausaufgabenKontrolle childId={4} account={zugang} onImported={onImported} /></AuthProvider>);
}

/*
 * B-1260 – der WebUntis-Import im Reiter „Schule“. Die Liste mit Annehmen steht seit B-762 im Reiter „Hausaufgaben“
 * (VaterHausaufgaben.test.tsx). Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Hausaufgaben-Import", () => {
  afterEach(() => { vi.restoreAllMocks(); });

  it("„Jetzt übernehmen“ ruft den Import und meldet, was kam", async () => {
    // Rot, wenn der Knopf nicht importiert oder die Meldung bei leerem Ergebnis eine Zahl erfindet.
    const importieren = vi.spyOn(api, "importChildSchoolHomework").mockResolvedValue({ taken: 0, created: [] });
    const onImported = vi.fn();
    zeige(onImported);
    expect(screen.getByText(/zuletzt übernommen am/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Jetzt übernehmen" }));
    await act(async () => {});
    expect(importieren).toHaveBeenCalledWith(4);
    expect(onImported).toHaveBeenCalledOnce();
    expect(screen.getByText("Nichts Neues in WebUntis.")).toBeTruthy();
  });

  it("liest keine zweite Hausaufgaben-Liste", () => {
    // Rot, wenn der Reiter „Schule“ wieder eine eigene Liste neben dem Reiter „Hausaufgaben“ lädt (zwei Stände derselben Daten).
    const liste = vi.spyOn(api, "childHomework");
    zeige();
    expect(liste).not.toHaveBeenCalled();
  });
});
