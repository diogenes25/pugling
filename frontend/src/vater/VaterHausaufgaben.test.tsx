import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { Homework, HomeworkPhoto } from "../lib/types";
import { AbgabeFoto, stoffText, VaterHausaufgaben, zustandText } from "./VaterHausaufgaben";

const foto = (over: Partial<HomeworkPhoto> = {}): HomeworkPhoto => ({
  id: 70, uploadedAt: "2026-12-02T15:30:00Z", width: 1500, height: 2000, deletedAt: null, ...over,
});
const hw = (over: Partial<Homework>): Homework => ({
  id: 1, childId: 4, subjectId: 3, subjectName: "Englisch", text: "S. 12 Nr. 3", dueOn: "2026-12-03",
  createdAt: "2026-12-02T13:00:00Z", status: "Open", reworkNote: null, reviewedAt: null, rewardCoins: 20, penaltyCoins: 2,
  penaltyCharged: false, submissions: [], fromSchool: false, penaltyWaived: false, ...over,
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

  it("B-1590: eine offene Hausaufgabe in einer Pause heißt „kein Malus“, ein gebuchter Malus bleibt gebucht", () => {
    // Rot, wenn `penaltyWaived` den Text nicht ändert (dann verspricht die Liste einen Malus, den der Server nie bucht) –
    // oder wenn es einen schon gebuchten Malus überschreibt.
    expect(zustandText(hw({ penaltyWaived: true }))).toBe("offen – kein Malus (Pause)");
    expect(zustandText(hw({ penaltyWaived: false }))).toBe("offen");
    expect(zustandText(hw({ penaltyWaived: true, penaltyCharged: true }))).toMatch(/Malus −\d+ gebucht/);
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

  it("B-1323 Punkt 2: „gelöscht“ steht über der Liste und überlebt das Verschwinden der Zeile", async () => {
    // Rot, wenn die Meldung an der Zeile hängt – sie ginge mit ihr, und der Vater sähe nur, dass etwas fehlt.
    vi.spyOn(api, "childHomework").mockResolvedValueOnce([hw({})]).mockResolvedValue([]);
    vi.spyOn(api, "deleteChildHomework").mockResolvedValue(undefined);
    vi.stubGlobal("confirm", vi.fn().mockReturnValue(true));
    zeige();
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: /löschen$/ }));
    await act(async () => {});
    expect(screen.queryByRole("list", { name: "Hausaufgaben" })).toBeNull();
    expect(screen.getByText("Englisch vom 03.12.2026 gelöscht.")).toBeTruthy();
  });

  it("B-1323 Punkt 2: die Lösch-Meldung weicht der nächsten Änderung an einer Zeile", async () => {
    // Rot, wenn „gelöscht“ neben der Meldung einer späteren Annahme stehen bleibt (Review-Hinweis, Nachtlauf c).
    vi.spyOn(api, "childHomework").mockResolvedValueOnce([hw({}), abgegeben({ id: 2, subjectName: "Mathe" })])
      .mockResolvedValue([abgegeben({ id: 2, subjectName: "Mathe" })]);
    vi.spyOn(api, "childHomeworkPhoto").mockResolvedValue("blob:foto");
    vi.spyOn(api, "deleteChildHomework").mockResolvedValue(undefined);
    vi.spyOn(api, "acceptChildHomework").mockResolvedValue(abgegeben({ id: 2, status: "Accepted" }));
    vi.stubGlobal("confirm", vi.fn().mockReturnValue(true));
    zeige();
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Englisch vom 03.12.2026 löschen" }));
    await act(async () => {});
    expect(screen.getByText("Englisch vom 03.12.2026 gelöscht.")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: /annehmen$/ }));
    await act(async () => {});
    expect(screen.queryByText("Englisch vom 03.12.2026 gelöscht.")).toBeNull();
  });

  it("Merge-Review 2026-12-10: die Lösch-Meldung weicht auch einer neu angelegten Hausaufgabe", async () => {
    // Rot, wenn „gelöscht“ nach dem Anlegen neben der Meldung des Formulars stehen bleibt.
    vi.spyOn(api, "childHomework").mockResolvedValueOnce([hw({})]).mockResolvedValue([]);
    vi.spyOn(api, "deleteChildHomework").mockResolvedValue(undefined);
    vi.spyOn(api, "createChildHomework").mockResolvedValue(hw({ id: 9 }));
    vi.stubGlobal("confirm", vi.fn().mockReturnValue(true));
    zeige();
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: /löschen$/ }));
    await act(async () => {});
    expect(screen.getByText("Englisch vom 03.12.2026 gelöscht.")).toBeTruthy();
    const klapp = screen.getByRole("button", { name: /Neue Hausaufgabe/ });
    if (klapp.getAttribute("aria-expanded") === "false") fireEvent.click(klapp);
    fireEvent.change(screen.getByLabelText("Fach"), { target: { value: "3" } });
    fireEvent.change(screen.getByLabelText(/Aufgabe/), { target: { value: "S. 12 Nr. 3" } });
    fireEvent.change(screen.getByLabelText(/Fällig am/), { target: { value: "2026-12-04" } });
    fireEvent.click(screen.getByRole("button", { name: "Anlegen" }));
    await act(async () => {});
    expect(screen.queryByText("Englisch vom 03.12.2026 gelöscht.")).toBeNull();
  });

  it("B-761: fachlose Hausaufgaben aus der Schule heißen nach ihrer ersten Textzeile", async () => {
    // Rot, wenn zwei fachlose Importe desselben Tages gleichnamige Knöpfe tragen (so liegen sie in der echten DB).
    vi.spyOn(api, "childHomework").mockResolvedValue([
      hw({ id: 1, subjectName: null, fromSchool: true, text: "Mathematik:\nS. 86 Nr. 12" }),
      hw({ id: 2, subjectName: null, fromSchool: true, text: "Deutsch:\nLesen" }),
    ]);
    zeige();
    await act(async () => {});
    expect(screen.getByRole("button", { name: "Mathematik vom 03.12.2026 löschen" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Deutsch vom 03.12.2026 löschen" })).toBeTruthy();
  });

  it("B-1323 Punkt 4d: ein Foto, das sich nicht laden ließ, lädt über „Nochmal laden“ neu", async () => {
    // Rot ohne Knopf oder wenn der Knopf keinen neuen Abruf auslöst.
    const holen = vi.spyOn(api, "childHomeworkPhoto").mockRejectedValueOnce(new Error("weg")).mockResolvedValue("blob:foto");
    render(<AbgabeFoto childId={4} homeworkId={1} photo={foto()} alt="Foto 1" />);
    await act(async () => {});
    expect(screen.getByText(/ließ sich nicht laden/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Foto 1 nochmal laden" }));
    await act(async () => {});
    expect(holen).toHaveBeenCalledTimes(2);
    expect((screen.getByRole("img") as HTMLImageElement).getAttribute("src")).toBe("blob:foto");
  });

  it("B-1323 Punkt 4a: ein anderes Foto zeigt weder das alte Bild noch den alten Fehler", async () => {
    // Rot, wenn das Ergebnis des vorigen Fotos stehen bleibt, bis das neue geladen ist – oder für immer, wenn es scheiterte.
    let fertig: (u: string) => void = () => {};
    vi.spyOn(api, "childHomeworkPhoto").mockRejectedValueOnce(new Error("weg"))
      .mockImplementationOnce(() => new Promise<string>((r) => { fertig = r; }));
    const { rerender } = render(<AbgabeFoto childId={4} homeworkId={1} photo={foto()} alt="Foto 1" />);
    await act(async () => {});
    expect(screen.getByText(/ließ sich nicht laden/)).toBeTruthy();
    rerender(<AbgabeFoto childId={4} homeworkId={1} photo={foto({ id: 71 })} alt="Foto 1" />);
    await act(async () => {});
    expect(screen.queryByText(/ließ sich nicht laden/)).toBeNull();
    expect(screen.getByText("Lade Foto…")).toBeTruthy();
    await act(async () => { fertig("blob:neu"); });
    expect((screen.getByRole("img") as HTMLImageElement).getAttribute("src")).toBe("blob:neu");
  });
});

/*
 * B-3100 – der Stoff einer Hausaufgabe: der Vorschlag aus dem Text zählt erst nach der Bestätigung des Vaters.
 */
describe("Stoff der Hausaufgabe (B-3100)", () => {
  afterEach(() => vi.restoreAllMocks());
  const vorschlag = { seriesUnitId: 21, unitLabel: "Unit 3 – Growing up", wordFrom: 1, wordTo: 5 };

  it("formuliert Bereich und ganze Unit", () => {
    // Rot, wenn ein Bereich ohne Wortnummern oder eine ganze Unit mit „Wörter null–null“ erscheint.
    expect(stoffText(vorschlag)).toBe("Unit 3 – Growing up, Wörter 1–5");
    expect(stoffText({ ...vorschlag, wordFrom: null, wordTo: null })).toBe("Unit 3 – Growing up (ganze Unit)");
  });

  it("übernimmt den Vorschlag erst auf Klick und schickt Unit und Bereich unverändert", async () => {
    // Rot, wenn der Vorschlag ohne Klick gesendet wird oder der Knopf Unit/Bereich verändert.
    vi.spyOn(api, "childHomework").mockResolvedValue([hw({ stoffSuggestion: vorschlag })]);
    const setzen = vi.spyOn(api, "setChildHomeworkStoff").mockResolvedValue(hw({ stoff: vorschlag }));
    zeige();
    await act(async () => {});
    expect(screen.getByText(/zählt erst, wenn du es bestätigst/)).toBeTruthy();
    expect(setzen).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole("button", { name: /Vorschlag für .* übernehmen/ }));
    await act(async () => {});
    expect(setzen).toHaveBeenCalledWith(4, 1, { seriesUnitId: 21, wordFrom: 1, wordTo: 5 });
  });

  it("zeigt eine bestätigte Zuordnung ohne Vorschlag und löscht sie über „Entfernen“", async () => {
    // Rot, wenn neben der Zuordnung noch der Vorschlag steht oder „Entfernen“ keine leere Unit sendet.
    vi.spyOn(api, "childHomework").mockResolvedValue([hw({ stoff: vorschlag, stoffSuggestion: vorschlag })]);
    const setzen = vi.spyOn(api, "setChildHomeworkStoff").mockResolvedValue(hw({}));
    zeige();
    await act(async () => {});
    expect(screen.getByText(/Stoff: Unit 3 – Growing up, Wörter 1–5/)).toBeTruthy();
    expect(screen.queryByText(/Vorschlag aus dem Text/)).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: /Stoff von .* entfernen/ }));
    await act(async () => {});
    expect(setzen).toHaveBeenCalledWith(4, 1, { seriesUnitId: null, wordFrom: null, wordTo: null });
  });
});
