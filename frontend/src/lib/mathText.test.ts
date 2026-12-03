import { describe, expect, it } from "vitest";
import { hasMath, mathParts, spokenMath, type MathPart } from "./mathText";

/*
 * B-638 AK 5 – die `$`-Regel als Tabelle. Je Zeile die Änderung, die sie rot macht.
 */

describe("mathParts", () => {
  const faelle: [string, MathPart[], string][] = [
    // Rot, wenn der Parser einen Text ohne `$` anfasst.
    ["la maison", [{ text: "la maison" }], "kein $"],
    // Rot, wenn die Formel nicht erkannt oder der Text daneben verschluckt wird (Leerzeichen am Rand bleiben).
    ["Löse $x^2 - 6x + 8 = 0$ jetzt.", [{ text: "Löse " }, { math: "x^2 - 6x + 8 = 0" }, { text: " jetzt." }], "Formel im Satz"],
    // Rot, wenn jedes `$`-Paar als Formel gilt (das zweite `$` hängt hinter einem Leerzeichen).
    ["it costs $5 and $6", [{ text: "it costs $5 and $6" }], "Preise"],
    // Rot, wenn ein unpaariges `$` wirft oder Text verschluckt.
    ["nur $ eines", [{ text: "nur $ eines" }], "unpaarig mit Leerzeichen"],
    ["$x", [{ text: "$x" }], "unpaarig am Ende"],
    // Rot ohne Escape: `\$` ist ein Dollarzeichen, keine Formelgrenze.
    ["kostet \\$5, also $x$", [{ text: "kostet $5, also " }, { math: "x" }], "Escape"],
    // Rot, wenn das schließende `$` vor einer Ziffer gilt.
    ["$a$1", [{ text: "$a$1" }], "schließend vor Ziffer"],
    // Rot, wenn `$$` als Formel gilt (Entscheidung 2: nur inline).
    ["$$x$$", [{ text: "$$x$$" }], "kein Display"],
    // Rot, wenn ein `\$` in der Formel sie beendet.
    ["$a\\$b$", [{ math: "a\\$b" }], "Escape in der Formel"],
    ["$a$ und $b$", [{ math: "a" }, { text: " und " }, { math: "b" }], "zwei Formeln"],
    ["", [{ text: "" }], "leer"],
  ];
  for (const [text, erwartet, name] of faelle) {
    it(name, () => expect(mathParts(text)).toEqual(erwartet));
  }
});

describe("hasMath und spokenMath", () => {
  it("erkennt nur gepaarte Formeln", () => {
    expect(hasMath("Löse $x^2 = 9$")).toBe(true);
    expect(hasMath("it costs $5 and $6")).toBe(false);
    expect(hasMath(null)).toBe(false);
  });

  // AK 7: die Ansage trägt kein LaTeX. Rot, wenn `spokenMath` den Quelltext durchreicht.
  it("ersetzt die Formel durch das Wort", () => {
    expect(spokenMath("Löse $\\frac{1}{2}x^2 = 9$.", "Formel")).toBe("Löse Formel.");
    expect(spokenMath("it costs $5 and $6", "Formel")).toBe("it costs $5 and $6");
  });
});
