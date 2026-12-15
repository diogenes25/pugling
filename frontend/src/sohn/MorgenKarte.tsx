import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import type { DayPreview } from "../lib/types";

/**
 * „Morgen in der Schule“ auf der Startseite (B-1447): die Fächer des nächsten Tages mit ihrem Thema – aus der Schule
 * (WebUntis) oder aus der aktuellen Unit des Buchs. Nur ein Vorschlag (Entscheidung 2): keine Pflicht, kein Knopf. Ohne
 * Stunden morgen steht nichts da; scheitert das Lesen, bleibt die Karte weg wie die Klassenarbeit-Karte – ein Hinweis, kein Weg.
 */
export function MorgenKarte({ childId }: { childId: number }) {
  const vorschau = useAsync<DayPreview>(() => api.dayPreview(childId), [childId]);
  // Nach einem Kindwechsel gehört die alte Vorschau nicht mehr zur Anzeige (B-170).
  if (!vorschau.data || vorschau.stale) return null;
  return <MorgenAnzeige vorschau={vorschau.data} />;
}

/**
 * „Heute zum Aufwärmen“ (B-2301): am Schultag selbst noch einmal die Vorab-Übungen der Stunden von heute – dieselbe Lesung wie am
 * Vorabend, nichts gespeichert; eine inzwischen abgegebene Hausaufgabe fällt von selbst heraus. Ohne Vorab-Übung steht nichts da.
 */
export function HeuteAufwaermen({ childId }: { childId: number }) {
  const vorschau = useAsync<DayPreview>(() => api.dayPreview(childId, true), [childId]);
  if (!vorschau.data || vorschau.stale) return null;
  return <HeuteAufwaermenAnzeige vorschau={vorschau.data} />;
}

/** Die Karte ohne Laden – prüfbar ohne gefälschten Server. */
export function HeuteAufwaermenAnzeige({ vorschau }: { vorschau: DayPreview }) {
  const { t } = useTranslation();
  const mitUebung = vorschau.lessons.filter((l) => l.prep);
  if (mitUebung.length === 0) return null;
  return (
    <section className="card morgen-karte" aria-label={t("dayPreview.todayLabel")}>
      <div className="row"><span aria-hidden="true">🔥</span><b>{t("dayPreview.todayLabel")}</b></div>
      <ul style={{ listStyle: "none", padding: 0, margin: "6px 0 0", display: "flex", flexDirection: "column", gap: 6 }}>
        {mitUebung.map((l) => (
          <li key={l.subjectId}>
            <span className="pill cyan">{l.subjectName}</span> {l.prep!.exerciseTitle}{" "}
            <Link to={`/sohn/warmup/${l.prep!.exerciseId}`}>{t("dayPreview.warmUpPlay")}</Link>
          </li>
        ))}
      </ul>
    </section>
  );
}

/** Die Karte ohne Laden – prüfbar ohne gefälschten Server. */
export function MorgenAnzeige({ vorschau }: { vorschau: DayPreview }) {
  const { t } = useTranslation();
  if (vorschau.lessons.length === 0) return null;
  return (
    <section className="card morgen-karte" aria-label={t("dayPreview.label")}>
      <div className="row"><span aria-hidden="true">🎒</span><b>{t("dayPreview.label")}</b></div>
      <ul style={{ listStyle: "none", padding: 0, margin: "6px 0 0", display: "flex", flexDirection: "column", gap: 6 }}>
        {vorschau.lessons.map((l) => (
          <li key={l.subjectId}>
            <span className="pill cyan">{l.subjectName}</span>
            {l.topic ? <span> {l.topic}</span> : <span className="sub"> {t("dayPreview.noTopic")}</span>}
            {/* B-2302/B-3200: die Vorab-Übung ist spielbar – der Link führt in den Aufwärmlauf (ohne Münzen). */}
            {l.prep && (
              <div className="sub">{t("dayPreview.warmUp", { title: l.prep.exerciseTitle })}{" "}
                <Link to={`/sohn/warmup/${l.prep.exerciseId}`}>{t("dayPreview.warmUpPlay")}</Link></div>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
