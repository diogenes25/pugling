import { useEffect } from "react";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useSohn } from "./SohnApp";
import { isFirstLoad, readSeen, takeFreshAchieved, writeSeen } from "./seenIds";
import type { AchievementLadderStatus, AchievementStatus, MissionPeriod, MissionStatus, ProgressMetric } from "../lib/types";

// Chrome, nicht Nutzerdaten: der Zeitraum einer Mission reist als Schlüssel (B-294); der Titel bleibt roh.
const PERIOD_KEY = {
  Daily: "missions.periodDaily",
  Weekly: "missions.periodWeekly",
  OneOff: "missions.periodOneOff",
} as const satisfies Record<MissionPeriod, string>;

/**
 * Missionen des Sohns mit Fortschrittsbalken (Tages-/Wochen-/Zusatzziele). Der Server wertet beim
 * Abruf aus und belohnt fällige Ziele – die Anzeige spiegelt also den echten, gutgeschriebenen Stand.
 * Neu erfüllte Missionen werden gefeiert (Overlay + Ton + Haptik).
 */
export function MissionsPanel() {
  const { t } = useTranslation();
  // B-528: die Frist rechnet der Server (UTC-Periode); ohne sie (einmalig, älterer Server) bleibt der Zeitraum stehen.
  // `daysLeft` zählt die Tage NACH heute; angezeigt wird mit heute (+1), sonst hieße Samstag „noch 1 Tag", obwohl
  // Samstag und Sonntag bleiben.
  const frist = (m: MissionStatus) => m.daysLeft == null
    ? t(PERIOD_KEY[m.period])
    : m.daysLeft <= 0 ? t("missions.lastDay") : t("missions.daysLeft", { count: m.daysLeft + 1 });
  const { childId, celebrate } = useSohn();
  const missions = useAsync<MissionStatus[]>(() => api.missions(), []);

  useEffect(() => {
    if (!missions.data) return;
    const key = `pugling.seenMissions.${childId}`;
    const completedIds = missions.data.filter((m) => m.completed).map((m) => m.id);
    const first = isFirstLoad(key);
    const seen = readSeen(key);
    const fresh = completedIds.filter((id) => !seen.has(id));
    writeSeen(key, completedIds); // Tages-/Wochenziele setzen sich zurück – aktuellen Stand merken.
    if (first || fresh.length === 0) return;
    const bonus = fresh.reduce((sum, id) => sum + (missions.data!.find((m) => m.id === id)?.rewardPoints ?? 0), 0);
    celebrate("medium", "🎯", fresh.length > 1 ? t("missions.celebrateMany", { count: fresh.length }) : t("missions.celebrateOne"), bonus > 0 ? `+${bonus} 🪙` : undefined);
  }, [missions.data, childId, celebrate, t]);

  if (missions.loading || missions.error || !missions.data || missions.data.length === 0) return null;

  return (
    <div className="card">
      <div className="row" style={{ marginBottom: 10 }}>
        <b style={{ fontSize: 13 }}>{t("missions.title")}</b>
        <span className="sub" style={{ marginLeft: "auto" }}>
          {t("missions.done", { done: missions.data.filter((m) => m.completed).length, total: missions.data.length })}
        </span>
      </div>
      {missions.data.map((m) => {
        const pct = Math.min(100, Math.round((m.current / Math.max(1, m.target)) * 100));
        return (
          <div key={m.id} style={{ marginBottom: 10 }}>
            <div className="row" style={{ marginBottom: 4 }}>
              <span style={{ fontSize: 12 }}>{m.completed ? "✅ " : ""}{m.title}</span>
              <span className="sub" style={{ marginLeft: "auto" }}>
                {m.completed
                  ? <span className="pill lime">+{m.rewardPoints}</span>
                  : `${m.current}/${m.target} · ${frist(m)}`}
              </span>
            </div>
            <div className={`bar ${m.completed ? "" : "cyan"}`}><i style={{ width: `${pct}%` }} /></div>
          </div>
        );
      })}
    </div>
  );
}

/**
 * Auszeichnungs-Galerie (Duolingo-artig): erreichte Badges leuchten in Gold, offene sind gedimmt
 * und zeigen den Fortschritt zur Schwelle. Erreichte erscheinen zuerst (Serverreihenfolge).
 * Ein neu erreichtes Abzeichen wird groß gefeiert (Overlay + Ton + Haptik).
 */
export function BadgesGallery() {
  const { t } = useTranslation();
  const { childId, celebrate } = useSohn();
  const achievements = useAsync<AchievementStatus[]>(() => api.achievements(), []);

  useEffect(() => {
    if (!achievements.data) return;
    const key = `pugling.seenBadges.${childId}`;
    const earned = achievements.data.filter((a) => a.earned);
    const first = isFirstLoad(key);
    const seen = readSeen(key);
    const fresh = earned.filter((a) => !seen.has(a.id));
    writeSeen(key, earned.map((a) => a.id));
    if (first || fresh.length === 0) return;
    const b = fresh[0];
    celebrate("big", b.icon ?? "🏅", t("badges.celebrate"), fresh.length > 1 ? t("badges.fresh", { count: fresh.length }) : b.title);
  }, [achievements.data, childId, celebrate, t]);

  if (achievements.loading || achievements.error || !achievements.data || achievements.data.length === 0) return null;

  const earnedCount = achievements.data.filter((a) => a.earned).length;
  return (
    <div className="card">
      <div className="row" style={{ marginBottom: 12 }}>
        <b style={{ fontSize: 13 }}>{t("badges.title")}</b>
        <span className="sub" style={{ marginLeft: "auto" }}>{earnedCount}/{achievements.data.length}</span>
      </div>
      <div style={{ display: "grid", gridTemplateColumns: "repeat(3, 1fr)", gap: 12 }}>
        {achievements.data.map((a) => {
          const pct = Math.min(100, Math.round((a.current / Math.max(1, a.threshold)) * 100));
          return (
            <div key={a.id} style={{ textAlign: "center", opacity: a.earned ? 1 : 0.55 }}>
              <div
                style={{
                  width: 54, height: 54, margin: "0 auto 6px", borderRadius: 15,
                  display: "grid", placeItems: "center", fontSize: 26,
                  border: "2px solid var(--stroke)",
                  background: a.earned
                    ? "linear-gradient(160deg, var(--gold), var(--gold-2))"
                    : "#141748",
                  filter: a.earned ? "none" : "grayscale(1)",
                  boxShadow: a.earned ? "0 0 14px rgba(255,199,56,.45)" : "none",
                }}
                title={a.title}
              >
                {a.icon ?? "🏅"}
              </div>
              <div style={{ fontSize: 10, fontWeight: 800, lineHeight: 1.2 }}>{a.title}</div>
              <div className="sub" style={{ fontSize: 10 }}>
                {a.earned ? t("badges.earned") : `${a.current}/${a.threshold} (${pct}%)`}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}

// B-221: die Kennzahl reist als Schlüssel (Chrome, keine Nutzerdaten). Die Nummer bildet mit der Schwelle eine
// stabile Id fürs Gesehen-Gedächtnis – sie darf sich nie ändern, sonst würde eine alte Stufe nachgefeiert.
const LADDER_METRIC = {
  NewWords: { key: "ladder.metric.NewWords", n: 0 },
  CorrectReviews: { key: "ladder.metric.CorrectReviews", n: 1 },
  TestsPassed: { key: "ladder.metric.TestsPassed", n: 2 },
  MinutesPracticed: { key: "ladder.metric.MinutesPracticed", n: 3 },
  DaysComplete: { key: "ladder.metric.DaysComplete", n: 4 },
  StreakDays: { key: "ladder.metric.StreakDays", n: 5 },
  TowerWordsCorrect: { key: "ladder.metric.TowerWordsCorrect", n: 6 },
  TowerBestWave: { key: "ladder.metric.TowerBestWave", n: 7 },
  TowerNewWordsCorrect: { key: "ladder.metric.TowerNewWordsCorrect", n: 8 },
} as const satisfies Record<ProgressMetric, { key: string; n: number }>;

/** Id einer Stufe fürs Gesehen-Gedächtnis: Kennzahl × 1000 + Schwelle (Schwellen bleiben unter 1000). */
export const ladderRungId = (metric: ProgressMetric, threshold: number) => LADDER_METRIC[metric].n * 1000 + threshold;

/**
 * Die feste Stufen-Leiter (B-221): je Kennzahl fünf Stufen (5/10/25/50/100), für jedes Kind gleich und ohne dass der
 * Vater etwas anlegt. Zeigt die erreichte Stufe und was bis zur nächsten fehlt; eine neu erreichte Stufe wird genau
 * einmal gefeiert – beim allerersten Laden nicht, sonst feierte ein Kind mit Vorgeschichte alles auf einmal.
 */
export function LadderPanel() {
  const { t } = useTranslation();
  const { childId, celebrate } = useSohn();
  const ladder = useAsync<AchievementLadderStatus[]>(() => api.achievementLadder(), []);

  useEffect(() => {
    if (!ladder.data) return;
    const earned = ladder.data.flatMap((l) => l.rungs.filter((r) => r.earned).map((r) => ({ metric: l.metric, threshold: r.threshold })));
    const freshIds = new Set(takeFreshAchieved(`pugling.seenLadder.${childId}`, earned.map((r) => ladderRungId(r.metric, r.threshold))));
    const fresh = earned.filter((r) => freshIds.has(ladderRungId(r.metric, r.threshold)));
    if (fresh.length === 0) return;
    const first = fresh[0];
    celebrate("big", "🪜", t("ladder.celebrate"), fresh.length > 1
      ? t("ladder.fresh", { count: fresh.length })
      : t("ladder.reached", { metric: t(LADDER_METRIC[first.metric].key), threshold: first.threshold }));
  }, [ladder.data, childId, celebrate, t]);

  if (ladder.loading || ladder.error || !ladder.data || ladder.data.length === 0) return null;

  return (
    <div className="card">
      <div className="row" style={{ marginBottom: 4 }}>
        <b style={{ fontSize: 13 }}>{t("ladder.title")}</b>
      </div>
      <div className="sub" style={{ fontSize: 11, marginBottom: 10 }}>{t("ladder.intro")}</div>
      <ul style={{ listStyle: "none", margin: 0, padding: 0 }}>
        {ladder.data.map((l) => {
          const name = t(LADDER_METRIC[l.metric].key);
          const stand = l.nextThreshold == null
            ? t("ladder.top")
            : t("ladder.next", { current: l.current, left: l.nextThreshold - l.current, next: l.nextThreshold });
          return (
            <li key={l.metric} style={{ marginBottom: 8 }}>
              <div className="row" style={{ marginBottom: 3 }}>
                <span style={{ fontSize: 12 }}>{name}</span>
                <span className="sub" style={{ marginLeft: "auto", fontSize: 11 }}>
                  {t("ladder.level", { level: l.level, total: l.rungs.length })} · {stand}
                </span>
              </div>
              {/* Die Stufe steht oben als Text; die Punkte sind nur Schmuck, sonst läse der Screenreader sie doppelt. */}
              <div aria-hidden="true" style={{ display: "flex", gap: 4 }}>
                {l.rungs.map((r) => (
                  <span
                    key={r.threshold}
                    data-earned={r.earned ? "true" : "false"}
                    style={{
                      flex: 1, height: 16, borderRadius: 6, fontSize: 9, fontWeight: 800,
                      display: "grid", placeItems: "center",
                      border: "1px solid var(--stroke)",
                      background: r.earned ? "linear-gradient(160deg, var(--gold), var(--gold-2))" : "#141748",
                      color: r.earned ? "#1b1b3a" : "var(--muted)",
                    }}
                  >
                    {r.threshold}
                  </span>
                ))}
              </div>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
