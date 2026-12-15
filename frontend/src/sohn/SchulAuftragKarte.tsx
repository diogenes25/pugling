import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { arcadeDatum } from "../lib/datum";
import type { SchulAuftragKind } from "../lib/types";
import { useAsync } from "../lib/useAsync";

/**
 * Die Aufträge der Lehrerin (B-1762): ein eigener Abschnitt „Von der Schule“ mit Klasse und Frist, getrennt von den Pflichten des
 * Vaters und den Hausaufgaben. Nur lesen – gespielt wird die Position wie jede andere im Pfad; eine verpasste Frist kostet nichts.
 * Ohne Auftrag (oder wenn das Lesen scheitert) steht nichts da: die Tagessicht meldet einen ganz fehlenden Server.
 */
export function SchulAuftragKarte({ childId }: { childId: number }) {
  const liste = useAsync<SchulAuftragKind[]>(() => api.mySchoolAssignments(), [childId]);
  const rows = liste.stale ? [] : liste.data ?? [];
  if (rows.length === 0) return null;
  return <SchulAuftragAnzeige rows={rows} />;
}

/** Die Karte ohne Laden – damit sie ohne gefälschten Server prüfbar ist. */
export function SchulAuftragAnzeige({ rows }: { rows: readonly SchulAuftragKind[] }) {
  const { t, i18n } = useTranslation();
  return (
    <section className="card schul-auftrag-karte" aria-label={t("schoolAssignment.label")}>
      <div className="row">
        <span aria-hidden="true">🏫</span>
        <b>{t("schoolAssignment.label")}</b>
      </div>
      <ul className="list" style={{ marginTop: 8, listStyle: "none", paddingLeft: 0 }}>
        {rows.map((a) => (
          <li key={a.assignmentId} className="item" aria-label={`${a.className}, ${a.unitLabel}`}>
            <div className="row" style={{ flexWrap: "wrap", gap: 8 }}>
              <span className="pill">{a.className}</span>
              <span style={{ flex: "1 1 160px" }}>{a.subjectName} · {a.unitLabel}</span>
              <span className="sub">{t("schoolAssignment.due", { date: arcadeDatum(a.dueDate, i18n.language) })}</span>
            </div>
            <p className="sub" style={{ margin: "4px 0 0" }}>
              {t(`schoolAssignment.${a.status === "done" || a.status === "overdue" ? a.status : "open"}`)}
              {" · "}{a.positions.filter((p) => p.passed).length} / {a.positions.length}
            </p>
            <ul className="list" style={{ listStyle: "none", paddingLeft: 0 }}>
              {a.positions.map((p) => (
                <li key={p.positionId} className="sub">
                  {p.passed ? "✓" : "○"} {p.exerciseTitle}
                  <span className="sr-only"> – {t(p.passed ? "schoolAssignment.passed" : "schoolAssignment.notYet")}</span>
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ul>
    </section>
  );
}
