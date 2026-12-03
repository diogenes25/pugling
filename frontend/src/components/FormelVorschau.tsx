import { hasMath } from "../lib/mathText";
import { MathText } from "./MathText";

/*
 * Die Vorschauzeile unter einem Editor-Feld (B-1461): Wer im Editor eine Formel tippt, sieht darunter, wie sie beim Kind
 * gesetzt erscheint. Die Zeile steht **nur**, wenn der Text ein gepaartes `$…$` trägt (dieselbe Regel wie `MathText`) –
 * unter jedem Vokabel- oder Preisfeld wäre sie Lärm. Die Bedingung lebt hier, an einer Stelle, nicht an jedem Feld.
 *
 * Mit `feld` steht die Zeile nicht direkt unter ihrem Feld, sondern als volle Zeile am Ende einer Editor-Zeile
 * (`.zeilen-vorschau`) – dort nennt sie das Feld, dessen Formel sie zeigt.
 */
export function FormelVorschau({ text, feld, id }: { text: unknown; feld?: string; id?: string }) {
  if (vorschauFuer(text, "") === undefined) return null;
  return (
    <span id={id} className={feld ? "sub formel-vorschau zeilen-vorschau" : "sub formel-vorschau"}>
      <span className="muted">{feld ? `${feld} – so sieht es das Kind: ` : "So sieht es das Kind: "}</span>
      <MathText text={text as string} />
    </span>
  );
}

/**
 * Die Id der Vorschauzeile für das `aria-describedby` ihres Eingabefelds – nur, solange die Zeile steht. Wer per Tab
 * durch die Felder geht, hört die Vorschau sonst nie: sie steht im DOM neben dem Feld, nicht darin.
 */
export function vorschauFuer(text: unknown, id: string): string | undefined {
  return typeof text === "string" && hasMath(text) ? id : undefined;
}
