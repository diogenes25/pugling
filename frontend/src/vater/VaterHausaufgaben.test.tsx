import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { Homework, HomeworkPhoto } from "../lib/types";
import { VaterHausaufgaben, zustandText } from "./VaterHausaufgaben";

const foto = (over: Partial<HomeworkPhoto> = {}): HomeworkPhoto => ({
  id: 70, uploadedAt: "2026-12-02T15:30:00Z", width: 1500, height: 2000, deletedAt: null, ...over,
});
const hw = (over: Partial<Homework>): Homework => ({
  id: 1, childId: 4, subjectId: 3, subjectName: "Englisch", text: "S. 12 Nr. 3", dueOn: "2026-12-03",
  createdAt: "2026-12-02T13:00:00Z", status: "Open", reworkNote: null, reviewedAt: null, rewardCoins: 20, penaltyCoins: 2,
  penaltyCharged: false, submissions: [], fromSchool: false, ...over,
});
const abgegeben = (over: Partial<Homework> = {}) => hw({
  status: "Submitted",
  submissions: [{ id: 9, submittedAt: "2026-12-02T15:30:00Z", inTime: true, photos: [foto()] }],
  ...over,
});

const baum = (aktiv = true) =>
  <AuthProvider><VaterHausaufgaben childId={4} subjects={[{ id: 3, name: "Englisch" } as never]} aktiv={aktiv} /></AuthProvider>;

function zeige(aktiv = true) {
  return render(baum(aktiv));
}

/*
 * B-762 – die Hausaufgaben im Kind-Hub. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Hausaufgaben des Vaters", () => {
  beforeEach(() => {
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:foto");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
  });
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });

  it("unterscheidet offen, abgegeben, zurückgegeben, angenommen, vom Kind erledigt und gebuchten Malus", () => {
    // Rot, wenn zwei dieser Zustände denselben Text bekommen.
    const texte = [hw({}), hw({ status: "Submitted" }), hw({ status: "Rework" }), hw({ status: "Accepted" }),
      hw({ status: "Done", fromSchool: true }), hw({ penaltyCharged: true })].map(zustandText);
    expect(new Set(texte).size).toBe(6);
    // B-761 Entscheidung 9: die erledigte Schul-Hausaufgabe nennt keine Münzen, die nie gebucht wurden.
    expect(zustandText(hw({ status: "Done", fromSchool: true, rewardCoins: 0 }))).toMatch(/ohne Münzen/);
  });

  it("AK 1: legt eine Hausaufgabe mit Fach, Text und Frist an und lädt die Liste neu", async () => {
    // Rot, wenn das Formular den Pflichttext leer durchlässt, das Fach verliert oder die Liste nicht neu lädt.
    const liste = vi.spyOn(api, "childHomework").mockResolvedValue([]);
    const anlegen = vi.spyOn(api, "createChildHomework").mockResolvedValue(hw({}));
    zeige();
    await act(async () => {});
    const knopf = screen.getByRole("button", { name: "Anlegen" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText("Fach"), { target: { value: "3" } });
    fireEvent.change(screen.getByLabelText(/Aufgabe/), { target: { value: "  S. 12 Nr. 3  " } });
    fireEvent.change(screen.getByLabelText(/Fällig am/), { target: { value: "2026-12-04" } });
    expect(knopf.disabled).toBe(false);
    fireEvent.click(knopf);
    await act(async () => {});
    expect(anlegen).toHaveBeenCalledWith(4, { text: "S. 12 Nr. 3", dueOn: "2026-12-04", subjectId: 3 });
    expect(liste).toHaveBeenCalledTimes(2);
  });

  it("AK 1: der Klappknopf heißt nicht wie der Absende-Knopf darin", async () => {
    // Rot, wenn der Klappknopf „Anlegen“ im Namen trägt: Playwright vergleicht Namen als Teilstring, und ein Name träfe
    // zwei Knöpfe (frontend/CLAUDE.md, AddPanel; gefunden in der E2E am 2026-12-02).
    vi.spyOn(api, "childHomework").mockResolvedValue([]);
    zeige();
    await act(async () => {});
    expect(screen.getAllByRole("button", { name: /anlegen/i })).toHaveLength(1);
  });

  it("AK 2: holt das Foto mit dem Token und zeigt die Upload-Zeit; ein gelöschtes sagt warum", async () => {
    // Rot, wenn das Bild nicht über childHomeworkPhoto kommt oder die Zeit fehlt. Dass dabei der Token mitreist, prüft
    // erst die E2E (hausaufgabe.spec.ts) – hier ist der Abruf gefälscht.
    vi.spyOn(api, "childHomework").mockResolvedValue([
      abgegeben(),
      hw({ id: 2, status: "Accepted", submissions: [{ id: 10, submittedAt: "2026-11-01T15:00:00Z", inTime: true,
        photos: [foto({ id: 71, deletedAt: "2026-12-01T08:00:00Z" })] }] }),
    ]);
    const holen = vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    zeige();
    await act(async () => {});
    expect(holen).toHaveBeenCalledWith(4, 1, 70);
    expect(holen).toHaveBeenCalledTimes(1);
    const bild = screen.getByRole("img") as HTMLImageElement;
    expect(bild.getAttribute("src")).toBe("blob:foto");
    expect(screen.getAllByText(/hochgeladen \d\d\.12\.2026/)).toHaveLength(1);
    expect(screen.getByText(/Foto gelöscht am/)).toBeTruthy();
  });

  it("AK 3: Annehmen bucht bei zwei Klicks einmal", async () => {
    // Rot, wenn die Sperre gegen den zweiten Klick fehlt.
    vi.spyOn(api, "childHomework").mockResolvedValue([abgegeben()]);
    vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    let fertig: (h: Homework) => void = () => {};
    const annehmen = vi.spyOn(api, "acceptChildHomework").mockImplementation(() => new Promise((r) => { fertig = r; }));
    zeige();
    await act(async () => {});
    const knopf = screen.getByRole("button", { name: /annehmen$/ });
    act(() => { fireEvent.click(knopf); fireEvent.click(knopf); });
    expect(annehmen).toHaveBeenCalledTimes(1);
    expect((knopf as HTMLButtonElement).disabled).toBe(true);
    await act(async () => { fertig(abgegeben({ status: "Accepted" })); });
  });

  it("AK 3: Nacharbeit verlangt eine Notiz und schickt sie getrimmt", async () => {
    // Rot, wenn „Zurückgeben“ mit leerer Notiz geht oder die Notiz nicht beim Server ankommt.
    vi.spyOn(api, "childHomework").mockResolvedValue([abgegeben()]);
    vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    const zurueck = vi.spyOn(api, "reworkChildHomework").mockResolvedValue(abgegeben({ status: "Rework" }));
    zeige();
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: /zur Nacharbeit zurückgeben$/ }));
    const senden = screen.getByRole("button", { name: "Zurückgeben" }) as HTMLButtonElement;
    expect(senden.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText(/Was fehlt/), { target: { value: " Nr. 3c fehlt " } });
    expect(senden.disabled).toBe(false);
    fireEvent.click(senden);
    await act(async () => {});
    expect(zurueck).toHaveBeenCalledWith(4, 1, "Nr. 3c fehlt");
  });

  it("AK 4: zeigt nur Zeilen dieses Kindes und Annehmen nur bei einer Abgabe", async () => {
    // Rot, wenn die Zeilen ohne Kindfilter rendern (Ladefenster nach Kindwechsel) oder eine offene Aufgabe einen Knopf trägt.
    vi.spyOn(api, "childHomework").mockResolvedValue([hw({ id: 1, text: "Offen" }), abgegeben({ id: 2 }),
      abgegeben({ id: 3, childId: 5, text: "Vom Bruder" })]);
    vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    zeige();
    await act(async () => {});
    expect(screen.queryByText("Vom Bruder")).toBeNull();
    expect(screen.getAllByRole("button", { name: /annehmen$/ })).toHaveLength(1);
  });

  it("B-1322 Fund 7: gibt die Object-URL beim Aushängen frei", async () => {
    // Rot, wenn das Aufräumen von AbgabeFoto `URL.revokeObjectURL` nicht ruft – jedes Foto bliebe bis zum Neuladen im Speicher.
    vi.spyOn(api, "childHomework").mockResolvedValue([abgegeben()]);
    vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    const { unmount } = zeige();
    await act(async () => {});
    expect(URL.revokeObjectURL).not.toHaveBeenCalled();
    unmount();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith("blob:foto");
  });

  it("B-1322 Fund 1: lädt die Liste neu, wenn der Reiter aufgeht", async () => {
    // Rot, wenn das Öffnen des Reiters nicht neu lädt: ein Import aus „Schule“ bliebe bis zum Neuladen der Seite unsichtbar.
    const liste = vi.spyOn(api, "childHomework").mockResolvedValue([]);
    const { rerender } = zeige(false);
    await act(async () => {});
    expect(liste).toHaveBeenCalledTimes(1);
    rerender(baum(true));
    await act(async () => {});
    expect(liste).toHaveBeenCalledTimes(2);
    rerender(baum(true));
    await act(async () => {});
    expect(liste).toHaveBeenCalledTimes(2);
  });

  it("B-1322 Fund 2: holt die Fotos erst, wenn der Reiter offen ist", async () => {
    // Rot, wenn die Fotos auch im verborgenen Reiter geladen werden – bei jedem Öffnen des Kind-Hubs alle Abgaben.
    vi.spyOn(api, "childHomework").mockResolvedValue([abgegeben()]);
    const holen = vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    const { rerender } = zeige(false);
    await act(async () => {});
    expect(holen).not.toHaveBeenCalled();
    rerender(baum(true));
    await act(async () => {});
    expect(holen).toHaveBeenCalledTimes(1);
  });

  it("B-1322 Fund 8: löscht nach Rückfrage und lädt neu; Abbrechen löscht nichts", async () => {
    // Rot, wenn es keinen Löschen-Knopf gibt, die Rückfrage fehlt oder die Liste danach nicht neu lädt.
    const liste = vi.spyOn(api, "childHomework").mockResolvedValue([hw({})]);
    const loeschen = vi.spyOn(api, "deleteChildHomework").mockResolvedValue(undefined);
    const frage = vi.fn().mockReturnValueOnce(false).mockReturnValueOnce(true);
    vi.stubGlobal("confirm", frage);
    zeige();
    await act(async () => {});
    const knopf = screen.getByRole("button", { name: /löschen$/ });
    fireEvent.click(knopf);
    await act(async () => {});
    expect(frage).toHaveBeenCalledTimes(1);
    expect(loeschen).not.toHaveBeenCalled();
    fireEvent.click(knopf);
    await act(async () => {});
    expect(loeschen).toHaveBeenCalledWith(4, 1);
    expect(liste).toHaveBeenCalledTimes(2);
  });
});
