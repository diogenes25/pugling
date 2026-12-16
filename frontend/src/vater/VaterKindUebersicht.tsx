import { Link, useParams, useSearchParams } from "react-router-dom";
import { ListenAusfall } from "../components/ListenAusfall";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import type { ChildGlance, ChildResponse, ChildrenGlance, FeedbackEntry, LearnLevel, SubjectProgress } from "../lib/types";
import { SECTION_PARAM } from "../components/SectionTabs";
import { AnsichtAlsKindKnopf, VaterKind } from "./VaterKind";
import { AMPEL, hausaufgabenText, hausaufgabenWarnung, klassenarbeitText, kursText, zieleText } from "./blick";

const GRID: React.CSSProperties = { display: "grid", gap: 12, gridTemplateColumns: "repeat(auto-fit, minmax(260px, 1fr))" };

/** Index of the child frame: the overview, unless a hub tab (`?bereich=`) asks for the settings pages. */
export function VaterKindStart() {
  const [params] = useSearchParams();
  return params.get(SECTION_PARAM) ? <VaterKind /> : <VaterKindUebersicht />;
}

/**
 * One child at a glance (the landing page of `/vater/kind/:childId`): duty, homework, next class test, open feedback, balance
 * and a bar per subject for how well the words sit. Everything the father wants to know about this one child, before any
 * settings. The child list on `/vater` is the entry; the tabs of the frame lead on to the details.
 */
export function VaterKindUebersicht() {
  const childId = Number(useParams().childId);
  const child = useAsync<ChildResponse>(() => api.child(childId), [childId]);
  const glance = useAsync<ChildrenGlance>(() => api.childrenGlance(), [childId]);
  const feedback = useAsync<FeedbackEntry[]>(() => api.listFeedback(childId, "Open"), [childId]);
  const subjects = useAsync<SubjectProgress[]>(() => api.childLearnSubjects(childId), [childId]);
  const level = useAsync<LearnLevel>(() => api.childLearnLevel(childId), [childId]);

  const g: ChildGlance | undefined = glance.data?.children.find((c) => c.childId === childId);
  const c = child.data && !child.stale ? child.data : null;
  const arbeit = g ? klassenarbeitText(g.nextClassTest) : null;

  return (
    <section aria-label="Übersicht">
      <ListenAusfall was="Name und Kontostand des Kindes" fehler={child.error} laedt={child.loading} onRetry={child.reload} schluessel={childId} />
      {c && (
        <div className="row" style={{ marginBottom: 8, flexWrap: "wrap" }}>
          <h2 className="h-section">{c.name}</h2>
          <AnsichtAlsKindKnopf child={c} />
        </div>
      )}
      <div style={GRID}>
        <article className="card" aria-label="Kontostand">
          <h3 className="h-section">💰 Kontostand</h3>
          {c ? (
            <p style={{ fontSize: 22, margin: "4px 0" }}><strong>🪙 {c.coins}</strong> · 💎 {c.gems}</p>
          ) : <p className="muted">Lade…</p>}
          <p className="sub">
            <Link to={`/vater/konto?childId=${childId}`}>Buchungen</Link> · <Link to={`/vater/rewards?childId=${childId}`}>🏆 Belohnungen</Link>
            {" · "}<Link to={`/vater/shop?childId=${childId}`}>🛒 Shop</Link>
          </p>
        </article>

        <LernLevelKarte level={level} childId={childId} />

        <article className="card" aria-label="Pflicht">
          <h3 className="h-section">Pflicht</h3>
          <ListenAusfall was="Kurs und Hausaufgaben" fehler={glance.error} laedt={glance.loading} onRetry={glance.reload} schluessel={childId} />
          {g && (
            <>
              <p data-ton={AMPEL[g.duty.track].ton}>
                {AMPEL[g.duty.track].symbol} <Link to={`/vater/kind/${childId}/auswertung`}>{kursText(g.duty)}</Link>
              </p>
              {/* Heute und Woche getrennt wie auf der Startseite und beim Sohn (B-1640); die Summe hieß hier „Tagesziel heute". */}
              <p className="sub">{zieleText({ total: g.duty.goalsTotalToday, dailyTotal: g.duty.dailyGoalsTotalToday,
                dailyMet: g.duty.dailyGoalsMetToday, weeklyTotal: g.duty.weeklyGoalsTotalToday, weeklyMet: g.duty.weeklyGoalsMetToday })}</p>
              <Balken label="Ziele heute" teile={[{ wert: g.duty.dailyGoalsMetToday, ton: "gut" },
                { wert: Math.max(0, g.duty.dailyGoalsTotalToday - g.duty.dailyGoalsMetToday), ton: "offen" }]} schmuck />
              <Balken label="Ziele diese Woche" teile={[{ wert: g.duty.weeklyGoalsMetToday, ton: "gut" },
                { wert: Math.max(0, g.duty.weeklyGoalsTotalToday - g.duty.weeklyGoalsMetToday), ton: "offen" }]} schmuck />
            </>
          )}
          <p className="sub"><Link to={`/vater/plaene?childId=${childId}`}>🗂️ Lehrpläne →</Link></p>
        </article>

        <article className="card" aria-label="Hausaufgaben">
          <h3 className="h-section">📒 Hausaufgaben</h3>
          {g && (
            <>
              <p data-ton={hausaufgabenWarnung(g.homework) ? "rot" : undefined}>{hausaufgabenText(g.homework)}</p>
              <Balken label="Hausaufgaben" teile={[
                { wert: g.homework.doneToday, ton: "gut" }, { wert: g.homework.awaitingReview, ton: "mittel" },
                { wert: g.homework.open, ton: "offen" }, { wert: g.homework.missed, ton: "schlecht" }]} />
            </>
          )}
          <p className="sub"><Link to={`/vater/kind/${childId}?bereich=hausaufgaben`}>Hausaufgaben ansehen →</Link></p>
        </article>

        <article className="card" aria-label="Klassenarbeiten">
          <h3 className="h-section">📝 Klassenarbeit</h3>
          {g && <p>{arbeit ?? "Keine Klassenarbeit geplant"}
            {g.ungradedClassTests > 0 && <span className="muted"> · {g.ungradedClassTests} {g.ungradedClassTests === 1 ? "Note fehlt" : "Noten fehlen"}</span>}</p>}
          {g?.nextClassTest?.totalItems != null && g.nextClassTest.secureItems != null && (
            <Balken label="Wörter sicher" teile={[{ wert: g.nextClassTest.secureItems, ton: "gut" },
              { wert: g.nextClassTest.totalItems - g.nextClassTest.secureItems, ton: "offen" }]} />
          )}
          <p className="sub"><Link to={`/vater/class-tests?childId=${childId}`}>Klassenarbeiten →</Link></p>
        </article>

        <article className="card" aria-label="Rückmeldungen">
          <h3 className="h-section">💬 Rückmeldung</h3>
          <ListenAusfall was="Die Rückmeldungen" fehler={feedback.error} laedt={feedback.loading} onRetry={feedback.reload} schluessel={childId} />
          {feedback.data && <p>{feedback.data.length === 0 ? "Nichts offen."
            : `${feedback.data.length} ${feedback.data.length === 1 ? "offene Rückmeldung" : "offene Rückmeldungen"}`}</p>}
          <p className="sub"><Link to={`/vater/rueckmeldungen?childId=${childId}`}>Rückmeldungen →</Link></p>
        </article>
      </div>

      <h3 className="h-section" style={{ marginTop: 16 }}>🧠 Kenntnisstand</h3>
      <ListenAusfall was="Der Kenntnisstand" fehler={subjects.error} laedt={subjects.loading} onRetry={subjects.reload} schluessel={childId} />
      {subjects.data && !subjects.stale && (
        subjects.data.length === 0 ? <p className="muted">Noch kein Stoff zugewiesen.</p> : (
          <ul style={{ listStyle: "none", margin: 0, padding: 0, display: "grid", gap: 10 }} aria-label="Kenntnisstand je Fach">
            {subjects.data.map((s) => {
              const p = s.progress;
              return (
                <li key={s.subjectId} className="card">
                  <div className="row" style={{ gap: 8, flexWrap: "wrap" }}>
                    <strong>{s.name}</strong>
                    <span className="muted">{p.masteredItems} sicher · {p.weakItems} schwach · {p.introducedItems} von {p.totalItems} begonnen</span>
                  </div>
                  <Balken label={`${s.name}: Kenntnisstand`} teile={[
                    { wert: p.masteredItems, ton: "gut" },
                    { wert: p.weakItems, ton: "schlecht" },
                    { wert: Math.max(0, p.introducedItems - p.masteredItems - p.weakItems), ton: "mittel" },
                    { wert: Math.max(0, p.totalItems - p.introducedItems), ton: "offen" }]} />
                </li>
              );
            })}
          </ul>
        )
      )}
      <p className="sub"><Link to={`/vater/kind/${childId}/lernstand`}>Lernstand im Detail →</Link></p>
    </section>
  );
}

/**
 * B-1156: das Lern-Level des Kindes, nur lesend – dieselben Zahlen, die der Sohn in seiner Kopfzeile sieht, dazu woher die
 * XP kommen. Der Balken ist Schmuck: die Zeile darüber sagt die Zahlen schon.
 */
function LernLevelKarte({ level, childId }: { level: ReturnType<typeof useAsync<LearnLevel>>; childId: number }) {
  const l = level.data && !level.stale ? level.data : null;
  return (
    <article className="card" aria-label="Lern-Level">
      <h3 className="h-section">⭐ Lern-Level</h3>
      <LadenOderAusfall abfrage={level} was="Das Lern-Level" schluessel={childId} />
      {l && inhaltBereit(level) && (
        <>
          <p style={{ fontSize: 22, margin: "4px 0" }}><strong>Level {l.level}</strong> · {l.xp} XP</p>
          <p className="sub">{l.xpIntoLevel} von {l.xpForNextLevel} XP bis Level {l.level + 1}</p>
          <Balken label="XP im Level" teile={[{ wert: l.xpIntoLevel, ton: "gut" },
            { wert: Math.max(0, l.xpForNextLevel - l.xpIntoLevel), ton: "offen" }]} schmuck />
          <p className="sub">{l.carriedXp > 0 ? `${l.carriedXp} XP aus der Zeit vor dem Stichtag, dazu ` : "aus "}{l.correctAnswers} richtigen Antworten, {l.goalsMet} erfüllten Pflichten und {l.testsPassed} bestandenen Tests</p>
        </>
      )}
    </article>
  );
}

const FARBE = { gut: "var(--lime, #7bd34a)", mittel: "#e0b43c", schlecht: "var(--mag, #c0392b)", offen: "rgba(128,128,128,.28)" } as const;

/**
 * A stacked horizontal bar; the numbers stay readable for screen readers via the label. `schmuck` hides it from them where a
 * text line right above already says the numbers – the label lists parts ("1 / 2" = done / open), the line "1/3" = done of all,
 * and read one after the other the two would contradict each other (B-1640).
 */
function Balken({ label, teile, schmuck = false }: { label: string; teile: { wert: number; ton: keyof typeof FARBE }[]; schmuck?: boolean }) {
  const summe = teile.reduce((a, t) => a + t.wert, 0);
  if (summe === 0) return null;
  return (
    <div role="img" aria-hidden={schmuck || undefined} aria-label={`${label}: ${teile.filter((t) => t.wert > 0).map((t) => t.wert).join(" / ")}`}
      style={{ display: "flex", height: 12, borderRadius: 6, overflow: "hidden", marginTop: 6 }}>
      {teile.filter((t) => t.wert > 0).map((t, i) => <div key={i} style={{ flex: t.wert, background: FARBE[t.ton] }} />)}
    </div>
  );
}
