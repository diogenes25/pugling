import { useTranslation } from "react-i18next";
import { ClozePrompt } from "../components/ClozePrompt";
import { clozeSentence } from "../lib/cloze";
import { wissensSprung } from "../lib/wissen";
import type { KnowledgeJump } from "../lib/types";
import { WissensSprung } from "./WissensSprung";

/**
 * Eine Zeile einer Auswertung (Abschlusstest, Bonus-Runde): was gefragt war, was das Kind geantwortet hat, was richtig ist
 * – untereinander, damit die drei nicht in einer Zeile ineinanderlaufen. Ein Lückentext zeigt nur den Satz um seine
 * Lücke: alle Lücken teilen denselben Text, und der ganze Absatz in jeder Zeile begrub die Antworten.
 *
 * `zeigeAntwort` ist aus, wo es keine getippte Antwort gibt (selbst eingeschätzt) – dort ist nur die Lösung die Lehre.
 * Eine richtige Antwort wird nicht wiederholt: sie steht ohnehin als Lösung da.
 */
export function ErgebnisZeile({ prompt, gapIndex, expected, givenAnswer, wasCorrect, misspelled = false, akzent = false,
  zeigeAntwort, wissen = null }: {
  prompt?: string | null; gapIndex?: number | null; expected: string; givenAnswer?: string | null; wasCorrect: boolean;
  misspelled?: boolean;
  /** B-624: falsch nur am Akzent und halb gewertet (Mischrunde) – der Kasten hielt. Geht vor „falsch geschrieben“. */
  akzent?: boolean;
  zeigeAntwort: boolean;
  /** B-1158: wie die Antwort den Wissensgrad des Wortes bewegt hat – erst hier, auf der Auswertung, nie während des Tests. */
  wissen?: KnowledgeJump | null;
}) {
  const { t } = useTranslation();
  const sprung = wissensSprung(wissen);
  return (
    <div className="ergebnis-zeile">
      {/* B-524: „falsch geschrieben" ist eine eigene Lehre – das Wort war da, die Schreibweise nicht. */}
      <span aria-hidden="true">{wasCorrect ? "✅" : akzent || misspelled ? "✏️" : "❌"}</span>
      <div>
        <span className="sr-only">{wasCorrect ? t("test.correct") : akzent ? t("test.accentSlip") : misspelled ? t("test.misspelled") : t("test.incorrect")}</span>
        <ClozePrompt text={prompt ? clozeSentence(prompt, gapIndex) : null} gapIndex={gapIndex} className="test-prompt" />
        {zeigeAntwort && !wasCorrect && (
          <div className="falsch">
            {givenAnswer?.trim() ? t("test.answerYou", { given: givenAnswer }) : t("test.answerNone")}
            {akzent ? <> · {t("test.accentSlip")}</> : misspelled && <> · {t("test.misspelled")}</>}
          </div>
        )}
        <div className="richtig">{t("test.answerRight", { expected })}</div>
        {sprung && <WissensSprung sprung={sprung} />}
      </div>
    </div>
  );
}
