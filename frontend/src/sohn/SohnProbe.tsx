import { useEffect, useRef, useState, type Ref } from "react";
import { TagesBeute } from "./BeuteBild";
import { useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api, ApiError } from "../lib/api";
import { useErrorMessage } from "../lib/chromeText";
import { useAction } from "../lib/useAction";
import { Mascot } from "../components/Mascot";
import { TaskAnnouncer } from "../components/ClozePrompt";
import { useVoiceFor } from "../components/SpeakButton";
import { ErgebnisZeile } from "./ErgebnisZeile";
import { RundenFehler, istVoruebergehend, rundenFehlerText } from "./RundenFehler";
import { useSohn } from "./SohnApp";
import { aufgabenform, istDiktat } from "./aufgabenform";
import { Antwortflaeche, Aufgabe, LektionsRahmen } from "./Lektion";
import type { ProbeResult, ProbeRunResponse } from "../lib/types";

/*
 * Die Probeklausur (B-1751) über das Bündel einer Klassenarbeit. Welche Fragen kommen, in welcher Reihenfolge und was
 * richtig ist, entscheidet der Server (B-1750): er zeigt immer nur die Karte am Cursor, nimmt die Antwort und rückt vor –
 * ein Zurück gibt es nicht, die Lösungen kommen erst mit der Abgabe. Die Seite zeigt nur an und schickt weiter.
 */

/** Die Probe selbst: eine Frage nach der anderen, dann Prozent, Prognose-Note und die Fehler mit Lösung. */
export function SohnProbe() {
  const { t } = useTranslation();
  const { childId, skin } = useSohn();
  const { classTestId: param } = useParams();
  const classTestId = Number(param);
  const nav = useNavigate();
  const errorMessage = useErrorMessage();
  // Start, Antwort und Abgabe laufen über diese eine Aktion; ihre letzte Fehlermeldung ist der Fehlerzustand der Seite.
  // Der geteilte Text für `no_checkable_content` spricht von einer Übung – hier hat das Kind eine Klassenarbeit gestartet.
  const action = useAction((e) => e instanceof ApiError && e.code === "no_checkable_content" ? t("probe.nothingToCheck") : errorMessage(e));
  const error = rundenFehlerText(action.message);

  const [run, setRun] = useState<ProbeRunResponse | null>(null);
  const [wert, setWert] = useState("");
  const [result, setResult] = useState<ProbeResult | null>(null);
  // Scheiterte der Start vorübergehend, bietet der Fehlerkasten einen neuen Versuch an (B-1790). Gesetzt wird nur im
  // Fehlerfall des Starts; ist danach eine Runde da, zählt er nicht mehr – an Antwort und Abgabe gibt es keinen neuen
  // Versuch (Entscheidung 2).
  const [startNochmal, setStartNochmal] = useState(false);
  const gone = useRef(false);
  useEffect(() => { gone.current = false; return () => { gone.current = true; }; }, []);

  // Start oder Fortsetzen ist dieselbe Anfrage. Ist die offene Runde schon fertig beantwortet, wird sie gleich abgegeben.
  function starten() {
    void action.runFor(async () => {
      try {
        return await api.startProbe(childId, classTestId);
      } catch (e) {
        if (!gone.current) setStartNochmal(istVoruebergehend(e));
        throw e;
      }
    }).then((r) => {
      if (!r || gone.current) return;
      setRun(r);
      if (r.card == null) void submit(r);
    });
  }

  // Ein Effekt kann unter StrictMode zweimal laufen – das Ref-Gate lässt nur einen POST durch (Muster Mischrunde).
  const started = useRef(false);
  useEffect(() => {
    if (started.current) return;
    started.current = true;
    starten();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [childId, classTestId]);

  async function submit(r: ProbeRunResponse) {
    await action.run(async () => {
      const res = await api.submitProbe(childId, classTestId, r.runId);
      if (!gone.current) setResult(res);
    });
  }

  // Nach einer Antwort nimmt das Feld der nächsten Karte den Fokus, das Ergebnis seinen Titel.
  const focusIntent = useRef(false);
  const answerRef = useRef<HTMLDivElement>(null);
  const resultTitleRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!focusIntent.current) return;
    if (run?.card == null && !result && !error) return;
    focusIntent.current = false;
    if (result) resultTitleRef.current?.focus();
    else answerRef.current?.querySelector<HTMLElement>("input, button:not([disabled])")?.focus();
  }, [run, result, error]);

  async function answer(cardId: number, givenAnswer: string | null, givenParts?: string[] | null) {
    if (!run) return;
    focusIntent.current = true;
    // Eine abgewiesene Antwort (Runde von gestern, schon beantwortet) lässt sich am Platz nicht heilen: der Fehlerkasten
    // steht statt der Karte, „Zurück“ führt zur Startseite, ein neuer Start holt die gültige Runde.
    const next = await action.runFor(() => api.answerProbe(childId, classTestId, run.runId, { cardId, givenAnswer, givenParts }));
    if (!next || gone.current) return;
    setWert("");
    setRun(next);
    if (next.card == null) void submit(next);
  }

  const view = run && !result && !error ? run.card : null;
  const card = view?.card ?? null;
  const diktatStimme = useVoiceFor(card?.dictationLang ?? "");
  return (
    <>
      <TaskAnnouncer text={card && istDiktat(card, diktatStimme !== null) ? t("lektion.listen") : card?.prompt}
        gapIndex={card?.gapIndex} />
      {render()}
    </>
  );

  function render() {
    const zurueck = <button type="button" className="btn ghost" onClick={() => nav("/sohn")}>{t("probe.back")}</button>;
    if (error) return <RundenFehler text={error} zurueck={zurueck}
      nochmal={startNochmal && !run ? { name: t("probe.retry"), onClick: starten, busy: action.busy } : undefined} />;
    if (result) return <ProbeErgebnis result={result} titleRef={resultTitleRef} onZurueck={() => nav("/sohn")} skin={skin} childId={childId} />;
    if (!run || !view || !card) return (
      <div className="sohn-body"><div className="loading">{run ? t("probe.submitting") : t("probe.loading")}</div>{zurueck}</div>
    );

    const form = aufgabenform(card, diktatStimme !== null);
    return (
      <LektionsRahmen
        test
        schliessenName={t("probe.later")} onSchliessen={() => nav("/sohn")}
        zaehler={t("probe.cardOf", { n: run.answered + 1, total: run.total })} anteil={run.answered / run.total}
        unterKopf={<div className="sub">{view.exerciseTitle}</div>}
        anweisung={t(form.anweisung)}
        hinweis={t("probe.hint")}
      >
        <Aufgabe karte={card} form={form} skin={skin} gedreht={false} hinweis={null} aufloesung={null} />
        <div className="lektion-antwort" ref={answerRef}>
          <Antwortflaeche
            kartenId={view.cardId} karte={card} wert={wert} onWert={setWert} gesperrt={action.busy}
            knopf={t("practice.next")} feldName={t("test.solution")} platzhalter={t("test.solutionPlaceholder")}
            onAbschicken={(antwort) => void answer(view.cardId, antwort.givenAnswer ?? null, antwort.givenParts ?? null)}
          />
        </div>
      </LektionsRahmen>
    );
  }
}

/**
 * Das Ergebnis: richtig von gewertet, Prozent und die Note, die bei diesem Stand herauskäme – sichtbar als „Prognose“,
 * damit sie niemand für eine echte Note hält. Darunter jede Frage mit der Lösung.
 */
export function ProbeErgebnis({ result, titleRef, onZurueck, skin, childId }: {
  result: ProbeResult;
  /** B-1154: das Kind, dessen Serie und Truhen-Fortschritt das Bild zeigt; die Probe selbst zahlt keine Münzen. */
  childId?: number;
  titleRef?: Ref<HTMLDivElement>;
  onZurueck: () => void;
  skin: Parameters<typeof Mascot>[0]["skin"];
}) {
  const { t } = useTranslation();
  // Ohne eine einzige gewertete Frage (alle Übungen seit dem Start geändert) gibt es weder Prozent noch Note – der Server
  // schickt dann null statt einer Sechs, die das Kind nie geschrieben hat.
  const grade = result.forecastGrade;
  return (
    <div className="sohn-body">
      <div className="victory">
        {grade == null ? (
          <>
            <div className="vtitle" ref={titleRef} tabIndex={-1}>{t("probe.notGraded")}</div>
            <Mascot skin={skin} mood="happy" size={84} />
          </>
        ) : (
          <>
            <div className="vtitle win" ref={titleRef} tabIndex={-1}>{t("probe.forecast", { grade })}</div>
            <Mascot skin={skin} mood={grade <= 2 ? "hyped" : "happy"} size={84} />
            <p className="sub">{t("probe.score", { correct: result.correct, total: result.total, percent: result.percent })}</p>
            {/* Nur die erste gewertete Runde des Tages zählt als Prognose (B-249) – jede weitere ist freies Üben. */}
            <p className="sub">{result.countsForDay ? t("probe.countsForDay") : t("probe.practiceRound")}</p>
          </>
        )}
        <div className="card" style={{ width: "100%", textAlign: "left" }}>
          {result.outcomes.map((o) => (
            <ErgebnisZeile key={o.cardId} prompt={o.prompt} gapIndex={o.gapIndex} expected={o.expected}
              givenAnswer={o.givenAnswer} wasCorrect={o.wasCorrect} akzent={false} teilweise={false}
              zeigeAntwort={o.givenAnswer != null} />
          ))}
        </div>
        <TagesBeute coins={null} childId={childId} onChest={onZurueck} />
        <p className="sub">{t("probe.voluntary")}</p>
        <button type="button" className="btn gold" onClick={onZurueck}>{t("probe.back")}</button>
      </div>
    </div>
  );
}
