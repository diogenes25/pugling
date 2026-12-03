import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { StrictMode } from "react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import { heuteImLerntag } from "../lib/datum";
import type { ChildResponse, SchoolAccount, SchoolHomework } from "../lib/types";
import { VaterHausaufgabenUebersicht } from "./VaterHausaufgabenUebersicht";
import { plusTage } from "./wizardFinish";

/*
 * Die Hausaufgaben-Übersicht des Vaters über alle Kinder. Gerechnet („verpasst“) wird am Server; hier steht, dass der
 * Haken die Zeile ohne neuen Abruf nach „Erledigt“ bringt, das Zurücknehmen sie wieder unter „Nicht erledigt“ stellt und ein
 * Kind ohne Zugang den Weg zum Einrichten zeigt.
 */
const heute = heuteImLerntag();
const zugang = (configured: boolean) => ({ configured }) as SchoolAccount;
const kind = (id: number, name: string) => ({ id, name }) as ChildResponse;
const aufgabe = (h: Partial<SchoolHomework>): SchoolHomework => ({
  id: 1, subject: "Mathe", subjectId: null, teacher: null, assignedOn: plusTage(heute, -5), dueOn: plusTage(heute, -1),
  text: "S. 12 Nr. 3", remark: null, completed: false, missed: true, checkedAt: null, checkedBy: null, childConfirmedAt: null,
  ...h,
});

function zeige() {
  return render(<StrictMode><AuthProvider><MemoryRouter><VaterHausaufgabenUebersicht /></MemoryRouter></AuthProvider></StrictMode>);
}

describe("Hausaufgaben-Übersicht", () => {
  afterEach(() => { vi.restoreAllMocks(); });

  // Rot, wenn der Haken nicht an den Server geht, die Zeile danach unter „Nicht erledigt“ stehen bleibt oder „Haken entfernen“
  // sie nicht zurückstellt.
  it("hakt eine verpasste Aufgabe ab und nimmt den Haken zurück", async () => {
    vi.spyOn(api, "children").mockResolvedValue([kind(4, "Friedrich")]);
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(zugang(true));
    const abruf = vi.spyOn(api, "childSchoolHomework").mockResolvedValue([aufgabe({ id: 9 })]);
    const haken = vi.spyOn(api, "checkChildSchoolHomework")
      .mockResolvedValue({ webUntisId: 9, checkedAt: `${heute}T12:00:00Z`, checkedBy: "Papa" });
    const weg = vi.spyOn(api, "uncheckChildSchoolHomework").mockResolvedValue(undefined);
    zeige();

    const offen = await screen.findByRole("list", { name: "Nicht erledigt" });
    fireEvent.click(within(offen).getByRole("button", { name: /als erledigt abhaken/ }));
    await act(async () => {});

    expect(haken).toHaveBeenCalledWith(4, 9);
    expect(screen.queryByRole("list", { name: "Nicht erledigt" })).toBeNull();
    const erledigt = screen.getByRole("list", { name: "Erledigt" });
    expect(within(erledigt).getByText(/abgehakt von Papa/)).toBeTruthy();
    // Kein neuer Abruf an der Schule: die Antwort des Hakens reicht.
    const abrufe = abruf.mock.calls.length;

    fireEvent.click(within(erledigt).getByRole("button", { name: /entfernen/ }));
    await act(async () => {});
    expect(weg).toHaveBeenCalledWith(4, 9);
    expect(within(screen.getByRole("list", { name: "Nicht erledigt" })).getByText("S. 12 Nr. 3")).toBeTruthy();
    expect(abruf.mock.calls.length).toBe(abrufe);
  });

  // Rot, wenn ein Kind ohne Zugang trotzdem abgerufen wird oder keinen Weg zum Einrichten zeigt.
  it("zeigt für ein Kind ohne Zugang den Weg zum Einrichten", async () => {
    vi.spyOn(api, "children").mockResolvedValue([kind(5, "Theodor")]);
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(zugang(false));
    const abruf = vi.spyOn(api, "childSchoolHomework");
    zeige();

    const link = await screen.findByRole("link", { name: "WebUntis-Zugang einrichten" });
    expect(link.getAttribute("href")).toBe("/vater/kind/5?bereich=schule");
    expect(abruf).not.toHaveBeenCalled();
  });
});
