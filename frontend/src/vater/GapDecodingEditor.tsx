import { useEffect, useId, useRef, useState } from "react";
import { api } from "../lib/api";
import { clozeSentence } from "../lib/cloze";
import { LANGUAGES } from "../lib/languages";
import type { WordPair } from "../lib/types";
import { useAction } from "../lib/useAction";
import { StatusBanner } from "../components/StatusBanner";
import { confirmAction } from "../lib/ui";

/** Ein Paar der Dekodierung, wie das Formular es hält – ohne Id und Link, die setzt der Server (B-650). */
export type GapPair = Pick<WordPair, "learningWord" | "gloss" | "vocabularyId">;

/**
 * Der Satz der Lücke mit eingesetzten Lösungen – der Vorschlag fürs Ermitteln. Eine Lücke ohne bekanntes Wort (eine
 * Speicher-Lücke ohne Satzform) bleibt als `{{n}}` stehen: der Vater sieht so, wo er das Wort selbst eintragen muss.
 */
export function gapDecodingSentence(text: string, gapIndex: number, fills: Record<number, string>): string {
  return clozeSentence(text, gapIndex)
    .replace(/\{\{(\d+)\}\}/g, (whole, n: string) => fills[Number(n)]?.trim() || whole)
    .trim();
}

/**
 * Ob die Zeile das gesuchte Wort überhaupt enthält – je Paar das ganze Wort oder ein Teil davon („l'école“), ohne
 * Groß-/Kleinschreibung, wie der Server ausblendet. Ohne ein solches Paar schickt der Server dem Kind keine Zeile
 * (`ClozeGaps.WithDecodings`); das Formular sagt es, statt still „Gespeichert.“ zu melden. Leere Lösungen (eine
 * Speicherlücke ohne Satzform) kennt das Formular nicht – dann gilt die Zeile als passend.
 */
export function decodingHoldsSolution(pairs: readonly GapPair[], solutions: readonly string[]): boolean {
  const wanted = solutions.map((s) => s.trim().toLowerCase()).filter(Boolean);
  if (wanted.length === 0) return true;
  const words = new Set(wanted.flatMap((s) => [s, ...s.split(/[^\p{L}\p{N}']+/u)]).filter(Boolean));
  return pairs.some((p) => {
    const w = p.learningWord.trim().toLowerCase();
    return words.has(w) || w.split(/[^\p{L}\p{N}]+/u).some((part) => part && words.has(part));
  });
}

/**
 * Die Lösung, an der der Server die Zeile misst: die Satzform, sonst die Antwort – **ohne** „auch richtig“. Eine
 * Alternative blendet er nur mit aus; steht allein sie in der Zeile, bekommt das Kind keine (`ClozeGaps.MaskedDecoding`).
 */
export function gapSolutions(row: { form?: string | null; answer?: string | null }): string[] {
  return [row.form?.trim() || row.answer || ""];
}

/**
 * Die Sprachen des Ermittelns, einmal je Übung im `ConfigEditor` gehalten – nicht im Lücken-Editor: der hängt am Schlüssel
 * der Lückennummer und wird bei jeder Änderung des Vaters neu gebaut, was eine gewählte Sprache still auf Englisch zurücksetzte.
 * `learning` bleibt `null`, bis der Vater eine wählt; bis dahin nimmt jede Lücke die Sprache ihres Speicherschlüssels.
 */
export interface GapLangs { learning: string | null; native: string }

export const DEFAULT_GAP_LANGS: GapLangs = { learning: null, native: "de" };

/** Die Lernsprache aus einem Speicherschlüssel („en_home_de_heim" → „en"), sonst Englisch. */
function learningLangOf(vocabKey: string | null): string {
  const prefix = vocabKey?.split("_")[0] ?? "";
  return LANGUAGES.some((l) => l.code === prefix) ? prefix : "en";
}

/** Bedeutungen gelten als gleich, wenn sie sich nur in Groß-/Kleinschreibung und Rand-Leerzeichen unterscheiden (B-1420). */
function gleicheBedeutung(a: string | null | undefined, b: string | null | undefined): boolean {
  return (a ?? "").trim().toLocaleLowerCase() === (b ?? "").trim().toLocaleLowerCase();
}

/** Je Wortplatz die Bedeutung, mit der eine Speicherkarte kam, und ihre Id (B-1420). */
type Herkunft = Map<number, { gloss: string | null; vocabularyId: number }>;

function herkunftAus(pairs: readonly GapPair[]): Herkunft {
  const map: Herkunft = new Map();
  pairs.forEach((p, i) => { if (p.vocabularyId != null) map.set(i, { gloss: p.gloss ?? null, vocabularyId: p.vocabularyId }); });
  return map;
}

/**
 * B-650: die Wort-für-Wort-Zeile (Birkenbihl) einer Lücke. Sie steht beim Kind unter dem Satz; das gesuchte Wort blendet
 * der Server aus und lässt seine Bedeutung als Hinweis stehen („Tom rennt heim."). Darum zeigt die Liste hier jedes Wort
 * offen – der Vater pflegt die Bedeutungen, das Ausblenden ist nicht seine Arbeit.
 *
 * Ermittelt wird über die zustandslose Dekodierung des Vokabelspeichers (dieselbe wie im Birkenbihl-Editor); die Sprachen
 * gehören nur zu diesem Schritt und werden nicht gespeichert – ein Lückentext trägt keine.
 */
export function GapDecodingEditor({ value, sentence, solutions, vocabKey, langs, onLangsChange, onChange }: {
  value: GapPair[] | null;
  sentence: string;
  /** Die Lösung der Lücke (`gapSolutions`) – für den Hinweis, wenn die Zeile das Wort nicht mehr enthält. */
  solutions: readonly string[];
  vocabKey: string | null;
  langs: GapLangs;
  onLangsChange: (langs: GapLangs) => void;
  onChange: (pairs: GapPair[] | null) => void;
}) {
  const id = useId();
  const action = useAction();
  // Der getippte Satz gilt nur für den Vorschlag, gegen den er getippt wurde: ändern sich Text, Lösung oder Satzform,
  // steht wieder der neue Vorschlag da – sonst ermittelte „Neu ermitteln“ das alte Wort.
  const [draft, setDraft] = useState<{ basis: string; text: string } | null>(null);
  const learningLang = langs.learning ?? learningLangOf(vocabKey);
  const nativeLang = langs.native;
  const pairs = value ?? [];
  const toDecode = draft && draft.basis === sentence ? draft.text : sentence;
  const stale = pairs.length > 0 && !decodingHoldsSolution(pairs, solutions);
  // Ein Ergebnis, das nach dem Löschen dieser Lücke ankommt, gehört nirgends hin: der Rückruf kennt nur den Zeilenplatz.
  // Im Effekt gesetzt, nicht nur beim Anlegen: StrictMode baut den Effekt einmal ab und wieder auf.
  const mounted = useRef(false);
  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; };
  }, []);
  // Und es geht an den Rückruf des jüngsten Renders: der beim Klick gefangene zeigt nach dem Löschen einer Lücke darüber
  // auf den falschen Zeilenplatz.
  const onChangeRef = useRef(onChange);
  useEffect(() => { onChangeRef.current = onChange; });
  /*
   * B-1420: welche Bedeutung von einer Speicherkarte kam – aus dem geladenen Stand und aus jedem Ermitteln. Solange die
   * getippte Bedeutung ihr gleicht, bleibt die Karte (eine korrigierte Großschreibung kappt sie nicht); zurückgetippt kommt
   * sie wieder. Nur ein Ermitteln oder das Entfernen der Zeile setzt sie neu.
   */
  const herkunft = useRef<Herkunft | null>(null);
  if (herkunft.current === null) herkunft.current = herkunftAus(pairs);
  // B-1420: ein Ermitteln ohne einen Speicher-Treffer – gemerkt mit der Lernsprache, unter der es lief (ohne Schlüssel steht
  // sie auf Englisch, und ein französischer Satz fände still nichts). Mit einer anderen Sprache gilt der Hinweis nicht mehr.
  const [ohneTreffer, setOhneTreffer] = useState<string | null>(null);

  async function decode() {
    if (!toDecode.trim()) return;
    // B-1420: eine Bedeutung ohne Karte hat jemand geschrieben oder bewusst stehen lassen – das Ermitteln ersetzt sie.
    if (pairs.some((p) => p.gloss?.trim() && p.vocabularyId == null)
      && !confirmAction("„Neu ermitteln“ ersetzt auch die Bedeutungen ohne Speicherkarte. Trotzdem neu ermitteln?")) return;
    const lang = learningLang;
    const decoded = await action.runFor(() => api.decodeBirkenbihl(lang, nativeLang, toDecode));
    if (!decoded || !mounted.current) return;
    const next = decoded.result.map((w) => ({ learningWord: w.learningWord, gloss: w.gloss ?? null, vocabularyId: w.vocabularyId ?? null }));
    herkunft.current = herkunftAus(next);
    setOhneTreffer(next.length > 0 && next.every((w) => w.vocabularyId == null) ? lang : null);
    onChangeRef.current(next);
  }

  function setGloss(i: number, gloss: string) {
    // Eine echt andere Bedeutung gehört nicht mehr zur Speicherkarte, aus der sie kam; eine gleiche behält sie (B-1420).
    const karte = herkunft.current?.get(i);
    const vocabularyId = karte && gleicheBedeutung(gloss, karte.gloss) ? karte.vocabularyId : null;
    onChange(pairs.map((p, n) => (n === i ? { ...p, gloss: gloss || null, vocabularyId } : p)));
  }

  return (
    <fieldset className="field" style={{ flexBasis: "100%", minWidth: 0 }}>
      <legend className="label-row">Wort für Wort <span className="sub">(optional)</span></legend>
      <div className="row" style={{ gap: 6, alignItems: "flex-end", flexWrap: "wrap" }}>
        <div className="field" style={{ flex: "1 1 220px" }}>
          <label htmlFor={`${id}-satz`}>Satz mit eingesetztem Wort</label>
          <input id={`${id}-satz`} value={toDecode} onChange={(e) => setDraft({ basis: sentence, text: e.target.value })}
            placeholder="Tom runs home." />
        </div>
        <div className="field" style={{ flex: "none" }}>
          <label htmlFor={`${id}-lern`}>Lernsprache</label>
          <select id={`${id}-lern`} value={learningLang} onChange={(e) => onLangsChange({ ...langs, learning: e.target.value })}>
            {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
          </select>
        </div>
        <div className="field" style={{ flex: "none" }}>
          <label htmlFor={`${id}-mutter`}>Bedeutung in</label>
          <select id={`${id}-mutter`} value={nativeLang} onChange={(e) => onLangsChange({ ...langs, native: e.target.value })}>
            {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
          </select>
        </div>
        <button type="button" className="btn secondary" onClick={decode} disabled={action.busy || !toDecode.trim()}>
          {pairs.length ? "Neu ermitteln" : "Ermitteln"}
        </button>
        {pairs.length > 0 && (
          // Nicht „Zeile entfernen“: so heißt schon das × der Lücke selbst, und ein Name träfe zwei Knöpfe.
          <button type="button" className="btn secondary" onClick={() => { setDraft(null); herkunft.current = new Map(); setOhneTreffer(null); onChange(null); }} disabled={action.busy}>
            Wort-für-Wort-Zeile entfernen
          </button>
        )}
      </div>
      {pairs.length > 0 && (
        <ul className="decoding-editor" style={{ listStyle: "none", padding: 0, display: "flex", flexWrap: "wrap", gap: 8 }}>
          {pairs.map((p, i) => (
            <li key={i} className="field" style={{ flex: "none", width: 130 }}>
              <label htmlFor={`${id}-w${i}`} aria-hidden="true">{p.learningWord}</label>
              <input id={`${id}-w${i}`} value={p.gloss ?? ""} onChange={(e) => setGloss(i, e.target.value)}
                placeholder="Bedeutung" aria-label={`Bedeutung von „${p.learningWord}“`} />
            </li>
          ))}
        </ul>
      )}
      {/* Die Region steht immer da, nur ihr Text kommt und geht – sonst kündigt ein Screenreader den Hinweis nicht an. */}
      <p className="sub" role="status">
        {stale && "Das gesuchte Wort fehlt in der Zeile – das Kind bekommt sie so nicht zu sehen. Neu ermitteln?"}
        {ohneTreffer !== null && ohneTreffer === learningLang && (
          <span>{stale ? " " : ""}Kein Wort im Vokabelspeicher gefunden (Lernsprache: {LANGUAGES.find((l) => l.code === ohneTreffer)?.label ?? ohneTreffer}) – stimmt die Lernsprache?</span>
        )}
      </p>
      <StatusBanner message={action.message} />
    </fieldset>
  );
}
