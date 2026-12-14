import { useTranslation } from "react-i18next";
import { lernMinuten, tempoJeMinute } from "../lib/lernzeit";

/**
 * „Lernzeit heute“ auf der Startseite (B-781): die Minuten, die Antworten getragen haben, und daneben das Tempo. Nur
 * Anzeige – keine Pflicht, kein Ziel, keine Münzen (Entscheidung 3). Die Zahl rechnet der Server; der Vater liest in der
 * Auswertung dieselbe. Ohne gezählte Zeit steht ein ruhiger Satz statt „0 min“.
 */
export function LernzeitKarte({ sekunden, richtig }: { sekunden: number; richtig: number }) {
  const { t } = useTranslation();
  const tempo = tempoJeMinute(richtig, sekunden);
  return (
    <section className="card lernzeit-karte" aria-label={t("learnTime.label")}>
      <div className="row">
        <span aria-hidden="true">⏱️</span>
        <b>{t("learnTime.label")}</b>
        <span className="pill cyan">
          {sekunden > 0 ? t("learnTime.minutes", { count: lernMinuten(sekunden) }) : t("learnTime.none")}
        </span>
        {tempo !== null && <span className="sub">{t("learnTime.pace", { pace: tempo })}</span>}
      </div>
    </section>
  );
}
