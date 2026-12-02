import { afterEach, describe, expect, it, vi } from "vitest";
import { StrictMode } from "react";
import { act, fireEvent, render, screen } from "@testing-library/react";
import { api } from "../lib/api";
import { DEFAULT_GAP_LANGS, GapDecodingEditor, decodingHoldsSolution, gapDecodingSentence, gapSolutions, type GapPair } from "./GapDecodingEditor";

/**
 * B-650: der Vorschlag fürs Ermitteln ist der Satz der Lücke mit eingesetzten Lösungen – nicht der ganze Text, sonst
 * stünden die Wörter der Nachbarsätze in der Zeile dieser Lücke.
 */
describe("gapDecodingSentence", () => {
  it("nimmt nur den Satz der Lücke und setzt die Lösungen ein", () => {
    expect(gapDecodingSentence("Tom runs {{1}}. He likes {{2}}.", 2, { 1: "home", 2: "school" })).toBe("He likes school.");
  });

  it("lässt eine Lücke ohne bekanntes Wort als Platzhalter stehen", () => {
    expect(gapDecodingSentence("Tom runs {{1}} to {{2}}.", 1, { 1: "home", 2: "  " })).toBe("Tom runs home to {{2}}.");
  });
});

const zeile: GapPair[] = [{ learningWord: "Tom", gloss: "Tom", vocabularyId: null }, { learningWord: "home", gloss: "heim", vocabularyId: null }];

function editor(props: Partial<Parameters<typeof GapDecodingEditor>[0]> = {}) {
  const all = { value: zeile, sentence: "Tom runs home.", solutions: ["home"], vocabKey: null, langs: DEFAULT_GAP_LANGS, onLangsChange: vi.fn(), onChange: vi.fn(), ...props };
  return { ...render(<GapDecodingEditor {...all} />), props: all };
}

afterEach(() => { vi.restoreAllMocks(); });

/** Review-Funde zum Formular (frontend-reviewer, Nachtlauf c). Je Fall die Änderung, die ihn rot macht. */
describe("GapDecodingEditor", () => {
  // Rot, wenn der Knopf wieder „Zeile entfernen“ heißt – so heißt das × der Lücke, ein Name träfe zwei Knöpfe.
  it("nennt das Entfernen der Zeile anders als das Löschen der Lücke", () => {
    editor();
    expect(screen.queryByRole("button", { name: "Zeile entfernen" })).toBeNull();
    expect(screen.getByRole("button", { name: "Wort-für-Wort-Zeile entfernen" })).toBeTruthy();
  });

  // Rot, wenn der getippte Satz an einem geänderten Vorschlag hängen bleibt (Lösung „home“ → „house“).
  it("zeigt nach einer geänderten Lösung wieder den neuen Satz, nicht den alten Entwurf", () => {
    const { rerender, props } = editor();
    const feld = screen.getByLabelText("Satz mit eingesetztem Wort");
    fireEvent.change(feld, { target: { value: "Tom runs home!" } });
    expect((feld as HTMLInputElement).value).toBe("Tom runs home!");

    rerender(<GapDecodingEditor {...props} sentence="Tom runs house." />);

    expect((screen.getByLabelText("Satz mit eingesetztem Wort") as HTMLInputElement).value).toBe("Tom runs house.");
  });

  // Rot, wenn ein leerer Satz wieder eine Meldung statt eines gesperrten Knopfs ergibt (B-233).
  it("sperrt Ermitteln ohne Satz", () => {
    editor({ value: null, sentence: "  " });
    expect((screen.getByRole("button", { name: "Ermitteln" }) as HTMLButtonElement).disabled).toBe(true);
  });

  // Rot, wenn das Formular eine Zeile ohne das gesuchte Wort still stehen lässt (der Server schickt sie dem Kind nicht).
  it("sagt, wenn das gesuchte Wort in der Zeile fehlt", () => {
    editor({ solutions: ["house"] });
    expect(screen.getByText(/Das gesuchte Wort fehlt in der Zeile/)).toBeTruthy();
  });

  // Re-Review: der Server misst die Zeile nur an der Hauptlösung. Rot, wenn „auch richtig“ wieder in den Vergleich kommt –
  // dann schwiege der Hinweis zu einer Zeile, die das Kind nie sieht („house“ als Alternative, die Zeile sagt „house“).
  it("misst die Zeile an der Satzform bzw. Antwort, nicht an den Alternativen", () => {
    expect(gapSolutions({ form: " runs ", answer: "run" })).toEqual(["runs"]);
    expect(gapSolutions({ form: "", answer: "home" })).toEqual(["home"]);
    const nurAlternative: GapPair[] = [{ learningWord: "house", gloss: "Haus", vocabularyId: null }];
    expect(decodingHoldsSolution(nurAlternative, gapSolutions({ answer: "home" }))).toBe(false);
  });

  it("schweigt, wenn die Zeile das Wort trägt – auch als Teil", () => {
    editor({ solutions: ["home"] });
    expect(screen.queryByText(/Das gesuchte Wort fehlt/)).toBeNull();
    expect(decodingHoldsSolution([{ learningWord: "l'école", gloss: null, vocabularyId: null }], ["école"])).toBe(true);
    expect(decodingHoldsSolution(zeile, [""])).toBe(true);
  });

  // Rot, wenn das Bedeutungsfeld nur das Wort als Namen trägt („Tom“) – der Screenreader hörte nicht, was einzutragen ist.
  it("benennt jedes Bedeutungsfeld nach seinem Wort", () => {
    editor();
    expect(screen.getByLabelText("Bedeutung von „home“")).toBeTruthy();
  });

  // Die App rendert unter StrictMode (main.tsx): React baut den Effekt einmal ab und wieder auf. Rot, wenn die Sperre gegen
  // späte Ergebnisse dabei auf „abgebaut“ stehen bleibt – dann landet kein Ermitteln-Ergebnis je im Formular (E2E fand es).
  it("übernimmt das Ermittelte auch unter StrictMode", async () => {
    const decode = vi.spyOn(api, "decodeBirkenbihl").mockResolvedValue({
      sentenceId: 0, learningSentence: "", naturalTranslation: "",
      result: [{ wordId: 0, learningWord: "home", gloss: "heim", vocabularyId: 3, _self: null, candidates: null, baseFormSuggestion: null }],
    });
    const onChange = vi.fn();
    render(<StrictMode><GapDecodingEditor value={null} sentence="Tom runs home." solutions={["home"]} vocabKey={null} langs={DEFAULT_GAP_LANGS} onLangsChange={() => {}} onChange={onChange} /></StrictMode>);

    fireEvent.click(screen.getByRole("button", { name: "Ermitteln" }));
    await act(async () => {});

    expect(onChange).toHaveBeenCalledWith([{ learningWord: "home", gloss: "heim", vocabularyId: 3 }]);
    expect(decode).toHaveBeenCalledTimes(1);
  });

  // Ein Ergebnis, das erst nach dem Neurendern ankommt, geht an den Rückruf DIESES Renders: wurde eine Lücke darüber
  // gelöscht, zeigt der alte auf den falschen Zeilenplatz (Review). Rot, wenn der beim Klick gefangene Rückruf gewinnt.
  it("liefert ein spätes Ergebnis an den aktuellen Rückruf", async () => {
    let fertig: (v: Awaited<ReturnType<typeof api.decodeBirkenbihl>>) => void = () => {};
    vi.spyOn(api, "decodeBirkenbihl").mockReturnValue(new Promise((resolve) => { fertig = resolve; }));
    const alt = vi.fn();
    const neu = vi.fn();
    const props = { value: null, sentence: "Tom runs home.", solutions: ["home"], vocabKey: null, langs: DEFAULT_GAP_LANGS, onLangsChange: () => {} };
    const { rerender } = render(<GapDecodingEditor {...props} onChange={alt} />);

    fireEvent.click(screen.getByRole("button", { name: "Ermitteln" }));
    rerender(<GapDecodingEditor {...props} onChange={neu} />);
    await act(async () => {
      fertig({ sentenceId: 0, learningSentence: "", naturalTranslation: "",
        result: [{ wordId: 0, learningWord: "home", gloss: "heim", vocabularyId: null, _self: null, candidates: null, baseFormSuggestion: null }] });
    });

    expect(alt).not.toHaveBeenCalled();
    expect(neu).toHaveBeenCalledTimes(1);
  });

  // Rot, wenn die Sperre fehlt: das Ergebnis einer gelöschten Lücke landete sonst auf dem alten Zeilenplatz.
  it("verwirft ein Ergebnis, das nach dem Abbau ankommt", async () => {
    let fertig: (v: Awaited<ReturnType<typeof api.decodeBirkenbihl>>) => void = () => {};
    vi.spyOn(api, "decodeBirkenbihl").mockReturnValue(new Promise((resolve) => { fertig = resolve; }));
    const onChange = vi.fn();
    const { unmount } = render(<GapDecodingEditor value={null} sentence="Tom runs home." solutions={["home"]} vocabKey={null} langs={DEFAULT_GAP_LANGS} onLangsChange={() => {}} onChange={onChange} />);

    fireEvent.click(screen.getByRole("button", { name: "Ermitteln" }));
    unmount();
    await act(async () => {
      fertig({ sentenceId: 0, learningSentence: "", naturalTranslation: "",
        result: [{ wordId: 0, learningWord: "home", gloss: "heim", vocabularyId: null, _self: null, candidates: null, baseFormSuggestion: null }] });
    });

    expect(onChange).not.toHaveBeenCalled();
  });
});
