import { Link } from "react-router-dom";
import { arcadeDatum } from "../lib/datum";
import { useTranslation } from "react-i18next";
import { inhaltBereit, type LeseAbfrage } from "../components/LadenOderAusfall";
import { SohnLadenOderAusfall } from "./SohnAusfall";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useChosenPlan } from "./useChosenPlan";
import { useSohn } from "./SohnApp";
import { BadgesGallery, LadderPanel, MissionsPanel } from "./GamificationPanels";
import { MyObjectives } from "./MyObjectives";
import type { OverviewResponse, ProgressCurveResponse, ProgressResponse, WeekCoins } from "../lib/types";

export function SohnProgress() {
  const { t } = useTranslation();
  // Der gemerkte Plan („Los“ auf der Startseite setzt ihn), geprüft gegen die Pläne des Kindes statt der rohen Id:
  // die kann zu einem gelöschten Plan gehören (B-254).
  const { plans, chosen } = useChosenPlan();
  const { setPlanId } = useSohn();

  if (!inhaltBereit(plans)) return <div className="sohn-body"><SohnLadenOderAusfall abfrage={plans} platzhalter={t("progress.loading")} /></div>;
  if (!chosen) return <div className="sohn-body"><div className="loading">{t("progress.noPlan")}</div>
    <Link to="/sohn" className="btn ghost" style={{ textDecoration: "none" }}>{t("progress.toHome")}</Link></div>;
  // Je Fach ein aktiver Plan (B-539): mit mehreren Plänen wählt das Kind hier, wessen Fortschritt es sieht, statt nur
  // den zuletzt mit „Los“ gemerkten zu bekommen. Die Wahl wird gemerkt wie dort.
  const all = plans.data ?? [];
  return (
    <>
      {all.length > 1 && (
        <div className="sohn-body" style={{ paddingBottom: 0 }}>
          <div className="row" role="group" aria-label={t("progress.choosePlan")} style={{ gap: 8, flexWrap: "wrap" }}>
            {all.map((p) => (
              <button key={p.id} type="button" className={`btn ${p.id === chosen.id ? "" : "ghost"} small`}
                style={{ width: "auto" }} aria-pressed={p.id === chosen.id} onClick={() => setPlanId(p.id)}>
                {p.title}
              </button>
            ))}
          </div>
        </div>
      )}
      {/* Eine eigene Komponente, erst mit der Wahl gemountet: ihr Laden beginnt mit `loading`, statt einen Render lang
          die Antwort für „kein Plan“ als fehlende Daten zu lesen und den Fehlerkasten aufblitzen zu lassen. Der
          Schlüssel baut sie beim Planwechsel neu auf, statt die Zahlen des vorigen Plans stehen zu lassen. */}
      <ProgressForPlan key={chosen.id} planId={chosen.id} />
    </>
  );
}

/**
 * B-253 (G-6): die eigene Woche gegen die eigene Vorwoche bis zum selben Zeitpunkt – neutral, ohne Rot und ohne
 * „schlechter"; Lob ja, Tadel nein. Sind beide Zahlen 0, gibt es nichts zu vergleichen, und die Zeile entfällt. Ein
 * Fehler beim Laden lässt sie still weg: sie ist Beiwerk, kein Grund für einen Fehlerkasten auf der Erfolge-Seite.
 */
function WeekComparison() {
  const { t } = useTranslation();
  const week = useAsync<WeekCoins>(() => api.weekCoins(), []);
  const w = week.data;
  if (!w || (w.thisWeek === 0 && w.lastWeekSoFar === 0)) return null;
  return (
    <p className="sub week-comparison">
      {t("progress.week", { thisWeek: w.thisWeek, lastWeekSoFar: w.lastWeekSoFar })}{" "}
      <span style={{ fontSize: 11 }}>{t("progress.weekTotal", { total: w.lastWeekTotal })}</span>
    </p>
  );
}

/**
 * B-1206: die eigene Kurve – gefestigte Wörter je ausgewertetem Tag über alle Fächer, ohne Fehlerarten und ohne Zahlen
 * eines anderen Kindes (die liefert der Endpunkt gar nicht erst). Der Server wertet beim ersten Lesen alle 28 vergangenen Tage
 * aus, auch ungespielte – „noch nichts“ heißt darum Summe 0, nicht eine leere Liste. Wie der Wochenvergleich Beiwerk: ein
 * Ladefehler lässt die Karte still weg.
 */
export function EigeneKurve({ childId }: { childId: number }) {
  const { t, i18n } = useTranslation();
  const kurve = useAsync<ProgressCurveResponse>(() => api.progressCurve(childId), [childId]);
  const punkte = kurve.data?.points;
  if (!punkte) return null;
  const summe = punkte.reduce((s, p) => s + p.consolidatedWords, 0);
  const hoechst = Math.max(1, ...punkte.map((p) => p.consolidatedWords));
  const breite = 280;
  const hoehe = 64;
  const schritt = punkte.length > 0 ? breite / punkte.length : breite;
  return (
    <div className="card eigene-kurve">
      <div className="row" style={{ marginBottom: 8 }}>
        <b style={{ fontSize: 13 }}>{t("progress.curveTitle")}</b>
        <span className="sub" style={{ marginLeft: "auto" }}>{t("progress.curveTotal", { count: summe })}</span>
      </div>
      {summe === 0 ? (
        <p className="sub" style={{ margin: 0 }}>{t("progress.curveEmpty")}</p>
      ) : (
        <svg viewBox={`0 0 ${breite} ${hoehe}`} width="100%" height={hoehe} role="img"
          aria-label={t("progress.curveLabel", { count: summe, days: punkte.length })}>
          {punkte.map((p, i) => {
            const h = Math.round((p.consolidatedWords / hoechst) * (hoehe - 4));
            return (
              <rect key={p.day} x={i * schritt + 1} y={hoehe - h} width={Math.max(1, schritt - 2)} height={h}
                rx={2} fill="var(--lime)">
                <title>{`${arcadeDatum(p.day, i18n.language)}: ${p.consolidatedWords}`}</title>
              </rect>
            );
          })}
        </svg>
      )}
    </div>
  );
}

function ProgressForPlan({ planId }: { planId: number }) {
  const { t, i18n } = useTranslation();
  const { childId } = useSohn();
  const overview = useAsync<OverviewResponse>(() => api.overview(planId), [planId]);
  const prog = useAsync<ProgressResponse>(() => api.overviewProgress(planId), [planId]);

  // Zwei Abfragen, eine Fläche: sie steht, sobald beide Daten haben; sonst gilt die gescheiterte (oder ladende).
  const beide: LeseAbfrage = {
    data: overview.data && prog.data, loading: overview.loading || prog.loading, error: overview.error ?? prog.error,
    reload: () => { if (overview.error) overview.reload(); if (prog.error) prog.reload(); },
  };
  if (!overview.data || !prog.data) return <div className="sohn-body"><SohnLadenOderAusfall abfrage={beide} platzhalter={t("progress.loading")} /></div>;

  const o = overview.data;
  const pr = prog.data;
  const last7 = pr.days.slice(-7);

  return (
    <div className="sohn-body">
      <div className="row">
        <span className="screen-title" style={{ margin: 0 }}>{t("progress.title")}</span>
        {/* B-955: die Zahl sind die Punkte der Positionen dieses Plans, keine Münzen – das Wort trennt sie vom 🪙 daneben. */}
        <span className="chip" style={{ marginLeft: "auto" }}>
          <span aria-hidden="true">🏆</span> {t("progress.planPoints")} <b className="tabnum">{pr.totalPoints}</b>
        </span>
      </div>
      <p className="sub">{t("progress.summary", { title: o.title, done: pr.daysComplete, total: pr.totalDays, streak: pr.currentStreak })}</p>
      <WeekComparison />
      <EigeneKurve childId={childId} />

      {/* Die Positionen stehen nicht mehr hier: sie sind der Pfad auf der Startseite (B-525). Die Missionen sind
          von dort hierher gezogen – der Pfad soll ohne Scrollen bis zum nächsten Knoten reichen. */}
      <MissionsPanel />

      <div className="card">
        <div className="row" style={{ marginBottom: 8 }}>
          <b style={{ fontSize: 13 }}>{t("progress.lastDays")}</b>
          <span className="sub" style={{ marginLeft: "auto" }}>{t("progress.days", { count: last7.length })}</span>
        </div>
        <div className="calendar">
          {last7.map((d) => (
            <i key={d.day} className={d.dutyDone ? "t" : d.goalsMet > 0 ? "d" : ""} title={arcadeDatum(d.day, i18n.language)} />
          ))}
        </div>
        <div className="sub" style={{ marginTop: 8, fontSize: 11 }}>
          <span style={{ color: "var(--lime)" }}>■</span> {t("progress.partly")} &nbsp; <span style={{ color: "var(--gold)" }}>■</span> {t("progress.complete")}
        </div>
      </div>

      {/* Die großen Ziele stehen über den Abzeichen: sie laufen über Wochen und sagen, wofür das alles gut ist. */}
      <MyObjectives />

      <BadgesGallery />

      {/* B-221: die feste Leiter unter den Abzeichen des Vaters – sie gilt für jedes Kind, auch ohne ein einziges Abzeichen. */}
      <LadderPanel />

      <Link to="/sohn/album" className="btn ghost" style={{ textDecoration: "none" }}>{t("progress.myAlbum")}</Link>
      <Link to="/sohn/woerter" className="btn ghost" style={{ textDecoration: "none" }}>{t("progress.myWords")}</Link>
      <Link to="/sohn" className="btn gold" style={{ textDecoration: "none" }}>{t("progress.toMission")}</Link>
    </div>
  );
}
