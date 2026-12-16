import { useState } from "react";
import { useParams } from "react-router-dom";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { PAGE_SIZE, Pager } from "../components/ListControls";
import { ListenAusfall } from "../components/ListenAusfall";
import { MathText } from "../components/MathText";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import { tempoJeMinute } from "../lib/lernzeit";
import type {
  ChildResponse, ClassTestReadiness, SubjectTarget, DailyEvaluation, EvaluationProfile, Paged, ProblemWord, ProfileWindow, UpcomingClassTest,
} from "../lib/types";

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
/** Lernzeit mit Tempo (B-781): dieselbe Definition wie auf der Startseite des Kindes – Zeit, die Antworten getragen haben. */
const lernzeitZelle = (seconds: number, richtig: number) => {
  const tempo = tempoJeMinute(richtig, seconds);
  return tempo === null ? minuten(seconds) : `${minuten(seconds)} · ${tempo} richtig/min`;
};

/** The filters of the history table: subject (`"alle"` or the subject key), duty state, how many recent days, and the gap rows. */
export interface VerlaufFilter {
  fach: string;
  pflicht: "alle" | "verpasst" | "erfuellt";
  tage: 7 | 14 | 28;
  luecken: boolean;
}

export const VERLAUF_OHNE_FILTER: VerlaufFilter = { fach: "alle", pflicht: "alle", tage: 28, luecken: true };

/**
 * Narrows the history like a spreadsheet filter. `tage` is newest first. Gap days (no row at all) only survive while no
 * subject/duty filter is set - a gap has no subject and no duty, so under a filter it cannot match and would only be noise.
 * A day whose rows are all filtered out disappears; `luecken: false` hides the gaps and nothing else.
 */
export function verlaufFiltern(tage: VerlaufTag[], f: VerlaufFilter): VerlaufTag[] {
  const gefiltert = f.fach !== "alle" || f.pflicht !== "alle";
  return tage.slice(0, f.tage).flatMap((t) => {
    if (t.rows.length === 0) return gefiltert || !f.luecken ? [] : [t];
    const rows = t.rows.filter((r) =>
      (f.fach === "alle" || String(r.subjectId ?? 0) === f.fach)
      && (f.pflicht === "alle"
        || (f.pflicht === "verpasst" ? r.dutiesMissed > 0 : r.dutiesMet > 0 && r.dutiesMissed === 0)));
    return rows.length === 0 ? [] : [{ ...t, rows }];
  });
}

export function VaterAuswertung() {
  const childId = Number(useParams().childId);
  const child = useAsync<ChildResponse>(() => api.child(childId), [childId]);
  // Window formed once per child and sent to the server: what is drawn and what is delivered come from the same values.
  // The profile chart reads the same rows, so one request feeds both.
  const [{ from, to: today }] = useState(() => verlaufFenster());
  const rows = useAsync<DailyEvaluation[]>(() => api.childEvaluations(childId, { from, to: today }), [childId, from, today]);
  return (
    <>
      <div className="row" style={{ marginBottom: 8 }}>
        <h2 className="h-section">Auswertung{child.data && !child.stale ? ` · ${child.data.name}` : ""}</h2>
      </div>
      <ListenAusfall was="Die Angaben zum Kind" fehler={child.error} laedt={child.loading} onRetry={child.reload} schluessel={childId} />
      {/* Ein anderes Kind ist eine andere Auswertung: nichts vom vorigen bleibt stehen (B-509). */}
      <Profil key={`p${childId}`} childId={childId} rows={rows.data} from={from} to={today} />
      <Verlauf key={`v${childId}`} childId={childId} rows={rows} from={from} today={today} />
      <Problemwoerter key={`w${childId}`} childId={childId} />
    </>
  );
}

/** One point of the trend chart: the share of right answers over the trailing 7 and 28 days ending that day. */
export interface VerlaufPunkt {
  day: string;
  /** Percent right over the 7 days up to and including `day`; `null` when no answer fell into the window. */
  p7: number | null;
  /** Same over 28 days. Before the first loaded day the window is cut short, so the first 27 points are partial. */
  p28: number | null;
}

/**
 * The two trend lines for one subject, from the daily rows the page already loaded: for every day of `from..to` the
 * right-answer share of the trailing 7 and 28 days. A window without any answer is `null` (a gap in the line), never 0 %.
 */
export function verlaufLinien(rows: DailyEvaluation[], subjectId: number | null | undefined, from: string, to: string): VerlaufPunkt[] {
  const own = rows.filter((r) => (r.subjectId ?? null) === (subjectId ?? null));
  const dayMs = 86_400_000;
  const start = Date.parse(`${from}T00:00:00Z`);
  const end = Date.parse(`${to}T00:00:00Z`);
  const share = (endMs: number, days: number): number | null => {
    let right = 0, wrong = 0;
    for (const r of own) {
      const t = Date.parse(`${r.day}T00:00:00Z`);
      if (t <= endMs && t > endMs - days * dayMs) { right += r.correctAnswers; wrong += r.wrongAnswers; }
    }
    return right + wrong === 0 ? null : Math.round((100 * right) / (right + wrong));
  };
  const punkte: VerlaufPunkt[] = [];
  for (let t = start; t <= end; t += dayMs) {
    punkte.push({ day: new Date(t).toISOString().slice(0, 10), p7: share(t, 7), p28: share(t, 28) });
  }
  return punkte;
}

/** SVG path for a series with gaps: a `null` ends the current segment so the line is not drawn through a gap. */
export function linienPfad(werte: (number | null)[], x: (i: number) => number, y: (v: number) => number): string {
  let d = "";
  let offen = false;
  werte.forEach((v, i) => {
    if (v === null) { offen = false; return; }
    d += `${offen ? "L" : "M"}${x(i).toFixed(1)} ${y(v).toFixed(1)} `;
    offen = true;
  });
  return d.trim();
}

function VerlaufDiagramm({ punkte }: { punkte: VerlaufPunkt[] }) {
  const w = 560, h = 150, l = 30, r = 8, t = 8, b = 20;
  const x = (i: number) => l + (punkte.length < 2 ? 0 : (i * (w - l - r)) / (punkte.length - 1));
  const y = (v: number) => t + ((100 - v) * (h - t - b)) / 100;
  const beschreibung = "Anteil richtiger Antworten je Tag, gleitend über 7 und über 28 Tage";
  return (
    <figure style={{ margin: "12px 0 0" }}>
      <svg viewBox={`0 0 ${w} ${h}`} role="img" aria-label={beschreibung} style={{ width: "100%", height: "auto" }}>
        {[0, 50, 100].map((v) => (
          <g key={v}>
            <line x1={l} x2={w - r} y1={y(v)} y2={y(v)} stroke="var(--stroke)" strokeWidth="1" />
            <text x={l - 4} y={y(v) + 4} textAnchor="end" fontSize="10" fill="var(--muted)">{v} %</text>
          </g>
        ))}
        <text x={l} y={h - 4} fontSize="10" fill="var(--muted)">{formatDate(punkte[0].day)}</text>
        <text x={w - r} y={h - 4} textAnchor="end" fontSize="10" fill="var(--muted)">{formatDate(punkte[punkte.length - 1].day)}</text>
        <path d={linienPfad(punkte.map((p) => p.p28), x, y)} fill="none" stroke="#f5a524" strokeWidth="2" strokeDasharray="5 3" data-testid="linie-28" />
        <path d={linienPfad(punkte.map((p) => p.p7), x, y)} fill="none" stroke="var(--cyan)" strokeWidth="2.5" data-testid="linie-7" />
      </svg>
      <figcaption className="muted" style={{ fontSize: 13 }}>
        <span style={{ color: "var(--cyan)" }}>━</span> 7 Tage &nbsp; <span style={{ color: "#f5a524" }}>╌</span> 28 Tage · Anteil richtiger Antworten.
        Die 28-Tage-Linie wird erst nach vier Wochen vollständig; Lücken sind Tage ohne Antworten im Fenster.
      </figcaption>
    </figure>
  );
}

/** One line of "Stand zum Soll": how many of the test's words the child is already sure of. */
export function sollZeile(t: UpcomingClassTest, r: ClassTestReadiness | null): string {
  const wann = t.daysUntil === 0 ? "heute" : t.daysUntil === 1 ? "morgen" : `in ${t.daysUntil} Tagen`;
  const kopf = `${t.title}${t.subjectName ? ` (${t.subjectName})` : ""} · ${formatDate(t.scheduledDate)}, ${wann}`;
  if (r === null) return `${kopf}: Stand nicht lesbar`;
  if (r.totalItems == null || r.secureItems == null) return `${kopf}: kein Vokabelstoff – dafür gibt es keine Messung`;
  const prozent = r.totalItems === 0 ? 0 : Math.round((100 * r.secureItems) / r.totalItems);
  return `${kopf}: ${r.secureItems} von ${r.totalItems} Wörtern sicher (${prozent} %)`;
}

/**
 * Stand zum Soll eines Fachs (B-3101): „x von y Wörtern sicher“ gegen den bestätigten Stoff bis heute. Ohne bestätigten Stoff
 * steht „kein Soll bekannt“ – nie 0 % und nie 100 %, denn ohne Nenner gibt es keine Zahl.
 */
export function stoffZeile(fach: string, t: SubjectTarget | undefined): string {
  if (!t) return `${fach}: kein Soll bekannt`;
  const stand = `${fach}: ${t.secureWords} von ${t.totalWords} Wörtern sicher (Stoff bis heute)`;
  return t.dailyTarget == null ? stand : `${stand} · ${tagesziel(t)}`;
}

/**
 * Die Fächer der Zeile „Stand zum Soll je Fach“: die des Profils und jedes Fach mit bestätigtem Stoff, auch ohne ausgewertete
 * Tage (Rollengang 2026-12-15: bei leerem Profil fehlte die Zeile trotz Stoff).
 */
export function stoffFaecher(faecher: { id: number | null | undefined; name: string }[], stoff: SubjectTarget[] | null) {
  return [
    ...faecher.filter((f) => f.id != null && f.name),
    ...(stoff ?? []).filter((t) => !faecher.some((f) => f.id === t.subjectId)).map((t) => ({ id: t.subjectId, name: t.subjectName })),
  ];
}

/**
 * Das Tagesziel (B-3102): Rest des Stoffs je Lerntag bis zur nächsten Klassenarbeit des Fachs. Ohne Klassenarbeit gibt es keins –
 * ohne Frist ist „je Tag“ nicht ableitbar; dann bleibt das Tempo ohne Maßstab.
 */
export function tagesziel(t: SubjectTarget | undefined): string {
  if (!t || t.dailyTarget == null || t.learningDaysLeft == null || !t.nextClassTestOn) return "";
  return t.dailyTarget === 0 ? "Soll erfüllt"
    : `Ziel ${t.dailyTarget} ${t.dailyTarget === 1 ? "Wort" : "Wörter"} je Lerntag (${t.learningDaysLeft} ${t.learningDaysLeft === 1 ? "Lerntag" : "Lerntage"} bis ${formatDate(t.nextClassTestOn)})`;
}

/**
 * What the child should know versus what he knows: for every upcoming class test the share of its words that are secure.
 * A word never practised counts as not secure, so a child who drills three words perfectly still shows a low stand.
 * The accuracy column of the profile cannot say this – it only looks at what was practised.
 */
export function SollStand({ childId, faecher, stoff }: { childId: number; faecher: { id: number | null | undefined; name: string }[]; stoff: SubjectTarget[] | null }) {
  const stand = useAsync<{ test: UpcomingClassTest; readiness: ClassTestReadiness | null }[]>(async () => {
    const tests = await api.upcomingClassTests(childId);
    return Promise.all(tests.map(async (test) => ({
      test, readiness: await api.classTestReadiness(childId, test.id).catch(() => null),
    })));
  }, [childId]);
  const tests = stand.data ?? [];
  const faecherMitName = stoffFaecher(faecher, stoff);
  // Ohne das stünde bei einem Ausfall gar nichts da – „keine Klassenarbeit“ und „nicht ladbar“ sähen gleich aus (B-1800).
  if (stand.error) return <ListenAusfall was="Der Stand zum Soll" fehler={stand.error} laedt={stand.loading} onRetry={stand.reload} schluessel={childId} />;
  if (tests.length === 0 && faecherMitName.length === 0) return null;
  return (
    <div style={{ marginBottom: 12 }}>
      <h4 className="h-sub" style={{ marginBottom: 4 }}>Stand zum Soll</h4>
      {faecherMitName.length > 0 && stoff && (
        <ul style={{ margin: 0, paddingLeft: 18 }} aria-label="Stand zum Soll je Fach">
          {faecherMitName.map((f) => <li key={f.id}>{stoffZeile(f.name, stoff.find((t) => t.subjectId === f.id))}</li>)}
        </ul>
      )}
      {tests.length > 0 && (
        <ul style={{ margin: 0, paddingLeft: 18 }} aria-label="Stand zum Soll je Klassenarbeit">
          {tests.map(({ test, readiness }) => <li key={test.id}>{sollZeile(test, readiness)}</li>)}
        </ul>
      )}
    </div>
  );
}

function Profil({ childId, rows, from, to }: { childId: number; rows: DailyEvaluation[] | null; from: string; to: string }) {
  const profile = useAsync<EvaluationProfile>(() => api.childEvaluationProfile(childId), [childId]);
  const stoff = useAsync<SubjectTarget[]>(() => api.childTargetStatus(childId), [childId]);
  // One subject and one window at a time: the table was two rows per subject and grew with every subject taught.
  const [fach, setFach] = useState<string | null>(null);
  const [fenster, setFenster] = useState<"7" | "28">("28");
  const subjects = profile.data?.subjects ?? [];
  const key = (id: number | null | undefined) => String(id ?? 0);
  const s = subjects.find((x) => key(x.subjectId) === fach) ?? subjects[0];
  const w: ProfileWindow | null = s ? (fenster === "7" ? s.last7Days : s.last28Days) : null;
  return (
    <section className="card" aria-labelledby="profil-titel" style={{ marginBottom: 16 }}>
      <h3 id="profil-titel" className="h-sub">Profil je Fach</h3>
      <ListenAusfall was="Das Profil" fehler={profile.error} laedt={profile.loading && profile.data === null}
        onRetry={profile.reload} schluessel={childId} />
      <ListenAusfall was="Der Stand zum Soll" fehler={stoff.error} laedt={stoff.loading && stoff.data === null}
        onRetry={stoff.reload} schluessel={childId} />
      {profile.data && subjects.length === 0 && (
        <p className="muted">Noch keine ausgewerteten Tage in den letzten 28 Tagen.</p>
      )}
      <SollStand childId={childId} stoff={stoff.data} faecher={subjects.map((x) => ({ id: x.subjectId, name: x.subjectName }))} />
      {s && w && (
        <>
          <div className="row" style={{ gap: 12, flexWrap: "wrap", marginBottom: 8 }}>
            <label className="row" style={{ gap: 6, margin: 0 }}>
              <span className="muted">Fach</span>
              <select value={key(s.subjectId)} onChange={(e) => setFach(e.target.value)} style={{ width: "auto" }}>
                {subjects.map((x) => <option key={key(x.subjectId)} value={key(x.subjectId)}>{x.subjectName || "ohne Fach"}</option>)}
              </select>
            </label>
            <label className="row" style={{ gap: 6, margin: 0 }}>
              <span className="muted">Zeitraum</span>
              <select value={fenster} onChange={(e) => setFenster(e.target.value === "7" ? "7" : "28")} style={{ width: "auto" }}>
                <option value="7">Letzte 7 Tage</option>
                <option value="28">Letzte 28 Tage</option>
              </select>
            </label>
          </div>
          <table className="table" aria-label="Profil">
            <thead>
              <tr><th>Lerntage</th>
                <th title="Anteil richtiger Antworten in dem, was geübt wurde. Sagt nichts darüber, wie viel vom Soll schon gelernt ist – das zeigt „Stand zum Soll“ oben.">Trefferquote</th>
                <th>Gefestigt je Lerntag</th><th>Belastbarkeit</th><th>Häufigste Fehler</th></tr>
            </thead>
            <tbody>
              <tr>
                <td>{w.learningDays}</td>
                <td>{w.correctAnswers + w.wrongAnswers === 0 ? "–" : `${w.masteryPercent} %`}</td>
                <td title="Gefestigte Wörter je Lerntag – nicht je Kalendertag">{w.learningDays === 0 ? "–" : `${w.tempoPerLearningDay} Wörter`}
                  {tagesziel(stoff.data?.find((t) => t.subjectId === s.subjectId)) && (
                    <div className="muted" style={{ fontSize: 13 }}>{tagesziel(stoff.data?.find((t) => t.subjectId === s.subjectId))}</div>
                  )}
                </td>
                <td title="Tage mit allen Tagespflichten erfüllt">
                  {w.resiliencePercent == null ? "–" : `${w.resiliencePercent} % (${w.dutyDaysMet}/${w.dutyDays})`}
                </td>
                <td>{w.topErrorKinds.length === 0 ? "–"
                  : w.topErrorKinds.map((k) => `${FEHLERART[k.kind] ?? k.kind} ${k.count}×`).join(", ")}</td>
              </tr>
            </tbody>
          </table>
          {rows && <VerlaufDiagramm punkte={verlaufLinien(rows, s.subjectId, from, to)} />}
        </>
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
  return r.tasksStruck ? `${aufgaben}, ${r.tasksStruck} gestrichen` : aufgaben;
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

function Verlauf({ childId, rows, from, today }: {
  childId: number; rows: { data: DailyEvaluation[] | null; error: string | null; loading: boolean; reload: () => void };
  from: string; today: string;
}) {
  const [filter, setFilter] = useState<VerlaufFilter>(VERLAUF_OHNE_FILTER);
  const alle = rows.data ? verlaufTage(rows.data, from, today) : [];
  const tage = verlaufFiltern(alle, filter);
  const faecher = [...new Map((rows.data ?? []).map((r) => [String(r.subjectId ?? 0), r.subjectName || "ohne Fach"])).entries()];
  const gesetzt = (k: Partial<VerlaufFilter>) => setFilter((f) => ({ ...f, ...k }));
  return (
    <section className="card" aria-labelledby="verlauf-titel" style={{ marginBottom: 16 }}>
      <h3 id="verlauf-titel" className="h-sub">Verlauf der letzten 28 Tage</h3>
      <ListenAusfall was="Der Verlauf" fehler={rows.error} laedt={rows.loading && rows.data === null}
        onRetry={rows.reload} schluessel={childId} />
      {rows.data && (
        <div className="row" style={{ gap: 12, flexWrap: "wrap", marginBottom: 8 }} role="group" aria-label="Verlauf filtern">
          <label className="row" style={{ gap: 6, margin: 0 }}>
            <span className="muted">Fach</span>
            <select value={filter.fach} onChange={(e) => gesetzt({ fach: e.target.value })} style={{ width: "auto" }}>
              <option value="alle">Alle Fächer</option>
              {faecher.map(([k, name]) => <option key={k} value={k}>{name}</option>)}
            </select>
          </label>
          <label className="row" style={{ gap: 6, margin: 0 }}>
            <span className="muted">Pflicht</span>
            <select value={filter.pflicht} style={{ width: "auto" }}
              onChange={(e) => gesetzt({ pflicht: e.target.value === "verpasst" ? "verpasst" : e.target.value === "erfuellt" ? "erfuellt" : "alle" })}>
              <option value="alle">Alle</option>
              <option value="verpasst">Offen / verpasst</option>
              <option value="erfuellt">Erfüllt</option>
            </select>
          </label>
          <label className="row" style={{ gap: 6, margin: 0 }}>
            <span className="muted">Zeitraum</span>
            <select value={filter.tage} style={{ width: "auto" }}
              onChange={(e) => gesetzt({ tage: e.target.value === "7" ? 7 : e.target.value === "14" ? 14 : 28 })}>
              <option value="7">Letzte 7 Tage</option>
              <option value="14">Letzte 14 Tage</option>
              <option value="28">Letzte 28 Tage</option>
            </select>
          </label>
          <label className="row" style={{ gap: 6, margin: 0 }}>
            <input type="checkbox" checked={!filter.luecken} onChange={(e) => gesetzt({ luecken: !e.target.checked })} />
            <span>Lücken ausblenden</span>
          </label>
          <span className="muted" role="status">{tage.length} von {alle.length} Tagen</span>
        </div>
      )}
      {rows.data && (
        <div className="table-scroll">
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
                  <td>{lernzeitZelle(r.practicedSeconds, r.correctAnswers)}</td>
                  <td>{pflichtText(r)}</td>
                  <td>{tagesplanText(r)}</td>
                  <td>{fehlerartText(r.errorKinds) || "–"}</td>
                </tr>
              )), ...zusammenfassungZeile(t)])}
          </tbody>
        </table>
        </div>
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

/** Die Problemwörter der letzten 28 Tage; Wort, Übersetzung und Antwort des Kindes setzen eine Formel wie das Kind sie sieht (B-1673). */
export function Problemwoerter({ childId }: { childId: number }) {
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
                  <td><MathText text={w.front} /></td>
                  <td><MathText text={w.back} /></td>
                  <td>{w.wrongAnswers} / {w.correctAnswers}</td>
                  <td>{fehlerartText(w.errorKinds) || "–"}</td>
                  <td>{w.lastWrongAnswer ? <>„<MathText text={w.lastWrongAnswer} />“ · </> : null}{formatDateTime(w.lastWrongAt)}</td>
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
