import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import "../lib/i18n";
import type { WordMastery } from "../lib/types";
import { klemmeProzent, wissensSprung } from "../lib/wissen";
import { ErgebnisZeile } from "./ErgebnisZeile";
import { ordneNachWissen, WortZeile } from "./WortZeile";
import { WissensBalken } from "./WissensSprung";

/*
 * B-1158 – der Wissensgrad auf der Sohn-Seite. Je Fall steht dabei, welche Änderung ihn rot macht.
 */

const wort = (over: Partial<WordMastery>): WordMastery => ({
  vocabularyId: 1, word: "la gare", translation: "der Bahnhof", itemCount: 1, avgMasteryPercent: 25, minBox: 2,
  seenCount: 2, correctCount: 1, correctPercent: 50, vocabulary: "/vocabulary/1", knowledgePercent: 40, ...over,
});

describe("wissensSprung", () => {
  it("meldet nur, wenn die Antwort den Wert bewegt hat", () => {
    // Rot, wenn gleiche Zahlen (Antwort zählte nicht) einen Sprung „40 % → 40 %“ ergäben.
    expect(wissensSprung({ from: 40, to: 40 })).toBeNull();
    expect(wissensSprung(null)).toBeNull();
    expect(wissensSprung(undefined)).toBeNull();
  });

  it("übersetzt from/to in von/nach, auch bei einem Rückgang", () => {
    // Rot, wenn von und nach vertauscht sind oder ein Rückgang unterdrückt wird.
    expect(wissensSprung({ from: 40, to: 100 })).toEqual({ von: 40, nach: 100 });
    expect(wissensSprung({ from: 100, to: 50 })).toEqual({ von: 100, nach: 50 });
  });

  it("hält den Prozentwert in 0–100", () => {
    // Rot, wenn der Balken über seinen Rand liefe, was der Server auch schickt.
    expect(klemmeProzent(-5)).toBe(0);
    expect(klemmeProzent(140)).toBe(100);
    expect(klemmeProzent(49.6)).toBe(50);
  });
});

describe("WissensBalken", () => {
  it("trägt die Zahl als Wert und im vorgelesenen Namen", () => {
    // Rot, wenn die Zahl nur gemalt wäre: ein Screenreader bekäme einen Balken ohne Wert.
    render(<WissensBalken percent={60} />);
    const balken = screen.getByRole("progressbar");
    expect(balken.getAttribute("aria-valuenow")).toBe("60");
    expect(balken.getAttribute("aria-label")).toBe("Wissensgrad 60 %");
  });
});

describe("WortZeile (Entscheidung 7: Lösung erst auf Antippen)", () => {
  it("zeigt zunächst nur die Vorgabe, nicht die Lösung", () => {
    // Rot, wenn die Liste beide Seiten zeigte – sie wäre vor einem Test ein Nachschlagewerk.
    render(<WortZeile word={wort({})} offen={false} onToggle={() => {}} />);
    expect(screen.getByText("der Bahnhof")).toBeTruthy();
    expect(screen.queryByText("la gare")).toBeNull();
    expect(screen.getByRole("button", { name: "Lösung zeigen: der Bahnhof" }).getAttribute("aria-expanded")).toBe("false");
  });

  it("zeigt die Lösung, wenn die Zeile offen ist, und meldet den Antipp-Wunsch", () => {
    // Rot, wenn „offen“ die Lösung nicht zeigte oder der Knopf den Wunsch nicht meldete.
    let getippt = 0;
    render(<WortZeile word={wort({})} offen onToggle={() => { getippt++; }} />);
    expect(screen.getByText("la gare")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Lösung verbergen: der Bahnhof" }));
    expect(getippt).toBe(1);
  });
});

describe("WortZeile – Knopfname je Zeile (B-1244)", () => {
  it("nennt die Vorgabe der Zeile, damit zwei Knöpfe auseinander zu hören sind", () => {
    // Rot, wenn der Name ohne Vorgabe bliebe (alle Zeilen hießen „Lösung zeigen“) oder offen und zu denselben Namen trügen.
    render(<>
      <WortZeile word={wort({ vocabularyId: 1 })} offen={false} onToggle={() => {}} />
      <WortZeile word={wort({ vocabularyId: 2, word: "la ville", translation: "die Stadt" })} offen onToggle={() => {}} />
    </>);
    expect(screen.getAllByRole("button").map((b) => b.getAttribute("aria-label")))
      .toEqual(["Lösung zeigen: der Bahnhof", "Lösung verbergen: die Stadt"]);
  });

  it("verrät im Namen nie die Lösung, auch nicht bei geschlossener Zeile", () => {
    // Rot, wenn der Name das Wort statt der Vorgabe trüge (`word.word`): ein Screenreader läse die Lösung vor dem Antippen vor.
    render(<WortZeile word={wort({})} offen={false} onToggle={() => {}} />);
    expect(screen.getByRole("button").getAttribute("aria-label")).not.toContain("la gare");
  });

  it("liest Sonderzeichen der Vorgabe so vor, wie sie dasteht", () => {
    // Rot, wenn i18next den Platzhalter HTML-maskierte (`escapeValue`): der Screenreader läse „Tom &amp; Jerry“.
    render(<WortZeile word={wort({ translation: "Tom & Jerry <3" })} offen={false} onToggle={() => {}} />);
    expect(screen.getByRole("button").getAttribute("aria-label")).toBe("Lösung zeigen: Tom & Jerry <3");
  });
});

// B-1495: ein Wort mit Formel steht in „Meine Wörter“ wie auf der Karte (B-638) – gesetzt, und vorgelesen als „Formel“.
describe("WortZeile – Formeln (B-1495)", () => {
  // Rot, wenn die Vorgabe roh steht: dann fehlt die Annotation `a^2`, und `$` steht in der Zeile.
  it("setzt die Formel der Vorgabe und der Lösung", async () => {
    const { container } = render(<WortZeile word={wort({ translation: "Fläche $a^2$", word: "$A$" })} offen onToggle={() => {}} />);
    await waitFor(() => expect(container.querySelectorAll(".katex annotation")).toHaveLength(2));
    expect([...container.querySelectorAll(".katex annotation")].map((a) => a.textContent)).toEqual(["a^2", "A"]);
    expect(container.textContent).not.toContain("$");
  });

  // Rot, wenn der Knopfname den Quelltext durchreicht (B-638, Entscheidung 5: keine Stimme liest LaTeX).
  it("nennt die Formel im Knopfnamen „Formel“", () => {
    render(<WortZeile word={wort({ translation: "Fläche $a^2$" })} offen={false} onToggle={() => {}} />);
    expect(screen.getByRole("button").getAttribute("aria-label")).toBe("Lösung zeigen: Fläche Formel");
  });
});

describe("ordneNachWissen", () => {
  it("ordnet das schwächste Wort nach oben, bei Gleichstand nach Id", () => {
    // Rot, wenn nach der Beherrschung statt dem Wissensgrad geordnet bliebe (die Reihenfolge des Servers).
    const rows = [
      wort({ vocabularyId: 3, knowledgePercent: 100, avgMasteryPercent: 0 }),
      wort({ vocabularyId: 2, knowledgePercent: 40, avgMasteryPercent: 100 }),
      wort({ vocabularyId: 1, knowledgePercent: 40, avgMasteryPercent: 50 }),
    ];
    expect(ordneNachWissen(rows).map((w) => w.vocabularyId)).toEqual([1, 2, 3]);
  });
});

describe("ErgebnisZeile mit Wissensgrad", () => {
  it("zeigt den Sprung unter der Lösung, aber keinen bei unbewegtem Wert", () => {
    // Rot, wenn der Test-Ergebnis-Zeile der Sprung fehlte (er steht dort, nie während des Tests) oder ein „40 → 40“ erschiene.
    const { container, rerender } = render(
      <ErgebnisZeile prompt="der Bahnhof" expected="la gare" givenAnswer="la gar" wasCorrect={false} zeigeAntwort
        wissen={{ from: 100, to: 50 }} />);
    expect(container.textContent).toContain("Das Wort wackelt: 100 % → 50 %");
    rerender(<ErgebnisZeile prompt="der Bahnhof" expected="la gare" givenAnswer="la gar" wasCorrect={false} zeigeAntwort
      wissen={{ from: 50, to: 50 }} />);
    expect(container.querySelector(".wissen-sprung")).toBeNull();
  });
});
