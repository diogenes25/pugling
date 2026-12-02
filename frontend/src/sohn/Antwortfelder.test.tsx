import { fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { antwortNutzlast, hatEingabe, wertAus } from "../lib/antwortfelder";
import { Antwortflaeche, RueckmeldungsBlatt, type LektionsKarte, type Rueckmeldung } from "./Lektion";
import { ErgebnisZeile } from "./ErgebnisZeile";

/*
 * B-625 – ein Eintrag mit mehreren Formen, je Form ein Feld. Je Fall steht dabei, welche Änderung ihn rot macht.
 */

const karte = (over: Partial<LektionsKarte>): LektionsKarte => ({
  itemIndex: 0, type: "Vocabulary", prompt: "welcher", gapIndex: null, passage: null, audioUrl: null, decoding: null,
  anyOrder: false, cueBox: null, choices: null, letterTiles: null, answerLength: null, answerPattern: null, ...over,
});

function Flaeche({ k, onAbschicken }: { k: LektionsKarte; onAbschicken: (wert: string) => void }) {
  const [wert, setWert] = useState("");
  return (
    <Antwortflaeche karte={k} kartenId={0} wert={wert} onWert={setWert} gesperrt={false} knopf="Prüfen"
      feldName="Deine Antwort" platzhalter="Antwort…" onAbschicken={() => onAbschicken(wert)} />
  );
}

describe("Antwortfläche mit mehreren Feldern", () => {
  it("zeigt im Freitext ein Textfeld je Form und schickt die Teile einzeln (AK 1, AK 2)", () => {
    // Rot, wenn die Fläche `answerFields` übergeht (ein Feld wie bisher) oder die Teile nicht einzeln ankommen.
    const abschicken = vi.fn();
    render(<Flaeche k={karte({ answerFields: 4 })} onAbschicken={abschicken} />);
    const felder = screen.getAllByRole("textbox");
    expect(felder).toHaveLength(4);
    expect(felder[2].getAttribute("aria-label")).toBe("Deine Antwort, Feld 3 von 4");
    ["quel", "quelle", "quels", "quelles"].forEach((f, i) => fireEvent.change(felder[i], { target: { value: f } }));
    fireEvent.click(screen.getByRole("button", { name: "Prüfen" }));

    const wert = abschicken.mock.calls[0][0] as string;
    expect(antwortNutzlast(wert, { answerFields: 4 })).toEqual({
      givenAnswer: "quel / quelle / quels / quelles", givenParts: ["quel", "quelle", "quels", "quelles"],
    });
  });

  it("springt mit Enter ins nächste Feld und schickt erst im letzten ab", () => {
    // Rot, wenn Enter im ersten Feld schon abschickt – das Kind verlöre die übrigen Formen.
    const abschicken = vi.fn();
    render(<Flaeche k={karte({ answerFields: 2 })} onAbschicken={abschicken} />);
    const [erstes, zweites] = screen.getAllByRole("textbox");
    fireEvent.change(erstes, { target: { value: "turn left" } });
    fireEvent.keyDown(erstes, { key: "Enter" });
    expect(abschicken).not.toHaveBeenCalled();
    expect(document.activeElement).toBe(zweites);
    fireEvent.keyDown(zweites, { key: "Enter" });
    expect(abschicken).toHaveBeenCalledTimes(1);
  });

  it("zeigt auf der Kästchenstufe eine Reihe je Maske ohne feste Trenner (AK 1)", () => {
    // Rot, wenn die Fläche die eine Maske über den ganzen Eintrag rendert.
    render(<Flaeche k={karte({ answerFields: 2, answerLength: 12, answerPattern: "___ / ______", answerPatterns: ["___", "______"] })}
      onAbschicken={() => {}} />);
    expect(screen.getAllByRole("textbox")).toHaveLength(9);
    expect(screen.queryByText("/")).toBeNull();
    expect(screen.getByRole("group", { name: "Deine Antwort, Feld 2 von 2" })).toBeTruthy();
  });

  it("sperrt den Hauptknopf, solange kein Feld etwas trägt – das Trennzeichen ist kein Inhalt", () => {
    // Rot, wenn die Sperre `wert.trim()` liest: drei leere Felder sind dann schon „eingegeben".
    render(<Flaeche k={karte({ answerFields: 3 })} onAbschicken={() => {}} />);
    const pruefen = screen.getByRole("button", { name: "Prüfen" }) as HTMLButtonElement;
    fireEvent.change(screen.getAllByRole("textbox")[1], { target: { value: "x" } });
    fireEvent.change(screen.getAllByRole("textbox")[1], { target: { value: "" } });
    expect(pruefen.disabled).toBe(true);
    expect(hatEingabe(wertAus(["", "", ""]))).toBe(false);
  });

  it("verhält sich bei einem Feld wie bisher (AK 5)", () => {
    // Rot, wenn eine Karte ohne `answerFields` mehrere Felder bekäme oder die Nutzlast Teile trüge.
    render(<Flaeche k={karte({})} onAbschicken={() => {}} />);
    expect(screen.getAllByRole("textbox")).toHaveLength(1);
    expect(antwortNutzlast("quel", {})).toEqual({ givenAnswer: "quel" });
  });
});

describe("Ergebnis je Feld (AK 7)", () => {
  const blatt = (over: Partial<Rueckmeldung>): Rueckmeldung => ({
    richtig: false, gegeben: "quel / quelle / quels / quell", loesung: "quel / quelle / quels / quelles", muenzen: 0,
    comboBonus: 0, tempoBonus: 0, faelligAm: null, lob: 0, ...over,
  });

  it("zeigt im Blatt je Feld ✔/✘ und bei halb den Titel der Teilwertung", () => {
    // Rot, wenn das Blatt die Felder übergeht oder „teilweise“ nicht als halb (gelb) zeigt.
    const { container } = render(<RueckmeldungsBlatt r={blatt({
      teilweise: true,
      felder: [{ text: "quel", richtig: true }, { text: "quelle", richtig: true }, { text: "quels", richtig: true },
        { text: "quell", richtig: false }],
    })} onWeiter={() => {}} />);
    expect(container.querySelector(".lektion-blatt.halb")).toBeTruthy();
    expect(screen.getByText("Fast! Nicht alle Formen stimmen:")).toBeTruthy();
    const zeilen = container.querySelectorAll(".feld-ergebnisse li");
    expect(zeilen).toHaveLength(4);
    expect(zeilen[3].className).toBe("falsch");
    expect(zeilen[3].textContent).toContain("quell");
  });

  it("zeigt in der Auswertung die Felder aus der verbundenen Antwort", () => {
    // Rot, wenn die Ergebniszeile `fieldResults` übergeht (nur „Du: …“).
    const { container } = render(<ErgebnisZeile expected="quel / quelle" givenAnswer="quel / quell" wasCorrect={false}
      zeigeAntwort feldErgebnisse={[true, false]} />);
    const zeilen = container.querySelectorAll(".feld-ergebnisse li");
    expect(zeilen).toHaveLength(2);
    expect(zeilen[0].className).toBe("richtig");
    expect(zeilen[1].className).toBe("falsch");
  });
});
