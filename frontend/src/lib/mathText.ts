/*
 * Formeln im Aufgabentext (B-638): `$…$` ist eine Formel, alles andere Text.
 *
 * Die Regel ist die von Pandoc, weil Englisch-Stoff Preise trägt: ein öffnendes `$` steht nicht vor einem Leerzeichen,
 * ein schließendes nicht hinter einem Leerzeichen und nicht vor einer Ziffer. So bleibt „it costs $5 and $6“ Text – das
 * zweite `$` hängt hinter einem Leerzeichen. Ein `$` ohne passenden Partner bleibt Text, `\$` ist ein Dollarzeichen.
 * `$$…$$` gibt es bewusst nicht (B-638, Entscheidung 2).
 *
 * Rein und ohne DOM: dieselbe Zerlegung trägt den Baustein `MathText` und die Ansage (`TaskAnnouncer`), damit beide nie
 * verschieden reden.
 */

/** Ein Stück: gewöhnlicher Text (mit `\$` schon als `$`) oder eine Formel als LaTeX-Quelltext. */
export type MathPart = { text: string } | { math: string };

const isSpace = (c: string | undefined) => c !== undefined && /\s/.test(c);
const isDigit = (c: string | undefined) => c !== undefined && c >= "0" && c <= "9";

/** Das schließende `$` zur Formel ab `open`, oder -1. Ein `\$` in der Formel gehört zum Quelltext. */
function closingDollar(text: string, open: number): number {
  for (let j = open + 2; j < text.length; j++) {
    if (text[j] === "\\") { j++; continue; }
    if (text[j] === "$" && !isSpace(text[j - 1]) && !isDigit(text[j + 1]) && text[j + 1] !== "$") return j;
  }
  return -1;
}

/** Zerlegt einen Text in Text- und Formelstücke. Ohne Formel kommt der Text als ein Stück zurück. */
export function mathParts(text: string): MathPart[] {
  const parts: MathPart[] = [];
  let buffer = "";
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if (c === "\\" && text[i + 1] === "$") { buffer += "$"; i++; continue; }
    // Ein `$` neben einem `$` ist kein Rand: `$$…$$` bleibt Text statt einer Formel mit Dollarresten.
    if (c === "$" && text[i - 1] !== "$" && text[i + 1] !== undefined && !isSpace(text[i + 1]) && text[i + 1] !== "$") {
      const close = closingDollar(text, i);
      if (close > 0) {
        if (buffer) parts.push({ text: buffer });
        buffer = "";
        parts.push({ math: text.slice(i + 1, close) });
        i = close;
        continue;
      }
    }
    buffer += c;
  }
  if (buffer || parts.length === 0) parts.push({ text: buffer });
  return parts;
}

/** Ob der Text eine Formel trägt – dann liest ihn keine Stimme vor (B-638, Entscheidung 5). */
export function hasMath(text: string | null | undefined): boolean {
  return !!text && text.includes("$") && mathParts(text).some((p) => "math" in p);
}

/** Der Text für eine Ansage: jede Formel als `wort` statt als Quelltext. */
export function spokenMath(text: string, wort: string): string {
  if (!text.includes("$")) return text;
  return mathParts(text).map((p) => ("math" in p ? wort : p.text)).join("");
}
