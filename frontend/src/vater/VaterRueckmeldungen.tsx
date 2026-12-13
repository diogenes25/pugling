import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { ListenAusfall } from "../components/ListenAusfall";
import { MathText } from "../components/MathText";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import { feedbackReasonLabel } from "../lib/labels";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { spokenMath } from "../lib/mathText";
import { confirmAction } from "../lib/ui";
import type { ChildResponse, FeedbackEntry, FeedbackOutcome, FeedbackStatus } from "../lib/types";

/** Höchstlänge einer Antwort – dieselbe Grenze wie die Meldung des Kindes (B-586 Entscheidung 5). */
const ANTWORT_MAX = 500;

/**
 * Darf dieser Betreuer an der Meldung (noch) antworten? Ohne Antwort jeder; eine Antwort ersetzt nur ihr Autor, und nur bis
 * das Kind sie gelesen hat (B-586 Entscheidung 3) – sonst böte die Seite ein Feld an, das der Server abweist.
 */
function antwortOffen(f: FeedbackEntry): boolean {
  if (f.status === "Open" || f.replyText == null) return true;
  return f.repliedByMe && !f.replySeenAt;
}

/**
 * B-1611: Kind und Stichwort einer Meldung, für die Namen von Antwortfeld und Knöpfen – sonst hört ein Screenreader in der
 * Elementliste jede Zeile gleich. Eine Formel heißt „Formel“ (vorgelesener Quelltext wäre Lärm).
 */
function gegenstand(f: FeedbackEntry): string {
  return `${f.childName} zu „${spokenMath(f.cue ?? f.exerciseTitle, "Formel")}“`;
}

/** Der Status-Filter der Seite: offen (Vorgabe – das ist die Arbeit), erledigt oder alle. */
type StatusFilter = FeedbackStatus | "alle";

/**
 * Die Rückmeldungen der eigenen Kinder zu Karten (B-629, B-623 Entscheidung 7): je Meldung Kind, Übung, Karte samt
 * Lösung, die letzte gespeicherte Antwort des Kindes und sein Text. „Erledigt“ gilt für alle Betreuer des Kindes, und das
 * Kind bekommt einmal einen Hinweis. Zeigt die Meldung auf eine Test-Antwort, erledigt der Vater sie mit einem Urteil
 * (B-769): „Berechtigt“ rechnet den Test nach und bucht Pflicht, Belohnung und Malus nach (B-768) – endgültig, darum mit
 * Rückfrage und ohne „Wieder öffnen“ –, „Abgewiesen“ ändert nichts. Ein Fehler in der Karte wird an der Übung korrigiert – der Sprung führt zum Plan,
 * in dem das Kind sie spielt.
 * Mit „erledigt“ kann eine kurze Antwort ans Kind gehen (B-586): die erste gilt für alle Betreuer, ersetzen darf nur ihr
 * Autor und nur, bis das Kind sie gelesen hat – danach steht sie nur noch da. Das Kind liest sie auf seiner Startseite,
 * nicht während eines Tests zu dieser Übung.
 */
export function VaterRueckmeldungen() {
  const children = useAsync<ChildResponse[]>(() => api.children(), []);
  // Die Kind-Auswahl lebt in der URL (B-950): der Link der Startseite wählt vor, ein Wechsel schreibt zurück, und ein Kind,
  // das es (nicht mehr) gibt, gilt als „alle Kinder“ – sonst zeigte die Auswahl „alle“, während die Liste gefiltert ist.
  const [params, setParams] = useSearchParams();
  const ausUrl = Number(params.get("childId"));
  const gewaehlt = Number.isInteger(ausUrl) && ausUrl > 0 ? ausUrl : null;
  const childId: number | "" = gewaehlt !== null && children.data?.some((c) => c.id === gewaehlt) ? gewaehlt : "";
  // Eine Id aus der URL ist erst geprüft, wenn die Kinder da sind: bis dahin wartet die Liste, statt mit einer fremden Id
  // zu fragen. Scheitert das Laden der Kinder, gilt „alle Kinder“ – die Auswahl kann dann nichts anderes zeigen.
  const wartetAufKinder = gewaehlt !== null && children.showPlaceholder;
  const setChildId = (id: number | "") => setParams((p) => {
    const next = new URLSearchParams(p);
    if (id === "") next.delete("childId"); else next.set("childId", String(id));
    return next;
  }, { replace: true });
  const [status, setStatus] = useState<StatusFilter>("Open");
  const list = useAsync<FeedbackEntry[]>(
    () => (wartetAufKinder
      ? new Promise<FeedbackEntry[]>(() => {})
      : api.listFeedback(childId === "" ? undefined : childId, status === "alle" ? undefined : status)),
    [childId, status, wartetAufKinder]);
  // Eine Instanz für die ganze Liste: eine laufende Änderung sperrt die übrigen Knöpfe sichtbar (`disabled={busy}`).
  const action = useAction();
  // Die Antwort-Entwürfe je Meldung: ein Neuladen der Liste darf einen halb geschriebenen Satz nicht verwerfen.
  const [entwuerfe, setEntwuerfe] = useState<Record<number, string>>({});

  // Nach einem Filterwechsel stehen bis zur Antwort noch die Zeilen des vorigen Filters da (`data` überlebt den Wechsel):
  // sperren, nicht ausblenden – sonst erledigte ein Klick im Ladefenster eine Meldung, die der Vater gar nicht mehr sieht.
  const veraltet = list.stale;

  async function setze(entry: FeedbackEntry, next: FeedbackStatus, outcome?: FeedbackOutcome) {
    if (outcome === "Justified" && !confirmAction(
      "Berechtigt ist endgültig: der Test wird nachgerechnet, ein Malus zurückgenommen und eine fehlende Belohnung nachgebucht. Fortfahren?"))
      return;
    // B-1580: Wieder öffnen verwirft die Antwort ans Kind – der geschriebene Satz ist sonst mit einem Klick weg.
    if (next === "Open" && entry.replyText && !confirmAction("Deine Antwort an das Kind wird verworfen. Wieder öffnen?"))
      return;
    // Wieder öffnen nimmt keine Antwort mit – der Server verwirft sie dann ohnehin.
    const antwort = next === "Done" ? entwuerfe[entry.id]?.trim() || undefined : undefined;
    const hinweis = antwort ? "das Kind bekommt einen Hinweis mit deiner Antwort." : "das Kind bekommt einen Hinweis.";
    const meldung = next === "Open" ? "Wieder geöffnet."
      : entry.status === "Done" ? "Antwort gesendet – das Kind liest sie auf seiner Startseite."
      : outcome === "Justified" ? `Als berechtigt erledigt – der Test ist nachgerechnet, ${hinweis}`
      : outcome === "Rejected" ? `Als abgewiesen erledigt – ${hinweis}`
      : `Als erledigt markiert – ${hinweis}`;
    if (await action.run(() => api.updateFeedback(entry.id, next, outcome, antwort), meldung)) {
      setEntwuerfe((cur) => { const { [entry.id]: _weg, ...rest } = cur; return rest; });
      list.reload();
    } else if (antwort) {
      // Abgewiesen (schon gelesen, ein anderer Betreuer war schneller): der Entwurf bleibt, die Zeile zeigt den Stand.
      list.reload();
    }
  }

  const gesperrt = action.busy || veraltet;

  return (
    <section>
      <h2 className="h-section">Rückmeldungen</h2>
      <p className="muted">Was deine Kinder an einzelnen Karten gemeldet haben. Eine Meldung ändert nichts an Punkten oder
        Lernstand – sie ist ein Hinweis an dich, die Übung zu prüfen.</p>
      <div className="row" style={{ gap: 12, flexWrap: "wrap", alignItems: "flex-end" }}>
        <div className="field" style={{ maxWidth: 240 }}>
          <label htmlFor="rm-kind">Kind</label>
          <select id="rm-kind" value={childId} onChange={(e) => setChildId(e.target.value === "" ? "" : Number(e.target.value))}>
            <option value="">alle Kinder</option>
            {children.data?.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          {children.error && <ListenAusfall was="Deine Kinder" fehler={children.error} laedt={children.loading}
            onRetry={children.reload} style={{ marginTop: 6 }} />}
        </div>
        <div className="field" style={{ maxWidth: 200 }}>
          <label htmlFor="rm-status">Status</label>
          <select id="rm-status" value={status} onChange={(e) => setStatus(e.target.value as StatusFilter)}>
            <option value="Open">offen</option>
            <option value="Done">erledigt</option>
            <option value="alle">alle</option>
          </select>
        </div>
      </div>
      <StatusBanner message={action.message} />
      {list.loading && list.data === null ? <div className="loading">Lade…</div>
        : list.error ? <ListenAusfall was="Die Rückmeldungen" fehler={list.error} laedt={list.loading}
          onRetry={list.reload} schluessel={`${childId}|${status}`} />
        : (
          <div style={{ overflowX: "auto" }}>
            <table className="table" aria-busy={veraltet} style={veraltet ? { opacity: 0.5 } : undefined}>
              <thead>
                <tr><th>Kind</th><th>Übung · Karte</th><th>Grund</th><th>Antwort des Kindes</th><th>Text</th><th>Antwort an das Kind</th><th>Zuletzt</th><th /></tr>
              </thead>
              <tbody>
                {list.data?.map((f) => (
                  <tr key={f.id}>
                    <td>{f.childName}</td>
                    <td>
                      {f.studyPlanId != null
                        ? <Link to={`/vater/plan/${f.studyPlanId}`}>{f.exerciseTitle}</Link>
                        : f.exerciseTitle}
                      {/* B-1603: Karte und Antwort so, wie das Kind sie sah – eine Formel gesetzt. */}
                      {f.cue != null && <div className="muted"><MathText text={f.cue} /> → <MathText text={f.solution ?? ""} /></div>}
                      {f.itemIndex == null && <div className="muted">ganze Übung</div>}
                    </td>
                    <td>{feedbackReasonLabel(f.reason)}{f.count > 1 && <span className="muted"> ×{f.count}</span>}</td>
                    <td className="muted">
                      {f.childAnswer != null ? <MathText text={f.childAnswer} /> : "—"}
                      {f.testAnswerCorrect === false && <div>im Test als falsch gewertet</div>}
                    </td>
                    <td style={{ whiteSpace: "pre-line" }}>{f.text ?? <span className="muted">—</span>}</td>
                    <td style={{ minWidth: 220 }}>
                      {f.replyText && (
                        <div style={{ whiteSpace: "pre-line" }}>
                          {f.replyText}
                          <div className="muted">
                            {f.repliedByName ?? "ein Betreuer"}
                            {f.replySeenAt ? " · vom Kind gelesen" : " · noch nicht gelesen"}
                          </div>
                        </div>
                      )}
                      {antwortOffen(f) && (
                        <>
                          <label className="sr-only" htmlFor={`rm-antwort-${f.id}`}>
                            Antwort an {gegenstand(f)}
                          </label>
                          <textarea id={`rm-antwort-${f.id}`} rows={2} maxLength={ANTWORT_MAX} disabled={gesperrt}
                            placeholder={f.replyText ? "Antwort ersetzen…" : "Kurze Antwort (optional)…"}
                            value={entwuerfe[f.id] ?? ""}
                            onChange={(e) => setEntwuerfe((cur) => ({ ...cur, [f.id]: e.target.value }))} />
                          {/* Eine erledigte Meldung bekommt ihre Antwort über einen eigenen Knopf; eine offene mit „Erledigt“. */}
                          {f.status === "Done" && (
                            <button type="button" className="btn small" disabled={gesperrt || !entwuerfe[f.id]?.trim()}
                              onClick={() => setze(f, "Done")} aria-label={`Antwort senden: ${gegenstand(f)}`}>Antwort senden</button>
                          )}
                        </>
                      )}
                    </td>
                    <td className="muted">{formatDate(f.lastReportedAt)}</td>
                    <td>
                      {f.status === "Open"
                        // Ein Urteil nur mit einer im Test als falsch gewerteten Antwort (B-769 Entscheidung 1): ohne sie, oder
                        // wenn der Test sie richtig gewertet hat, gibt es nichts nachzurechnen (Produktfrage dazu: B-970).
                        ? f.testItemResultId != null && f.testAnswerCorrect === false
                          ? (
                            <div className="row" style={{ gap: 6, flexWrap: "wrap" }}>
                              <button type="button" className="btn small" disabled={gesperrt} onClick={() => setze(f, "Done", "Justified")}
                                aria-label={`Berechtigt: ${gegenstand(f)}`}>Berechtigt</button>
                              <button type="button" className="btn ghost small" disabled={gesperrt} onClick={() => setze(f, "Done", "Rejected")}
                                aria-label={`Abgewiesen: ${gegenstand(f)}`}>Abgewiesen</button>
                            </div>
                          )
                          : <button type="button" className="btn small" disabled={gesperrt} onClick={() => setze(f, "Done")}
                            aria-label={`Erledigt: ${gegenstand(f)}`}>Erledigt</button>
                        : (
                          <>
                            {f.outcome && <div className="muted">{f.outcome === "Justified" ? "berechtigt" : "abgewiesen"}</div>}
                            {/* Berechtigt ist endgültig: die Nachbuchung nimmt niemand zurück (B-767). */}
                            {f.outcome !== "Justified" && (
                              <button type="button" className="btn ghost small" disabled={gesperrt} onClick={() => setze(f, "Open")}
                                aria-label={`Wieder öffnen: ${gegenstand(f)}`}>Wieder öffnen</button>
                            )}
                          </>
                        )}
                    </td>
                  </tr>
                ))}
                {list.data?.length === 0 && (
                  <tr><td colSpan={8} className="muted">{status === "Open" ? "Keine offenen Rückmeldungen." : "Keine Rückmeldungen."}</td></tr>
                )}
              </tbody>
            </table>
          </div>
        )}
    </section>
  );
}
