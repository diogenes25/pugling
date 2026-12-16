import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useSohn } from "./SohnApp";

/**
 * Restzeit der täglichen Mindestübungszeit (B-5212): was heute noch fehlt, bis die Pflichtzeit erreicht ist. Der Server zählt
 * (nur aktive Übungszeit, kein Turmspiel) und nennt die Sekunden; hier steht nur die Anzeige. Ohne Mindestzeit (0 = aus) und
 * bei einem Fehler bleibt die Karte weg – sie ist ein Hinweis, kein Lernfluss, und eine Vater-Vorschau („Ansicht als Kind“) darf
 * hier still leer ausgehen, weil `student/me/…` nur dem Kind selbst antwortet.
 */
export function MindestzeitKarte() {
  const { t } = useTranslation();
  const { childId } = useSohn();
  const zeit = useAsync(() => api.myStudyTime(), [childId]);
  const z = zeit.data;
  if (!z || z.requiredMinutes <= 0) return null;
  const rest = Math.ceil(z.remainingSeconds / 60);
  return (
    <section className="card mindestzeit-karte" aria-label={t("studyMinimum.label")}>
      <div className="row">
        <span aria-hidden="true">⏳</span>
        <b>{t("studyMinimum.label")}</b>
        <span className={`pill ${z.met ? "lime" : "cyan"}`}>
          {z.met ? t("studyMinimum.done") : t("studyMinimum.remaining", { count: rest })}
        </span>
      </div>
    </section>
  );
}
