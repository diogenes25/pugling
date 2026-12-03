import { useTranslation } from "react-i18next";
import { ClozePrompt } from "../components/ClozePrompt";
import { SatzMitFormel, WERT } from "../components/MathText";
import { clozeSentence } from "../lib/cloze";
import { wissensSprung } from "../lib/wissen";
import type { KnowledgeJump } from "../lib/types";
import { WissensSprung } from "./WissensSprung";
import { FeldErgebnisse } from "./Lektion";
import { feldZeilen } from "../lib/antwortfelder";

/**
 * Eine Zeile einer Auswertung (Abschlusstest, Bonus-Runde): was gefragt war, was das Kind geantwortet hat, was richtig ist
 * – untereinander, damit die drei nicht in einer Zeile ineinanderlaufen. Ein Lückentext zeigt nur den Satz um seine
 * Lücke: alle Lücken teilen denselben Text, und der ganze Absatz in jeder Zeile begrub die Antworten.
 *
 * `zeigeAntwort` ist aus, wo es keine getippte Antwort gibt (selbst eingeschätzt) – dort ist nur die Lösung die Lehre.
 * Eine richtige Antwort wird nicht wiederholt: sie steht ohnehin als Lösung da.
 */
export function ErgebnisZeile({ prompt, gapIndex, expected, givenAnswer, wasCorrect, misspelled = false, akzent = false,
  teilweise = false, zeigeAntwort, wissen = null, feldErgebnisse = null }: {
  prompt?: string | null; gapIndex?: number | null; expected: string; givenAnswer?: string | null; wasCorrect: boolean;
  misspelled?: boolean;
  /** B-624: falsch nur am Akzent und halb gewertet (Mischrunde) – der Kasten hielt. Geht vor „falsch geschrieben“. */
  akzent?: boolean;
  /** B-625: mindestens die Hälfte der Formen traf und zählte halb (Mischrunde) – der Kasten hielt wie im Üben. */
  teilweise?: boolean;
  zeigeAntwort: boolean;
  /** B-1158: wie die Antwort den Wissensgrad des Wortes bewegt hat – erst hier, auf der Auswertung, nie während des Tests. */
  wissen?: KnowledgeJump | null;
  /**
   * B-625: je Feld eines Eintrags mit mehreren Formen, ob es traf (`fieldResults` des Servers). Die Antwort steht dann
   * Feld für Feld da – der Server verbindet die Felder mit „ / “ und trennt sie für die Wertung genauso.
   */
  feldErgebnisse?: readonly boolean[] | null;
}) {
  const { t } = useTranslation();
  const sprung = wissensSprung(wissen);
  const felder = feldZeilen(givenAnswer?.split(/\s\/\s/), feldErgebnisse);
  return (
    <div className="ergebnis-zeile">
      {/* B-524: „falsch geschrieben" ist eine eigene Lehre – das Wort war da, die Schreibweise nicht. */}
      <span aria-hidden="true">{wasCorrect ? "✅" : akzent || teilweise || misspelled ? "✏️" : "❌"}</span>
      <div>
        <span className="sr-only">{wasCorrect ? t("test.correct") : akzent ? t("test.accentSlip") : teilweise ? t("test.partlyRight") : misspelled ? t("test.misspelled") : t("test.incorrect")}</span>
        <ClozePrompt text={prompt ? clozeSentence(prompt, gapIndex) : null} gapIndex={gapIndex} className="test-prompt" />
        {/* Je Feld statt „Du: …“. Ohne „falsch geschrieben“: der Server nennt es bei mehreren Feldern nicht (B-625). */}
        {zeigeAntwort && !wasCorrect && felder ? (
          <>
            <FeldErgebnisse felder={felder} />
            {teilweise && <div className="falsch">{t("test.partlyRight")}</div>}
          </>
        ) : zeigeAntwort && !wasCorrect && (
          <div className="falsch">
            {givenAnswer?.trim() ? t("test.answerYou", { given: givenAnswer }) : t("test.answerNone")}
            {akzent ? <> · {t("test.accentSlip")}</> : teilweise ? <> · {t("test.partlyRight")}</> : misspelled && <> · {t("test.misspelled")}</>}
          </div>
        )}
        <div className="richtig"><SatzMitFormel satz={t("test.answerRight", { expected: WERT })} wert={expected} /></div>
        {sprung && <WissensSprung sprung={sprung} />}
      </div>
    </div>
  );
}
