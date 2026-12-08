import { fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { WordTiles } from "./WordTiles";

/*
 * B-1561: Wörter ordnen. Die Kacheln stehen absichtlich NICHT in Lösungsreihenfolge und tragen ein Wort doppelt
 * („de … de“): so fällt auf, wenn die Komponente Wörter statt Kacheln verfolgt oder die Reihenfolge der Kacheln statt der
 * des Legens meldet.
 */
const TILES = ["de", "parle", "Il", "amis.", "de", "ses"];

function Harness({ gesperrt = false }: { gesperrt?: boolean }) {
  const [tiles, setTiles] = useState<readonly string[]>(TILES);
  const [value, setValue] = useState("");
  return (
    <>
      <WordTiles tiles={tiles} value={value} onChange={setValue} gesperrt={gesperrt} />
      <span data-testid="wert">{value}</span>
      <button type="button" onClick={() => setValue("")}>leeren</button>
      <button type="button" onClick={() => { setTiles(["suis", "Je"]); setValue(""); }}>naechste</button>
    </>
  );
}

const wert = () => screen.getByTestId("wert").textContent;
const kacheln = (w: string) => screen.getAllByRole("button", { name: w });

describe("WordTiles", () => {
  it("meldet die Wörter in der Reihenfolge des Legens, mit je einem Leerzeichen", () => {
    // Rot, wenn der Wert der Kachel-Reihenfolge folgt oder ohne Trenner zusammengesetzt wird.
    render(<Harness />);
    fireEvent.click(kacheln("Il")[0]);
    fireEvent.click(kacheln("parle")[0]);
    fireEvent.click(kacheln("de")[1]);
    expect(wert()).toBe("Il parle de");
  });

  it("sperrt die gelegte Kachel und lässt ihr gleichlautendes Geschwister frei", () => {
    // Rot, wenn gelegt nach dem Wort statt nach dem Platz gemerkt wird: beide „de“ wären gesperrt.
    render(<Harness />);
    fireEvent.click(kacheln("de")[1]);
    expect(kacheln("de")[1].getAttribute("aria-disabled")).toBe("true");
    expect(kacheln("de")[0].getAttribute("aria-disabled")).toBe("false");
    fireEvent.click(kacheln("de")[1]);
    expect(wert()).toBe("de");
  });

  it("nimmt mit Zurück das letzte Wort und mit Neu anfangen alle", () => {
    render(<Harness />);
    fireEvent.click(kacheln("Il")[0]);
    fireEvent.click(kacheln("parle")[0]);
    fireEvent.click(screen.getByRole("button", { name: "⌫ Zurück" }));
    expect(wert()).toBe("Il");
    fireEvent.click(kacheln("parle")[0]);
    fireEvent.click(screen.getByRole("button", { name: "Neu anfangen" }));
    expect(wert()).toBe("");
    expect(kacheln("Il")[0].getAttribute("aria-disabled")).toBe("false");
  });

  it("gibt die Kacheln frei, wenn der Aufrufer leert oder eine neue Karte kommt", () => {
    // Rot, wenn die gelegten Plätze der alten Karte auf die neuen Kacheln zeigen.
    render(<Harness />);
    fireEvent.click(kacheln("Il")[0]);
    fireEvent.click(screen.getByRole("button", { name: "leeren" }));
    expect(kacheln("Il")[0].getAttribute("aria-disabled")).toBe("false");
    fireEvent.click(kacheln("de")[0]);
    fireEvent.click(screen.getByRole("button", { name: "naechste" }));
    expect(kacheln("suis")[0].getAttribute("aria-disabled")).toBe("false");
    fireEvent.click(kacheln("Je")[0]);
    expect(wert()).toBe("Je");
  });

  it("legt gesperrt nichts", () => {
    render(<Harness gesperrt />);
    fireEvent.click(kacheln("Il")[0]);
    expect(wert()).toBe("");
  });
});
