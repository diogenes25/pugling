import { render, waitFor } from "@testing-library/react";
import { StrictMode } from "react";
import { describe, expect, it } from "vitest";
import { MathText } from "./MathText";

/*
 * B-638 – der Baustein. Je Fall die Änderung, die ihn rot macht.
 */

describe("MathText", () => {
  // AK 1: gesetzte Formel mit MathML, der Text daneben unverändert (samt Leerzeichen an den Rändern). Rot, wenn der
  // Baustein den Quelltext stehen lässt, Text verschluckt oder die Wortgrenze verliert.
  it("setzt die Formel und lässt den Text daneben stehen", async () => {
    const { container } = render(<StrictMode><p>Löse <MathText text="die $x^2 - 6x + 8 = 0$ jetzt." /></p></StrictMode>);
    await waitFor(() => expect(container.querySelector(".katex")).toBeTruthy());
    expect(container.querySelector("math")).toBeTruthy();
    expect(container.querySelector(".formel-quelle")).toBeNull();
    const p = container.querySelector("p")!;
    expect(p.firstChild?.textContent).toBe("Löse ");
    expect(p.childNodes[1].textContent).toBe("die ");
    expect(p.lastChild?.textContent).toBe(" jetzt.");
  });

  // Review: eine geänderte Formel ersetzt die alte, und ist KaTeX schon geladen, steht sie sofort – ohne Quelltext-Phase.
  // Rot, wenn die Wirkung nicht an `tex` hängt (alte Formel bliebe), wenn die Quelle stehen bleibt, oder wenn die zweite
  // Formel erst asynchron käme (die Zusicherung direkt nach `rerender` sähe dann `.formel-quelle`).
  it("ersetzt eine geänderte Formel sofort", async () => {
    const { container, rerender } = render(<StrictMode><p><MathText text="$a + b$" /></p></StrictMode>);
    await waitFor(() => expect(container.querySelector(".katex")).toBeTruthy());
    rerender(<StrictMode><p><MathText text="$c - d$" /></p></StrictMode>);
    expect(container.querySelector(".formel-quelle")).toBeNull();
    expect(container.querySelectorAll(".katex")).toHaveLength(1);
    expect(container.querySelector("annotation")?.textContent).toBe("c - d");
  });

  // B-1721 AK 4: ist KaTeX geladen, steht eine NEU eingehängte Formel ohne Quelltext-Phase (nicht nur eine geänderte). Rot,
  // wenn der Baustein das geladene Modul nicht als Anfangszustand nimmt und erst auf den Lade-Rückruf wartet.
  it("setzt eine neu eingehängte Formel sofort, wenn KaTeX schon geladen ist", async () => {
    const erste = render(<StrictMode><p><MathText text="$a + b$" /></p></StrictMode>);
    await waitFor(() => expect(erste.container.querySelector(".katex")).toBeTruthy());
    const { container } = render(<StrictMode><p><MathText text="$e = m c^2$" /></p></StrictMode>);
    expect(container.querySelector(".formel-quelle")).toBeNull();
    expect(container.querySelector("annotation")?.textContent).toBe("e = m c^2");
  });

  // AK 10: ohne `$` ein nackter Textknoten – kein Wrapper, nichts nachgeladen. Rot, wenn der Baustein jeden Text einpackt.
  it("lässt einen Text ohne Formel unverändert", () => {
    const { container } = render(<p><MathText text="la maison" /></p>);
    expect(container.querySelector("p")!.innerHTML).toBe("la maison");
  });

  // AK 5: Preise bleiben Text, `\$` zeigt ein Dollarzeichen. Rot, wenn der Baustein am Parser vorbei setzt.
  it("setzt Preise und Escapes nicht", () => {
    const { container } = render(<p><MathText text={"it costs $5 and $6, \\$7"} /></p>);
    expect(container.querySelector("p")!.innerHTML).toBe("it costs $5 and $6, $7");
  });

  // AK 6: ein LaTeX-Fehler zeigt den Quelltext, keine leere Stelle und keinen Fehler. Rot, wenn `throwOnError` an ist
  // (dann bliebe nur `.formel-quelle` stehen und `.katex-error` fehlte) oder die Stelle leer bliebe.
  it("zeigt bei einem LaTeX-Fehler den Quelltext", async () => {
    const { container } = render(<p><MathText text={"Bruch $\\frac{1$ hier"} /></p>);
    await waitFor(() => expect(container.querySelector(".katex-error")).toBeTruthy());
    expect(container.querySelector(".katex-error")!.textContent).toBe("\\frac{1");
    expect(container.textContent).toBe("Bruch \\frac{1 hier");
  });

  // Entscheidung 4: `trust: false` – ein `\href` wird kein Link. Rot, wenn `trust` an ist.
  it("macht aus \\href keinen Link", async () => {
    const { container } = render(<p><MathText text={"$\\href{https://example.org}{a}$"} /></p>);
    await waitFor(() => expect(container.querySelector(".katex, .katex-error")).toBeTruthy());
    expect(container.querySelector("a")).toBeNull();
  });
});
