import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { KlassenMitgliedschaft, SchulKlasse } from "../lib/types";
import * as ui from "../lib/ui";
import { KlassenBeitritt } from "./KlassenBeitritt";
import { perspectivesFor } from "./navigation";
import { VaterKlassen } from "./VaterKlassen";

const klasse = (over: Partial<SchulKlasse> = {}): SchulKlasse =>
  ({ id: 3, name: "8b Latein", joinCode: "ABCD2345", memberCount: 2, createdAt: "2026-12-14T08:00:00Z", ...over });
const mitglied = (over: Partial<KlassenMitgliedschaft> = {}): KlassenMitgliedschaft =>
  ({ id: 5, classId: 3, className: "8b Latein", teacherName: "Frau Beispiel", alias: "Theo", joinedAt: "2026-12-14T09:00:00Z", ...over });

/* B-3300 – Klassen des Lehrers und Beitritt des Vaters. Je Fall steht, was ihn rot macht. */
describe("Klassen", () => {
  afterEach(() => vi.restoreAllMocks());
  beforeEach(() => {
    // Die Klassenkarte lädt ihre Aufträge mit; ohne Vorgabe ginge der Aufruf ins Netz.
    vi.spyOn(api, "classAssignments").mockResolvedValue([]);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
  });

  it("ein Lehrer-Konto erreicht die Klassen: sie stehen in der Perspektive, die es hat", () => {
    // Rot, wenn „Klassen" aus der Erstellen-Perspektive fällt – ein Konto nur mit Creator-Rolle sähe die Seite nie.
    const links = perspectivesFor("Creator").flatMap((p) => p.entries.map((e) => e.to));
    expect(links).toContain("/vater/klassen");
  });

  it("legt eine Klasse mit getrimmtem Namen an und lädt neu; ohne Namen ist der Knopf gesperrt", async () => {
    // Rot, wenn der Name ungetrimmt geht, der Knopf bei leerem Namen frei ist oder die Liste nicht neu lädt.
    const liste = vi.spyOn(api, "myClasses").mockResolvedValueOnce([]).mockResolvedValue([klasse()]);
    const anlegen = vi.spyOn(api, "createClass").mockResolvedValue(klasse());
    render(<AuthProvider><VaterKlassen /></AuthProvider>);
    await screen.findByText("Noch keine Klasse angelegt.");
    expect((screen.getByRole("button", { name: "Klasse anlegen" }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(screen.getByLabelText(/Name der Klasse/), { target: { value: "  8b Latein " } });
    fireEvent.click(screen.getByRole("button", { name: "Klasse anlegen" }));
    await waitFor(() => expect(anlegen).toHaveBeenCalledWith("8b Latein"));
    expect(await screen.findByText("ABCD2345")).toBeTruthy();
    expect(liste).toHaveBeenCalledTimes(2);
  });

  it("stellt einen neuen Code erst nach Rückfrage aus", async () => {
    // Rot, wenn „Neuer Code" ohne Rückfrage ausstellt – der alte Code, den Eltern schon haben, gälte sofort nicht mehr.
    vi.spyOn(api, "myClasses").mockResolvedValue([klasse()]);
    const neu = vi.spyOn(api, "renewClassCode").mockResolvedValue(klasse({ joinCode: "ZZZZ9999" }));
    const frage = vi.spyOn(ui, "confirmAction").mockReturnValue(false);
    render(<AuthProvider><VaterKlassen /></AuthProvider>);
    fireEvent.click(await screen.findByRole("button", { name: "Neuen Code für 8b Latein ausstellen" }));
    expect(frage).toHaveBeenCalled();
    expect(neu).not.toHaveBeenCalled();
    frage.mockReturnValue(true);
    fireEvent.click(screen.getByRole("button", { name: "Neuen Code für 8b Latein ausstellen" }));
    await waitFor(() => expect(neu).toHaveBeenCalledWith(3));
  });

  it("tritt mit Code und Alias bei, beides getrimmt, und zeigt den Namen, den der Lehrer sieht", async () => {
    // Rot, wenn der Alias verloren geht (der Lehrer sähe dann den echten Namen) oder ein Feld leer durchgeht.
    vi.spyOn(api, "childClassMemberships").mockResolvedValueOnce([]).mockResolvedValue([mitglied()]);
    const beitritt = vi.spyOn(api, "joinClass").mockResolvedValue(mitglied());
    render(<AuthProvider><KlassenBeitritt childId={4} /></AuthProvider>);
    await screen.findByText("Noch in keiner Klasse.");
    expect((screen.getByRole("button", { name: "Beitreten" }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(screen.getByLabelText(/Code vom Lehrer/), { target: { value: " ABCD2345 " } });
    fireEvent.change(screen.getByLabelText(/Name für den Lehrer/), { target: { value: " Theo " } });
    fireEvent.click(screen.getByRole("button", { name: "Beitreten" }));
    await waitFor(() => expect(beitritt).toHaveBeenCalledWith(4, "ABCD2345", "Theo"));
    expect(await screen.findByText(/der Lehrer sieht „Theo“/)).toBeTruthy();
  });

  it("zeigt die Erledigung je Kind unter dem Alias und lässt den Auftrag nur mit Unit und Frist zu", async () => {
    // Rot, wenn der Statuscode roh statt auf Deutsch erscheint, der Alias fehlt oder der Knopf ohne Unit/Frist frei ist.
    vi.spyOn(api, "myClasses").mockResolvedValue([klasse()]);
    vi.spyOn(api, "classAssignments").mockResolvedValue([
      { id: 9, classId: 3, seriesUnitId: 4, unitLabel: "Unit 1", subjectName: "Englisch", dueDate: "2026-12-20", createdAt: "2026-12-15T08:00:00Z",
        done: 0, open: 0, overdue: 1, pending: 0 },
    ]);
    const erledigung = vi.spyOn(api, "assignmentCompletions").mockResolvedValue([
      { alias: "Theo", status: "overdue", positions: 3, passed: 1, completedAt: null },
    ]);
    const { container } = render(<AuthProvider><VaterKlassen /></AuthProvider>);
    // Die Aufträge laden erst beim Aufklappen (B-1761 ii): ohne Aufklappen kein Abruf.
    await screen.findByText("8b Latein");
    expect(api.classAssignments).not.toHaveBeenCalled();
    const details = container.querySelector("details")!;
    details.open = true;
    fireEvent(details, new Event("toggle"));
    fireEvent.click(await screen.findByRole("button", { name: "Erledigung zu Unit 1 zeigen" }));
    expect(await screen.findByText("Frist verpasst")).toBeTruthy();
    expect(screen.getByText("Theo")).toBeTruthy();
    expect(screen.getByText("1 / 3")).toBeTruthy();
    expect(erledigung).toHaveBeenCalledWith(3, 9);
    expect((screen.getByRole("button", { name: "Auftrag erteilen" }) as HTMLButtonElement).disabled).toBe(true);
  });
});
