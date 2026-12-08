import { useEffect, useRef, useState } from "react";
import { useChromeT } from "../lib/chromeText";

/**
 * Wörter ordnen (B-1561): Der Server schickt die Wörter der Lösung gemischt (`wordTiles`), das Kind tippt sie in der
 * richtigen Reihenfolge an. Der gelegte Satz – die Wörter mit je einem Leerzeichen – geht wie jede getippte Antwort nach
 * oben; die Bewertung bleibt serverseitig. Eine Hilfe-Form: sie erscheint nur, wenn das Kind die Karte leichter schaltet.
 *
 * Geschwister von `LetterTiles` und aus denselben Gründen so gebaut: gemerkt wird der **Platz** der Kachel (ein Satz
 * kann ein Wort zweimal tragen), neue Kacheln sind eine neue Karte, eine gelegte Kachel ist `aria-disabled` statt
 * `disabled` (ein gesperrter Knopf gäbe den Fokus an `body` ab), und der Fokus folgt der Karte nur, wenn er im Block
 * stand oder verloren war. Ohne Buchstaben-Tastatur: ein Wort wird angetippt oder per Tab und Enter gewählt, Backspace
 * nimmt das letzte zurück.
 */
export function WordTiles({ tiles, value, onChange, gesperrt = false }: {
  tiles: readonly string[];
  value: string;
  onChange: (v: string) => void;
  /** Nichts legen und nichts zurücknehmen – als `aria-disabled`, aus demselben Fokus-Grund wie bei `LetterTiles`. */
  gesperrt?: boolean;
}) {
  const t = useChromeT();
  const [picked, setPicked] = useState<number[]>([]);
  const pool = useRef<HTMLDivElement>(null);

  const [shown, setShown] = useState(tiles);
  if (tiles !== shown) {
    setShown(tiles);
    setPicked([]);
  }

  function update(next: number[]) {
    if (gesperrt) return;
    setPicked(next);
    onChange(next.map((i) => tiles[i]).join(" "));
  }

  // Der Aufrufer hat geleert (nach dem Absenden): die gelegten Kacheln gehören zur alten Antwort.
  useEffect(() => {
    if (value === "" && picked.length > 0) setPicked([]);
  }, [value, picked.length]);

  useEffect(() => {
    const active = document.activeElement;
    if (!active || active === document.body || pool.current?.contains(active)) {
      pool.current?.querySelector<HTMLButtonElement>("button")?.focus();
    }
  }, [tiles]);

  const pick = (i: number) => { if (!picked.includes(i)) update([...picked, i]); };
  const undo = () => update(picked.slice(0, -1));
  const satz = picked.map((i) => tiles[i]).join(" ");

  return (
    <div className="lettertiles" onKeyDown={(e) => { if (e.key === "Backspace") { e.preventDefault(); undo(); } }}>
      {/* Immer im DOM, nur der Inhalt wechselt: so wird jedes gelegte Wort angesagt. */}
      <p className="wordtiles-satz" role="status" aria-live="polite">{satz || " "}</p>
      <div ref={pool} className="lettertiles-pool" role="group" aria-label={t("play.wordsPool")}>
        {tiles.map((tile, i) => (
          <button type="button" key={i} className="btn ghost wordtiles-tile" aria-disabled={gesperrt || picked.includes(i)}
            onClick={() => pick(i)}>{tile}</button>
        ))}
      </div>
      <div className="row" style={{ gap: 8, justifyContent: "center" }}>
        <button type="button" className="btn ghost small" disabled={gesperrt || picked.length === 0} onClick={undo}>{t("play.undo")}</button>
        <button type="button" className="btn ghost small" disabled={gesperrt || picked.length === 0} onClick={() => update([])}>{t("play.restart")}</button>
      </div>
    </div>
  );
}
