import { useRef } from "react";
import { useTranslation } from "react-i18next";
import { LetterBoxes } from "../components/LetterBoxes";
import { SonderzeichenLeiste } from "../components/Sonderzeichen";
import { felderAus, wertAus } from "../lib/antwortfelder";
import { einsetzen } from "../lib/sonderzeichen";

/**
 * B-625: ein Eintrag mit mehreren Formen, je Form ein Feld – eine Kästchenreihe je Maske (`masken`) oder ein Textfeld je
 * Teil. Die Felder tragen keine Beschriftung außer ihrer Nummer: welche Form in welches Feld kommt, ist gleich
 * (Entscheidung 4), und eine Beschriftung verriete die Form.
 *
 * Enter springt ins nächste Feld – in die nächste Kästchenreihe bzw. das nächste Textfeld –, erst im letzten schickt es
 * ab: sonst ginge im Test (binär) eine Antwort mit leeren Formen ab, nur weil das Kind Enter wie bei einer Reihe drückte.
 * Die Sonderzeichen-Leiste steht einmal darunter und schreibt ins zuletzt fokussierte Feld; bei den Kästchen trägt jede
 * Reihe ihre eigene, weil ein Zeichen dort in ein bestimmtes Kästchen gehört.
 */
export function Antwortfelder({ anzahl, masken, wert, onWert, onAbschicken, gesperrt, feldName, zeichen }: {
  anzahl: number;
  /** Je Feld eine Kästchen-Maske (Kästchenstufe), sonst `null` – dann Textfelder. */
  masken: readonly string[] | null;
  wert: string;
  onWert: (wert: string) => void;
  onAbschicken: () => void;
  gesperrt: boolean;
  feldName: string;
  zeichen: readonly string[];
}) {
  const { t } = useTranslation();
  const felder = felderAus(wert, anzahl);
  const refs = useRef<(HTMLInputElement | null)[]>([]);
  const reihen = useRef<(HTMLDivElement | null)[]>([]);
  const zuletzt = useRef(0);
  const setzen = (i: number, v: string) => onWert(wertAus(felder.map((f, j) => (j === i ? v : f))));
  const name = (i: number) => t("lektion.fieldOf", { name: feldName, n: i + 1, total: anzahl });

  if (masken) {
    return (
      <div className="antwortfelder" role="group" aria-label={feldName}>
        {masken.map((maske, i) => (
          <div key={i} ref={(el) => { reihen.current[i] = el; }} className="antwortfeld-reihe" role="group" aria-label={name(i)}>
            <LetterBoxes length={maske.length} pattern={maske} value={felder[i]} onChange={(v) => setzen(i, v)}
              onSubmit={i < anzahl - 1 ? () => reihen.current[i + 1]?.querySelector("input")?.focus() : onAbschicken}
              gesperrt={gesperrt} sonderzeichen={zeichen} />
          </div>
        ))}
      </div>
    );
  }
  return (
    <form className="antwortfelder" role="group" aria-label={feldName} onSubmit={(e) => e.preventDefault()}>
      {felder.map((f, i) => (
        <input
          key={i}
          ref={(el) => { refs.current[i] = el; }}
          className="lektion-feld" aria-label={name(i)} name={`answer-part-${i}`}
          autoComplete="off" autoCapitalize="off" autoCorrect="off" spellCheck={false}
          enterKeyHint={i < anzahl - 1 ? "next" : "done"}
          value={f} readOnly={gesperrt}
          onFocus={() => { zuletzt.current = i; }}
          onChange={(e) => setzen(i, e.target.value)}
          onKeyDown={(e) => {
            if (e.key !== "Enter") return;
            e.preventDefault();
            if (i < anzahl - 1) refs.current[i + 1]?.focus();
            else onAbschicken();
          }}
        />
      ))}
      <SonderzeichenLeiste zeichen={zeichen} gesperrt={gesperrt}
        // Nach einem Kartenwechsel mit weniger Feldern zeigte der alte Index ins Leere.
        onZeichen={(z) => { const i = Math.min(zuletzt.current, anzahl - 1); einsetzen(refs.current[i], felder[i], z, (v) => setzen(i, v)); }} />
    </form>
  );
}
