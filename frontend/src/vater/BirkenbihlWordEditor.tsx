import { useEffect, useState } from "react";
import { api } from "../lib/api";
import type { BirkenbihlConfig, BirkenbihlSentence, ExerciseDetail, VocabCandidate, WordPair } from "../lib/types";
import { useAction, type ActionState } from "../lib/useAction";
import { StatusBanner } from "../components/StatusBanner";
import { Pflicht } from "../components/Pflicht";
import { AddPanel } from "../components/AddPanel";

/** Die Config, wie sie gespeichert vorliegt: eine Alt-Übung ohne Sätze trägt das Feld gar nicht (B-1243: Typ aus dem Vertrag). */
type StoredConfig = Omit<BirkenbihlConfig, "sentences"> & { sentences?: BirkenbihlSentence[] | null };

/**
 * Wort-für-Wort-Werkzeug einer gespeicherten Birkenbihl-Übung (B-648). Jedes Wort soll eine Vokabel tragen: ein Wort
 * ohne Glosse ist **unvollständig** und trägt eine Marke (die Übung bleibt spielbar, Entscheidung 4). Eine gesetzte
 * Glosse legt die Vokabel im Speicher an (`PUT …/words/{id}`). Steht zu einem unbekannten Wort seine Grundform im
 * Speicher („is" → „be"), schlägt der Server sie vor, und der Creator bestätigt die Form (Entscheidung 5).
 *
 * Der Inhalts-Vollersatz bleibt gesperrt (`CONTENT_EDITABLE`): die Wörter tragen Ids, an denen die Vokabel hängt. Darum
 * schreibt jede Zeile über ihren eigenen Endpunkt, und `onChanged` lässt den Dialog den Server-Stand nachladen – sein
 * Speichern-Knopf schickt die Config sonst aus einem veralteten Stand zurück (B-210).
 */
export function BirkenbihlWordEditor({ detail, route, onChanged }: {
  detail: ExerciseDetail;
  route: string;
  onChanged: () => Promise<void>;
}) {
  const config = detail.config as unknown as StoredConfig;
  // Eine Alt-Übung ohne Sätze trägt das Feld gar nicht; das Werkzeug zeigt dann nur das Hinzufügen.
  const sentences = config.sentences ?? [];
  const action = useAction();
  // Grundform-Vorschläge kommen nur aus einer Dekodierung, nicht aus der gespeicherten Config: einmal die zustandslose
  // Vorschau über alle Sätze zusammen (B-1243 – die Dekodierung arbeitet Wort für Wort, ein Satzende trennt nichts, was
  // sie bräuchte), nach Wort (klein) geschlüsselt.
  const [suggestions, setSuggestions] = useState<Record<string, VocabCandidate>>({});
  const sentencesKey = sentences.map((s) => s.learningSentence).join("\n");
  useEffect(() => {
    let alive = true;
    if (sentences.length === 0) { setSuggestions({}); return; }
    api.decodeBirkenbihl(config.learningLang, config.nativeLang, sentences.map((s) => s.learningSentence).join(" "))
      .then((decoded) => {
        if (!alive) return;
        const next: Record<string, VocabCandidate> = {};
        for (const w of decoded.result)
          if (w.baseFormSuggestion) next[w.learningWord.toLowerCase()] = w.baseFormSuggestion;
        setSuggestions(next);
      })
      // Ohne Vorschläge bleibt das Werkzeug benutzbar; die Glosse lässt sich weiter setzen.
      .catch(() => { if (alive) setSuggestions({}); });
    return () => { alive = false; };
    // Die Sätze, nicht das Objekt: ein Nachladen mit denselben Sätzen fragt nicht erneut.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sentencesKey, config.learningLang, config.nativeLang]);

  async function setGloss(wordId: number, gloss: string) {
    const ok = await action.run(() => api.setBirkenbihlWord(detail.seriesId, detail.seriesUnitId, route, detail.id, wordId,
      { vocabularyId: null, gloss }));
    if (ok) await onChanged();
  }

  async function confirmBaseForm(wordId: number, baseFormId: number, tense: string, person: string, number: string) {
    const ok = await action.run(() => api.setBirkenbihlWord(detail.seriesId, detail.seriesUnitId, route, detail.id, wordId,
      { vocabularyId: null, gloss: null, baseForm: { baseFormId, tense: tense || null, person: person || null, number: number || null } }),
    "Form angelegt und verknüpft.");
    if (ok) await onChanged();
  }

  async function addSentence(sentence: string, translation: string) {
    const ok = await action.run(() => api.addBirkenbihlSentence(detail.seriesId, detail.seriesUnitId, route, detail.id,
      sentence.trim(), translation.trim()), "Satz dekodiert und angefügt.");
    if (ok) await onChanged();
    return ok;
  }

  return (
    <section aria-label="Wort für Wort" className="card" style={{ display: "flex", flexDirection: "column", gap: 8 }}>
      <h3 style={{ margin: 0 }}>Wort für Wort</h3>
      <p className="sub" style={{ margin: 0 }}>
        Jedes Wort braucht eine wörtliche Bedeutung; sie legt die Vokabel im Speicher an. Wörter ohne sie sind
        unvollständig – die Übung bleibt trotzdem spielbar.
      </p>
      {sentences.map((s, i) => (
        <SentenceWords key={s.sentenceId} index={i} sentence={s} suggestions={suggestions} busy={action.busy}
          onGloss={setGloss} onConfirm={confirmBaseForm} />
      ))}
      {/* Zugeklappt wie jedes Hinzufügen neben einem Bestand (B-534); der Knopf darin heißt anders als der Schalter. */}
      <AddPanel label="Satz hinzufügen"><AddSentence busy={action.busy} onAdd={addSentence} /></AddPanel>
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
    </section>
  );
}

/** Die Wörter eines Satzes – props-getrieben, damit die Marke ohne gefälschtes `fetch` prüfbar ist. */
export function SentenceWords({ index, sentence, suggestions, busy, onGloss, onConfirm }: {
  index: number;
  sentence: BirkenbihlSentence;
  suggestions: Record<string, VocabCandidate>;
  busy: ActionState["busy"];
  onGloss: (wordId: number, gloss: string) => void;
  onConfirm: (wordId: number, baseFormId: number, tense: string, person: string, number: string) => void;
}) {
  return (
    <div>
      <p style={{ margin: "4px 0" }}><b>Satz {index + 1}:</b> {sentence.learningSentence}</p>
      <ul style={{ listStyle: "none", padding: 0, margin: 0, display: "flex", flexDirection: "column", gap: 4 }}>
        {sentence.decoding.map((w) => (
          <WordRow key={w.wordId} word={w} scope={`Satz ${index + 1}`} busy={busy}
            suggestion={w.vocabularyId == null ? suggestions[w.learningWord.toLowerCase()] : undefined}
            onGloss={onGloss} onConfirm={onConfirm} />
        ))}
      </ul>
    </div>
  );
}

function WordRow({ word, scope, suggestion, busy, onGloss, onConfirm }: {
  word: WordPair;
  scope: string;
  suggestion?: VocabCandidate;
  busy: boolean;
  onGloss: (wordId: number, gloss: string) => void;
  onConfirm: (wordId: number, baseFormId: number, tense: string, person: string, number: string) => void;
}) {
  const saved = word.gloss ?? "";
  const [draft, setDraft] = useState(saved);
  useEffect(() => setDraft(saved), [saved]);
  const [tense, setTense] = useState("");
  const [person, setPerson] = useState("");
  const [number, setNumber] = useState("");
  const label = `${word.learningWord} (${scope})`;
  const incomplete = !saved.trim();

  return (
    <li className="row" style={{ gap: 6, alignItems: "center", flexWrap: "wrap" }}>
      <span style={{ minWidth: 90 }}><b>{word.learningWord}</b></span>
      <input aria-label={`wörtlich: ${label}`} value={draft} placeholder="wörtlich"
        onChange={(e) => setDraft(e.target.value)} />
      <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} aria-label={`Übernehmen: ${label}`}
        disabled={busy || draft.trim() === saved.trim()} onClick={() => onGloss(word.wordId, draft.trim())}>
        Übernehmen
      </button>
      {incomplete && <span className="chip" style={{ padding: "2px 8px" }}>unvollständig</span>}
      {suggestion && (
        <span className="row" style={{ gap: 4, alignItems: "center", flexWrap: "wrap" }}>
          <span className="sub" style={{ margin: 0 }}>Form von „{suggestion.word}" ({suggestion.translation})?</span>
          <input aria-label={`Zeit: ${label}`} value={tense} placeholder="Zeit" style={{ maxWidth: 90 }}
            onChange={(e) => setTense(e.target.value)} />
          <input aria-label={`Person: ${label}`} value={person} placeholder="Person" style={{ maxWidth: 70 }}
            onChange={(e) => setPerson(e.target.value)} />
          <input aria-label={`Zahl: ${label}`} value={number} placeholder="Zahl" style={{ maxWidth: 90 }}
            onChange={(e) => setNumber(e.target.value)} />
          <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={busy}
            onClick={() => onConfirm(word.wordId, suggestion.vocabularyId, tense.trim(), person.trim(), number.trim())}>
            Als Form von „{suggestion.word}" anlegen
          </button>
        </span>
      )}
    </li>
  );
}

function AddSentence({ busy, onAdd }: { busy: boolean; onAdd: (sentence: string, translation: string) => Promise<boolean> }) {
  const [sentence, setSentence] = useState("");
  const [translation, setTranslation] = useState("");
  return (
    <div className="row" style={{ gap: 6, alignItems: "flex-end", flexWrap: "wrap" }}>
      <div className="field"><label htmlFor="bb-neuer-satz">Neuer Satz <Pflicht /></label>
        <input id="bb-neuer-satz" value={sentence} onChange={(e) => setSentence(e.target.value)} /></div>
      <div className="field"><label htmlFor="bb-neue-uebersetzung">Übersetzung</label>
        <input id="bb-neue-uebersetzung" value={translation} onChange={(e) => setTranslation(e.target.value)} /></div>
      <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={busy || !sentence.trim()}
        onClick={async () => {
          if (!sentence.trim()) return;
          if (await onAdd(sentence, translation)) { setSentence(""); setTranslation(""); }
        }}>
        Satz dekodieren und anfügen
      </button>
    </div>
  );
}
