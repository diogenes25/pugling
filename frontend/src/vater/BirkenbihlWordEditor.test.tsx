import { describe, expect, it, vi } from "vitest";
import { StrictMode } from "react";
import { act, fireEvent, render, screen } from "@testing-library/react";
import { BirkenbihlWordEditor, SentenceWords } from "./BirkenbihlWordEditor";
import { api } from "../lib/api";
import type { ExerciseDetail } from "../lib/types";

/**
 * B-648 AK 4: ein Wort ohne Glosse trägt im Übungseditor die Marke „unvollständig“, ein Wort mit Glosse nicht; ein
 * Grundform-Vorschlag erscheint nur bei einem Wort ohne Karte und bestätigt mit den eingegebenen Angaben.
 */
const satz = {
  sentenceId: 1, learningSentence: "It is late.", naturalTranslation: "",
  decoding: [
    { wordId: 1, learningWord: "It", gloss: "Es", vocabularyId: 7 },
    { wordId: 2, learningWord: "is", gloss: null, vocabularyId: null },
  ],
};
const vorschlag = { vocabularyId: 42, word: "(to) be", translation: "sein", partOfSpeech: "Verb", _self: "/x/42" };

function view(decoding = satz.decoding, onConfirm = vi.fn()) {
  render(<SentenceWords index={0} sentence={{ ...satz, decoding }} suggestions={{ is: vorschlag, it: vorschlag }} busy={false}
    onGloss={vi.fn()} onConfirm={onConfirm} />);
  return onConfirm;
}

describe("Birkenbihl: Wort für Wort", () => {
  // Rot, wenn die Marke entfällt oder an der falschen Bedingung hängt (auch am Wort mit Glosse).
  it("markiert genau das Wort ohne Glosse als unvollständig", () => {
    view();
    expect(screen.getAllByText("unvollständig")).toHaveLength(1);
    expect(screen.getByText("unvollständig").closest("li")?.textContent).toContain("is");
  });

  // Rot, wenn die Marke aus dem Entwurf statt aus dem gespeicherten Stand kommt: erst die gespeicherte Glosse nimmt sie weg.
  it("die Marke verschwindet mit der gespeicherten Glosse, nicht mit dem Tippen", () => {
    view();
    fireEvent.change(screen.getByLabelText("wörtlich: is (Satz 1)"), { target: { value: "ist" } });
    expect(screen.getByText("unvollständig")).toBeTruthy();
  });

  // Rot, wenn jede Zeile nur „Übernehmen“ hieße: ein Screenreader könnte die Wörter nicht auseinanderhalten.
  it("der Übernehmen-Knopf nennt sein Wort", () => {
    view();
    expect(screen.getByRole("button", { name: "Übernehmen: is (Satz 1)" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Übernehmen: It (Satz 1)" })).toBeTruthy();
  });

  it("ohne unvollständige Wörter keine Marke", () => {
    view([satz.decoding[0], { ...satz.decoding[1], gloss: "ist", vocabularyId: 8 }]);
    expect(screen.queryByText("unvollständig")).toBeNull();
  });

  // Rot, wenn der Vorschlag auch an einem verknüpften Wort hängt („It“ hat eine Karte) oder die Angaben nicht mitreisen.
  it("bestätigt die vorgeschlagene Grundform mit Zeit, Person und Zahl", () => {
    const onConfirm = view();
    expect(screen.getAllByRole("button", { name: /Als Form von/ })).toHaveLength(1);
    fireEvent.change(screen.getByLabelText("Zeit: is (Satz 1)"), { target: { value: "present" } });
    fireEvent.change(screen.getByLabelText("Person: is (Satz 1)"), { target: { value: "3" } });
    fireEvent.change(screen.getByLabelText("Zahl: is (Satz 1)"), { target: { value: "singular" } });
    fireEvent.click(screen.getByRole("button", { name: "Als Form von „(to) be\" anlegen" }));
    expect(onConfirm).toHaveBeenCalledWith(2, 42, "present", "3", "singular");
  });
});

/**
 * B-1243: die Grundform-Vorschläge kommen aus EINER Dekodierung über alle Sätze, nicht aus einer je Satz – drei Sätze
 * waren drei POSTs bei jedem Öffnen des Dialogs. Rot, wenn je Satz dekodiert wird (drei Aufrufe) oder ein Vorschlag aus
 * einem späteren Satz nicht ankommt.
 */
describe("Birkenbihl: Grundform-Vorschläge", () => {
  it("dekodiert alle Sätze in einer Anfrage und findet den Vorschlag des letzten Satzes", async () => {
    const decode = vi.spyOn(api, "decodeBirkenbihl").mockResolvedValue({
      sentenceId: 0, learningSentence: "", naturalTranslation: "",
      result: [{ wordId: 0, learningWord: "is", gloss: null, vocabularyId: null, _self: null, candidates: null, baseFormSuggestion: vorschlag }],
    });
    const satzMit = (sentenceId: number, learningSentence: string, learningWord: string) => ({
      sentenceId, learningSentence, naturalTranslation: "",
      decoding: [{ wordId: sentenceId, learningWord, gloss: null, vocabularyId: null }],
    });
    const detail = {
      id: 3, seriesId: 1, seriesUnitId: 2,
      config: { learningLang: "en", nativeLang: "de", nextSentenceId: 4, nextWordId: 4,
        sentences: [satzMit(1, "Hi.", "Hi"), satzMit(2, "Go.", "Go"), satzMit(3, "It is.", "is")] },
    } as unknown as ExerciseDetail;

    // Under StrictMode like main.tsx: the dev browser runs the effect twice, so the call count is not the claim – every
    // call carries the whole text, and the suggestion appears exactly once.
    render(<StrictMode><BirkenbihlWordEditor detail={detail} route="birkenbihl" onChanged={vi.fn()} /></StrictMode>);
    await act(async () => {});

    expect(decode).toHaveBeenLastCalledWith("en", "de", "Hi. Go. It is.");
    expect(decode.mock.calls.map((c) => c[2])).toEqual(decode.mock.calls.map(() => "Hi. Go. It is."));
    expect(screen.getAllByRole("button", { name: /^Als Form von/ })).toHaveLength(1);
    decode.mockRestore();
  });
});
