import { act, fireEvent, render, screen } from "@testing-library/react";
import { readFileSync } from "node:fs";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { ApiError } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { Homework } from "../lib/types";

const submit = vi.fn<(id: number, photos: readonly File[]) => Promise<Homework>>();
const confirm = vi.fn<(id: number) => Promise<Homework>>();
const list = vi.fn<() => Promise<Homework[]>>();
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      ...original.api,
      submitMyHomework: (id: number, photos: readonly File[]) => submit(id, photos),
      confirmMyHomework: (id: number) => confirm(id),
      myHomework: () => list(),
    },
  };
});

const { HausaufgabenAnzeige, HausaufgabenKarte, sichtbar } = await import("./HausaufgabenKarte");

const hw = (over: Partial<Homework>): Homework => ({
  id: 1, childId: 4, subjectId: 3, subjectName: "Englisch", text: "S. 12 Nr. 3 – fällig 03.12.", dueOn: "2026-12-02",
  createdAt: "2026-12-02T13:00:00Z", status: "Open", reworkNote: null, reviewedAt: null, rewardCoins: 20, penaltyCoins: 2,
  penaltyCharged: false, submissions: [], fromSchool: false, penaltyWaived: false, ...over,
});

const bild = (name = "heft.jpg") => new File([new Uint8Array([1, 2, 3])], name, { type: "image/jpeg" });

function zeige(rows: Homework[], onDone = vi.fn(), heute = "2026-12-04") {
  render(<AuthProvider><HausaufgabenAnzeige onDone={onDone} rows={rows} heute={heute} /></AuthProvider>);
  return onDone;
}

function waehle(...files: File[]) {
  fireEvent.change(document.querySelector("input[type=file]")!, { target: { files } });
}

afterEach(() => { submit.mockReset(); confirm.mockReset(); list.mockReset(); });

/*
 * B-1260/B-763 – die Hausaufgaben-Karte der Startseite: abgeben mit Foto. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Hausaufgaben-Karte", () => {
  it("zeigt Heutiges und Künftiges, Zurückgegebenes auch danach – früheste zuerst", () => {
    // Rot, wenn eine vergangene offene Aufgabe stehen bleibt, eine zurückgegebene verschwindet oder die Reihenfolge kippt.
    const rows = [hw({ id: 1, dueOn: "2026-12-03" }), hw({ id: 2, dueOn: "2026-12-01" }),
      hw({ id: 3, dueOn: "2026-11-30", status: "Rework" }), hw({ id: 4, dueOn: "2026-12-02" })];
    expect(sichtbar(rows, "2026-12-02").map((h) => h.id)).toEqual([3, 4, 1]);
  });

  it("AK 1: ohne offene Hausaufgabe keine Karte", async () => {
    // Rot, wenn die Karte als leerer Kasten erscheint.
    list.mockResolvedValue([]);
    const { container } = render(<AuthProvider><HausaufgabenKarte childId={4} /></AuthProvider>);
    await act(async () => {});
    expect(container.textContent).toBe("");
  });

  it("AK 1/2: bietet die Foto-Abgabe nur für Offenes und schickt die gewählten Fotos der Zeile", async () => {
    // Rot, wenn eine abgegebene oder angenommene Aufgabe ein Foto-Feld trägt, ohne Foto abgegeben werden kann oder der
    // Knopf eine fremde Id oder andere Dateien schickt.
    submit.mockResolvedValue(hw({ id: 7, status: "Submitted" }));
    const onDone = zeige([hw({ id: 7 }), hw({ id: 8, subjectName: "Latein", status: "Submitted" }),
      hw({ id: 9, subjectName: null, status: "Accepted" })]);

    const karte = screen.getByRole("region", { name: "Hausaufgaben" });
    expect(karte.textContent).toContain("Englisch");
    expect(karte.textContent).toContain("S. 12 Nr. 3");
    expect(karte.textContent).toContain("✓ abgegeben");
    expect(karte.textContent).toContain("✓ von Papa angenommen");
    expect(karte.textContent).toContain("Sonst −2 Münzen");
    expect(document.querySelectorAll("input[type=file]")).toHaveLength(1);
    const feld = document.querySelector("input[type=file]")!;
    expect(feld.getAttribute("accept")).toBe("image/*");
    expect(feld.getAttribute("capture")).toBe("environment");

    const abgeben = screen.getByRole("button", { name: /^Abgeben: / }) as HTMLButtonElement;
    expect(abgeben.disabled).toBe(true);
    const a = bild("a.jpg"), b = bild("b.jpg");
    waehle(a, b);
    expect(karte.textContent).toContain("2 Fotos gewählt");
    fireEvent.click(abgeben);
    await act(async () => {});
    expect(submit).toHaveBeenCalledWith(7, [a, b]);
    expect(onDone).toHaveBeenCalledOnce();
  });

  it("AK 2: zweimal tippen sendet einmal", async () => {
    // Rot, wenn die Sperre gegen den zweiten Tipp fehlt.
    let fertig: (h: Homework) => void = () => {};
    submit.mockImplementation(() => new Promise((r) => { fertig = r; }));
    zeige([hw({ id: 7 })]);
    waehle(bild());
    const abgeben = screen.getByRole("button", { name: /^Abgeben: / });
    act(() => { fireEvent.click(abgeben); fireEvent.click(abgeben); });
    expect(submit).toHaveBeenCalledTimes(1);
    expect((screen.getByRole("button", { name: /^Sende…: / }) as HTMLButtonElement).disabled).toBe(true);
    await act(async () => { fertig(hw({ id: 7, status: "Submitted" })); });
  });

  it("AK 2: mehr als fünf Fotos sperrt die Abgabe und sagt warum", () => {
    // Rot, wenn sechs Fotos zum Server gehen, der sie doch nur ablehnt.
    zeige([hw({ id: 7 })]);
    waehle(bild("1"), bild("2"), bild("3"), bild("4"), bild("5"), bild("6"));
    expect((screen.getByRole("button", { name: /^Abgeben: / }) as HTMLButtonElement).disabled).toBe(true);
    expect(screen.getByRole("alert").textContent).toContain("Höchstens 5 Fotos");
  });

  it("AK 3: eine Ablehnung des Servers steht an der Karte, die Karte bleibt offen", async () => {
    // Rot, wenn der Fehler verschluckt wird oder die Karte trotzdem neu lädt.
    submit.mockRejectedValue(new ApiError(400, "The file is not a readable image.", undefined, "media_not_an_image"));
    const onDone = zeige([hw({ id: 7 })]);
    waehle(bild());
    fireEvent.click(screen.getByRole("button", { name: /^Abgeben: / }));
    await act(async () => {});
    expect(onDone).not.toHaveBeenCalled();
    expect(screen.getByRole("region", { name: "Hausaufgaben" }).textContent).toMatch(/Bild/);
    expect((screen.getByRole("button", { name: /^Abgeben: / }) as HTMLButtonElement).disabled).toBe(false);
  });

  it("AK 4: die Nacharbeits-Notiz steht an der Karte", () => {
    // Rot, wenn die Notiz fehlt.
    zeige([hw({ id: 7, status: "Rework", reworkNote: "Nr. 3c fehlt" })]);
    expect(screen.getByText(/Nr. 3c fehlt/)).toBeTruthy();
  });

  it("B-1322 Fund 3: jede Auswahl hängt an, ✕ nimmt ein Foto heraus", async () => {
    // Rot, wenn eine zweite Auswahl die erste ersetzt – mit `capture` kommt je Aufnahme nur ein Bild, also nie mehr als eins.
    submit.mockResolvedValue(hw({ id: 7, status: "Submitted" }));
    zeige([hw({ id: 7 })]);
    const a = bild("a.jpg"), b = bild("b.jpg"), c = bild("c.jpg");
    waehle(a);
    waehle(b);
    waehle(c);
    expect(screen.getByRole("region", { name: "Hausaufgaben" }).textContent).toContain("3 Fotos gewählt");
    fireEvent.click(screen.getByRole("button", { name: "Foto 1 entfernen" }));
    fireEvent.click(screen.getByRole("button", { name: /^Abgeben: / }));
    await act(async () => {});
    expect(submit).toHaveBeenCalledWith(7, [b, c]);
  });

  it("B-1322 Fund 4: die Karte zeigt die Frist", () => {
    // Rot, wenn das Fälligkeitsdatum fehlt – bei einer von Hand angelegten Aufgabe steht es sonst nirgends.
    zeige([hw({ id: 7, text: "S. 12", dueOn: "2026-12-04" })]);
    expect(screen.getByRole("region", { name: "Hausaufgaben" }).textContent).toMatch(/fällig 4\.12\./); // das Jahr steht nur außerhalb des laufenden Jahres (arcadeDatum)
  });

  it("B-1547: eine Schul-Zeile sagt „heute abhaken“ statt eines zweiten „fällig“ neben der Schulfrist im Text", () => {
    // Rot, wenn das Schild der Schul-Zeile wieder „fällig 4.12.“ neben dem „fällig 09.12.“ des Textes zeigt, wenn die
    // Handaufgabe (id 8) ihr „fällig“ verliert oder wenn eine künftige Schul-Frist (id 9) „heute“ behauptet.
    zeige([hw({ id: 7, fromSchool: true, text: "Mathe: S.86 – fällig 09.12.", dueOn: "2026-12-04" }),
      hw({ id: 8, text: "S. 12", dueOn: "2026-12-05" }), hw({ id: 9, fromSchool: true, dueOn: "2026-12-07" }),
      hw({ id: 10, fromSchool: true, status: "Rework", dueOn: "2026-12-03" })]);
    const zeilen = screen.getAllByRole("listitem").map((z) => z.textContent ?? "");
    expect(zeilen[0]).toContain("heute abhaken");
    expect(zeilen[0]).not.toMatch(/fällig 4\.12\./);
    expect(zeilen[1]).toMatch(/fällig 5\.12\./);
    expect(zeilen[2]).toContain("abhaken bis 7.12.");
    expect(zeilen[3]).toContain("heute abhaken"); // überfällig (zurückgegeben) heißt auch „heute“, nicht „bis 3.12.“
  });

  it("B-1322 Fund 5: der Foto-Knopf zeigt den Tastaturfokus des versteckten Felds", () => {
    // Rot, wenn das Label vor dem Feld steht (der Geschwister-Selektor träfe nicht) oder die Regel in index.css fehlt.
    zeige([hw({ id: 7 })]);
    const feld = document.querySelector("input[type=file]")!;
    expect(feld.classList.contains("foto-feld")).toBe(true);
    const label = feld.nextElementSibling as HTMLLabelElement;
    expect(label.tagName).toBe("LABEL");
    expect(label.htmlFor).toBe(feld.id);
    expect(readFileSync("src/index.css", "utf-8")).toMatch(/\.foto-feld:focus-visible \+ label\s*\{[^}]*outline:\s*2px/);
  });

  it("B-1322 Fund 6: ein Foto über 10 MB sperrt die Abgabe und sagt warum", () => {
    // Rot, wenn das zu große Foto erst nach dem Upload auffällt (der Server antwortete mit einem rohen 413) oder nicht
    // erkennbar ist, welches es ist.
    zeige([hw({ id: 7 })]);
    const gross = bild("gross.jpg");
    Object.defineProperty(gross, "size", { value: 10 * 1024 * 1024 + 1 });
    waehle(bild("klein.jpg"), gross);
    expect((screen.getByRole("button", { name: /^Abgeben: / }) as HTMLButtonElement).disabled).toBe(true);
    expect(screen.getByRole("alert").textContent).toContain("größer als 10 MB");
    expect(screen.getByRole("button", { name: "Foto 1 entfernen" }).textContent).not.toContain("zu groß");
    expect(screen.getByRole("button", { name: "Foto 2 entfernen, es ist zu groß" }).textContent).toContain("Foto 2 – zu groß");
    fireEvent.click(screen.getByRole("button", { name: "Foto 2 entfernen, es ist zu groß" }));
    expect((screen.getByRole("button", { name: /^Abgeben: / }) as HTMLButtonElement).disabled).toBe(false);
  });

  it("B-761 Entscheidung 9: eine Hausaufgabe aus der Schule erledigt ein Tipp, ohne Foto", async () => {
    // Rot, wenn die Schul-Hausaufgabe den Foto-Knopf zeigt, „Ja, erledigt“ fehlt oder die Foto-Abgabe statt der Bestätigung ruft.
    confirm.mockResolvedValue(hw({ id: 7, status: "Done", fromSchool: true }));
    const onDone = zeige([hw({ id: 7, fromSchool: true })]);
    expect(screen.queryByText(/Foto vom Heft/)).toBeNull();
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: /^Ja, erledigt: / })); });
    expect(confirm).toHaveBeenCalledWith(7);
    expect(submit).not.toHaveBeenCalled();
    expect(onDone).toHaveBeenCalled();
  });

  it("B-761 Entscheidung 9: die erledigte Schul-Hausaufgabe sagt „erledigt“, nicht „Papa schaut drauf“", () => {
    // Rot, wenn „Done“ in die Foto-Abgabe fällt oder als Abgabe an Papa erscheint.
    zeige([hw({ id: 7, status: "Done", fromSchool: true }), hw({ id: 8, subjectName: "Latein", status: "Open" })]);
    expect(screen.getByText("✓ erledigt")).toBeTruthy();
    expect(screen.queryByText(/Papa schaut drauf/)).toBeNull();
    // Die Hausaufgabe vom Vater daneben behält die Foto-Abgabe.
    expect(screen.getByText(/Foto vom Heft/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: /^Ja, erledigt: / })).toBeNull();
  });

  it("B-1442: in der Ansicht als Kind bleibt „Ja, erledigt“ gesperrt", async () => {
    // Rot, wenn die Bestätigung die Sperre der Ansicht nicht trägt – der Vater erledigte sonst die Hausaufgabe seines Kindes.
    const { AnsichtAlsKindProvider } = await import("./AnsichtAlsKind");
    render(<AuthProvider><AnsichtAlsKindProvider value={true}>
      <HausaufgabenAnzeige onDone={vi.fn()} rows={[hw({ id: 7, fromSchool: true })]} />
    </AnsichtAlsKindProvider></AuthProvider>);
    expect((screen.getByRole("button", { name: /^Ja, erledigt: / }) as HTMLButtonElement).disabled).toBe(true);
  });

  it("B-761: bei zwei Fächern trägt jeder Knopf Fach und Frist im Namen", async () => {
    // Rot, wenn ein Knopf nur „Ja, erledigt“, „Abgeben“ oder „Foto vom Heft“ heißt – dann trügen zwei Zeilen denselben
    // Namen – oder wenn der Name die falsche Zeile nennt.
    confirm.mockResolvedValue(hw({ id: 8, status: "Done", fromSchool: true }));
    zeige([hw({ id: 7, fromSchool: true, dueOn: "2026-12-04" }), hw({ id: 8, subjectName: "Mathe", fromSchool: true, dueOn: "2026-12-04" }),
      hw({ id: 9, subjectName: "Latein", dueOn: "2026-12-05" }), hw({ id: 10, subjectName: null, text: " ", dueOn: "2026-12-05" }),
      // So stehen WebUntis-Importe ohne Pugling-Fach in der echten DB: der Schulfach-Name in der ersten Zeile.
      hw({ id: 11, subjectName: null, fromSchool: true, text: "Deutsch:\nLesen – fällig 05.12.", dueOn: "2026-12-04" }),
      hw({ id: 12, subjectName: null, fromSchool: true, text: "Physik:\nVersuch – fällig 05.12.", dueOn: "2026-12-04" })]);
    expect(screen.getByRole("button", { name: "Ja, erledigt: Englisch, fällig 4.12." })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Abgeben: Latein, fällig 5.12." })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Abgeben: Hausaufgabe, fällig 5.12." })).toBeTruthy();
    expect(screen.getByLabelText("Foto vom Heft: Latein, fällig 5.12.")).toBeTruthy();
    expect(screen.getByLabelText("Foto vom Heft: Hausaufgabe, fällig 5.12.")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Ja, erledigt: Deutsch, fällig 4.12." })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Ja, erledigt: Physik, fällig 4.12." })).toBeTruthy();
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Ja, erledigt: Mathe, fällig 4.12." })); });
    expect(confirm).toHaveBeenCalledWith(8);
  });

  it("B-763 Entscheidung 5: in einer Pause droht keine Zeile einen Malus", () => {
    // Rot, wenn die Schul-Zeile oder die Foto-Zeile „Sonst −2 Münzen“ trotz `penaltyWaived` zeigt – oder ohne es nicht mehr.
    zeige([hw({ id: 7, fromSchool: true, penaltyWaived: true }), hw({ id: 8, subjectName: "Latein", penaltyWaived: true }),
      hw({ id: 9, subjectName: "Mathe", fromSchool: true }), hw({ id: 10, subjectName: "Erdkunde" })]);
    const zeilen = screen.getAllByRole("listitem");
    expect(zeilen.map((z) => (z.textContent ?? "").includes("Sonst −2 Münzen"))).toEqual([false, false, true, true]);
  });

  it("B-1323: nach ✕ bleibt der Fokus beim Nachbarn, nach dem letzten Foto am Foto-Feld", async () => {
    // Rot, wenn der Fokus mit dem entfernten Knopf an <body> fällt.
    zeige([hw({ id: 7 })]);
    waehle(bild("a.jpg"), bild("b.jpg"));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Foto 2 entfernen" })); });
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Foto 1 entfernen" }));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Foto 1 entfernen" })); });
    expect(document.activeElement).toBe(document.querySelector("input[type=file]"));
  });
});
