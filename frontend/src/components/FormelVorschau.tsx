import { hasMath } from "../lib/mathText";
import { MathText } from "./MathText";

/*
 * Die Vorschauzeile unter einem Editor-Feld (B-1461): Wer im Editor eine Formel tippt, sieht darunter, wie sie beim Kind
 * gesetzt erscheint. Die Zeile steht **nur**, wenn der Text ein gepaartes `$…$` trägt (dieselbe Regel wie `MathText`) –
 * unter jedem Vokabel- oder Preisfeld wäre sie Lärm. Die Bedingung lebt hier, an einer Stelle, nicht an jedem Feld.
 *
 * Mit `feld` steht die Zeile nicht direkt unter ihrem Feld, sondern als volle Zeile am Ende einer Editor-Zeile
 * (`.zeilen-vorschau`) – dort nennt sie das Feld, dessen Formel sie zeigt.
 *
 * Mit `zeilenweise` (B-1551, Rechenweg) setzt sie jede Zeile für sich als nummerierten Schritt – so wie das Kind ihn sieht;
 * als ein Text fielen die Umbrüche zu Leerzeichen zusammen, und ein `$…$` über eine Zeilengrenze erschiene nur hier gesetzt.
 */
export function FormelVorschau({ text, feld, id, zeilenweise }: {
  text: unknown; feld?: string; id?: string; zeilenweise?: boolean;
}) {
  if (vorschauFuer(text, "") === undefined) return null;
  // Eine Liste gehört nicht in ein `span`: zeilenweise ist der Rahmen ein Block.
  const Rahmen = zeilenweise ? "div" : "span";
  return (
    <Rahmen id={id} className={feld ? "sub formel-vorschau zeilen-vorschau" : "sub formel-vorschau"}>
      <span className="muted">{feld ? `${feld} – so sieht es das Kind: ` : "So sieht es das Kind: "}</span>
      {zeilenweise
        ? <ol>{(text as string).split("\n").map((z) => z.trim()).filter((z) => z.length > 0)
            .map((z, i) => <li key={i}><MathText text={z} /></li>)}</ol>
        : <MathText text={text as string} />}
    </Rahmen>
  );
}

/**
 * Die Id der Vorschauzeile für das `aria-describedby` ihres Eingabefelds – nur, solange die Zeile steht. Wer per Tab
 * durch die Felder geht, hört die Vorschau sonst nie: sie steht im DOM neben dem Feld, nicht darin.
 */
export function vorschauFuer(text: unknown, id: string): string | undefined {
  return typeof text === "string" && hasMath(text) ? id : undefined;
}
