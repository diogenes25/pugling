import { StrictMode } from "react";
import { act, render, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

/*
 * B-638 – der Ladeweg von `MathText`. Eigene Datei mit frisch importiertem Modul je Fall: sobald KaTeX einmal geladen
 * ist, setzt der Baustein synchron, und der Weg „Quelltext bis zum Laden“ wäre in jeder anderen Datei nach dem ersten
 * Fall unerreichbar (Re-Review).
 */

type Modul = typeof import("./MathText");
let MathText: Modul["MathText"];

beforeEach(async () => {
  vi.resetModules();
  ({ MathText } = await import("./MathText"));
});

describe("MathText beim ersten Laden", () => {
  // Rot, wenn vor dem Laden nichts stünde (leere Stelle) oder der Quelltext nach dem Setzen stehen bliebe.
  it("zeigt den Quelltext, bis KaTeX geladen ist", async () => {
    const { container } = render(<p><MathText text="Löse $x^2 = 9$" /></p>);
    expect(container.querySelector(".formel-quelle")?.textContent).toBe("$x^2 = 9$");
    expect(container.querySelector(".katex")).toBeNull();
    await waitFor(() => expect(container.querySelector(".katex")).toBeTruthy());
    expect(container.querySelector(".formel-quelle")).toBeNull();
  });

  // B-1721 AK 1: Formel setzen und Quelltext wegnehmen geschehen in einem Schritt. Ein Beobachter sieht jeden DOM-Zwischenstand,
  // den ein `waitFor` treffen könnte. Rot, wenn KaTeX zeichnet und der Quelltext erst einen Render später geht – unter Last
  // traf ein Test genau diese Lücke und sah Formel und `$` zugleich.
  it("zeigt nie Formel und Quelltext zugleich", async () => {
    // Unter <StrictMode> wie `main.tsx`: der doppelte Lauf der Lade-Wirkung hängt einen zweiten Rückruf an (B-650).
    const { container } = render(<StrictMode><p><MathText text="Löse $x^2 = 9$" /></p></StrictMode>);
    let beides = false;
    const beobachter = new MutationObserver(() => {
      if (container.querySelector(".katex") && container.querySelector(".formel-quelle")) beides = true;
    });
    beobachter.observe(container, { childList: true, subtree: true, characterData: true });
    await waitFor(() => {
      expect(container.querySelector(".katex")).toBeTruthy();
      expect(container.querySelector(".formel-quelle")).toBeNull();
    });
    await act(async () => {});
    beobachter.disconnect();
    expect(beides).toBe(false);
  });

  // Absichtserklärung, gemessen: ohne die `lebt`-Sperre bleibt der Fall grün (Mutante L1) – alle Formeln teilen ein
  // Ladeversprechen, dessen Rückrufe in Anmelde-Reihenfolge laufen, also setzt die neueste zuletzt. Rot wird er, wenn die
  // Wirkung nicht an `tex` hängt (die Annotation bliebe `a + b`) oder zwei Formeln stehen blieben.
  it("setzt nach dem Laden die aktuelle Formel, nicht die frühere", async () => {
    const { container, rerender } = render(<p><MathText text="$a + b$" /></p>);
    rerender(<p><MathText text="$c - d$" /></p>);
    await waitFor(() => expect(container.querySelector(".katex")).toBeTruthy());
    await act(async () => {});
    expect(container.querySelectorAll(".katex")).toHaveLength(1);
    expect(container.querySelector("annotation")?.textContent).toBe("c - d");
  });

  // Rot, wenn das Abhängen vor dem Laden einen Fehler wirft (Schreiben in einen entfernten Knoten).
  it("verträgt das Abhängen vor dem Laden", async () => {
    const fehler = vi.spyOn(console, "error").mockImplementation(() => {});
    const { unmount } = render(<p><MathText text="$x$" /></p>);
    unmount();
    await act(async () => { await new Promise((r) => setTimeout(r, 50)); });
    expect(fehler).not.toHaveBeenCalled();
    fehler.mockRestore();
  });
});
