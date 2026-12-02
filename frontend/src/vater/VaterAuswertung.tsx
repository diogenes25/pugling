import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { PAGE_SIZE, Pager } from "../components/ListControls";
import { ListenAusfall } from "../components/ListenAusfall";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import type { ChildResponse, DailyEvaluation, EvaluationProfile, Paged, ProblemWord, ProfileWindow } from "../lib/types";

/**
 * Die Auswertung eines Kindes (B-733): je Tag und Fach, was gelernt wurde und wo es hakte – mit dem *Warum* (Fehlerart),
 * nicht nur einer Wortliste. Alles kommt vom Server: abgeschlossene Tage sind dort gespeichert und ändern sich nicht mehr,
 * der heutige Tag ist live. Ein Tag ohne Zeile (Sonntag, Pause, nicht geübt und keine Pflicht) ist eine **Lücke**, keine
 * Null – darum zeichnet der Verlauf jeden Tag des Zeitraums und markiert die Lücken ausdrücklich.
 */

/** Anzeigename je Fehlerart (Server-Enum `AnswerErrorKind`). Ein unbekannter Schlüssel erscheint roh statt gar nicht. */
export const FEHLERART: Record<string, string> = {
  Accent: "Akzent",
  Typo: "Tippfehler",
  Synonym: "Synonym",
  WrongWord: "falsches Wort",
};

export const fehlerartText = (kinds: Record<string, number>): string =>
  Object.entries(kinds)
    .sort(([a, x], [b, y]) => y - x || a.localeCompare(b))
    .map(([kind, n]) => `${FEHLERART[kind] ?? kind} ${n}×`)
    .join(", ");

/** Ein Tag im Verlauf: seine Zeilen je Fach, oder keine – dann ist er eine Lücke. */
export interface VerlaufTag {
  day: string;
  rows: DailyEvaluation[];
}

/**
 * Jeder Tag von `to` rückwärts bis `from` (beide ISO-Daten, einschließlich), mit den Zeilen des Servers. Tage ohne Zeile
 * bleiben drin und tragen eine leere Liste: die Oberfläche zeigt sie als Lücke, nie als Nulltag (AK 7).
 */
export function verlaufTage(rows: DailyEvaluation[], from: string, to: string): VerlaufTag[] {
  const byDay = new Map<string, DailyEvaluation[]>();
  for (const r of rows) byDay.set(r.day, [...(byDay.get(r.day) ?? []), r]);
  const tage: VerlaufTag[] = [];
  // Eine Zeile des Servers geht nie verloren: liegt sie hinter `to`, wächst das Fenster bis zu ihr.
  const last = [to, ...byDay.keys()].sort().reverse()[0];
  const end = new Date(`${last}T00:00:00Z`);
  for (let d = end; d >= new Date(`${from}T00:00:00Z`); d = new Date(d.getTime() - 86_400_000)) {
    const day = d.toISOString().slice(0, 10);
    tage.push({ day, rows: byDay.get(day) ?? [] });
  }
  return tage;
}

/**
 * Das Fenster des Verlaufs: 28 Lerntage bis heute, „heute" in deutscher Zeit wie am Server (B-730) – nicht der UTC-Tag,
 * sonst fehlte zwischen Mitternacht und 1 Uhr der laufende Tag und der älteste würde als Lücke gezeichnet.
 */
export function verlaufFenster(jetzt: Date = new Date()): { from: string; to: string } {
  const to = heuteImLerntag(jetzt);
  const from = new Date(Date.parse(`${to}T00:00:00Z`) - 27 * 86_400_000).toISOString().slice(0, 10);
  return { from, to };
}

const minuten = (seconds: number) => (seconds === 0 ? "–" : `${Math.max(1, Math.round(seconds / 60))} min`);

export function VaterAuswertung() {
  const childId = Number(useParams().childId);
  const child = useAsync<ChildResponse>(() => api.child(childId), [childId]);
  return (
    <>
      <div className="row" style={{ marginBottom: 8 }}>
        <h2 className="h-section">Auswertung{child.data && !child.stale ? ` · ${child.data.name}` : ""}</h2>
        <Link to={`/vater/kind/${childId}`} className="btn ghost small"
          style={{ marginLeft: "auto", textDecoration: "none" }}>← Kind</Link>
      </div>
      <ListenAusfall was="Die Angaben zum Kind" fehler={child.error} laedt={child.loading} onRetry={child.reload} schluessel={childId} />
      {/* Ein anderes Kind ist eine andere Auswertung: nichts vom vorigen bleibt stehen (B-509). */}
      <Profil key={`p${childId}`} childId={childId} />
      <Verlauf key={`v${childId}`} childId={childId} />
      <Problemwoerter key={`w${childId}`} childId={childId} />
    </>
  );
}

function Profil({ childId }: { childId: number }) {
  const profile = useAsync<EvaluationProfile>(() => api.childEvaluationProfile(childId), [childId]);
  return (
    <section className="card" aria-labelledby="profil-titel" style={{ marginBottom: 16 }}>
      <h3 id="profil-titel" className="h-sub">Profil je Fach</h3>
      <ListenAusfall was="Das Profil" fehler={profile.error} laedt={profile.loading && profile.data === null}
        onRetry={profile.reload} schluessel={childId} />
      {profile.data && profile.data.subjects.length === 0 && (
        <p className="muted">Noch keine ausgewerteten Tage in den letzten 28 Tagen.</p>
      )}
      {profile.data && profile.data.subjects.length > 0 && (
        <table className="table" aria-label="Profil">
          <thead>
            <tr><th>Fach</th><th>Zeitraum</th><th>Lerntage</th><th>Beherrschung</th><th>Tempo</th>
              <th>Belastbarkeit</th><th>Häufigste Fehler</th></tr>
          </thead>
          <tbody>
            {profile.data.subjects.flatMap((s) =>
              ([["7 Tage", s.last7Days], ["28 Tage", s.last28Days]] as [string, ProfileWindow][]).map(([label, w]) => (
                <tr key={`${s.subjectId ?? 0}-${label}`}>
                  <td>{s.subjectName || "ohne Fach"}</td>
                  <td>{label}</td>
                  <td>{w.learningDays}</td>
                  <td>{w.correctAnswers + w.wrongAnswers === 0 ? "–" : `${w.masteryPercent} %`}</td>
                  <td title="gefestigte Wörter je Lerntag">{w.learningDays === 0 ? "–" : `${w.tempoPerLearningDay} / Tag`}</td>
                  <td title="Tage mit allen Tagespflichten erfüllt">
                    {w.resiliencePercent == null ? "–" : `${w.resiliencePercent} % (${w.dutyDaysMet}/${w.dutyDays})`}
                  </td>
                  <td>{w.topErrorKinds.length === 0 ? "–"
                    : w.topErrorKinds.map((k) => `${FEHLERART[k.kind] ?? k.kind} ${k.count}×`).join(", ")}</td>
                </tr>
              )))}
          </tbody>
        </table>
      )}
    </section>
  );
}

/**
 * Die Pflicht-Zelle eines Tages. „Malus ruht“ (B-1247) trennt eine verpasste Pflicht, die nichts gekostet hat, von einer, die
 * Münzen gekostet hat: das Kind hatte im Plan bis dahin nichts selbst geübt, und der Malus beginnt erst am Tag des ersten
 * eigenen Übens (B-535). Ob das so ist, sagt der Server – nach denselben Regeln, nach denen er abrechnet.
 */
export function pflichtText(r: DailyEvaluation): string {
  if (r.dutiesMet + r.dutiesMissed === 0) return "–";
  if (r.dutiesMissed === 0) return `✅ ${r.dutiesMet}`;
  const ruht = r.penaltyDormant ? " · Malus ruht" : "";
  return `${r.live ? "offen" : "❌ verpasst"} ${r.dutiesMissed}${ruht}${r.dutiesMet ? ` · ✅ ${r.dutiesMet}` : ""}`;
}

/**
 * Der Eingriff des Vaters an einem Tag (B-1203): wie viele Aufgaben der Planer im Fach stellte und wie viele davon gestrichen wurden.
 * Ohne Tagesplan „–“; die Zahlen kommen vom Server, damit die Auswertung Planer-Menge und Vater-Eingriff unterscheidet.
 */
export function tagesplanText(r: DailyEvaluation): string {
  if (r.tasksPlanned == null) return "–";
  const aufgaben = `${r.tasksPlanned} ${r.tasksPlanned === 1 ? "Aufgabe" : "Aufgaben"}`;
  return r.tasksStruck ? `${aufgaben}, ${r.tasksStruck} von dir gestrichen` : aufgaben;
}

/**
 * Die Zusammenfassung eines Tages (B-739): ein paar Sätze, die der KI-Creator nachts schreibt. Der Server hängt sie an jede
 * Fachzeile des Tages; gezeigt wird sie einmal je Tag. Ein laufender Tag hat keine – geschrieben wird nur zu einem
 * abgeschlossenen. `veraltet`: der Tag wurde nach dem Schreiben neu ausgewertet (Nachtrag, B-1432) – die Zahlen können sich
 * geändert haben, der Text bleibt lesbar.
 */
export function tagesZusammenfassung(rows: DailyEvaluation[]): { text: string; veraltet: boolean } | null {
  const row = rows.find((r) => !r.live && r.summary);
  return row?.summary ? { text: row.summary, veraltet: row.summaryStale ?? false } : null;
}

/** Die Zeile unter den Fachzeilen eines Tages: neben den Zahlen, nie statt ihrer – und als Modelltext gekennzeichnet. */
function zusammenfassungZeile(t: VerlaufTag) {
  const z = tagesZusammenfassung(t.rows);
  return z
    ? [(
      <tr key={`${t.day}-zusammenfassung`} data-testid="tages-zusammenfassung">
        <td><span className="sr-only">{formatDate(t.day)}</span></td>
        <td colSpan={9}>
          <span className="muted">Zusammenfassung (vom KI-Creator, ohne Gewähr – maßgeblich sind die Zahlen): </span>
          {z.text}
          {z.veraltet && <span className="muted" data-testid="zusammenfassung-veraltet"> (geschrieben vor dem Nachtrag – die Zahlen können sich seitdem geändert haben)</span>}
        </td>
      </tr>
    )]
    : [];
}

function Verlauf({ childId }: { childId: number }) {
  // Fenster einmal je Kind gebildet und an den Server gegeben: Gezeichnetes und Geliefertes kommen aus denselben Werten.
  const [{ from, to: today }] = useState(() => verlaufFenster());
  const rows = useAsync<DailyEvaluation[]>(() => api.childEvaluations(childId, { from, to: today }), [childId, from, today]);
  const tage = rows.data ? verlaufTage(rows.data, from, today) : [];
  return (
    <section className="card" aria-labelledby="verlauf-titel" style={{ marginBottom: 16 }}>
      <h3 id="verlauf-titel" className="h-sub">Verlauf der letzten 28 Tage</h3>
      <ListenAusfall was="Der Verlauf" fehler={rows.error} laedt={rows.loading && rows.data === null}
        onRetry={rows.reload} schluessel={childId} />
      {rows.data && (
        <table className="table" aria-label="Verlauf">
          <thead>
            <tr><th>Tag</th><th>Fach</th><th>Neu</th><th>Gefestigt</th><th>Zurückgefallen</th><th>Richtig / Falsch</th>
              <th>Übungszeit</th><th>Pflicht</th><th>Tagesplan</th><th>Fehlerarten</th></tr>
          </thead>
          <tbody>
            {tage.flatMap((t) => t.rows.length === 0
              ? [(
                <tr key={t.day} className="muted" data-luecke="true">
                  <td>{formatDate(t.day)}</td>
                  <td colSpan={9}>{t.day === today ? "heute noch nichts" : "Lücke – nicht geübt, keine Tagespflicht"}</td>
                </tr>
              )]
              : [...t.rows.map((r) => (
                <tr key={`${t.day}-${r.subjectId ?? 0}`}>
                  <td>{formatDate(r.day)}{r.live ? " (heute, läuft)" : ""}</td>
                  <td>{r.subjectName || "ohne Fach"}</td>
                  <td>{r.newWords}</td>
                  <td>{r.consolidatedWords}</td>
                  <td>{r.fellBackWords}</td>
                  <td>{r.correctAnswers} / {r.wrongAnswers}</td>
                  <td>{minuten(r.practicedSeconds)}</td>
                  <td>{pflichtText(r)}</td>
                  <td>{tagesplanText(r)}</td>
                  <td>{fehlerartText(r.errorKinds) || "–"}</td>
                </tr>
              )), ...zusammenfassungZeile(t)])}
          </tbody>
        </table>
      )}
      {rows.data?.some((r) => r.penaltyDormant) && (
        <p className="muted" data-testid="malus-ruht">
          „Malus ruht“: Bis zu dem markierten Tag (einschließlich) hatte das Kind im Plan dieses Fachs noch nichts selbst
          geübt – keine eigene Antwort, kein eigener Test. Der Malus beginnt erst an dem Tag, an dem es zum ersten Mal übt;
          eine verpasste Pflicht davor kostet keine Münzen.
        </p>
      )}
    </section>
  );
}

function Problemwoerter({ childId }: { childId: number }) {
  const [skip, setSkip] = useState(0);
  const words = useAsync<Paged<ProblemWord>>(() => api.childProblemWords(childId, { skip, take: PAGE_SIZE }), [childId, skip]);
  return (
    <section className="card" aria-labelledby="problem-titel">
      <h3 id="problem-titel" className="h-sub">Problemwörter der letzten 28 Tage</h3>
      <ListenAusfall was="Die Problemwörter" fehler={words.error} laedt={words.loading && words.data === null}
        onRetry={words.reload} schluessel={childId} />
      {words.data && words.data.total === 0 && <p className="muted">Keine falsche Antwort in den letzten 28 Tagen.</p>}
      {words.data && words.data.total > 0 && (
        <>
          <table className="table" aria-label="Problemwörter">
            <thead>
              <tr><th>Wort</th><th>Übersetzung</th><th>Falsch / Richtig</th><th>Warum</th><th>Zuletzt falsch</th>
                <th>Box</th></tr>
            </thead>
            <tbody>
              {words.data.items.map((w) => (
                <tr key={w.vocabularyId}>
                  <td>{w.front}</td>
                  <td>{w.back}</td>
                  <td>{w.wrongAnswers} / {w.correctAnswers}</td>
                  <td>{fehlerartText(w.errorKinds) || "–"}</td>
                  <td>{w.lastWrongAnswer ? <>„{w.lastWrongAnswer}“ · </> : null}{formatDateTime(w.lastWrongAt)}</td>
                  <td>{w.box} · {w.masteryPercent} %</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pager skip={skip} take={PAGE_SIZE} total={words.data.total} onSkip={setSkip} busy={words.loading || words.stale} />
        </>
      )}
    </section>
  );
}
