import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import { SentenceWords } from "./BirkenbihlWordEditor";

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
