import { act, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError, api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { SchoolAccount, SchoolHomework } from "../lib/types";
import { SchulZugangSection, exerciseFromHomeworkHref } from "./SchulZugangSection";

/*
 * B-655: der WebUntis-Zugang eines Kindes im Reiter „Schule“. Gerechnet und gefiltert wird am Server (B-654); hier steht,
 * dass die Maske das Passwort nie zurückzeigt, nur beim Einrichten verlangt, die Zustände unterscheidbar macht und die
 * Fehler der Schule in Klartext an die Liste schreibt.
 */
const ohneZugang: SchoolAccount = {
  configured: false, server: null, school: null, userName: null, studentId: null, updatedAt: null, lastFetchAt: null,
  lastFetchError: null, lastImportOn: null,
};
const mitZugang: SchoolAccount = {
  configured: true, server: "nessa.webuntis.com", school: "test-gym", userName: "eltern.test", studentId: 4711,
  updatedAt: "2026-11-29T10:00:00Z", lastFetchAt: null, lastFetchError: null, lastImportOn: null,
};
const aufgabe = (h: Partial<SchoolHomework>): SchoolHomework => ({
  id: 1, subject: "Englisch", subjectId: 3, teacher: "Lehrkraft A", assignedOn: "2026-11-20", dueOn: "2026-11-24",
  text: "Workbook p. 12", remark: null, completed: false, missed: false, checkedAt: null, checkedBy: null,
  childConfirmedAt: null, ...h,
});

function zeige() {
  return render(<AuthProvider><MemoryRouter><SchulZugangSection childId={4} /></MemoryRouter></AuthProvider>);
}

const feld = (name: string) => screen.getByLabelText(name, { exact: false, selector: "input" }) as HTMLInputElement;

describe("Schulzugang (B-655)", () => {
  // Die Hausaufgaben-Kontrolle (B-1260) liest mit, sobald ein Zugang steht – hier ohne Belang, also leer.
  beforeEach(() => { vi.spyOn(api, "childHomework").mockResolvedValue([]); });
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });

  // AK 1 – rot, wenn „Speichern“ beim ersten Einrichten ohne Passwort möglich ist.
  it("verlangt das Passwort nur beim Einrichten", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(ohneZugang);
    zeige();
    await screen.findByText("Noch kein Schulzugang eingerichtet.");
    // Erst die Effekte abarbeiten: sie setzen die Felder aus dem geladenen Zugang und überschrieben sonst die Eingabe.
    await act(async () => {});

    fireEvent.change(feld("Server"), { target: { value: "nessa.webuntis.com" } });
    fireEvent.change(feld("Schule"), { target: { value: "test-gym" } });
    fireEvent.change(feld("Benutzer"), { target: { value: "eltern.test" } });
    fireEvent.change(feld("Schüler-ID"), { target: { value: "4711" } });
    const speichern = screen.getByRole("button", { name: "Zugang speichern" }) as HTMLButtonElement;
    expect(speichern.disabled).toBe(true);

    fireEvent.change(feld("Passwort"), { target: { value: "geheim-1" } });
    expect(speichern.disabled).toBe(false);
  });

  // AK 1 + AK 2 – rot, wenn das Feld nach dem Speichern den Wert behält oder beim Ändern ein leeres Passwort mitgeschickt wird.
  it("leert das Passwort nach dem Speichern und schickt beim Ändern ohne Passwort null", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    const setzen = vi.spyOn(api, "setChildSchoolAccount").mockResolvedValue(mitZugang);
    zeige();
    await screen.findByText(/eingerichtet/);
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Schulzugang ändern" }));

    // Beim Ändern darf das Feld leer bleiben.
    expect(feld("Passwort").value).toBe("");
    fireEvent.change(feld("Schüler-ID"), { target: { value: "815" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Zugang speichern" })); });
    expect(setzen).toHaveBeenLastCalledWith(4, {
      server: "nessa.webuntis.com", school: "test-gym", userName: "eltern.test", password: null, studentId: 815,
    });

    fireEvent.change(feld("Passwort"), { target: { value: "neu-geheim-9" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Zugang speichern" })); });
    expect(setzen).toHaveBeenLastCalledWith(4, expect.objectContaining({ password: "neu-geheim-9" }));
    expect(feld("Passwort").value).toBe("");
    expect(document.body.innerHTML).not.toContain("neu-geheim-9");
  });

  // AK 1 – rot, wenn „Löschen“ keinen Aufruf auslöst.
  it("löscht den Zugang nach Rückfrage", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    const loeschen = vi.spyOn(api, "removeChildSchoolAccount").mockResolvedValue(undefined);
    vi.stubGlobal("confirm", () => true);
    zeige();
    await screen.findByText(/eingerichtet/);
    fireEvent.click(screen.getByRole("button", { name: "Schulzugang ändern" }));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Zugang löschen" })); });
    expect(loeschen).toHaveBeenCalledWith(4);
  });

  // AK 3 – rot, wenn ein Kind ohne Zugang einen Abruf anbietet.
  it("bietet ohne Zugang keinen Abruf an", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(ohneZugang);
    zeige();
    await screen.findByText("Noch kein Schulzugang eingerichtet.");
    expect(screen.queryByRole("button", { name: "Hausaufgaben abrufen" })).toBeNull();
  });

  // AK 3 – rot, wenn „verpasst“ und „erledigt“ nicht unterscheidbar sind.
  it("zeigt erledigt, verpasst und offen unterscheidbar", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    const abruf = vi.spyOn(api, "childSchoolHomework").mockResolvedValue([
      aufgabe({ id: 1, text: "Aufgabe A", completed: true }),
      aufgabe({ id: 2, text: "Aufgabe B", missed: true }),
      aufgabe({ id: 3, text: "Aufgabe C" }),
    ]);
    zeige();
    const abrufen = await screen.findByRole("button", { name: "Hausaufgaben abrufen" });
    await act(async () => { fireEvent.click(abrufen); });

    expect(abruf).toHaveBeenCalledWith(4, expect.stringMatching(/^\d{4}-\d{2}-\d{2}$/), expect.stringMatching(/^\d{4}-\d{2}-\d{2}$/));
    const zeilen = screen.getAllByRole("listitem");
    expect(zeilen[0].textContent).toContain("erledigt");
    expect(zeilen[1].textContent).toContain("verpasst");
    expect(zeilen[2].textContent).toContain("offen");
    expect(zeilen[0].textContent).not.toContain("verpasst");
    expect(zeilen[1].textContent).not.toContain("erledigt");
    expect(zeilen[2].textContent).not.toMatch(/verpasst|erledigt/);
  });

  // AK 4 – rot, wenn die Meldung fehlt, roh als Code erscheint oder der Zugang danach nicht mehr bearbeitbar ist.
  it.each([
    ["school_login_failed", "Anmeldung abgelehnt"],
    ["school_unreachable", "nicht erreichbar"],
  ])("schreibt %s in Klartext an die Liste", async (code, klartext) => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    vi.spyOn(api, "childSchoolHomework").mockRejectedValue(new ApiError(409, "The school rejected the login.", undefined, code));
    zeige();
    const abrufen = await screen.findByRole("button", { name: "Hausaufgaben abrufen" });
    await act(async () => { fireEvent.click(abrufen); });

    expect(screen.getByText(new RegExp(klartext))).toBeTruthy();
    expect(document.body.textContent).not.toContain(code);
    expect((screen.getByRole("button", { name: "Schulzugang ändern" }) as HTMLButtonElement).disabled).toBe(false);
  });

  // Rot, wenn das Neuladen des Zugangs nach einem Abruf (neuer „zuletzt …“-Stand) die laufende Eingabe im Formular überschreibt.
  it("lässt eine laufende Eingabe beim Abruf stehen", async () => {
    vi.spyOn(api, "childSchoolAccount")
      .mockResolvedValueOnce(mitZugang)
      .mockResolvedValue({ ...mitZugang, lastFetchAt: "2026-11-29T11:00:00Z" });
    vi.spyOn(api, "childSchoolHomework").mockResolvedValue([]);
    zeige();
    await screen.findByText(/eingerichtet/);
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Schulzugang ändern" }));
    fireEvent.change(feld("Schüler-ID"), { target: { value: "999" } });

    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Hausaufgaben abrufen" })); });
    await screen.findByText(/zuletzt abgerufen/);
    expect(feld("Schüler-ID").value).toBe("999");
  });

  // Rot, wenn die Zeilen nach einem Kindwechsel stehen bleiben: dann sähe der Vater bei Kind B die Aufgaben von Kind A.
  it("zeigt nach einem Kindwechsel keine Aufgaben des vorigen Kindes", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    vi.spyOn(api, "childSchoolHomework").mockResolvedValue([aufgabe({ id: 1, text: "Aufgabe von Kind A" })]);
    const { rerender } = zeige();
    const abrufen = await screen.findByRole("button", { name: "Hausaufgaben abrufen" });
    await act(async () => { fireEvent.click(abrufen); });
    expect(screen.getByText("Aufgabe von Kind A")).toBeTruthy();

    rerender(<AuthProvider><MemoryRouter><SchulZugangSection childId={5} /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    expect(screen.queryByText("Aufgabe von Kind A")).toBeNull();
  });

  // Rot, wenn der Zugang des vorigen Kindes nach einem Wechsel stehen bleibt, solange das neue lädt (Speichern/Löschen
  // wirkten sonst mit dessen Werten auf das neue Kind).
  it("zeigt nach einem Kindwechsel den alten Zugang nicht, solange der neue lädt", async () => {
    vi.spyOn(api, "childSchoolAccount").mockImplementation((id) =>
      id === 4 ? Promise.resolve(mitZugang) : new Promise<SchoolAccount>(() => {}));
    const { rerender } = zeige();
    await screen.findByText(/Benutzer eltern\.test/);

    rerender(<AuthProvider><MemoryRouter><SchulZugangSection childId={5} /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    expect(screen.queryByText(/Benutzer eltern\.test/)).toBeNull();
    expect(screen.queryByRole("button", { name: "Schulzugang ändern" })).toBeNull();
  });

  // Rot, wenn ein gescheiterter Abruf die Liste des vorigen Abrufs stehen lässt – sie sähe aktuell aus.
  it("räumt die alte Liste, wenn der nächste Abruf scheitert", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    vi.spyOn(api, "childSchoolHomework")
      .mockResolvedValueOnce([aufgabe({ id: 1, text: "Alte Aufgabe" })])
      .mockRejectedValueOnce(new ApiError(502, "unreachable", undefined, "school_unreachable"));
    zeige();
    const abrufen = await screen.findByRole("button", { name: "Hausaufgaben abrufen" });
    await act(async () => { fireEvent.click(abrufen); });
    expect(screen.getByText("Alte Aufgabe")).toBeTruthy();
    await act(async () => { fireEvent.click(abrufen); });
    expect(screen.queryByText("Alte Aufgabe")).toBeNull();
  });

  // Rot, wenn ein Zeitraum mit „Von“ nach „Bis“ abgeschickt werden kann – der Server antwortete englisch.
  it("sperrt den Abruf, wenn Von nach Bis liegt", async () => {
    vi.spyOn(api, "childSchoolAccount").mockResolvedValue(mitZugang);
    zeige();
    const abrufen = await screen.findByRole("button", { name: "Hausaufgaben abrufen" }) as HTMLButtonElement;
    fireEvent.change(feld("Von"), { target: { value: "2026-12-10" } });
    fireEvent.change(feld("Bis"), { target: { value: "2026-12-01" } });
    expect(abrufen.disabled).toBe(true);
    fireEvent.change(feld("Bis"), { target: { value: "2026-12-10" } });
    expect(abrufen.disabled).toBe(false);
  });

  // AK 5 – rot, wenn das Fach ohne `subjectId` gesetzt wird oder der Text fehlt.
  it("führt mit Text und nur mit zugeordnetem Fach zur Übungserstellung", () => {
    const mitFach = new URL(exerciseFromHomeworkHref(aufgabe({ subjectId: 3, text: "S. 80 Nr. 1+2" })), "http://x");
    expect(mitFach.pathname).toBe("/vater/exercises/neu");
    expect(mitFach.searchParams.get("subjectId")).toBe("3");
    expect(mitFach.searchParams.get("description")).toBe("S. 80 Nr. 1+2");

    const ohneFach = new URL(exerciseFromHomeworkHref(aufgabe({ subjectId: null, subject: "Franz.", text: "Vokabeln" })), "http://x");
    expect(ohneFach.searchParams.has("subjectId")).toBe(false);
    expect(ohneFach.searchParams.get("description")).toBe("Vokabeln");
  });
});
