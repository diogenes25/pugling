import { Link } from "react-router-dom";
import { api } from "../lib/api";
import { feedbackReasonLabel } from "../lib/labels";
import { useAsync } from "../lib/useAsync";
import { formatDate } from "../lib/datum";
import type { ExerciseFeedbackSummary, FeedbackReasonCount } from "../lib/types";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";

/** „Falsch übersetzt ×2 · Zu schwer ×1“ – die Gründe einer Zeile, häufigster zuerst (so liefert sie der Server). */
export function reasonCounts(reasons: readonly FeedbackReasonCount[]): string {
  return reasons.map((r) => `${feedbackReasonLabel(r.reason)} ×${r.count}`).join(" · ");
}

/**
 * Was Kinder an dieser Übung gemeldet haben, für den, der sie reparieren kann (B-629, B-623 Entscheidung 7): gezählte
 * Gründe je Karte und gesamt – ohne Kind und ohne Text; das liefert der Server schon so. Nur mit Schreibrecht sichtbar.
 */
export function ExerciseFeedbackPanel({ exerciseId }: { exerciseId: number }) {
  const summary = useAsync<ExerciseFeedbackSummary>(() => api.exerciseFeedbackSummary(exerciseId), [exerciseId]);
  // B-1801: scheitert ein Nachladen über geladenen Daten, steht der Kasten über der Fläche statt an ihrer Stelle.
  const ausfall = <LadenOderAusfall abfrage={summary} was="Die Rückmeldungen" schluessel={exerciseId} />;
  if (!inhaltBereit(summary)) return <>{ausfall}</>;
  const s = summary.data;
  if (!s || s.total === 0) return <>{ausfall}<p className="muted" style={{ margin: "6px 0" }}>Keine Rückmeldungen von Kindern.</p></>;
  return (
    <>
    {ausfall}
    <div style={{ margin: "6px 0" }}>
      <div><b>Rückmeldungen von Kindern ({s.total}):</b> {reasonCounts(s.byReason)}</div>
      <ul className="muted" style={{ margin: "4px 0 0", paddingLeft: 18 }}>
        {s.byCard.map((c) => (
          <li key={c.itemIndex ?? "ganz"}>
            {c.itemIndex == null ? "ganze Übung" : `Karte ${c.itemIndex + 1}`}: {reasonCounts(c.reasons)}
          </li>
        ))}
      </ul>
    </div>
    </>
  );
}

/**
 * Der Posteingang des Erstellers (B-1546): welche seiner Übungen offene Meldungen tragen, neueste zuerst – damit auch ein
 * Lehrer-Konto ohne Betreuung weiß, welche Übung es öffnen soll. Nur Zahl und Gründe (B-623 Entscheidung 7); die Zeile führt
 * in die Übungsliste, gefiltert auf ihre Unit.
 */
export function OpenFeedbackInbox() {
  const inbox = useAsync(() => api.openFeedbackExercises(), []);
  const ausfall = <LadenOderAusfall abfrage={inbox} was="Die offenen Rückmeldungen" schluessel={0} />;
  if (!inhaltBereit(inbox)) return <>{ausfall}</>;
  const rows = inbox.data ?? [];
  // An empty list still returns the sink, so the box of a failed reload stays visible over it (B-1801).
  if (rows.length === 0) return <>{ausfall}</>;
  return (
    <>
    {ausfall}
    <section className="card" aria-labelledby="offene-rueckmeldungen" style={{ margin: "8px 0" }}>
      <h3 id="offene-rueckmeldungen" style={{ margin: 0, fontSize: "1em" }}>
        Offene Rückmeldungen von Kindern ({rows.length} {rows.length === 1 ? "Übung" : "Übungen"})
      </h3>
      <ul style={{ margin: "6px 0 0", paddingLeft: 18 }}>
        {rows.map((r) => (
          <li key={r.exerciseId}>
            {/* Two exercises may share a title, so the name carries the count to tell the links apart. */}
            <Link to={`/vater/exercises?seriesId=${r.seriesId}&seriesUnitId=${r.seriesUnitId}`}
              aria-label={`${r.title}, ${r.openCount} offen`}>{r.title}</Link>
            {" – "}{r.openCount} offen, zuletzt {formatDate(r.newestAt)}: <span className="muted">{reasonCounts(r.reasons)}</span>
          </li>
        ))}
      </ul>
    </section>
    </>
  );
}
