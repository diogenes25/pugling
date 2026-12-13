import { act, fireEvent, render, screen } from "@testing-library/react";
import { StrictMode } from "react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { ApiError } from "../lib/api";
import { DEFAULT_SKIN } from "../lib/skins";
import { ProbeErgebnis, SohnProbe } from "./SohnProbe";
import type { ProbeResult, ProbeRunResponse } from "../lib/types";

const { startProbe, answerProbe, submitProbe } = vi.hoisted(() => ({ startProbe: vi.fn(), answerProbe: vi.fn(), submitProbe: vi.fn() }));
vi.mock("./SohnApp", async () => {
  const { DEFAULT_SKIN: skin } = await import("../lib/skins");
  return { useSohn: () => ({ childId: 7, skin }) };
});
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return { ...original, api: { ...original.api, startProbe, answerProbe, submitProbe } };
});

const ergebnis = (over: Partial<ProbeResult>): ProbeResult => ({
  runId: 1, classTestId: 2, day: "2026-12-12", total: 4, correct: 3, percent: 75, forecastGrade: 3, countsForDay: true,
  outcomes: [
    { cardId: 1, exerciseTitle: "Unit 1", prompt: "Apfel", expected: "apple", givenAnswer: "aple", wasCorrect: false, gapIndex: null },
    { cardId: 2, exerciseTitle: "Unit 1", prompt: "Birne", expected: "pear", givenAnswer: "pear", wasCorrect: true, gapIndex: null },
  ],
  ...over,
});

/*
 * B-1751 – das Ergebnis der Probeklausur. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Probeklausur-Ergebnis", () => {
  it("nennt die Note ausdrücklich als Prognose, dazu Treffer und Prozent", () => {
    // AK 3. Rot, wenn die Note ohne „Prognose“ steht (sie sähe aus wie eine echte) oder Prozent/Treffer fehlen.
    render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("Prognose: Note 3")).toBeTruthy();
    expect(screen.getByText("3 von 4 richtig (75 %)")).toBeTruthy();
  });

  it("zeigt jede Frage mit der Lösung", () => {
    // AK 3. Rot, wenn falsche Antworten ohne die erwartete Lösung erscheinen.
    const { container } = render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("apple");
    expect(container.textContent).toContain("aple");
  });

  it("sagt, ob die Runde die Prognose des Tages ist oder freies Üben", () => {
    // B-249: nur die erste Runde des Tages zählt. Rot, wenn beide Fälle denselben Satz zeigen.
    const { rerender, container } = render(<ProbeErgebnis result={ergebnis({})} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("Das ist deine Prognose für heute");
    rerender(<ProbeErgebnis result={ergebnis({ countsForDay: false })} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(container.textContent).toContain("diese hier war zum Üben");
    expect(container.textContent).not.toContain("Das ist deine Prognose für heute");
  });

  it("zeigt ohne gewertete Frage keine Note, auch keine Sechs", () => {
    // B-1750 Review 2: alle Übungen seit dem Start geändert → percent/forecastGrade null. Rot, wenn der Titel dann
    // „Prognose: Note …“ zeigt oder ein Prozentwert erscheint.
    const { container } = render(<ProbeErgebnis onZurueck={() => {}} skin={DEFAULT_SKIN}
      result={ergebnis({ total: 0, correct: 0, percent: null, forecastGrade: null, countsForDay: false, outcomes: [] })} />);
    expect(screen.getByText("Diese Probe ließ sich nicht werten – die Aufgaben wurden inzwischen geändert. Schreib einfach eine neue.")).toBeTruthy();
    expect(container.textContent).not.toContain("Prognose: Note");
    expect(container.textContent).not.toContain("%");
  });

  it("sagt bei einer Arbeit ohne prüfbaren Stoff einen Satz über die Klassenarbeit", async () => {
    // B-1751 AK 4 und Review 1: `no_checkable_content` spricht sonst von „dieser Übung“. Rot, wenn der geteilte Text steht.
    startProbe.mockRejectedValue(new ApiError(400, "no checkable", undefined, "no_checkable_content"));
    render(<MemoryRouter initialEntries={["/sohn/probe/11"]}>
      <Routes><Route path="/sohn/probe/:classTestId" element={<SohnProbe />} /></Routes>
    </MemoryRouter>);
    await act(async () => {});
    expect(startProbe).toHaveBeenCalledWith(7, 11);
    expect(screen.getByRole("alert").textContent).toBe("In dieser Klassenarbeit gibt es nichts, was sich als Probe abfragen lässt.");
  });
});

const offen: ProbeRunResponse = {
  runId: 5, classTestId: 11, day: "2026-12-12", total: 1, answered: 0,
  card: { cardId: 21, order: 0, exerciseTitle: "Unit 1", stage: 4, card: { itemIndex: 0, prompt: "Hund", coinsPerHit: 0, answerLength: null } },
} as unknown as ProbeRunResponse;

// Unter StrictMode wie `main.tsx`: erst der doppelte Effektlauf zeigt, ob das Start-Gate hält (frontend/CLAUDE.md, B-650).
const probeSeite = () => render(<StrictMode><MemoryRouter initialEntries={["/sohn/probe/11"]}>
  <Routes><Route path="/sohn/probe/:classTestId" element={<SohnProbe />} /></Routes>
</MemoryRouter></StrictMode>);

/*
 * B-1774 AK 3: jeder der drei Schreibwege (Start, Antwort, Abgabe) zeigt seinen Fehler als Kasten mit Fokus statt der
 * Karte. Die Fälle standen vor dem Umbau grün und tragen, dass er kein Verhalten ändert.
 */
describe("Probeklausur – Fehlerkasten", () => {
  beforeEach(() => { startProbe.mockReset(); answerProbe.mockReset(); submitProbe.mockReset(); });

  // Review Sprint 221 (🟡), Absichtserklärung: unter StrictMode geht genau ein Start-POST. Gemessen 2026-12-12: das Ref-Gate
  // `started` allein zu entfernen bleibt grün – die Sperre von `useAction` verwirft den zweiten Lauf schon; rot erst, wenn
  // beide fallen (Mutanten M9/M10, Nachtlauf b).
  it("startet unter StrictMode genau einmal", async () => {
    startProbe.mockResolvedValue(offen);
    probeSeite();
    expect(await screen.findByRole("textbox")).toBeTruthy();
    expect(startProbe).toHaveBeenCalledTimes(1);
  });

  // Rot, wenn ein gescheiterter Start den Kasten ohne Fokus zeigt (der Screenreader hörte den Fehler nicht als Ziel).
  it("fokussiert den Kasten nach einem gescheiterten Start", async () => {
    startProbe.mockRejectedValue(new ApiError(409, "stale", undefined, "probe_stale"));
    probeSeite();
    await act(async () => {});
    const kasten = screen.getByRole("alert");
    expect(kasten.textContent).toBe("Diese Probeklausur ist von gestern. Starte an der Klassenarbeit eine neue.");
    expect(document.activeElement).toBe(kasten);
    expect(screen.getByRole("button", { name: "Zur Startseite" })).toBeTruthy();
  });

  // Rot, wenn eine abgewiesene Antwort die Karte stehen lässt (das Kind tippte gegen eine Runde, die der Server nicht nimmt)
  // oder der Kasten den Fokus nicht bekommt.
  it("zeigt eine abgewiesene Antwort als Kasten mit Fokus statt der Karte", async () => {
    startProbe.mockResolvedValue(offen);
    answerProbe.mockRejectedValue(new ApiError(409, "out of order", undefined, "probe_out_of_order"));
    probeSeite();
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    const kasten = await screen.findByRole("alert");
    expect(kasten.textContent).toBe("Diese Frage ist schon beantwortet – die Probeklausur fragt eine nach der anderen.");
    expect(document.activeElement).toBe(kasten);
    expect(screen.queryByRole("textbox")).toBeNull();
    expect(answerProbe).toHaveBeenCalledWith(7, 11, 5, { cardId: 21, givenAnswer: "dog", givenParts: null });
  });

  // Rot, wenn eine abgewiesene Abgabe beim „Wird abgegeben …“ hängen bleibt statt den Grund zu nennen.
  it("zeigt eine abgewiesene Abgabe als Kasten mit Fokus", async () => {
    startProbe.mockResolvedValue({ ...offen, answered: 1, card: null });
    submitProbe.mockRejectedValue(new ApiError(409, "incomplete", undefined, "probe_incomplete"));
    probeSeite();
    const kasten = await screen.findByRole("alert");
    expect(kasten.textContent).toBe("Es sind noch Fragen offen – erst alle beantworten, dann abgeben.");
    expect(document.activeElement).toBe(kasten);
    expect(submitProbe).toHaveBeenCalledWith(7, 11, 5);
  });
});

/*
 * B-1790: nach einem Start, der vorübergehend scheiterte (Netz weg, 5xx, 408, 429), bietet der Kasten „Nochmal
 * versuchen“ an; nach einer fachlichen Absage und an Antwort oder Abgabe nicht. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Probeklausur – nochmal versuchen (B-1790)", () => {
  beforeEach(() => { startProbe.mockReset(); answerProbe.mockReset(); submitProbe.mockReset(); });
  const NOCHMAL = { name: "Nochmal versuchen" };

  // Entscheidung 1+3, unter StrictMode. Rot, wenn der Knopf fehlt, keinen zweiten Start schickt, die Runde danach nicht
  // zeigt oder ein Doppelklick zwei Starts schickt.
  it("startet nach einem Netzfehler auf Knopfdruck noch einmal und spielt die Runde", async () => {
    startProbe.mockRejectedValueOnce(new TypeError("Failed to fetch")).mockResolvedValueOnce(offen);
    probeSeite();
    const knopf = await screen.findByRole("button", NOCHMAL);
    await act(async () => { fireEvent.click(knopf); fireEvent.click(knopf); });
    expect(await screen.findByRole("textbox")).toBeTruthy();
    expect(startProbe).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole("alert")).toBeNull();
  });

  // Rot, wenn ein zweites Scheitern den Kasten ohne Fokus oder ohne Knopf zurücklässt.
  it("fängt ein zweites Scheitern wieder mit Kasten, Fokus und Knopf", async () => {
    startProbe.mockRejectedValue(new ApiError(503, "unavailable"));
    probeSeite();
    fireEvent.click(await screen.findByRole("button", NOCHMAL));
    await act(async () => {});
    expect(startProbe).toHaveBeenCalledTimes(2);
    expect(document.activeElement).toBe(screen.getByRole("alert"));
    expect(screen.getByRole("button", NOCHMAL)).toBeTruthy();
  });

  // Entscheidung 1. Rot, wenn eine fachliche Absage den Knopf zeigt – das Kind bekäme dieselbe Absage in der Schleife.
  it("bietet nach einer fachlichen Absage keinen neuen Versuch an", async () => {
    startProbe.mockRejectedValue(new ApiError(400, "no checkable", undefined, "no_checkable_content"));
    probeSeite();
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
    expect(screen.getByRole("button", { name: "Zur Startseite" })).toBeTruthy();
  });

  // Entscheidung 2, nach einem geglückten neuen Versuch. Rot, wenn der Knopf aus dem gescheiterten Start an der
  // abgewiesenen Antwort stehen bleibt.
  it("bietet nach geglücktem neuem Versuch an der Antwort keinen Start mehr an", async () => {
    startProbe.mockRejectedValueOnce(new TypeError("Failed to fetch")).mockResolvedValueOnce(offen);
    answerProbe.mockRejectedValue(new ApiError(409, "out of order", undefined, "probe_out_of_order"));
    probeSeite();
    fireEvent.click(await screen.findByRole("button", NOCHMAL));
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
  });

  // Entscheidung 2. Rot, wenn eine an der Antwort gescheiterte Runde den Start-Knopf anbietet.
  it("bietet an der Antwort keinen neuen Versuch an, auch nicht nach einem Netzfehler", async () => {
    startProbe.mockResolvedValue(offen);
    answerProbe.mockRejectedValue(new TypeError("Failed to fetch"));
    probeSeite();
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
  });
});
