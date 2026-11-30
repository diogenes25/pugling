import { useTranslation } from "react-i18next";
import { klemmeProzent, type WissensSprung as Sprung } from "../lib/wissen";

/**
 * Der Sprung des Wissensgrads nach einer Antwort (B-1158, Entscheidung 5): „Wissen 40 % → 100 %". Steigt der Wert, ist es
 * Lob; fällt er, sagt der Satz es ohne Tadel („das Wort wackelt"). Die Zahlen stehen im Text, nicht nur in der Farbe.
 */
export function WissensSprung({ sprung }: { sprung: Sprung }) {
  const { t } = useTranslation();
  const steigt = sprung.nach > sprung.von;
  return (
    <div className={`sub wissen-sprung ${steigt ? "up" : "down"}`}>
      {t(steigt ? "knowledge.jumpUp" : "knowledge.jumpDown", { from: sprung.von, to: sprung.nach })}
    </div>
  );
}

/** Der Wissensgrad als Balken mit Zahl (Wortliste). Vorgelesen wird der Name mit der Zahl; die Zahl daneben ist dafür aria-hidden. */
export function WissensBalken({ percent }: { percent: number }) {
  const { t } = useTranslation();
  const p = klemmeProzent(percent);
  return (
    <div className="wissen-balken" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={p}
      aria-label={t("knowledge.level", { percent: p })}>
      <i style={{ width: `${p}%` }} />
      <span className="tabnum" aria-hidden="true">{p} %</span>
    </div>
  );
}
