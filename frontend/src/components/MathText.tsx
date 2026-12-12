import { useLayoutEffect, useRef, useState } from "react";
import { mathParts } from "../lib/mathText";

/*
 * Formeln im Aufgabentext (B-638): `$…$` wird mit KaTeX gesetzt, alles andere bleibt Text.
 *
 * KaTeX kommt erst, wenn eine Formel erscheint (dynamischer Import): die Arcade ohne Mathe lädt nichts dazu. Bis es da
 * ist – oder wenn es scheitert –, steht der Quelltext. Gesetzt wird mit `katex.render` in einen Knoten **ohne**
 * React-Kinder, nie als HTML-String (`trust: false`, `throwOnError: false`, Entscheidung 4): React und KaTeX schreiben
 * so nie in denselben Knoten, und Nutzertext wird nie zu Markup.
 */

type Katex = typeof import("katex").default;
let katexLaden: Promise<Katex> | null = null;
/** Das geladene Modul – ab dann setzt jede neue Formel vor dem Zeichnen, ohne Quelltext-Aufblitzen. */
let katexGeladen: Katex | null = null;

/** Lädt KaTeX samt Stil einmal je Seite; ein Fehlschlag darf beim nächsten Mal neu versuchen. */
function ladeKatex(): Promise<Katex> {
  katexLaden ??= Promise.all([import("katex"), import("katex/dist/katex.min.css")])
    .then(([modul]) => (katexGeladen = modul.default))
    .catch((fehler: unknown) => {
      katexLaden = null;
      throw fehler;
    });
  return katexLaden;
}

/** Setzt `tex` in `ziel`; `false`, wenn KaTeX wirft (trotz `throwOnError: false`, etwa im Quirks-Modus). */
function setze(katex: Katex, tex: string, ziel: HTMLElement): boolean {
  try {
    katex.render(tex, ziel, { throwOnError: false, trust: false });
    return true;
  } catch {
    ziel.textContent = "";
    return false;
  }
}

/** Eine Formel: erst der Quelltext, dann – sobald KaTeX sie gesetzt hat – die Formel. */
function Formel({ tex }: { tex: string }) {
  const ziel = useRef<HTMLSpanElement>(null);
  const [gesetzt, setGesetzt] = useState(false);
  // Das geladene KaTeX als Zustand: der Lade-Rückruf zeichnet nicht selbst, er löst nur den Render aus, der zeichnet.
  const [katex, setKatex] = useState<Katex | null>(katexGeladen);
  useLayoutEffect(() => {
    if (katex) return;
    let lebt = true;
    ladeKatex().then((geladen) => { if (lebt) setKatex(() => geladen); }, () => {});
    return () => { lebt = false; };
  }, [katex]);
  /*
   * B-1721: Setzen und Quelltext-Wegnehmen in EINEM Commit. Zeichnete der Lade-Rückruf selbst, stünde die Formel im DOM,
   * bis ein geplanter Render den Quelltext nimmt – dazwischen beide (ein Bild lang sichtbar, und ein Test, der auf `.katex`
   * wartet, sah noch `$`). Ein `setState` in der Layout-Wirkung zieht React vor dem Zeichnen synchron nach.
   * Ist KaTeX schon da, steht die Formel so auch vor dem ersten Zeichnen.
   */
  useLayoutEffect(() => {
    // Eine geänderte Formel löscht die alte, bevor die neue steht – sonst stünden Quelltext und alte Formel nebeneinander.
    if (ziel.current) ziel.current.textContent = "";
    setGesetzt(katex !== null && ziel.current !== null && setze(katex, tex, ziel.current));
  }, [tex, katex]);
  return (
    <span className="formel">
      {!gesetzt && <span className="formel-quelle">${tex}$</span>}
      <span ref={ziel} />
    </span>
  );
}

/** Platzhalter für einen Wert in einem übersetzten Satz (`t(…, { expected: WERT })`), damit der Wert als Formel steht. */
export const WERT = "\u2063";

/** Ein übersetzter Satz, in dem `WERT` den Text `wert` vertritt – der Wert mit Formeln, der Satz als Text. */
export function SatzMitFormel({ satz, wert }: { satz: string; wert: string }) {
  const i = satz.indexOf(WERT);
  if (i < 0) return <>{satz}</>;
  return <>{satz.slice(0, i)}<MathText text={wert} />{satz.slice(i + WERT.length)}</>;
}

/**
 * Ein Text mit Formeln. Ohne `$` bleibt er ein nackter Textknoten – jede Vokabelkarte rendert genau wie vorher (AK 10).
 */
export function MathText({ text }: { text: string }) {
  if (!text.includes("$")) return <>{text}</>;
  const parts = mathParts(text);
  if (parts.length === 1 && "text" in parts[0]) return <>{parts[0].text}</>;
  return <>{parts.map((p, i) => ("math" in p ? <Formel key={i} tex={p.math} /> : p.text))}</>;
}
