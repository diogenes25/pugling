import { truhenZiele, type TruhenZiele } from "./pfad";
import { TagesBeute } from "./BeuteBild";
import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { inhaltBereit } from "../components/LadenOderAusfall";
import { SohnLadenOderAusfall } from "./SohnAusfall";
import { api, ApiError } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useErrorMessage } from "../lib/chromeText";
import { useAction } from "../lib/useAction";
import { Mascot } from "../components/Mascot";
import { TaskAnnouncer } from "../components/ClozePrompt";
import { MathText } from "../components/MathText";
import { ErgebnisZeile } from "./ErgebnisZeile";
import { RevealAlternatives } from "../components/RevealAlternatives";
import { useSohn } from "./SohnApp";
import { aufgabenform, istDiktat } from "./aufgabenform";
import { useVoiceFor } from "../components/SpeakButton";
import { Antwortflaeche, Aufgabe, LektionsRahmen } from "./Lektion";
import { SelfAssessAnswer } from "./SohnTest";
import { MischrundeEinstieg } from "./SohnMischrunde";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";
import type { ExtraAnswer, ExtraExercise, ExtraForm, ExtraRunResponse, ExtraRunResult, ExtraTrainingOverview } from "../lib/types";

/*
 * Das Bonus-Training: Extra-Übungen zum aktuellen Thema, offen erst nach der Tagespflicht. Alle Regeln liegen beim
 * Server – welche Übungen dazugehören, in welcher Form eine Runde fragt (Vokabeln: Karteikarte → Auswahl → Tippen),
 * was sie zahlt und wo der Tagesdeckel kappt. Hier wird nur angezeigt und am Ende einer Runde abgegeben.
 */

const FORM_KEY = {
  SelfAssess: "bonus.formSelfAssess", Choice: "bonus.formChoice", Typed: "bonus.formTyped",
} as const satisfies Record<ExtraForm, string>;

/** B-862: nur der Name der Form – wo ein Satz je Treffer nichts mehr zahlt (voller Deckel). */
const NAME_KEY = {
  SelfAssess: "bonus.formNameSelfAssess", Choice: "bonus.formNameChoice", Typed: "bonus.formNameTyped",
} as const satisfies Record<ExtraForm, string>;

/** B-608: dieselben Formen mit „bis zu“ – für eine Runde, deren Karten verschieden zahlen. */
const MIXED_KEY = {
  SelfAssess: "bonus.formSelfAssessMixed", Choice: "bonus.formChoiceMixed", Typed: "bonus.formTypedMixed",
} as const satisfies Record<ExtraForm, string>;

/**
 * Die Form einer Runde in Arcade-Sprache, mit dem Preis je Treffer. B-608: zahlen die Karten der Runde verschieden
 * (`mixedRates` vom Server, in jeder Form möglich – eine Auswahlkarte ohne Ablenker wird getippt), nennt die Zeile den
 * höchsten Satz als „bis zu“ statt ihn jeder Karte zu versprechen.
 */
function useFormText() {
  const { t } = useTranslation();
  return (form: ExtraForm, coins: number, mixed: boolean) =>
    t(mixed ? MIXED_KEY[form] : FORM_KEY[form], { coins });
}

// Die Antworten einer offenen Runde, je Runde im sessionStorage: „Später weiter“ soll dort weitermachen, wo das Kind
// war. Eine Bequemlichkeit – fehlt der Speicher (privates Fenster), beginnt die Runde eben bei Karte 1.
const answersKey = (runId: number) => `pugling.bonus.run.${runId}`;
function loadAnswers(runId: number): ExtraAnswer[] {
  try { return JSON.parse(sessionStorage.getItem(answersKey(runId)) ?? "[]") as ExtraAnswer[]; } catch { return []; }
}
function saveAnswers(runId: number, all: ExtraAnswer[]) {
  try { sessionStorage.setItem(answersKey(runId), JSON.stringify(all)); } catch { /* ohne Speicher von vorn */ }
}
function clearAnswers(runId: number) {
  try { sessionStorage.removeItem(answersKey(runId)); } catch { /* nichts zu räumen */ }
}

/** Der Einstieg auf dem Pfad: gesperrt, bis die Belohnungsziele (Tag oder Woche) erfüllt sind – die Sperre hält der Server. */
// B-1562: fehlend counts the daily goals still missing to the threshold; 0 falls back to the general sentence.
export function BonusEinstieg({ offen, ziele = "tag", fehlend = 0 }: { offen: boolean; ziele?: TruhenZiele; fehlend?: number }) {
  const { t } = useTranslation();
  const { childId } = useSohn();
  // B-862: offen verspricht der Teaser „Extra-Münzen“ – bei Deckel 0 oder vollem Deckel sagt er stattdessen, was gilt.
  // Beiwerk: ohne Antwort (Ladefehler) bleibt der allgemeine Satz.
  const bonus = useAsync<ExtraTrainingOverview | null>(
    () => (offen ? api.extraTraining(childId) : Promise.resolve(null)), [offen, childId]);
  const b = bonus.data;
  // Bis die Antwort da ist, kein Satz – sonst blitzte genau das Versprechen auf, das bei Deckel 0 nicht gilt.
  const offenText = bonus.error ? t("bonus.teaserOpen")
    : !b ? null
    : b.dailyCoinCap === 0 ? t("bonus.capZero")
    : b.dailyCoinCap != null && b.coinsToday >= b.dailyCoinCap ? t("bonus.capReached")
    : t("bonus.teaserOpen");
  return (
    <div className="card bonus-einstieg" style={{ borderColor: offen ? "var(--gold)" : undefined }}>
      <div className="row">
        <span style={{ fontSize: 26 }} aria-hidden="true">{offen ? "⭐" : "🔒"}</span>
        <b>{t("bonus.title")}</b>
      </div>
      <p className="sub" style={{ margin: "6px 0" }}>{offen ? offenText : ziele === "woche" ? t("bonus.teaserLockedWeek")
        : fehlend > 0 ? t("bonus.teaserLockedMissing", { count: fehlend }) : t("bonus.teaserLocked")}</p>
      {offen && (
        <Link to="/sohn/bonus" className="btn gold small" style={{ textDecoration: "none", textAlign: "center" }}>{t("bonus.enter")}</Link>
      )}
    </div>
  );
}

/** Die Übersicht: Sperre oder Pool, dazu die Münzen des Tages gegen den Deckel. */
export function SohnBonus() {
  const { t } = useTranslation();
  const { childId, skin } = useSohn();
  const overview = useAsync<ExtraTrainingOverview>(() => api.extraTraining(childId), [childId]);

  if (!inhaltBereit(overview) || !overview.data) return <div className="sohn-body"><SohnLadenOderAusfall abfrage={overview} platzhalter={t("bonus.loading")} /></div>;
  const o = overview.data;
  const capReached = o.dailyCoinCap != null && o.coinsToday >= o.dailyCoinCap;
  // Ein Deckel von 0 heißt „zahlt nichts“ – dort gibt es kein „morgen wieder“ zu versprechen.
  const capZero = o.dailyCoinCap === 0;

  return (
    <div className="sohn-body">
      <div className="row">
        <Mascot skin={skin} mood={o.unlocked ? "hyped" : "sleepy"} size={72} />
        <div>
          <h1 className="screen-title" style={{ margin: 0 }}>{t("bonus.title")}</h1>
          <div className="sub">
            {o.dailyCoinCap != null
              ? t("bonus.coinsToday", { coins: o.coinsToday, cap: o.dailyCoinCap })
              : t("bonus.coinsTodayNoCap", { coins: o.coinsToday })}
          </div>
        </div>
      </div>

      {!o.unlocked ? (
        <div className="card">
          <p className="sub" style={{ marginTop: 0 }}>{o.lockReason === "no_plan" ? t("bonus.lockedNoPlan")
            // B-612: die Sperre nennt die Zielart, an der sie hängt – auch bei einem Plan nur mit Wochenzielen.
            : truhenZiele(o.rewardCadence) === "woche" ? t("bonus.lockedDutyWeek")
            // B-1562: daily goals open at a threshold – name how many are still missing.
            : o.goalsMissing > 0 ? t("bonus.lockedDutyMissing", { count: o.goalsMissing }) : t("bonus.lockedDuty")}</p>
          {o.outstanding.length > 0 && (
            <>
              <b style={{ fontSize: 13 }}>{t("bonus.stillOpen")}</b>
              <ul className="sub" style={{ margin: "4px 0 0 18px", padding: 0 }}>
                {o.outstanding.map((s) => <li key={s}>{s}</li>)}
              </ul>
            </>
          )}
          <Link to="/sohn" className="btn ghost small" style={{ textDecoration: "none", textAlign: "center", marginTop: 10 }}>{t("progress.toHome")}</Link>
        </div>
      ) : (
        <>
          {capReached && <div className="card" style={{ borderColor: "var(--gold)" }}><p className="sub" style={{ margin: 0 }}>{t(capZero ? "bonus.capZero" : "bonus.capReached")}</p></div>}
          {/* Ansicht als Kind (B-1442): der Bonusbereich ist zu sehen, aber nicht zu spielen – er bucht eigene Münzen
              (folgenlos spielbar wird er erst mit B-1443). */}
          <AnsichtGesperrt />
          {/* B-766: die Mischrunde steht neben den Bonus-Übungen – nur im offenen Zweig, gesperrt zeigt die Seite den Grund. */}
          <MischrundeEinstieg />
          {o.exercises.length === 0 && <div className="card"><p className="sub" style={{ margin: 0 }}>{t("bonus.empty")}</p></div>}
          {o.exercises.map((e) => <BonusZeile key={e.exerciseId} e={e} capReached={capReached} capZero={capZero} />)}
        </>
      )}
    </div>
  );
}

/**
 * Eine Zeile des Pools. Bei vollem Deckel bietet eine Übung ohne Formleiter (`!repeatable`) keinen Start an: der Server
 * wiese ihn ab (`extra_cap_reached`), weil ihre Runde die Lösungen für 0 Münzen zeigte – die Zeile sagt stattdessen, wann
 * sie wieder geht.
 */
function BonusZeile({ e, capReached, capZero }: { e: ExtraExercise; capReached: boolean; capZero: boolean }) {
  const { t } = useTranslation();
  const formText = useFormText();
  const wartetAufMorgen = capReached && !e.repeatable && !e.done;
  const ansicht = useAnsichtAlsKind();
  return (
    <div className={`card bonus-zeile${e.done ? " erledigt" : ""}`}>
      <div className="row">
        <b>{e.title}</b>
        {e.unitLabel && <span className="pill" style={{ marginLeft: "auto" }}>{e.unitLabel}</span>}
      </div>
      <div className="sub" style={{ margin: "4px 0 8px" }}>
        {e.done && !e.repeatable ? t(capZero ? "bonus.doneTodayNoCoins" : "bonus.doneToday")
          // B-862: am vollen Deckel zahlt eine Vokabelrunde nichts – kein Münzsatz je Treffer unter der Deckel-Karte.
          : capReached && e.repeatable ? t("bonus.vocabNoWorth")
          : formText(e.nextForm, e.coinsPerHit, e.mixedRates)}
        {/* B-538: jede weitere Runde derselben Übung am selben Tag zahlt die Hälfte – der Wert steht vor dem Spielen da. Am
            vollen Deckel zahlt ohnehin nichts mehr; dann sagt es die Deckel-Karte, nicht ein Prozentwert. */}
        {!capReached && e.repeatable && e.done && <> · {t("bonus.vocabNoWorth")}</>}
        {!capReached && !e.done && e.nextRunPercent < 100 && <> · {t("bonus.worth", { percent: e.nextRunPercent })}</>}
        {e.repeatable && e.completedRuns > 0 && <> · {t("bonus.played", { count: e.completedRuns })}</>}
      </div>
      {wartetAufMorgen && <div className="sub"><b>{t(capZero ? "bonus.oneShotNoCoins" : "bonus.oneShotTomorrow")}</b></div>}
      {!(e.done && !e.repeatable) && !wartetAufMorgen && !ansicht && (
        <Link to={`/sohn/bonus/${e.exerciseId}`} className="btn lime small" style={{ textDecoration: "none", textAlign: "center" }}
          aria-label={`${e.openRunId != null ? t("bonus.resume") : t("bonus.play")}: ${e.title}`}>
          {e.openRunId != null ? t("bonus.resume") : t("bonus.play")}
        </Link>
      )}
    </div>
  );
}

/**
 * Eine Bonus-Runde: alle Karten nacheinander, abgegeben wird am Stück. Kein Blatt nach jeder Karte – gewertet wird
 * erst am Ende, wie im Test, damit eine Runde nicht Karte für Karte verrät, was richtig war.
 */
export function SohnBonusRun({ aufwaermen = false, einstufung = false }: { aufwaermen?: boolean; einstufung?: boolean } = {}) {
  const { t } = useTranslation();
  const { childId, skin, refreshWallet, celebrate } = useSohn();
  const { exerciseId: raw, planId: rawPlan, positionId: rawPosition } = useParams();
  // B-4300: der Einstufungstest läuft je Position (Plan + Position in der Route), nicht je Übung.
  const planId = Number(rawPlan);
  const positionId = Number(rawPosition);
  const exerciseId = einstufung ? positionId : Number(raw);
  // Das Aufwärmen und der Einstufungstest zahlen nichts und kehren zur Startseite zurück.
  const ohneMuenzen = aufwaermen || einstufung;
  const nav = useNavigate();
  const errorMessage = useErrorMessage();
  const formText = useFormText();
  // B-3200: das Aufwärmen kommt von der Startseite und kehrt dorthin zurück; seine Antworten liegen je Übung (Lauf-Id ist immer 0).
  const zurueck = ohneMuenzen ? "/sohn" : "/sohn/bonus";
  const zurueckText = einstufung ? t("placement.back") : aufwaermen ? t("dayPreview.warmUpBack") : t("bonus.back");
  // Der Einstufungstest hat Lauf-Id 0 wie das Aufwärmen; sein Schlüssel liegt weit unter dem der Übungs-Ids, damit beide nie kollidieren.
  const slot = (r: ExtraRunResponse) => (einstufung ? -(1_000_000 + positionId) : aufwaermen ? -exerciseId : r.runId);

  const [run, setRun] = useState<ExtraRunResponse | null>(null);
  const [cursor, setCursor] = useState(0);
  const [answers, setAnswers] = useState<ExtraAnswer[]>([]);
  const [wert, setWert] = useState("");
  const [revealed, setRevealed] = useState(false);
  const [result, setResult] = useState<ExtraRunResult | null>(null);
  const [next, setNext] = useState<ExtraExercise | null>(null);
  const [error, setError] = useState<string | null>(null);
  const action = useAction(errorMessage);
  const errorBox = useRef<HTMLDivElement | null>(null);
  // Hat das Kind die Runde verlassen, darf eine später antwortende Abgabe es nicht zurückholen und nicht anderswo
  // feiern (Muster `SohnTest`). Beim Einhängen zurückgesetzt, weil StrictMode im Dev einmal aus- und wieder einhängt.
  const gone = useRef(false);
  useEffect(() => { gone.current = false; return () => { gone.current = true; }; }, []);
  // Der Fehler ersetzt die Lektion samt fokussiertem Knopf: ohne Fokus-Landung fiele er auf `body`.
  useEffect(() => { if (error) errorBox.current?.focus(); }, [error]);

  // Ein Effekt kann zweimal laufen (StrictMode); der Server setzt zwar die offene Runde fort, aber ein zweiter POST
  // ist unnötig – dasselbe Ref-Gate wie im Test.
  const startedFor = useRef<number | null>(null);
  useEffect(() => {
    if (startedFor.current === exerciseId) return;
    startedFor.current = exerciseId;
    (einstufung ? api.startPlacement(planId, positionId) : aufwaermen ? api.startWarmUp(childId, exerciseId) : api.startExtraRun(childId, exerciseId)).then((r) => {
      // Die Runde bleibt beim Server offen und kommt mit denselben Karten zurück; die schon gegebenen Antworten liegen
      // nur hier – ohne sie hieße „Weiterspielen“ in Wahrheit „von vorn“.
      const saved = loadAnswers(slot(r)).filter((a) => r.cards.some((c) => c.itemIndex === a.itemIndex));
      setRun(r); setAnswers(saved); setCursor(Math.min(saved.length, r.cards.length - 1));
      if (saved.length >= r.cards.length) void submit(r, saved);
    }, (e) => setError(errorMessage(e)));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [childId, exerciseId]);

  async function submit(r: ExtraRunResponse, all: ExtraAnswer[]) {
    await action.run(async () => {
      let res: ExtraRunResult;
      try {
        res = einstufung ? await api.checkPlacement(planId, positionId, all)
          : aufwaermen ? await api.checkWarmUp(childId, exerciseId, all) : await api.submitExtraRun(childId, r.runId, all);
      } catch (e) {
        // B-545: der Server hat die Runde verworfen – ihre gespeicherten Antworten gehören zu Karten, die es nicht mehr gibt.
        if (e instanceof ApiError && e.code === "extra_run_stale") clearAnswers(slot(r));
        if (!gone.current) setError(errorMessage(e));
        throw e;
      }
      clearAnswers(slot(r));
      if (!ohneMuenzen) refreshWallet();
      if (gone.current) return;
      setResult(res);
      // B-3200: das Aufwärmen zahlt nichts und hat keine „nächste Runde“.
      if (ohneMuenzen) return;
      if (res.coinsAwarded > 0) celebrate("small", "⭐", undefined, `+${res.coinsAwarded} 🪙`);
      // Was die nächste Runde fragt, weiß nur der Server – eine Zugabe: scheitert sie, bleibt das Ergebnis stehen.
      api.extraTraining(childId).then(
        (o) => { if (!gone.current) setNext(o.exercises.find((x) => x.exerciseId === exerciseId) ?? null); },
        () => {});
    });
  }

  // B-671: after an answer the next card's first control takes the focus (pattern of test and practice). Focusing the first
  // letter box also resets its "last focused box", so a key from the special-character bar lands in the new card, not in
  // the box the previous card ended on. Set only by the child's answer, never on the first load (B-443).
  const focusIntent = useRef(false);
  // A reveal sets the intent and `revealed` together; an effect run from another dependency in between (a late `run`) would
  // spend the intent on the still unrevealed card and the focus fell to <body> (measured: ~1 in 10 runs of the focus test).
  const revealPending = useRef(false);
  const answerRef = useRef<HTMLDivElement>(null);
  // B-778: the result sheet replaces the lesson; its title takes the focus, as in the test (`SohnTest.tsx`).
  const resultTitleRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!focusIntent.current) return;
    if (revealPending.current && !revealed) return;
    revealPending.current = false;
    // After the last card the intent waits for the result: until it arrives there is no target ("Wird ausgewertet …").
    const waitingForResult = run != null && cursor >= run.cards.length && !result && !error;
    if (waitingForResult) return;
    // Consumed even without a target (an error box takes the focus by its own effect): a lingering intent would focus the
    // next cursor change, which would be a load. Unlike the test there is no window where the zone stands but is still busy.
    focusIntent.current = false;
    if (result) resultTitleRef.current?.focus();
    else answerRef.current?.querySelector<HTMLElement>("input, button:not([disabled])")?.focus();
  }, [cursor, revealed, result, error, run]);

  function answer(a: ExtraAnswer) {
    if (!run) return;
    focusIntent.current = true;
    const all = [...answers, a];
    setAnswers(all); setWert(""); setRevealed(false); saveAnswers(slot(run), all);
    // Auch nach der letzten Karte weiter: dann zeigt das Bild „Wird ausgewertet …“ statt der beantworteten Karte.
    setCursor(cursor + 1);
    if (all.length >= run.cards.length) void submit(run, all);
  }

  const card = run && !result && !error && cursor < run.cards.length ? run.cards[cursor] : null;
  // B-597: Ob das Gerät die aktuelle Karte diktieren kann – vor view(), das die Form erst nach den frühen Ausstiegen baut.
  const diktatStimme = useVoiceFor(card?.dictationLang ?? "");
  return (
    <>
      {/* B-597: beim Diktat sagt die Ansage die Aufgabe, nicht das deutsche Wort, das die Karte verbirgt. */}
      <TaskAnnouncer text={card && istDiktat(card, diktatStimme !== null) ? t("lektion.listen") : card?.prompt}
        gapIndex={card?.gapIndex} />
      {view()}
    </>
  );

  function view() {
    if (error) return (
      <div className="sohn-body"><div className="error-box" role="alert" tabIndex={-1} ref={errorBox}>{error}</div>
        <button type="button" className="btn ghost" onClick={() => nav(zurueck)}>{zurueckText}</button></div>
    );
    // Selbst eingeschätzte Runden zahlen nichts je Treffer – dort gäbe es keine Rechnung, nur Nullen.
    const zahlt = !ohneMuenzen && result != null && result.coinsPerHit > 0;
    if (result) return (
      <div className="sohn-body">
        <div className="victory">
          <div className="vtitle win" ref={resultTitleRef} tabIndex={-1}>{t("bonus.resultTitle", { correct: result.correct, total: result.total })}</div>
          <Mascot skin={skin} mood={result.coinsAwarded > 0 ? "hyped" : "happy"} size={84} />
          <p className="sub">{einstufung ? t(result.correct > 0 ? "placement.doneSome" : "placement.doneNone", { count: result.correct })
            : aufwaermen ? t("dayPreview.warmUpDone")
            : result.coinsAwarded > 0 ? t("bonus.earned", { coins: result.coinsAwarded }) : t("bonus.noCoins")}</p>
          {!ohneMuenzen && result.capReached && <p className="sub">{t("bonus.capCut")}</p>}
          {!ohneMuenzen && <TagesBeute coins={null} childId={childId} onChest={() => nav("/sohn")} />}
          {next && next.repeatable && next.nextForm !== result.form && (
            // B-862: am vollen Deckel nennt die Vorschau nur die Form – ein Satz je Treffer zahlte dort nichts.
            <p className="sub">{t("bonus.nextHarder", {
              form: result.dailyCoinCap != null && result.coinsToday >= result.dailyCoinCap
                ? t(NAME_KEY[next.nextForm]) : formText(next.nextForm, next.coinsPerHit, next.mixedRates),
            })}</p>
          )}
          <div className="card" style={{ width: "100%", textAlign: "left" }}>
            {result.items.map((o) => (
              <ErgebnisZeile key={o.itemIndex} prompt={o.prompt} gapIndex={o.gapIndex} expected={o.expected}
                givenAnswer={o.givenAnswer} wasCorrect={o.wasCorrect} zeigeAntwort={result.form !== "SelfAssess"}
                feldErgebnisse={o.fieldResults} />
            ))}
            {zahlt && (
              // Die Rechnung in einer Zeile, vom Satz bis zur Buchung. Kein Betrag an den Aufgaben: „+3“ je Zeile las sich
              // als Summe, auch wenn die Runde heute nur einen Bruchteil zählte. Prozent und Deckel stehen nur da, wo sie
              // etwas abzogen.
              <p className="erloes-summe">
                {/* B-597/B-599: jeder Treffer zahlt nach der Form seiner Karte – mischt die Runde Auswahl und Schreiben,
                    ist die Summe kein „richtig × Satz“ mehr, und die Zeile sagt das statt falsch zu rechnen. */}
                {result.coinsForHits === result.correct * result.coinsPerHit
                  ? t("bonus.sumHits", { correct: result.correct, perHit: result.coinsPerHit, full: result.coinsForHits })
                  : t("bonus.sumMixedHits", { correct: result.correct, full: result.coinsForHits })}
                {result.runPercent < 100 && <> · {t("bonus.sumPercent", { percent: result.runPercent })}</>}
                {result.capReached && <> · {t("bonus.sumCap")}</>}
                {" → "}<b className="gesamt">{t("bonus.sumTotal", { coins: result.coinsAwarded })}</b>
              </p>
            )}
          </div>
          <button type="button" className="btn gold" onClick={() => nav(zurueck)}>{zurueckText}</button>
        </div>
      </div>
    );
    if (!run || !card) return (
      <div className="sohn-body"><div className="loading">{run ? t("bonus.submitting") : t("bonus.loading")}</div>
        <button type="button" className="btn ghost" onClick={() => nav(zurueck)}>{zurueckText}</button></div>
    );

    const form = aufgabenform(card, diktatStimme !== null);
    const typed = form.antwort !== "selbst" && form.antwort !== "kennenlernen";
    return (
      <LektionsRahmen
        test
        // Die Runde bleibt beim Server offen und wird mit denselben Karten fortgesetzt – darum ohne Rückfrage.
        schliessenName={t("bonus.later")} onSchliessen={() => nav(zurueck)}
        zaehler={t("bonus.cardOf", { n: cursor + 1, total: run.cards.length })} anteil={cursor / run.cards.length}
        anweisung={t(form.anweisung)}
        // B-862: auch ein leerer Tagesdeckel (0 oder aufgebraucht) zahlt nichts, egal was die Runde wert wäre.
        hinweis={einstufung ? t("placement.hint") : aufwaermen ? t("dayPreview.warmUpHint")
          : run.runPercent === 0 || run.coinsLeftToday === 0 ? t("bonus.hintNoWorth")
          // B-657: auch die Karteikarte zahlt – ihr Hinweis bittet trotzdem um eine ehrliche Einschätzung.
          : run.form === "SelfAssess" && run.runPercent === 100 ? t("bonus.hintSelf", { coins: card.coinsPerHit })
          // B-538: die Runde nennt ihren heutigen Wert, nicht den vollen Satz – sonst verspräche der Hinweis zu viel.
          // B-608: der Satz der gezeigten Karte, nicht der Runde – eine Auswahlkarte in einer Tipp-Runde zahlt weniger.
          : run.runPercent < 100 ? t("bonus.hintPaidReduced", { percent: run.runPercent, coins: card.coinsPerHit })
          : t("bonus.hintPaid", { coins: card.coinsPerHit })}
      >
        <Aufgabe
          karte={card} form={form} skin={skin} gedreht={!typed && revealed}
          hinweis={card.hint && typed && <div className="sub" style={{ marginTop: 6 }}>💡 <MathText text={card.hint} /></div>}
          aufloesung={!typed && revealed && (
            <>
              <div className="rev">→ {card.reveal ? <MathText text={card.reveal} /> : t("test.revealedFallback")}</div>
              <RevealAlternatives alternatives={card.revealAlternatives} />
            </>
          )}
        />
        <div className="lektion-antwort" ref={answerRef}>
          {typed ? (
            <Antwortflaeche
              kartenId={card.itemIndex} karte={card} wert={wert} onWert={setWert} gesperrt={action.busy}
              knopf={t("practice.next")} feldName={t("test.solution")} platzhalter={t("test.solutionPlaceholder")}
              onAbschicken={(antwort) => answer({ itemIndex: card.itemIndex, ...antwort })}
            />
          ) : (
            <div className="lektion-fuss">
              <SelfAssessAnswer
                reveal={card.reveal} alternatives={card.revealAlternatives} revealed={revealed} loesungInDerKarte
                busy={action.busy} onReveal={() => { focusIntent.current = true; revealPending.current = true; setRevealed(true); }}
                onJudge={(wasKnown) => answer({ itemIndex: card.itemIndex, wasKnown })}
              />
            </div>
          )}
        </div>
      </LektionsRahmen>
    );
  }
}
