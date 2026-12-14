import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { KlassenarbeitFehler, KlassenarbeitScan } from "../lib/types";
import { KlausurKorrektur } from "./KlausurKorrektur";

const seite = (id: number, over: Partial<KlassenarbeitScan> = {}): KlassenarbeitScan => ({
  id, uploadedAt: "2026-12-14T10:00:00Z", expiresAt: "2027-03-14T10:00:00Z", width: 1500, height: 2000, deletedAt: null, ...over,
});
const fehler = (id: number, text: string, over: Partial<KlassenarbeitFehler> = {}): KlassenarbeitFehler => ({
  id, text, art: "Spelling", exerciseId: null, exerciseTitle: null, itemIndex: null, createdAt: "2026-12-14T10:05:00Z", ...over,
});
const datei = (name: string) => new File(["x"], name, { type: "image/png" });

const zeige = () => render(<AuthProvider><KlausurKorrektur classTestId={7} /></AuthProvider>);

/* B-3202/B-3203 – die korrigierte Arbeit im Klassenarbeits-Detail. Je Fall steht, was ihn rot macht. */
describe("Korrigierte Arbeit des Vaters", () => {
  beforeEach(() => {
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:seite");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
    vi.spyOn(api, "classTestScanImage").mockResolvedValue("blob:seite");
    vi.spyOn(api, "classTestErrors").mockResolvedValue([]);
  });
  afterEach(() => vi.restoreAllMocks());

  it("trägt einen Fehler mit Art und Text ein und lädt die Liste neu", async () => {
    // Rot, wenn das Formular die gewählte Art verliert, den getrimmten Text nicht sendet oder die Liste nicht neu lädt.
    vi.spyOn(api, "classTestScans").mockResolvedValue([]);
    const liste = vi.spyOn(api, "classTestErrors").mockResolvedValueOnce([]).mockResolvedValue([fehler(1, "Akzent vergessen")]);
    const eintragen = vi.spyOn(api, "addClassTestError").mockResolvedValue(fehler(1, "Akzent vergessen"));
    zeige();
    await screen.findByText("Noch keine Fehler eingetragen.");
    fireEvent.change(screen.getByLabelText("Art"), { target: { value: "Content" } });
    fireEvent.change(screen.getByLabelText(/Was war falsch/), { target: { value: "  Akzent vergessen " } });
    fireEvent.click(screen.getByRole("button", { name: "Eintragen" }));
    await waitFor(() => expect(eintragen).toHaveBeenCalledWith(7, { text: "Akzent vergessen", art: "Content" }));
    expect(await screen.findByText("Akzent vergessen")).toBeTruthy();
    expect(liste).toHaveBeenCalledTimes(2);
  });

  it("sperrt „Eintragen“ bei leerem Fehlertext", async () => {
    // Rot, wenn der Knopf bei leerem Text frei ist (Pflichtfeld-Regel B-233).
    vi.spyOn(api, "classTestScans").mockResolvedValue([]);
    zeige();
    await screen.findByText("Noch keine Fehler eingetragen.");
    expect((screen.getByRole("button", { name: "Eintragen" }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(screen.getByLabelText(/Was war falsch/), { target: { value: "x" } });
    expect((screen.getByRole("button", { name: "Eintragen" }) as HTMLButtonElement).disabled).toBe(false);
  });

  it("zeigt gelöschte Seiten mit Grund statt Bild und zählt sie nicht auf die zehn", async () => {
    // Rot, wenn eine gelöschte Seite noch ein Bild lädt oder in die Zählung "x von 10" eingeht.
    vi.spyOn(api, "classTestScans").mockResolvedValue([seite(1), seite(2, { deletedAt: "2027-03-15T00:00:00Z" })]);
    zeige();
    expect(await screen.findByText(/Seiten der korrigierten Arbeit \(1 von 10\)/)).toBeTruthy();
    expect(screen.getByText(/Seite 2: Foto gelöscht am/)).toBeTruthy();
    await screen.findByAltText("Seite 1 der korrigierten Arbeit");
    expect(api.classTestScanImage).toHaveBeenCalledTimes(1);
  });

  it("lädt höchstens fünf Dateien auf einmal und nie über zehn Seiten", async () => {
    // Rot, wenn die lokale Vorprüfung fehlt (der Server lehnt es zwar ab, aber erst nach dem Upload).
    vi.spyOn(api, "classTestScans").mockResolvedValue([seite(1), seite(2), seite(3), seite(4), seite(5), seite(6)]);
    const hoch = vi.spyOn(api, "addClassTestScans").mockResolvedValue([]);
    zeige();
    const feld = await screen.findByLabelText(/Seiten hinzufügen/);
    fireEvent.change(feld, { target: { files: [1, 2, 3, 4, 5, 6].map((n) => datei(`s${n}.png`)) } });
    expect(await screen.findByText("Höchstens 5 Seiten auf einmal.")).toBeTruthy();
    fireEvent.change(feld, { target: { files: [1, 2, 3, 4, 5].map((n) => datei(`s${n}.png`)) } });
    expect(await screen.findByText(/Höchstens 10 Seiten je Arbeit/)).toBeTruthy();
    expect(hoch).not.toHaveBeenCalled();
  });
});
