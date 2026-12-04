import { useTranslation } from "react-i18next";
import type { WordMastery } from "../lib/types";
import { MathText } from "../components/MathText";
import { spokenMath } from "../lib/mathText";
import { WissensBalken } from "./WissensSprung";

/*
 * Die Bausteine der Wortliste (B-1158): nur Props, kein `useSohn` – so prüft ein Test sie ohne die Shell und ohne Mock.
 */

/**
 * Der Server ordnet das Rollup nach der Beherrschung (Leitner); den Wissensgrad rechnet er je Seite, nicht in der
 * Sortierung. Darum ordnet die Liste die geladenen Wörter selbst nach dem Wissensgrad, schwächste zuerst.
 */
export function ordneNachWissen(words: readonly WordMastery[]): WordMastery[] {
  return [...words].sort((a, b) => (a.knowledgePercent ?? 0) - (b.knowledgePercent ?? 0) || a.vocabularyId - b.vocabularyId);
}

/**
 * Eine Zeile: Vorgabe, Wissensgrad, und die Lösung hinter einem Knopf (Entscheidung 7) – eine Liste mit beiden Seiten wäre vor
 * einem Test ein Nachschlagewerk. Rein über Props, damit sie ohne Server prüfbar ist. Der Knopfname nennt die Vorgabe der Zeile
 * (B-1244) – sonst hört ein Screenreader lauter gleiche Knöpfe –, nie die Lösung, die er verbergen soll.
 */
export function WortZeile({ word, offen, onToggle }: { word: WordMastery; offen: boolean; onToggle: () => void }) {
  const { t } = useTranslation();
  // B-1495: eine Vorgabe mit Formel steht gesetzt wie auf der Karte (B-638), und ihr Knopfname sagt „Formel“ statt LaTeX.
  const vorgabe = spokenMath(word.translation, t("play.formula"));
  return (
    <div className="wort-zeile">
      <div className="row" style={{ alignItems: "center", gap: 8 }}>
        <b className="test-prompt"><MathText text={word.translation} /></b>
        <button type="button" className="btn ghost small" style={{ width: "auto", marginLeft: "auto" }}
          aria-expanded={offen} onClick={onToggle}
          aria-label={t(offen ? "words.hideFor" : "words.revealFor", { prompt: vorgabe })}>
          {offen ? t("words.hide") : t("words.reveal")}
        </button>
      </div>
      {offen && <div className="richtig" style={{ margin: "4px 0" }}><MathText text={word.word} /></div>}
      <WissensBalken percent={word.knowledgePercent ?? 0} />
    </div>
  );
}
