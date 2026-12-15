import { useState } from "react";
import { Link } from "react-router-dom";
import { ListenAusfall } from "../components/ListenAusfall";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { unitAmount } from "../lib/shop";
import { formatDate } from "../lib/datum";
import { ChildrenTimeline } from "./ChildrenTimeline";
import { LobPanel } from "./LobPanel";
import { stoffZeile } from "./VaterAuswertung";
import { bestaetigeFreigabe, entscheideEinloesung } from "./einloesungen";
import { useAuth } from "../lib/auth";
import type { ActivationRequest, ChildDay, SubjectTarget, ChildGlance, ChildrenDashboard, ChildrenGlance, FeedbackEntry, Paged } from "../lib/types";
import {
  AMPEL, AUSSICHT, TAGESAUSGANG, chanceText, drohtText, hausaufgabenText, hausaufgabenWarnung, klassenarbeitText, kursText,
  letzterTagText, lernstandText, zieleText,
} from "./blick";

/*
 * Layout inline statt in index.css: kein Stilblock, den andere Seiten mitlesen, und eine Liste aus Karten statt einer
 * Tabelle bricht am Handy (390 px) um, statt seitlich zu scrollen (B-749, AK 5).
 */
const LISTE: React.CSSProperties = { listStyle: "none", margin: 0, padding: 0, display: "grid", gap: 10 };

/**
 * Die Betreuen-Startseite (B-749), gebaut für den Blick am Handy. Zuerst je Kind die drei Fragen des Vaters: ist es auf
 * Kurs, macht es seine Hausaufgaben, wann ist die nächste Klassenarbeit – dazu, was es heute getan hat. Darunter nur, wenn
 * etwas ansteht, was der Vater selbst tun muss (Rückmeldungen, Einlösen), und eingeklappt der Verlauf. Die Verwaltung
 * (Kinder anlegen, Stammdaten, der Weg zu den Plänen) liegt unter „Kinder".
 */
export function VaterDashboard() {
  const { session } = useAuth();
  const adultId = session!.id;

  const today = useAsync<ChildrenDashboard>(() => api.childrenDaily(), [adultId]);
  // Die drei Zeilen je Kind kommen aus einem eigenen Abruf: fällt er aus, bleibt der Tagesstand trotzdem stehen.
  const blick = useAsync<ChildrenGlance>(() => api.childrenGlance(), [adultId]);
  // Einmal aufgeklappt, bleibt der Verlauf geladen: Zuklappen soll weder neu laden noch die gewählte Stufe vergessen.
  const [verlauf, setVerlauf] = useState(false);
  const offen = useAsync<Paged<ActivationRequest>>(
    () => api.allActivations({ status: "Pending", take: 100 }), [adultId]);
  // B-950: eine Kartenmeldung des Kindes gehört dorthin, wo der Vater täglich hinsieht – nur die offenen.
  const meldungen = useAsync<FeedbackEntry[]>(() => api.listFeedback(undefined, "Open"), [adultId]);
  const action = useAction();

  // Der Kindname je Zeile kommt aus der Tagesübersicht (B-747 Entscheidung 2: kein Namensfeld im Vertrag). Beide listen
  // dieselben Kinder – die des Vaters; fehlt die Übersicht, steht die Id statt einer leeren Stelle.
  const nameOf = (childId: number) =>
    today.data?.children.find((c) => c.childId === childId)?.name ?? `Kind #${childId}`;

  async function decide(r: ActivationRequest, approve: boolean) {
    if (approve && !bestaetigeFreigabe(r)) return;
    await action.run(() => entscheideEinloesung(r, approve),
      approve ? `${nameOf(r.childId)}: „${r.articleTitle}" freigegeben.` : `${nameOf(r.childId)}: „${r.articleTitle}" abgelehnt.`);
    // Auch nach einem Fehler neu laden: hat ein anderer Erwachsener schon entschieden, darf die Zeile nicht stehen bleiben.
    offen.reload();
  }

  return (
    <>
      <section>
        <h2 className="h-section">Heute</h2>
        <ListenAusfall was="Die Tagesübersicht" fehler={today.error} laedt={today.loading} onRetry={today.reload} />
        {today.showPlaceholder ? <div className="loading">Lade…</div> : today.data && (
          today.data.children.length === 0
            ? <p className="muted">Noch keine Kinder. <Link to="/vater/kinder">Kind anlegen →</Link></p>
            : <ul className="vater-heute" aria-label="Kinder heute" style={LISTE}>
              {today.data.children.map((c) => (
                <HeuteKind key={c.childId} c={c} heute={blick.data?.date ?? today.data!.date}
                  blick={blick.data?.children.find((g) => g.childId === c.childId)} />
              ))}
            </ul>
        )}
        <ListenAusfall was="Der Blick je Kind (letzter Pflichttag, Notenstufe, Klassenarbeit, Kurs, Hausaufgaben)" fehler={blick.error} laedt={blick.loading} onRetry={blick.reload} />
      </section>

      {/* Sichtbar bei offenen Meldungen und nach einem Fehler – auch während „Erneut laden“ (B-216): nach einem abgeschlossenen
          Versuch heißt `data === null`, dass der letzte scheiterte; der Abschnitt darf dann nicht samt Fehlerkasten verschwinden. */}
      {((meldungen.data === null && !meldungen.showPlaceholder) || (meldungen.data?.length ?? 0) > 0) && (
        <section>
          <h2 className="h-section">Rückmeldungen</h2>
          <ListenAusfall was="Die offenen Rückmeldungen" fehler={meldungen.error} laedt={meldungen.loading}
            onRetry={meldungen.reload} />
          {meldungen.data && meldungen.data.length > 0 && (
            <ul className="vater-rueckmeldungen" aria-label="Offene Rückmeldungen" style={LISTE}>
              {offeneJeKind(meldungen.data).map((m) => (
                <li key={m.childId} className="card">
                  <strong>{m.name}</strong>: {m.anzahl} {m.anzahl === 1 ? "offene Rückmeldung" : "offene Rückmeldungen"}{" "}
                  <Link to={`/vater/rueckmeldungen?childId=${m.childId}`}>ansehen →</Link>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      {/* Nur sichtbar, wenn etwas einzulösen ist, eine Entscheidung gerade gemeldet wird oder der Abruf scheiterte: ein leerer
          Abschnitt schiebt am Handy nur die Kinder-Karten nach oben weg. */}
      {((offen.data === null && !offen.showPlaceholder) || (offen.data?.items.length ?? 0) > 0 || action.message !== null) && (
      <section>
        <h2 className="h-section">Einlösen</h2>
        <StatusBanner message={action.message} style={{ marginBottom: 8 }} />
        <ListenAusfall was="Die offenen Einlöse-Wünsche" fehler={offen.error} laedt={offen.loading} onRetry={offen.reload} />
        {offen.data && (
          offen.data.items.length === 0
            ? <p className="muted">Nichts mehr einzulösen.</p>
            : <ul className="vater-einloesen" aria-label="Offene Einlöse-Wünsche" style={LISTE}>
              {offen.data.items.map((r) => (
                <li key={r.id} className="card" style={{ display: "flex", flexDirection: "column", gap: 8 }}>
                  <div>
                    <strong>{nameOf(r.childId)}</strong>: {unitAmount(r.requestedQuantity, r.unitType)} „{r.articleTitle}"
                    <span className="muted"> · {formatDate(r.requestedAt)}</span>
                  </div>
                  <div className="row" style={{ gap: 8, flexWrap: "wrap" }}>
                    {r.canApprove && <button type="button" className="btn lime inline-btn" style={{ width: "auto" }}
                      aria-label={`${nameOf(r.childId)}: „${r.articleTitle}" freigeben`}
                      disabled={action.busy} onClick={() => decide(r, true)}>Freigeben</button>}
                    {r.canReject && <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }}
                      aria-label={`${nameOf(r.childId)}: „${r.articleTitle}" ablehnen`}
                      disabled={action.busy} onClick={() => decide(r, false)}>Ablehnen</button>}
                  </div>
                </li>
              ))}
              {offen.data.total > offen.data.items.length && (
                <li className="muted">
                  … und {offen.data.total - offen.data.items.length} weitere – im <Link to="/vater/shop">Shop</Link> je Kind.
                </li>
              )}
            </ul>
        )}
      </section>
      )}

      {/* Der Verlauf ist Rückschau, nicht der tägliche Blick: eingeklappt, und erst beim Aufklappen geladen. */}
      <details className="card vater-verlauf" onToggle={(e) => { if (e.currentTarget.open) setVerlauf(true); }}>
        <summary style={{ cursor: "pointer", fontWeight: 700 }}>📈 Verlauf nach Tag, Woche, Monat</summary>
        {verlauf && <ChildrenTimeline />}
      </details>
    </>
  );
}

/**
 * Hat das Kind sein Tagesziel geschafft (B-1693)? Mit Tageszielen: alle Tagesziele erfüllt – ein offenes Wochenziel nimmt dem
 * geschafften Tag nichts, die Zeile darunter nennt die Woche getrennt (B-1636). Nur mit Wochenzielen: alle Ziele erfüllt, wie
 * bisher (B-1636 Entscheidung 1). Pille und Hervorhebung lesen beide diese eine Regel.
 */
export function tageszielGeschafft(c: Pick<ChildDay, "dutyDone" | "dailyGoalsTotal" | "dailyGoalsMet">): boolean {
  return c.dailyGoalsTotal > 0 ? c.dailyGoalsMet === c.dailyGoalsTotal : c.dutyDone;
}

/**
 * Ein Kind auf einen Blick. Kopf: Name, Tagesstatus und „Loben". Darunter zuerst die drei Morgenfragen (B-748): hat es am
 * letzten Pflichttag die Tagesmission geschafft, auf welcher Notenstufe steht es, was ist von der nächsten Arbeit zu erwarten
 * – dann, solange etwas droht, was heute noch kostet (B-592). Danach auf Kurs? und Hausaufgaben? – je als Zeile mit Weg
 * zur Seite dahinter, dann der heutige Tag in einer Zeile:
 * Antworten (B-770), die Ziele als „heute n/m · Woche n/m" wie beim Sohn (B-1636) und die verdienten Münzen (B-954). Fehlt der Blick
 * (lädt noch oder scheiterte), steht der Tag allein.
 */
function HeuteKind({ c, blick, heute }: { c: ChildDay; blick?: ChildGlance; heute: string }) {
  const [loben, setLoben] = useState(false);
  // B-377 Entscheidung 8: der Erfolg des Tages hebt die Zeile hervor und macht „Loben“ zum Hauptknopf; loben darf man
  // auch fürs Dranbleiben, dort steht der Knopf zurückhaltend. Die Hervorhebung hängt am geschafften Tagesziel, nicht an `practiced`.
  const erfolg = tageszielGeschafft(c);
  return (
    <li className={`card${erfolg ? " heute-erfolg" : ""}`} data-erfolg={erfolg ? "true" : undefined}>
      <div className="row" style={{ alignItems: "center", gap: 8, flexWrap: "wrap" }}>
        <Link to={`/vater/kind/${c.childId}`}><strong>{c.name}</strong></Link>
        {c.goalsTotal === 0 ? <span className="pill">kein Tagesziel</span>
          : erfolg ? <span className="pill lime">✓ Tagesziel geschafft</span>
          : c.practiced ? <span className="pill">dran</span>
          : <span className="pill mag">offen</span>}
        <button type="button" className={`btn ${erfolg ? "lime" : "ghost"} inline-btn`} style={{ width: "auto", marginLeft: "auto" }}
          aria-expanded={loben} aria-controls={`lob-panel-${c.childId}`} aria-label={`${c.name} loben`}
          onClick={() => setLoben((o) => !o)}>👏 Loben</button>
      </div>
      {blick && <BlickZeilen c={c} blick={blick} heute={heute} />}
      <SollZeilen childId={c.childId} />
      <p className="muted vater-heute-zahlen" style={{ margin: "8px 0 0", fontSize: 14 }}>
        {/* „Münzen heute" heißt die Zahl auch im Kind-Hub (B-954): dasselbe Wort für dieselbe Zahl. */}
        Heute {c.answersToday} {c.answersToday === 1 ? "Antwort" : "Antworten"}
        {" · "}{zieleText({ total: c.goalsTotal, dailyTotal: c.dailyGoalsTotal, dailyMet: c.dailyGoalsMet,
              weeklyTotal: c.weeklyGoalsTotal, weeklyMet: c.weeklyGoalsMet })}
        {" · "}Münzen heute: {c.coinsToday}
      </p>
      {(c.madeGoodCoins > 0 || c.shieldCoveredDay) && (
        <p className="muted" data-testid="vater-schutz-zeile" style={{ margin: "4px 0 0", fontSize: 14 }}>
          {c.madeGoodCoins > 0 && <>Wiedergutgemacht: +{c.madeGoodCoins} 🪙 (halber Malus von gestern zurück)</>}
          {c.madeGoodCoins > 0 && c.shieldCoveredDay && " · "}
          {c.shieldCoveredDay && <>🛡️ Streak-Schutz deckte den {c.shieldCoveredDay.split("-").reverse().slice(0, 2).join(".")}.</>}
        </p>
      )}
      {loben && <LobPanel id={`lob-panel-${c.childId}`} childId={c.childId} name={c.name} />}
    </li>
  );
}

/**
 * Stand zum Soll je Kind (B-3101 Entscheidung 3): je Fach mit bestätigtem Stoff „x von y Wörtern sicher“, ohne Stoff eine
 * Zeile „kein Soll bekannt“ – nie eine Prozentzahl ohne Nenner. Die Zeile lädt für sich: ihr Ausfall nimmt dem Blick nichts.
 */
function SollZeilen({ childId }: { childId: number }) {
  const stand = useAsync<SubjectTarget[]>(() => api.childTargetStatus(childId), [childId]);
  if (stand.error) return <ListenAusfall was="Der Stand zum Soll" fehler={stand.error} laedt={stand.loading} onRetry={stand.reload} />;
  if (!stand.data) return null;
  // Absätze statt einer Liste: „Kinder heute“ bleibt flach, je Kind genau ein Listeneintrag.
  const zeilen = stand.data.length === 0 ? ["Stand zum Soll: kein Soll bekannt"] : stand.data.map((t) => stoffZeile(t.subjectName, t));
  return (
    <div className="blick-soll" role="group" aria-label="Stand zum Soll">
      {zeilen.map((z) => <p key={z} className="muted" style={{ margin: "8px 0 0", fontSize: 14 }}><span aria-hidden="true">📚</span> {z}</p>)}
    </div>
  );
}

/**
 * Die Zeilen des Blicks je Kind, oben die drei Morgenantworten (B-748 AK 4): letzter Pflichttag, Notenstufe (mit der Chance
 * der nächsten Arbeit, wenn sie eine erwartete Note hat), die Arbeit selbst; dann die Drohung (B-592), Kurs und Hausaufgaben.
 * Jede Lage spricht als Wort und Form, die Farbe am Rand kommt nur dazu. Absätze statt einer Liste: die Karten-Liste „Kinder
 * heute" soll flach bleiben – je Kind genau ein Listeneintrag.
 */
function BlickZeilen({ c, blick, heute }: { c: ChildDay; blick: ChildGlance; heute: string }) {
  const ausgang = TAGESAUSGANG[blick.lastDutyDay.outcome];
  const test = blick.nextClassTest;
  const aussicht = test?.outlook ? AUSSICHT[test.outlook] : null;
  const ohneSchaetzung = test ? chanceText(test, blick.level) : null;
  const droht = drohtText(blick.duty);
  return (
    <div className="blick-zeilen" role="group" aria-label={`${c.name} auf einen Blick`}>
      <p data-ton={ausgang.ton}>
        <span aria-hidden="true">{ausgang.symbol}</span>{" "}
        <Link to={`/vater/kind/${c.childId}/auswertung`}>{letzterTagText(blick.lastDutyDay, heute)}</Link>
      </p>
      <p data-ton={aussicht?.ton}>
        <span aria-hidden="true">{aussicht?.symbol ?? "📊"}</span>{" "}
        <Link to={`/vater/kind/${c.childId}`}>{lernstandText(blick.level, test)}</Link>
      </p>
      <p>
        <span aria-hidden="true">📝</span>{" "}
        <Link to={`/vater/class-tests?childId=${c.childId}`}>{klassenarbeitText(test) ?? "Keine Klassenarbeit geplant"}</Link>
        {ohneSchaetzung && <span className="muted"> · {ohneSchaetzung}</span>}
        {blick.ungradedClassTests > 0 && (
          <span className="muted"> · {blick.ungradedClassTests} {blick.ungradedClassTests === 1 ? "Note fehlt" : "Noten fehlen"}</span>
        )}
      </p>
      {droht && (
        <p data-ton="rot">
          <span aria-hidden="true">⏰</span> {droht}
        </p>
      )}
      <p data-ton={AMPEL[blick.duty.track].ton}>
        <span aria-hidden="true">{AMPEL[blick.duty.track].symbol}</span>{" "}
        <Link to={`/vater/kind/${c.childId}/auswertung`}>{kursText(blick.duty)}</Link>
      </p>
      <p data-ton={hausaufgabenWarnung(blick.homework) ? "rot" : undefined}>
        <span aria-hidden="true">📒</span>{" "}
        <Link to={`/vater/kind/${c.childId}?bereich=hausaufgaben`}>Hausaufgaben: {hausaufgabenText(blick.homework)}</Link>
      </p>
    </div>
  );
}

/**
 * Die offenen Kartenmeldungen je Kind (B-950), in der Reihenfolge, in der die Kinder zuerst vorkommen. Gezählt wird je
 * Meldung, nicht nach `count`: eine wiederholte Meldung ist dieselbe offene Frage.
 */
export function offeneJeKind(entries: FeedbackEntry[]): { childId: number; name: string; anzahl: number }[] {
  const je = new Map<number, { childId: number; name: string; anzahl: number }>();
  for (const e of entries) {
    const m = je.get(e.childId) ?? { childId: e.childId, name: e.childName, anzahl: 0 };
    m.anzahl += 1;
    je.set(e.childId, m);
  }
  return [...je.values()];
}
