import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import type { PracticeCard } from "../lib/types";
import { abgeschrieben, Lernkarte, nurAkzenteFalsch } from "./Lernkarte";
import { aufgabenform } from "./aufgabenform";

/*
 * B-598 – die Lernkarte in drei Schritten (B-686). Je Fall steht dabei, welche Änderung ihn rot macht.
 */
const KARTE = {
  itemIndex: 0, stage: 8, type: "Vocabulary", prompt: "gehen", reveal: "walk", learnCard: true, introduction: true,
  revealSpeechLang: "en", revealAudioUrl: null,
} as unknown as PracticeCard;

class Aeusserung { lang = ""; voice: unknown = null; constructor(public text: string) {} }
function stimme() {
  vi.stubGlobal("SpeechSynthesisUtterance", Aeusserung);
  vi.stubGlobal("speechSynthesis", {
    getVoices: () => [{ lang: "en-GB", name: "Daniel" }], speak: vi.fn(), cancel: vi.fn(),
    addEventListener: vi.fn(), removeEventListener: vi.fn(),
  });
}
afterEach(() => vi.unstubAllGlobals());

describe("Lernkarte", () => {
  // B-638 (Review): das aufgedeckte Wort setzt eine Formel, und keine Stimme liest LaTeX vor. Rot, wenn `→ {wort}` roh
  // rendert oder der Anhören-Knopf bei einer Formel erscheint.
  it("setzt eine Formel und bietet dann kein Anhören an", async () => {
    stimme();
    render(<Lernkarte karte={{ ...KARTE, reveal: "$x = 2$" }} gesperrt={false} onFertig={vi.fn()} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    await waitFor(() => expect(document.querySelector(".lernkarte-wort .katex")).toBeTruthy());
    expect(screen.queryByRole("button", { name: "🔊 Anhören" })).toBeNull();
  });

  // AK 2–4 im Ablauf. Rot, wenn ein Schritt fehlt, das Wort im Erinnern noch zu sehen oder zu hören ist, oder wenn
  // die Karte mehr als einen Aufruf mit beiden Ergebnissen schickte.
  it("führt vom Aufdecken übers Abschreiben zum Erinnern und schickt beide Ergebnisse auf einmal", () => {
    stimme();
    const fertig = vi.fn();
    render(<Lernkarte karte={KARTE} gesperrt={false} onFertig={fertig} />);
    expect(screen.queryByText(/walk/)).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    expect(screen.getByText("→ walk")).toBeTruthy();
    expect(screen.getByRole("button", { name: "🔊 Anhören" })).toBeTruthy();

    // Schritt 2: das Wort bleibt sichtbar und hörbar, „OK“ erst mit der richtigen Abschrift.
    const kopie = screen.getByLabelText("Schreib es ab");
    const ok = () => screen.getByRole("button", { name: "OK" }) as HTMLButtonElement;
    fireEvent.change(kopie, { target: { value: "wakl" } });
    expect(ok().disabled).toBe(true);
    fireEvent.change(kopie, { target: { value: "Walk" } });
    expect(ok().disabled).toBe(false);
    fireEvent.click(ok());

    // Schritt 3: das Wort ist weg, kein Vorlesen.
    expect(screen.queryByText("→ walk")).toBeNull();
    expect(screen.queryByRole("button", { name: "🔊 Anhören" })).toBeNull();
    fireEvent.change(screen.getByLabelText("Und jetzt aus dem Kopf"), { target: { value: "walk" } });
    fireEvent.click(ok());
    expect(fertig).toHaveBeenCalledTimes(1);
    expect(fertig).toHaveBeenCalledWith({ givenAnswer: "walk" });
  });

  // B-686: Aufdecken führt ohne Zwischenfrage direkt zum Abschreiben, und die Antwort trägt kein `wasKnown` mehr.
  // Entscheidung 8: Aufgeben schickt `null` und sagt es mit `gaveUp` – sonst wäre die Antwort am Server kein Urteil (B-433).
  // Rot, wenn die Frage „Kanntest du das Wort schon?“ wiederkäme (kein Abschreibfeld direkt nach dem Aufdecken) oder
  // die Antwort wieder ein `wasKnown` mitschickte, oder wenn Aufgeben das `gaveUp` vergäße (das Wort käme nicht wieder).
  it("geht vom Aufdecken direkt zum Abschreiben, und Aufgeben schickt keine Antwort", () => {
    const fertig = vi.fn();
    render(<Lernkarte karte={KARTE} gesperrt={false} onFertig={fertig} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    expect(screen.queryByText(/Kanntest du/)).toBeNull();
    fireEvent.change(screen.getByLabelText("Schreib es ab"), { target: { value: "walk" } });
    fireEvent.click(screen.getByRole("button", { name: "OK" }));

    fireEvent.click(screen.getByRole("button", { name: "Später nochmal" }));
    expect(fertig).toHaveBeenCalledWith({ givenAnswer: null, gaveUp: true });
  });

  // Entscheidung 5. Rot, wenn die Abschrift strenger prüfte als der Server (Großbuchstabe, typografischer Apostroph,
  // Schlusspunkt) oder lascher (ein anderes Wort).
  it("prüft die Abschrift nach den Regeln des Servers", () => {
    expect(abgeschrieben("Walk", "walk")).toBe(true);
    expect(abgeschrieben("don’t", "don't")).toBe(true);
    expect(abgeschrieben("la gare.", "la gare")).toBe(true);
    expect(abgeschrieben("talk", "walk")).toBe(false);
    expect(abgeschrieben("  ", "walk")).toBe(false);
    // Klammerteile einzeln weglassbar wie am Server (B-462). Rot, wenn die Klammern wieder exakt verlangt werden.
    expect(abgeschrieben("folk", "folk (pl) (infml)")).toBe(true);
    expect(abgeschrieben("folk pl", "folk (pl) (infml)")).toBe(true);
    expect(abgeschrieben("folk (pl) (infml)", "folk (pl) (infml)")).toBe(true);
    expect(abgeschrieben("reply to", "(to) reply (to)")).toBe(true);
    // Der Klammertext allein und ein Tippfehler im Kürzel bleiben falsch. Rot, wenn Klammern beliebig abgeschnitten werden.
    expect(abgeschrieben("pl", "folk (pl) (infml)")).toBe(false);
    expect(abgeschrieben("folk (pl) (inform)", "folk (pl) (infml)")).toBe(false);
  });

  // Rot, wenn die Lernkarte als Selbsteinschätzung erschiene (sie bringt `reveal` mit) – dann gäbe es „Gewusst?“
  // statt der Lernkarten-Schritte, und die Anweisung sagte „Weißt du es?“.
  it("hat ihre eigene Form und Anweisung", () => {
    const form = aufgabenform(KARTE, false);
    expect([form.antwort, form.anweisung]).toEqual(["lernkarte", "lektion.learn"]);
  });
});

describe("Lernkarte – leichter schalten (B-643)", () => {
  // Bis zum Erinnern durchspielen, dann steht das Erinnern-Feld.
  function bisZumErinnern() {
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    fireEvent.change(screen.getByLabelText("Schreib es ab"), { target: { value: "walk" } });
    fireEvent.click(screen.getByRole("button", { name: "OK" }));
  }

  // AK 1: der Knopf steht nur, wo der Server ihn anbietet, und erst im Erinnern. Rot, wenn das Frontend ihn selbst
  // zeigte (ohne `canEase`) oder schon beim Aufdecken – dort hieße leichter, das Wort zu verstecken, das es gerade lernt.
  it("zeigt „Mach's mir leichter“ nur im Erinnern und nur mit canEase", () => {
    const leichter = vi.fn();
    const { rerender } = render(<Lernkarte karte={{ ...KARTE, canEase: true }} gesperrt={false} onFertig={vi.fn()} onLeichter={leichter} />);
    const knopf = () => screen.queryByRole("button", { name: "Mach's mir leichter" });
    expect(knopf()).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    expect(knopf()).toBeNull();
    fireEvent.change(screen.getByLabelText("Schreib es ab"), { target: { value: "walk" } });
    fireEvent.click(screen.getByRole("button", { name: "OK" }));
    expect(knopf()).toBeTruthy();

    rerender(<Lernkarte karte={KARTE} gesperrt={false} onFertig={vi.fn()} onLeichter={leichter} />);
    expect(knopf()).toBeNull();
    rerender(<Lernkarte karte={{ ...KARTE, canEase: true }} gesperrt={false} onFertig={vi.fn()} onLeichter={leichter} />);
    fireEvent.click(screen.getByRole("button", { name: "Mach's mir leichter" }));
    expect(leichter).toHaveBeenCalledTimes(1);
  });

  // AK 1 + 2: die leichtere Form kommt vom Server (`eased`, hier Kästchen) und ersetzt das freie Feld; die Karte bleibt im
  // Erinnern, die Antwort geht wie jede andere an den Server. Rot, wenn die Karte nach dem Schalten von vorn begänne oder
  // das freie Feld stehen bliebe.
  it("spielt die leichtere Form des Servers im Erinnern", () => {
    const fertig = vi.fn();
    const { rerender } = render(<Lernkarte karte={{ ...KARTE, canEase: true }} gesperrt={false} onFertig={fertig} onLeichter={vi.fn()} />);
    bisZumErinnern();
    const kaesten = { ...KARTE, stage: 3, reveal: null, eased: true, canEase: true, answerLength: 4, answerPattern: "____" } as PracticeCard;
    rerender(<Lernkarte karte={kaesten} gesperrt={false} onFertig={fertig} onLeichter={vi.fn()} />);

    expect(screen.queryByRole("button", { name: "Aufdecken" })).toBeNull();
    expect(document.querySelectorAll(".letterboxes input")).toHaveLength(4);
    expect(document.getElementById("lernkarte-erinnern")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Später nochmal" }));
    expect(fertig).toHaveBeenCalledWith({ givenAnswer: null, gaveUp: true });
  });

  // B-1720: scheitert das Leichterschalten, gibt der Aufrufer dem Knopf den Fokus zurück – er muss ihn kennen. Rot, wenn einer
  // der beiden „Leichter“-Knöpfe (freies Feld, schon leichtere Form) ihn nicht durchreicht.
  it("reicht den gedrückten Knopf an onLeichter, in beiden Formen", () => {
    const leichter = vi.fn();
    const { rerender } = render(<Lernkarte karte={{ ...KARTE, canEase: true }} gesperrt={false} onFertig={vi.fn()} onLeichter={leichter} />);
    bisZumErinnern();
    const frei = screen.getByRole("button", { name: "Mach's mir leichter" });
    fireEvent.click(frei);
    expect(leichter).toHaveBeenLastCalledWith(frei);

    const kaesten = { ...KARTE, stage: 3, reveal: null, eased: true, canEase: true, answerLength: 4, answerPattern: "____" } as PracticeCard;
    rerender(<Lernkarte karte={kaesten} gesperrt={false} onFertig={vi.fn()} onLeichter={leichter} />);
    const leichtere = screen.getByRole("button", { name: "Mach's mir leichter" });
    fireEvent.click(leichtere);
    expect(leichter).toHaveBeenLastCalledWith(leichtere);
  });
});

describe("Lernkarte – Sonderzeichen (B-661)", () => {
  const FR = { ...KARTE, reveal: "dîner", revealSpeechLang: "fr", keyboardLang: "fr" } as unknown as PracticeCard;
  const zumAbschreiben = (karte: PracticeCard) => {
    render(<Lernkarte karte={karte} gesperrt={false} onFertig={vi.fn()} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    return screen.getByLabelText("Schreib es ab") as HTMLInputElement;
  };
  const ok = () => screen.getByRole("button", { name: "OK" }) as HTMLButtonElement;

  // Entscheidung 2. Rot, wenn „i“ statt „î“ doch „OK“ freigäbe (Toleranz) oder der Hinweis fehlte bzw. auch bei einem
  // falschen Buchstaben käme.
  it("lässt „diner“ nicht durch, sagt aber „Fast – achte auf die Akzente“", () => {
    const kopie = zumAbschreiben(FR);
    fireEvent.change(kopie, { target: { value: "diner" } });
    expect(ok().disabled).toBe(true);
    expect(screen.getByRole("status").textContent).toBe("Fast – achte auf die Akzente");

    fireEvent.change(kopie, { target: { value: "dinar" } });
    expect(screen.getByRole("status").textContent).toBe("");
  });

  // Entscheidungen 1 und 3, der eigentliche Blocker. Rot, wenn die Leiste beim Abschreiben fehlt oder ihr Zeichen nicht an
  // der Schreibmarke im Feld landet.
  it("schreibt „dîner“ über die Leiste ab, ohne dass die Tastatur ein „î“ haben muss", () => {
    const kopie = zumAbschreiben(FR);
    fireEvent.change(kopie, { target: { value: "dner" } });
    kopie.setSelectionRange(1, 1);
    fireEvent.click(screen.getByRole("button", { name: "î einsetzen" }));
    expect(kopie.value).toBe("dîner");
    expect(ok().disabled).toBe(false);
  });

  // Entscheidung 3. Rot, wenn die Wort-Ergänzung im Erinnern durchsickert – dann zeigte die Leiste dort, welche
  // Sonderzeichen die Lösung trägt – oder wenn sie beim Abschreiben fehlt.
  it("bietet die Zeichen des Wortes nur beim Abschreiben an, nicht aus dem Kopf", () => {
    const kopie = zumAbschreiben({ ...FR, reveal: "le cañon" } as unknown as PracticeCard);
    expect(screen.getByRole("button", { name: "ñ einsetzen" })).toBeTruthy();
    fireEvent.change(kopie, { target: { value: "le cañon" } });
    fireEvent.click(ok());

    expect(screen.getByLabelText("Und jetzt aus dem Kopf")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "ñ einsetzen" })).toBeNull();
    expect(screen.getByRole("button", { name: "î einsetzen" })).toBeTruthy();
  });

  it("erkennt „nur Akzente falsch“ auch mit Klammerteilen und nicht bei richtiger Abschrift", () => {
    expect(nurAkzenteFalsch("connaitre", "connaître (qn)")).toBe(true);
    expect(nurAkzenteFalsch("connaître", "connaître (qn)")).toBe(false);
    expect(nurAkzenteFalsch("conaitre", "connaître (qn)")).toBe(false);
  });
  // B-1544 AK 5 (beobachtet: Theodor, 2026-11-28, „Richtig abgeschrieben. trotzdem kann ich nicht OK drücken.“).
  // Je Zeile die Änderung, die sie rot macht.
  it("lässt ein Wort mit Auslassungszeichen so abschreiben, wie man es am Handy tippt", () => {
    const wort = "non solum …, sed etiam";
    // Rot ohne die neue Faltung in normalizeAnswer (Leerraum am „…“).
    expect(abgeschrieben("non solum..., sed etiam", wort)).toBe(true);
    // Rot ohne das freie Komma am „…“ (Entscheidung 2).
    expect(abgeschrieben("non solum … sed etiam", wort)).toBe(true);
    // Rot ohne die Form „…“ weg, Komma behalten (ohneAuslassung, erste Form).
    expect(abgeschrieben("non solum, sed etiam", wort)).toBe(true);
    // Rot ohne die Form „…“ und Komma weg (ohneAuslassung, zweite Form).
    expect(abgeschrieben("non solum sed etiam", wort)).toBe(true);
    // Rot, wenn das Auslassungszeichen beliebig viel vom Wort schluckte.
    expect(abgeschrieben("non solum", wort)).toBe(false);
    expect(abgeschrieben("sed etiam", wort)).toBe(false);
    // Ein Wort ohne „…“ bleibt beim Abschreiben wie vor B-1544: sein Schlusskomma bleibt Pflicht. Rot, wenn ohneAuslassung
    // auch ohne „…“ seine Formen bildete.
    expect(abgeschrieben("Dear Sir", "Dear Sir,")).toBe(false);
  });

  // B-1544 AK 6, Entscheidung 3: der Ausweg aus dem Abschreiben, nur mit Grund. Rot, wenn „Senden und weiter“ ohne Grund
  // frei ist, der Grund nicht beim Aufrufer ankommt, die Karte vor dem Erfolg weiterginge oder nach einem Fehler nicht
  // im Abschreiben bliebe.
  it("geht mit einem Grund aus dem Abschreiben weiter – erst nach erfolgreichem Senden", async () => {
    let scheitern = true;
    const ausweg = vi.fn(async () => { if (scheitern) throw new Error("kaputt"); });
    render(<Lernkarte karte={KARTE} gesperrt={false} onFertig={vi.fn()} onAusweg={ausweg} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    fireEvent.click(screen.getByRole("button", { name: "Klappt nicht?" }));
    // Der Fokus beim Öffnen kommt per requestAnimationFrame; erst abwarten, sonst setzte er den Fokus später selbst ins Feld
    // und die Zusicherung nach dem Fehler trüge nichts.
    await act(async () => { await new Promise((r) => requestAnimationFrame(r)); });

    const senden = () => screen.getByRole("button", { name: "Senden und weiter" }) as HTMLButtonElement;
    const feld = screen.getByLabelText("Warum klappt das Abschreiben nicht? (Pflicht)");
    expect(senden().disabled).toBe(true);
    fireEvent.change(feld, { target: { value: "   " } });
    expect(senden().disabled).toBe(true);
    fireEvent.change(feld, { target: { value: " OK bleibt grau " } });
    expect(senden().disabled).toBe(false);

    senden().focus();
    fireEvent.click(senden());
    await act(async () => {});
    expect(ausweg).toHaveBeenCalledWith("OK bleibt grau");
    expect(screen.getByLabelText("Schreib es ab")).toBeTruthy();
    expect(screen.queryByLabelText("Und jetzt aus dem Kopf")).toBeNull();

    // Review: nach dem Fehler steht der Fokus wieder im Feld. Rot ohne das Zurücksetzen nach `run`.
    expect(document.activeElement).toBe(feld);

    scheitern = false;
    fireEvent.click(senden());
    await act(async () => {});
    expect(ausweg).toHaveBeenCalledTimes(2);
    expect(screen.getByLabelText("Und jetzt aus dem Kopf")).toBeTruthy();
    expect(screen.queryByLabelText("Schreib es ab")).toBeNull();
  });

  // Review: wer den Ausweg aus Versehen öffnet, kommt zurück, und der Fokus steht wieder auf dem Knopf. Rot ohne
  // „Abbrechen“ oder wenn der Knopf nicht `aria-expanded` meldet.
  it("schließt den Ausweg mit Abbrechen wieder", async () => {
    render(<Lernkarte karte={KARTE} gesperrt={false} onFertig={vi.fn()} onAusweg={vi.fn(async () => {})} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    const knopf = screen.getByRole("button", { name: "Klappt nicht?" });
    expect(knopf.getAttribute("aria-expanded")).toBe("false");
    fireEvent.click(knopf);
    expect(knopf.getAttribute("aria-expanded")).toBe("true");
    fireEvent.click(screen.getByRole("button", { name: "Abbrechen" }));
    expect(screen.queryByLabelText("Warum klappt das Abschreiben nicht? (Pflicht)")).toBeNull();
    await waitFor(() => expect(document.activeElement).toBe(knopf));
    expect(screen.getByLabelText("Schreib es ab")).toBeTruthy();
  });

  // Review (B-1544): eine gehaltene Leertaste darf den Tab nicht einfrieren. Rot, wenn die Faltung am Auslassungszeichen
  // auf dem rohen Leerraum liefe (kubisches Backtracking im Browser; gemessen 2026-12-04 in Node: 2000 Leerzeichen 1,2 s,
  // 3000 Leerzeichen 3,9 s).
  it("prüft eine lange Leerzeichenfolge ohne Rechenzeit", () => {
    const start = performance.now();
    expect(abgeschrieben("a" + " ".repeat(3000) + "b", "a b")).toBe(true);
    expect(performance.now() - start).toBeLessThan(1000);
  });

  // Ohne `onAusweg` (keine Position zum Melden) gibt es keinen Ausweg. Rot, wenn der Knopf ohne Empfänger erschiene.
  it("zeigt den Ausweg nur, wenn jemand den Grund annimmt", () => {
    render(<Lernkarte karte={KARTE} gesperrt={false} onFertig={vi.fn()} />);
    fireEvent.click(screen.getByRole("button", { name: "Aufdecken" }));
    expect(screen.queryByRole("button", { name: "Klappt nicht?" })).toBeNull();
  });
});
