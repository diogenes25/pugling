import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { DEFAULT_SKIN } from "../lib/skins";
import { ClozePrompt, TaskAnnouncer } from "../components/ClozePrompt";
import { aufgabenform } from "./aufgabenform";
import { ErgebnisZeile } from "./ErgebnisZeile";
import { Antwortflaeche, Aufgabe, RueckmeldungsBlatt, type LektionsKarte, type Rueckmeldung } from "./Lektion";

/*
 * B-638 – Formeln im Sohn-Web, je Einsatzstelle ein Fall (AK 1, 2, 7, 8). Je Fall die Änderung, die ihn rot macht.
 */

const FORMEL = "$x^2 - 6x + 8 = 0$";

const karte = (over: Partial<LektionsKarte>): LektionsKarte => ({
  itemIndex: 0, type: "Vocabulary", prompt: "la gare", gapIndex: null, passage: null, audioUrl: null, decoding: null,
  anyOrder: false, cueBox: null, choices: null, letterTiles: null, answerLength: null, answerPattern: null, ...over,
});

const zeige = (k: LektionsKarte) =>
  render(<Aufgabe karte={k} form={aufgabenform({ reveal: null, ...k }, false)} skin={DEFAULT_SKIN} />);

/** Wartet, bis in `bereich` eine gesetzte Formel steht, und gibt sie zurück. */
async function formelIn(bereich: Element): Promise<Element> {
  await waitFor(() => expect(bereich.querySelector(".katex")).toBeTruthy());
  return bereich.querySelector(".katex")!;
}

describe("Formeln auf der Karte", () => {
  afterEach(() => vi.unstubAllGlobals());

  // AK 1. Rot, wenn `ClozePrompt` den Aufgabentext roh rendert.
  it("setzt die Formel im Aufgabentext", async () => {
    const { container } = zeige(karte({ prompt: `Löse ${FORMEL}` }));
    const wort = container.querySelector(".word")!;
    await formelIn(wort);
    expect(wort.textContent).toMatch(/^Löse /);
    expect(wort.textContent).not.toContain("$");
  });

  // AK 2, Lesetext. Rot, wenn `Passage` den Text roh rendert.
  it("setzt die Formel im Lesetext", async () => {
    const { container } = zeige(karte({ passage: `Gegeben ist ${FORMEL}.` }));
    await formelIn(container.querySelector(".passage")!);
  });

  // AK 2, Wortkasten. Rot, wenn `CueBox` die Wörter roh rendert.
  it("setzt die Formel im Wortkasten", async () => {
    zeige(karte({ cueBox: ["$p = -6$", "$q = 8$"] }));
    const kasten = screen.getByRole("group", { name: /Wortkasten|Wörter/ });
    await waitFor(() => expect(kasten.querySelectorAll(".katex")).toHaveLength(2));
  });

  // AK 7, Vorlesen. Rot, wenn der Knopf bei einer Formel erscheint (er spräche LaTeX) – oder bei Text ohne Formel fehlt.
  it("bietet bei einer Formel kein Vorlesen an", () => {
    class Aeusserung { lang = ""; voice: unknown = null; constructor(public text: string) {} }
    vi.stubGlobal("SpeechSynthesisUtterance", Aeusserung);
    vi.stubGlobal("speechSynthesis", {
      getVoices: () => [{ lang: "de-DE", name: "de" }], speak: vi.fn(), cancel: vi.fn(),
      addEventListener: vi.fn(), removeEventListener: vi.fn(),
    });
    const { unmount } = zeige(karte({ prompt: `Löse ${FORMEL}`, speechLang: "de" }));
    expect(screen.queryByRole("button", { name: /Vorlesen/ })).toBeNull();
    unmount();
    zeige(karte({ prompt: "Löse die Gleichung", speechLang: "de" }));
    expect(screen.getByRole("button", { name: /Vorlesen/ })).toBeTruthy();
  });
});

describe("Formeln in Auswahl und Auflösung", () => {
  // AK 2, Auswahl. Rot, wenn die Optionsknöpfe in `Antwortflaeche` roh rendern.
  it("setzt die Formel in der Auswahl", async () => {
    function Flaeche() {
      const [wert, setWert] = useState("");
      return (
        <Antwortflaeche karte={karte({ choices: ["$x = 2$", "$x = 4$"] })} kartenId={0} wert={wert} onWert={setWert}
          gesperrt={false} knopf="Prüfen" feldName="Antwort" platzhalter="" onAbschicken={() => {}} />
      );
    }
    const { container } = render(<Flaeche />);
    const gruppe = container.querySelector('[role="group"]')!;
    await waitFor(() => expect(gruppe.querySelectorAll(".katex")).toHaveLength(2));
    // Die Wahl bleibt bedienbar: der Knopf trägt die Formel, nicht daneben.
    fireEvent.click(gruppe.querySelectorAll("button")[1]);
    expect(gruppe.querySelectorAll("button")[1].className).toContain("gewaehlt");
  });

  // AK 2, Auflösung im Üben. Rot, wenn `Loesung` im Rückmeldungsblatt die Lösung roh rendert.
  it("setzt die Formel in der Lösung des Rückmeldungsblatts", async () => {
    const r: Rueckmeldung = {
      richtig: false, gegeben: "x = 3", loesung: "$x = 2$ oder $x = 4$", muenzen: 0, comboBonus: 0, tempoBonus: 0,
      faelligAm: null, lob: 0,
    };
    const { container } = render(<RueckmeldungsBlatt r={r} onWeiter={() => {}} />);
    await waitFor(() => expect(container.querySelectorAll(".rev .katex")).toHaveLength(2));
  });

  // Review: bei „falsch geschrieben“ markiert das Blatt keine Buchstaben in LaTeX – die Lösung steht gesetzt. Rot, wenn
  // `markiereSchreibfehler` über eine Formel läuft (dann stünden `$` und `mark` statt `.katex`).
  it("setzt eine Formel-Lösung auch nach einem Verschreiben", async () => {
    const r: Rueckmeldung = {
      richtig: false, gegeben: "$x = 3$", loesung: "$x = 2$", muenzen: 0, comboBonus: 0, tempoBonus: 0,
      faelligAm: null, lob: 0, falschGeschrieben: true,
    };
    const { container } = render(<RueckmeldungsBlatt r={r} onWeiter={() => {}} />);
    await waitFor(() => expect(container.querySelector(".rev .katex")).toBeTruthy());
    expect(container.querySelector(".rev mark")).toBeNull();
  });

  // AK 2, Auflösung im Ergebnis. Rot, wenn `ErgebnisZeile` „Richtig: …“ roh rendert oder den Satz um die Formel verliert.
  it("setzt die Formel in der Ergebniszeile", async () => {
    const { container } = render(<ErgebnisZeile prompt={`Löse ${FORMEL}`} expected="$x = 2$" givenAnswer="x = 3"
      wasCorrect={false} zeigeAntwort />);
    const richtig = container.querySelector(".richtig")!;
    await formelIn(richtig);
    expect(richtig.firstChild?.textContent).toBe("Richtig: ");
    await formelIn(container.querySelector(".test-prompt")!);
  });
});

describe("Formel und Lücke", () => {
  // AK 8. Rot, wenn die Zerlegung eine halbe Formel setzt oder die Karte leer bleibt.
  it("setzt die Formel neben einer Lücke und lässt eine Formel mit Lücke roh", async () => {
    const neben = render(<ClozePrompt text={`Die Lösung von $x^2 = 9$ ist {{1}}.`} gapIndex={1} />);
    await formelIn(neben.container);
    expect(screen.getByLabelText("gesuchte Lücke").textContent).toBe("?");
    neben.unmount();

    const drin = render(<ClozePrompt text={"$x = \\frac{{{1}}}{2}$"} gapIndex={1} />);
    expect(screen.getByLabelText("gesuchte Lücke")).toBeTruthy();
    expect(drin.container.textContent).toBe("$x = \\frac{?}{2}$");
    expect(drin.container.querySelector(".katex, .formel")).toBeNull();
  });

  // AK 7, Ansage. Rot, wenn die Live-Region LaTeX ansagt (`\frac`, `^`, `$`).
  it("sagt eine Formel als „Formel“ an", () => {
    const { container, rerender } = render(<TaskAnnouncer text={"Löse $\\frac{1}{2}x^2 = 8$ nach {{1}}."} gapIndex={1} />);
    expect(container.textContent).toContain("Löse Formel nach gesuchte Lücke.");
    rerender(<TaskAnnouncer text={`Löse ${FORMEL}`} />);
    expect(container.textContent).toContain("Löse Formel");
    expect(container.textContent).not.toMatch(/[\\^$]/);
  });
});
