import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import {
  BereitschaftZeile, ClassTestManager, FensterEditor, PrognoseZelle, RepeatPanel, SchluesselEditor, VorbereitungsZelle, abstandText,
  prognoseAbstand, schluesselGueltig, schluesselWerte,
} from "./VaterClassTests";
import type { ClassTestReadiness, KlassenarbeitRepeat, KlassenarbeitResponse } from "../lib/types";

/*
 * B-496: „keine schwach benotete Arbeit" ist auch die Antwort für ein Kind ganz ohne bewertete Arbeit. Der Leerfall darf
 * darum kein Erfolg sein. Rot, wenn er wieder 👍 bzw. „nichts nachzuholen" sagt.
 */
const state = (data: KlassenarbeitRepeat) =>
  ({ data, loading: false, error: null, showPlaceholder: false, stale: false, reload: () => {} });

describe("Wiederholen aus Klassenarbeiten – leer", () => {
  it("meldet keinen Erfolg", () => {
    render(<RepeatPanel repeat={state({ minBadGrade: 4, sources: [] } as unknown as KlassenarbeitRepeat)} />);
    // Der genaue neutrale Satz (B-507): ein Ausschluss zweier Erfolgswörter ließe jedes dritte durch.
    expect(screen.getByText("Keine Arbeit mit Note ≥ 4.0 – aus Klassenarbeiten ist nichts zu wiederholen.")).toBeTruthy();
  });
});

/*
 * B-380: Titel und Termin einer neuen Klassenarbeit sind Pflicht. Leer ist „Planen" gesperrt, beide Labels sagen
 * „(Pflicht)", Enter bleibt stumm. Gefälscht werden die Abrufe des Bausteins, nicht das `fetch`.
 */
describe("Klassenarbeit planen – Pflichtfelder (B-380)", () => {
  afterEach(() => vi.restoreAllMocks());
  const zeige = async () => {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [], total: 0 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    const view = render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    return view;
  };

  // AK 1, beide Zeilen. Rot, wenn am Knopf `|| !form.title.trim()` oder `|| !form.scheduledDate` fehlt.
  it("sperrt „Planen“, bis Titel und Termin gesetzt sind", async () => {
    await zeige();
    const knopf = screen.getByRole("button", { name: "Planen" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText("Titel (Pflicht)"), { target: { value: "Vokabeltest" } });
    expect(knopf.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText("Termin (Pflicht)"), { target: { value: "2026-12-01" } });
    expect(knopf.disabled).toBe(false);
    fireEvent.change(screen.getByLabelText("Titel (Pflicht)"), { target: { value: " " } });
    expect(knopf.disabled).toBe(true);
  });

  // AK 1. Rot, wenn eine `fail`-Zeile zurückkommt („Titel nötig." / „Termin nötig.") oder trotzdem angelegt wird.
  it("schickt nach Enter ohne Pflichtwerte nichts und meldet nichts", async () => {
    const anlegen = vi.spyOn(api, "createClassTest");
    const { container } = await zeige();
    fireEvent.change(screen.getByLabelText("Titel (Pflicht)"), { target: { value: "Vokabeltest" } });
    fireEvent.submit(container.querySelector("form")!);
    expect(anlegen).not.toHaveBeenCalled();
    expect(screen.queryByText(/nötig/)).toBeNull();
  });
});

/*
 * B-757: das Vorbereitungs-Fenster im Dialog. Die Zahl „etwa N Karten je Tag“ kommt vom Server; leer heißt Standard, 0 aus.
 * Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Vorbereitungs-Fenster (B-757)", () => {
  afterEach(() => vi.restoreAllMocks());
  const arbeit = (over: Partial<KlassenarbeitResponse>): KlassenarbeitResponse => ({
    id: 5, childId: 1, subjectId: 3, subjectName: "Englisch", title: "Vokabeltest", topic: null, scheduledDate: "2026-12-01",
    status: "Planned", grade: null, gradeComment: null, directExerciseCount: 2, tags: [], createdAt: "2026-11-23T10:00:00Z",
    prepWindowDays: null, prepWindowDefault: 7, prepCardsPerDay: 4, prepBlockedReason: null, prepNotExecutableCount: 0,
    probeForecastGrade: null, probeDays: 0, gradeThresholds: null, gradeThresholdsDefault: [92, 81, 67, 50, 30], ...over,
  } as KlassenarbeitResponse);

  // AK 1 (Anlegen). Rot, wenn das Formular `prepWindowDays` nicht schickt oder ein leeres Feld als 0 schickt.
  it("schickt das Fenster beim Anlegen – leer als Standard, 0 als aus", async () => {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [], total: 0 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    const anlegen = vi.spyOn(api, "createClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    const planen = async (fenster: string) => {
      fireEvent.change(screen.getByLabelText("Titel (Pflicht)"), { target: { value: "Vokabeltest" } });
      fireEvent.change(screen.getByLabelText("Termin (Pflicht)"), { target: { value: "2026-12-01" } });
      fireEvent.change(screen.getByLabelText("Vorbereitung (Tage)"), { target: { value: fenster } });
      await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Planen" })); });
    };
    await planen("");
    expect(anlegen.mock.calls[0][0]).toMatchObject({ prepWindowDays: null });
    await planen("0");
    expect(anlegen.mock.calls[1][0]).toMatchObject({ prepWindowDays: 0 });
    await planen("3");
    expect(anlegen.mock.calls[2][0]).toMatchObject({ prepWindowDays: 3 });
  });

  // AK 2. Rot, wenn die Zelle selbst rechnet (Zahl ≠ Server) oder bei Fenster 0 bzw. nicht geplanter Arbeit eine Zahl zeigt.
  it("zeigt die Zahl des Servers, bei Fenster 0 und nicht geplanten Arbeiten keine", () => {
    const { rerender, container } = render(<VorbereitungsZelle k={arbeit({ prepCardsPerDay: 4 })} />);
    expect(container.textContent).toContain("etwa 4 Karten je Tag");
    expect(container.textContent).toContain("7 Tage (Standard)");
    rerender(<VorbereitungsZelle k={arbeit({ prepWindowDays: 0, prepCardsPerDay: null })} />);
    expect(container.textContent).toBe("aus");
    // B-943: mit einer Zahl im Datensatz – sonst bleibt „Karten“ auch ohne die Statusprüfung fern.
    rerender(<VorbereitungsZelle k={arbeit({ status: "Written", prepCardsPerDay: 4 })} />);
    expect(container.textContent).toBe("–");
    rerender(<VorbereitungsZelle k={arbeit({ status: "Cancelled", prepCardsPerDay: 4 })} />);
    expect(container.textContent).toBe("–");
  });

  // B-941 AK 5. Rot, wenn der Hinweis fehlt oder bei 0 erscheint.
  it("nennt ausgelassene Übungen ohne Ausführ-Recht – und nur, wenn es welche gibt", () => {
    const { rerender, container } = render(<VorbereitungsZelle k={arbeit({ prepNotExecutableCount: 2 })} />);
    expect(container.textContent).toContain("2 Übungen ohne Ausführ-Recht ausgelassen");
    rerender(<VorbereitungsZelle k={arbeit({ prepNotExecutableCount: 1 })} />);
    expect(container.textContent).toContain("1 Übung ohne Ausführ-Recht ausgelassen");
    rerender(<VorbereitungsZelle k={arbeit({ prepNotExecutableCount: 0 })} />);
    expect(container.textContent).not.toMatch(/ausgelassen/);
  });

  // AK 3. Rot, wenn der Grund fehlt oder bei vorhandener Pflicht ein Grund steht.
  it("nennt den Grund, wenn keine Pflicht entsteht – und nur dann", () => {
    const { rerender, container } = render(<VorbereitungsZelle k={arbeit({ prepBlockedReason: "no_active_plan", prepCardsPerDay: null })} />);
    expect(container.textContent).toBe("keine Pflicht: kein aktiver Plan im Fach");
    rerender(<VorbereitungsZelle k={arbeit({ subjectId: null, prepBlockedReason: "no_subject", prepCardsPerDay: null })} />);
    expect(container.textContent).toBe("keine Pflicht: die Arbeit hat kein Fach");
    rerender(<VorbereitungsZelle k={arbeit({ prepBlockedReason: "no_exercises", prepCardsPerDay: 0 })} />);
    expect(container.textContent).toBe("noch keine Übungen zugewiesen");
    rerender(<VorbereitungsZelle k={arbeit({})} />);
    expect(container.textContent).not.toMatch(/keine Pflicht/);
  });

  // AK 1 (Ändern) und AK 4. Rot, wenn das Feld den gespeicherten Wert nicht zeigt, ein leeres Feld nichts zurücksetzt
  // (kein `clearPrepWindow`) oder eine Zahl ohne `prepWindowDays` gesendet wird.
  it("zeigt den gespeicherten Wert, speichert eine Zahl und setzt leer auf den Standard zurück", async () => {
    const aendern = vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><FensterEditor k={arbeit({ prepWindowDays: 5 })} onSaved={() => {}} /></AuthProvider>);
    const feld = screen.getByPlaceholderText("Standard 7") as HTMLInputElement;
    expect(feld.value).toBe("5");
    fireEvent.change(feld, { target: { value: "3" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Fenster speichern" })); });
    expect(aendern).toHaveBeenLastCalledWith(5, { prepWindowDays: 3 });
    fireEvent.change(feld, { target: { value: "" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Fenster speichern" })); });
    expect(aendern).toHaveBeenLastCalledWith(5, { clearPrepWindow: true });
  });

  // B-1577. Rot, wenn das Feld nach einem Neuladen mit anderem Serverwert beim alten bleibt (erwartet 9, bisher 5) – und
  // wenn dasselbe Neuladen eine halb getippte Eingabe überschreibt.
  it("zieht ein geändertes Fenster nach, lässt eine Eingabe bei gleichem Wert aber stehen", () => {
    const view = (k: ReturnType<typeof arbeit>) => <AuthProvider><FensterEditor k={k} onSaved={() => {}} /></AuthProvider>;
    const { rerender } = render(view(arbeit({ prepWindowDays: 5 })));
    const feld = screen.getByPlaceholderText("Standard 7") as HTMLInputElement;
    fireEvent.change(feld, { target: { value: "4" } });
    rerender(view(arbeit({ prepWindowDays: 5 })));
    expect(feld.value).toBe("4");
    rerender(view(arbeit({ prepWindowDays: 9 })));
    expect(feld.value).toBe("9");
    rerender(view(arbeit({ prepWindowDays: null })));
    expect(feld.value).toBe("");
  });

  // AK 4, erste Hälfte. Rot, wenn das Nachtragen einer Note das Fenster mitschickt (und damit überschreiben könnte).
  it("die Note nachtragen schickt kein Fenster", async () => {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [arbeit({ prepWindowDays: 5 })], total: 1 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    const aendern = vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    fireEvent.change(screen.getByTitle("Note"), { target: { value: "2" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "OK" })); });
    expect(aendern).toHaveBeenCalledWith(5, { grade: 2, status: "Written" });
  });

  // B-942. Rot, wenn die Detailkarte den Editor am gespeicherten Wert schlüsselt: das Neuladen nach dem Speichern bringt
  // `prepWindowDays: 3` statt 5, der Editor würde neu montiert und verlöre die Meldung.
  it("die Erfolgsmeldung des Fensters übersteht das Neuladen der Detailkarte", async () => {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [arbeit({ prepWindowDays: 5 })], total: 1 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    vi.spyOn(api, "classTestPractice").mockResolvedValue({ daysUntil: 7, exercises: [] } as never);
    vi.spyOn(api, "searchExercises").mockResolvedValue({ items: [], total: 0 } as never);
    // Das Detail trägt die korrigierte Arbeit (B-3202/B-3203): ihre Abfragen gehören nicht zu diesem Fall.
    vi.spyOn(api, "classTestScans").mockResolvedValue([]);
    vi.spyOn(api, "classTestErrors").mockResolvedValue([]);
    const detail = vi.spyOn(api, "classTest")
      .mockResolvedValueOnce({ klassenarbeit: arbeit({ prepWindowDays: 5 }), assignedExercises: [] } as never)
      .mockResolvedValue({ klassenarbeit: arbeit({ prepWindowDays: 3 }), assignedExercises: [] } as never);
    vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Übungen & Vorbereiten" })); });
    fireEvent.change(screen.getByPlaceholderText("Standard 7"), { target: { value: "3" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Fenster speichern" })); });
    await act(async () => {});
    expect(detail).toHaveBeenCalledTimes(2); // das Neuladen ist wirklich passiert
    expect(screen.getByText("Vorbereitung: 3 Tage.")).toBeTruthy();
  });
});

/*
 * B-949: der Vater liest „x von y Wörtern sicher“ vom selben Endpunkt wie das Kind. Gefälscht wird der Abruf des Bausteins.
 */
describe("Bereitschaft in der Vater-Liste (B-949)", () => {
  afterEach(() => vi.restoreAllMocks());
  const arbeit = (over: Partial<KlassenarbeitResponse>): KlassenarbeitResponse => ({
    id: 7, childId: 3, status: "Planned", directExerciseCount: 1, tags: [], ...over,
  } as KlassenarbeitResponse);
  const stand = (over: Partial<ClassTestReadiness>) => ({
    classTestId: 7, exerciseCount: 2, vocabularyExerciseCount: 1, totalItems: 209, secureItems: 21, weakBelowPercent: 50, ...over,
  } as ClassTestReadiness);

  // AK 1. Rot, wenn die Zeile fehlt, andere Zahlen zeigt oder Kind und Arbeit nicht an den Endpunkt reicht.
  it("zeigt die Zahlen des Servers für eine geplante Arbeit", async () => {
    const abruf = vi.spyOn(api, "classTestReadiness").mockResolvedValue(stand({}));
    render(<AuthProvider><BereitschaftZeile k={arbeit({})} /></AuthProvider>);
    await act(async () => {});
    expect(screen.getByText("21 von 209 Wörtern sicher")).toBeTruthy();
    expect(abruf).toHaveBeenCalledWith(3, 7);
  });

  // AK 2. Rot, wenn ein Bündel ohne Vokabeln „0 von 0“ oder „null von null“ zeigt.
  it("zeigt nichts ohne Vokabeln", async () => {
    vi.spyOn(api, "classTestReadiness").mockResolvedValue(stand({ totalItems: null, secureItems: null }));
    const { container } = render(<AuthProvider><BereitschaftZeile k={arbeit({})} /></AuthProvider>);
    await act(async () => {});
    expect(container.textContent).toBe("");
  });

  // AK 3. Rot, wenn eine geschriebene oder abgesagte Arbeit abfragt oder eine Zeile zeigt.
  it("fragt bei geschriebenen und abgesagten Arbeiten nicht", async () => {
    const abruf = vi.spyOn(api, "classTestReadiness").mockResolvedValue(stand({}));
    for (const status of ["Written", "Cancelled"] as const) {
      const { container, unmount } = render(<AuthProvider><BereitschaftZeile k={arbeit({ status })} /></AuthProvider>);
      await act(async () => {});
      expect(container.textContent).toBe("");
      unmount();
    }
    expect(abruf).not.toHaveBeenCalled();
  });

  // AK 4. Rot, wenn die Zeile einen Fehler als Text (Meldung, Fehlerkasten) in die Liste bringt.
  it("lässt die Zeile nach einem Fehler weg", async () => {
    vi.spyOn(api, "classTestReadiness").mockRejectedValue(new Error("kaputt"));
    const { container } = render(<AuthProvider><BereitschaftZeile k={arbeit({})} /></AuthProvider>);
    await act(async () => {});
    expect(container.textContent).toBe("");
  });

  // Review-Fund: weist der Vater Übungen zu, lädt die Liste neu – die Zahl muss mitziehen. Rot, wenn die Abhängigkeiten das
  // Bündel nicht kennen (die Zeile bliebe beim alten Stand bzw. erschiene nie).
  it("lädt neu, wenn sich das Bündel ändert", async () => {
    const abruf = vi.spyOn(api, "classTestReadiness").mockResolvedValue(stand({}));
    const { rerender } = render(<AuthProvider><BereitschaftZeile k={arbeit({ directExerciseCount: 1, tags: [] })} /></AuthProvider>);
    await act(async () => {});
    rerender(<AuthProvider><BereitschaftZeile k={arbeit({ directExerciseCount: 2, tags: [] })} /></AuthProvider>);
    await act(async () => {});
    expect(abruf).toHaveBeenCalledTimes(2);
  });
});

/*
 * B-746: die Prognose-Stufe vom Klausurtag neben der Note. Die Zahl kommt vom Server (`predictedLevel`), der Abstand ist
 * Note minus Stufe und steht in Worten („besser“/„schlechter“). Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Prognose neben der Note (B-746)", () => {
  const arbeit = (over: Partial<KlassenarbeitResponse>): KlassenarbeitResponse => ({
    id: 7, childId: 1, subjectId: 3, subjectName: "Englisch", title: "Vokabeltest", topic: null, scheduledDate: "2026-11-20",
    status: "Written", grade: null, gradeComment: null, directExerciseCount: 0, tags: [], createdAt: "2026-11-10T10:00:00Z",
    prepWindowDays: 0, prepWindowDefault: 7, prepCardsPerDay: null, prepBlockedReason: null, prepNotExecutableCount: 0,
    predictedLevel: null, probeForecastGrade: null, probeDays: 0, gradeThresholds: null,
    gradeThresholdsDefault: [92, 81, 67, 50, 30], ...over,
  } as KlassenarbeitResponse);

  // B-1752 AK 1 / Entscheidung 1+2: mit gewerteter Probe steht ihre Note statt der Stufe, dazu die Zahl der Probetage und
  // der Abstand zur echten Note. Rot, wenn die Stufe stehen bleibt, die Probetage fehlen oder der Abstand gegen die Stufe
  // statt gegen die Probe gerechnet wird (Stufe 3 gegen Note 2 hieße „1 besser“, Probe 2 gegen Note 2 „wie erwartet“).
  it("zeigt die Probe-Note statt der Stufe, mit Probetagen und Abstand", () => {
    const { container, rerender } = render(<PrognoseZelle k={arbeit({ predictedLevel: 3, probeForecastGrade: 2, probeDays: 3, grade: 2 })} />);
    expect(container.textContent).toBe("Probe: Note 2 · aus 3 Proben · wie erwartet");
    rerender(<PrognoseZelle k={arbeit({ predictedLevel: null, probeForecastGrade: 4, probeDays: 1, grade: null })} />);
    expect(container.textContent).toBe("Probe: Note 4 · aus 1 Probe");
  });

  // B-1752 AK 2. Rot, wenn eine Zeile ohne gewertete Probe „Probe“ zeigt oder die Stufe verliert.
  it("zeigt ohne Probe weiter die Stufe", () => {
    const { container } = render(<PrognoseZelle k={arbeit({ predictedLevel: 3, probeForecastGrade: null, probeDays: 0, grade: 2.5 })} />);
    expect(container.textContent).toBe("Stufe 3 · 0,5 besser");
  });

  // AK 1, Zeile mit Schnappschuss und Note. Rot, wenn die Stufe oder der Abstand fehlt oder die Richtung kippt
  // (Stufe minus Note statt Note minus Stufe: die 2,5 gegen Stufe 3 hieße „schlechter“).
  it("zeigt Stufe und Abstand in Worten, wenn beides da ist", () => {
    const { container } = render(<PrognoseZelle k={arbeit({ predictedLevel: 3, grade: 2.5 })} />);
    expect(container.textContent).toBe("Stufe 3 · 0,5 besser");
    const schlechter = render(<PrognoseZelle k={arbeit({ predictedLevel: 2, grade: 4 })} />);
    expect(schlechter.container.textContent).toBe("Stufe 2 · 2 schlechter");
  });

  // AK 1, Zeile ohne Schnappschuss, aber mit Note. Rot, wenn eine Zeile ohne Schnappschuss eine Stufe oder eine Zahl
  // zeigt (etwa die Note selbst als Prognose oder 0).
  it("zeigt ohne Schnappschuss „keine Prognose“", () => {
    const { container } = render(<PrognoseZelle k={arbeit({ predictedLevel: null, grade: 2 })} />);
    expect(container.textContent).toBe("keine Prognose");
  });

  // B-980: eine geplante Arbeit eines Fachs, deren Tag noch nicht vorbei ist, sagt „kommt am Klausurtag“ statt „keine Prognose“.
  // Rot, wenn der Zweig fehlt (es stünde „keine Prognose“), wenn er auch eine Arbeit ohne Fach trifft (die nie eine Prognose
  // bekommt) oder wenn er eine vergangene Arbeit ohne Schnappschuss trifft (die zu Recht keine hat).
  it("sagt bei einer kommenden Arbeit „kommt am Klausurtag“, sonst „keine Prognose“", () => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-14T10:00:00Z"));
    try {
      const text = (over: Partial<KlassenarbeitResponse>) => render(<PrognoseZelle k={arbeit({ predictedLevel: null, status: "Planned", ...over })} />).container.textContent;
      expect(text({ scheduledDate: "2026-12-14" })).toBe("kommt am Klausurtag");
      expect(text({ scheduledDate: "2026-12-20" })).toBe("kommt am Klausurtag");
      expect(text({ scheduledDate: "2026-12-13" })).toBe("keine Prognose");
      expect(text({ scheduledDate: "2026-12-20", subjectId: null })).toBe("keine Prognose");
      expect(text({ scheduledDate: "2026-12-20", status: "Written" })).toBe("keine Prognose");
    } finally {
      vi.useRealTimers();
    }
  });

  // Schnappschuss ohne Note (Arbeit geschrieben, Note fehlt noch). Rot, wenn eine fehlende Note als 0 gerechnet wird
  // (es stünde „3 besser“).
  it("zeigt vor der Note nur die Stufe", () => {
    const { container } = render(<PrognoseZelle k={arbeit({ predictedLevel: 3, grade: null })} />);
    expect(container.textContent).toBe("Stufe 3");
  });

  // Gleichstand, auch nach Gleitkomma-Rest (3,04 rundet auf 0). Rot, wenn er als „0 besser“/„0 schlechter“ erscheint.
  it("nennt den Gleichstand „wie erwartet“", () => {
    expect(render(<PrognoseZelle k={arbeit({ predictedLevel: 3, grade: 3 })} />).container.textContent).toBe("Stufe 3 · wie erwartet");
    expect(abstandText(3.04 - 3)).toBe("wie erwartet");
  });

  // Rundung erst in der Anzeige, auf Zehntel und symmetrisch. Rot, wenn die Anzeige auf ganze Noten rundet (2,7 gegen 3
  // hieße „wie erwartet“) oder die Funktion bei fehlender Seite eine Zahl liefert.
  it("rechnet Note minus Stufe und rundet erst in der Anzeige", () => {
    expect(prognoseAbstand(2.7, 3)).toBeCloseTo(-0.3);
    expect(abstandText(2.7 - 3)).toBe("0,3 besser");
    expect(abstandText(2.25 - 3)).toBe("0,8 besser");
    expect(abstandText(3.75 - 3)).toBe("0,8 schlechter");
    expect(prognoseAbstand(null, 3)).toBeNull();
    expect(prognoseAbstand(2, null)).toBeNull();
  });
});

/*
 * B-1576: dieselbe Einstellung heißt überall gleich, wird überall gleich geprüft und ist nur bei geplanten Arbeiten
 * änderbar. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Vorbereitungs-Fenster aufgeräumt (B-1576)", () => {
  afterEach(() => vi.restoreAllMocks());
  const arbeit = (over: Partial<KlassenarbeitResponse>): KlassenarbeitResponse => ({
    id: 5, childId: 1, subjectId: 3, subjectName: "Englisch", title: "Vokabeltest", topic: null, scheduledDate: "2026-12-01",
    status: "Planned", grade: null, gradeComment: null, directExerciseCount: 2, tags: [], createdAt: "2026-11-23T10:00:00Z",
    prepWindowDays: null, prepWindowDefault: 7, prepCardsPerDay: 4, prepBlockedReason: null, prepNotExecutableCount: 0,
    probeForecastGrade: null, probeDays: 0, gradeThresholds: null, gradeThresholdsDefault: [92, 81, 67, 50, 30], ...over,
  } as KlassenarbeitResponse);
  async function mitDetail(k: KlassenarbeitResponse) {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [k], total: 1 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    vi.spyOn(api, "classTestReadiness").mockResolvedValue(null as never);
    vi.spyOn(api, "classTestPractice").mockResolvedValue({ daysUntil: 7, exercises: [] } as never);
    vi.spyOn(api, "searchExercises").mockResolvedValue({ items: [], total: 0 } as never);
    // Das Detail trägt die korrigierte Arbeit (B-3202/B-3203): ihre Abfragen gehören nicht zu diesem Fall.
    vi.spyOn(api, "classTestScans").mockResolvedValue([]);
    vi.spyOn(api, "classTestErrors").mockResolvedValue([]);
    vi.spyOn(api, "classTest").mockResolvedValue({ klassenarbeit: k, assignedExercises: [] } as never);
    render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Übungen & Vorbereiten" })); });
  }

  // AK 1, Beschriftung. Rot, wenn eines der Felder wieder anders heißt oder sein ⓘ verliert.
  it("beide Felder heißen gleich und tragen dieselbe Feldhilfe", async () => {
    await mitDetail(arbeit({}));
    expect(screen.getAllByLabelText("Vorbereitung (Tage)")).toHaveLength(2);
    expect(screen.getAllByRole("button", { name: "Erklärung zu „Vorbereitungs-Fenster\"" })).toHaveLength(2);
    // Den Standard nennt der Platzhalter des Editors – die Information der alten Beschriftung bleibt sichtbar.
    expect(screen.getByPlaceholderText("Standard 7")).toBeTruthy();
  });

  // AK 1, Prüfung. Rot, wenn das Anlege-Formular außerhalb 0–60 planen lässt oder 0 bzw. 60 sperrt.
  it("das Anlege-Formular prüft den Bereich wie der Editor", async () => {
    vi.spyOn(api, "classTests").mockResolvedValue({ items: [], total: 0 } as never);
    vi.spyOn(api, "subjects").mockResolvedValue([]);
    vi.spyOn(api, "classTestRepeat").mockResolvedValue({ minBadGrade: 4, sources: [] } as never);
    const anlegen = vi.spyOn(api, "createClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><ClassTestManager childId={1} /></AuthProvider>);
    await act(async () => {});
    fireEvent.change(screen.getByLabelText("Titel (Pflicht)"), { target: { value: "Vokabeltest" } });
    fireEvent.change(screen.getByLabelText("Termin (Pflicht)"), { target: { value: "2026-12-01" } });
    const planen = screen.getByRole("button", { name: "Planen" }) as HTMLButtonElement;
    for (const [wert, gesperrt] of [["61", true], ["-1", true], ["60", false], ["0", false], ["", false]] as const) {
      fireEvent.change(screen.getByLabelText("Vorbereitung (Tage)"), { target: { value: wert } });
      expect(planen.disabled, `Fenster „${wert}"`).toBe(gesperrt);
    }
    // Enter im Feld umgeht den Knopf: auch dann geht nichts hinaus.
    fireEvent.change(screen.getByLabelText("Vorbereitung (Tage)"), { target: { value: "61" } });
    await act(async () => { fireEvent.submit(planen.form!); });
    expect(anlegen).not.toHaveBeenCalled();
  });

  // AK 2. Rot, wenn die Detailkarte den Editor wieder ohne Statusprüfung zeigt.
  it.each(["Written", "Cancelled"] as const)("bei Status %s gibt es keinen Fenster-Editor", async (status) => {
    await mitDetail(arbeit({ status, grade: status === "Written" ? 2 : null }));
    expect(screen.queryByRole("button", { name: "Fenster speichern" })).toBeNull();
  });

  // Gegenprobe zu AK 2. Rot, wenn die Statusprüfung den Editor auch bei geplanten Arbeiten verschluckt.
  it("bei einer geplanten Arbeit steht der Editor", async () => {
    await mitDetail(arbeit({}));
    expect(screen.getByRole("button", { name: "Fenster speichern" })).toBeTruthy();
  });
});

/*
 * B-1753: der Notenschlüssel der Arbeit, geprüft nach derselben Regel wie am Server (`GradeKey`). Je Fall steht, welche
 * Änderung ihn rot macht.
 */
describe("Notenschlüssel je Arbeit (B-1753)", () => {
  afterEach(() => vi.restoreAllMocks());
  const arbeit = (over: Partial<KlassenarbeitResponse>): KlassenarbeitResponse => ({
    id: 9, childId: 1, subjectId: 3, subjectName: "Englisch", title: "Vokabeltest", topic: null, scheduledDate: "2026-12-20",
    status: "Planned", grade: null, gradeComment: null, directExerciseCount: 0, tags: [], createdAt: "2026-12-01T10:00:00Z",
    prepWindowDays: null, prepWindowDefault: 7, prepCardsPerDay: null, prepBlockedReason: null, prepNotExecutableCount: 0,
    predictedLevel: null, probeForecastGrade: null, probeDays: 0, gradeThresholds: null,
    gradeThresholdsDefault: [92, 81, 67, 50, 30], ...over,
  } as KlassenarbeitResponse);
  const feld = (note: number) => screen.getByLabelText(`Note ${note} ab %`) as HTMLInputElement;

  // Rot je Form, wenn die Prüfung sie durchlässt (dann schickte das Formular einen Schlüssel, den der Server ablehnt).
  it("prüft fünf streng fallende Grenzen über 0 und bis 100", () => {
    expect(schluesselGueltig(schluesselWerte(["95", "90", "80", "70", "60"]))).toBe(true);
    expect(schluesselGueltig(schluesselWerte(["95", "90", "80", "70"]))).toBe(false);
    expect(schluesselGueltig(schluesselWerte(["95", "90", "90", "70", "60"]))).toBe(false);
    expect(schluesselGueltig(schluesselWerte(["101", "90", "80", "70", "60"]))).toBe(false);
    expect(schluesselGueltig(schluesselWerte(["95", "90", "80", "70", "0"]))).toBe(false);
    expect(schluesselGueltig(schluesselWerte(["95", "90", "", "70", "60"]))).toBe(false);
    expect(schluesselWerte(["87,5", "80", "70", "60", "50"])).toEqual([87.5, 80, 70, 60, 50]);
  });

  // Entscheidung 1: vorbefüllt mit dem Standard, ein Speichern schickt die fünf Zahlen. Rot, wenn die Felder leer starten
  // oder der PATCH ein anderes Feld trägt.
  it("startet mit dem Standard und speichert die geänderten Grenzen", async () => {
    const aendern = vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    const gespeichert = vi.fn();
    render(<AuthProvider><SchluesselEditor k={arbeit({})} onSaved={gespeichert} /></AuthProvider>);
    expect([1, 2, 3, 4, 5].map((n) => feld(n).value)).toEqual(["92", "81", "67", "50", "30"]);
    expect(screen.queryByRole("button", { name: "Standard wiederherstellen" })).toBeNull();
    fireEvent.change(feld(1), { target: { value: "95" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Notenschlüssel speichern" })); });
    expect(aendern).toHaveBeenCalledWith(9, { gradeThresholds: [95, 81, 67, 50, 30] });
    expect(gespeichert).toHaveBeenCalled();
  });

  // Review Sprint 222 (🟡 2): eine Kommazahl kommt als Zahl an, ein eigener Schlüssel mit Komma steht deutsch da. Rot, wenn
  // das Feld wieder ein Zahlenfeld ist (der Browser verschluckte „87,5“) oder die Anzeige „87.5“ schreibt.
  it("nimmt eine Grenze mit Komma an und zeigt sie deutsch", async () => {
    const aendern = vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    const { unmount } = render(<AuthProvider><SchluesselEditor k={arbeit({})} onSaved={() => {}} /></AuthProvider>);
    expect(feld(1).type).toBe("text");
    fireEvent.change(feld(1), { target: { value: "87,5" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Notenschlüssel speichern" })); });
    expect(aendern).toHaveBeenCalledWith(9, { gradeThresholds: [87.5, 81, 67, 50, 30] });
    unmount();
    render(<AuthProvider><SchluesselEditor k={arbeit({ gradeThresholds: [87.5, 80, 70, 60, 50] })} onSaved={() => {}} /></AuthProvider>);
    expect(feld(1).value).toBe("87,5");
    expect(screen.getByText(/Notenschlüssel: eigener \(87,5 \/ 80/)).toBeTruthy();
  });

  // Rot, wenn ein ungültiger Schlüssel speicherbar bleibt.
  it("sperrt das Speichern bei einem ungültigen Schlüssel", () => {
    render(<AuthProvider><SchluesselEditor k={arbeit({})} onSaved={() => {}} /></AuthProvider>);
    fireEvent.change(feld(3), { target: { value: "85" } });
    expect((screen.getByRole("button", { name: "Notenschlüssel speichern" }) as HTMLButtonElement).disabled).toBe(true);
  });

  // Entscheidung 1: ein eigener Schlüssel steht in den Feldern, „Standard wiederherstellen“ schickt den Löschschalter und
  // füllt die Felder mit dem Standard. Rot, wenn der Knopf fehlt, `gradeThresholds: null` statt des Schalters schickt oder
  // die Felder den alten Schlüssel behalten.
  it("zeigt einen eigenen Schlüssel und stellt den Standard wieder her", async () => {
    const aendern = vi.spyOn(api, "updateClassTest").mockResolvedValue({} as never);
    render(<AuthProvider><SchluesselEditor k={arbeit({ gradeThresholds: [95, 90, 80, 70, 60] })} onSaved={() => {}} /></AuthProvider>);
    expect(screen.getByText(/Notenschlüssel: eigener/)).toBeTruthy();
    expect(feld(1).value).toBe("95");
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Standard wiederherstellen" })); });
    expect(aendern).toHaveBeenCalledWith(9, { clearGradeThresholds: true });
    expect(feld(1).value).toBe("92");
  });
});
