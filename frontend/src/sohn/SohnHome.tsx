import { useEffect, useId, useRef, useState, type CSSProperties } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api, ApiError } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useAuth } from "../lib/auth";
import { Mascot } from "../components/Mascot";
import { useSohn } from "./SohnApp";
import { bekannteEintraege, fachStand, nachFach } from "./tagessicht";
import { fachMotiv, STERNE, svgUrl, type FachMotiv } from "./fachMotiv";
import { useSkinText } from "../lib/skinText";
import { jetztGerade } from "../lib/datum";
import { useAction } from "../lib/useAction";
import { useGemerkterFehler } from "../lib/useGemerkterFehler";
import { useErrorMessage } from "../lib/chromeText";
import { prefersReducedMotion } from "../lib/ui";
import { InterestIntroCard } from "./SohnInterests";
import { BonusEinstieg } from "./SohnBonus";
import {
  abschnitte, frist, hauptweg, kennenlernAnteil, naechstePositionId, pflichtErfuellt, spielPfad, truhenZiele,
  zielAnteil,
  type Frist,
} from "./pfad";
import type { DailyBoxOpened, DailyBoxStatus, PositionStatus, QueueResponse, SubjectLevel, TodayResponse } from "../lib/types";
import { notenstufeText } from "./notenstufe";
import type { TruhenZiele } from "./pfad";
import { MeldungsHinweis } from "./KartenMeldung";
import { KlassenarbeitKarte } from "./KlassenarbeitKarte";
import { HeuteAufwaermen, MorgenKarte } from "./MorgenKarte";
import { SchulAuftragKarte } from "./SchulAuftragKarte";
import { LernzeitKarte } from "./LernzeitKarte";
import { MindestzeitKarte } from "./MindestzeitKarte";
import { MuenzenHeute } from "./MuenzenHeute";
import { HausaufgabenKarte } from "./HausaufgabenKarte";
import { SparzielStart } from "./Sparziel";
import { LobOverlay } from "./LobOverlay";
import { AbbuchungsHinweis } from "./AbbuchungsHinweis";
import { TagesLob } from "./TagesLob";
import { Warteschlange } from "./Warteschlange";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";

const TYPE_ICON: Record<string, string> = {
  Vocabulary: "🗣️", Cloze: "📝", Matching: "🔗", Arithmetic: "➗", ArithmeticDrill: "➗",
  List: "📋", Birkenbihl: "🎧", Reading: "📖", Grammar: "🔤", Translation: "🌍", Essay: "✍️", Listening: "🎧",
};
const typeIcon = (type: string) => TYPE_ICON[type] ?? "🎯";
export const cadenceKey = (c: PositionStatus["cadence"]) =>
  c === "Daily" ? "home.cadenceDaily" : c === "Weekly" ? "home.cadenceWeekly"
    : c === "UntilDone" ? "home.cadenceUntilDone" : "home.cadenceNone";

/** Seitlicher Versatz der Knoten: eine Schlangenlinie, die sich alle acht Knoten wiederholt. */
const SCHLANGE = [0, -56, -84, -56, 0, 56, 84, 56];

/**
 * Die Startseite der Arcade (B-606): die Kind-Tagessicht über **alle** aktiven Pläne, nach Fach gegliedert – nicht mehr
 * die Übersicht des einen gewählten Plans. Pflicht, Truhe und Serie meldet der Server für das ganze Kind; eine Position
 * führt in den Weg ihres eigenen Plans (`planId`). Der gemerkte Plan (`useChosenPlan`) gilt nur noch für Üben und Test.
 */
export function SohnHome() {
  const { t } = useTranslation();
  const { signOut } = useAuth();
  const { childId, skin, setStreak } = useSohn();
  // „Abmelden" träfe in der Ansicht als Kind die Sitzung des Vaters (B-1442) – dort führt „Beenden" im Band hinaus.
  const ansicht = useAnsichtAlsKind();
  const skinText = useSkinText();
  const titelPraefix = useId();
  const nav = useNavigate();
  // Die Probeklausur (B-1751) öffnet sich an der Karte der nächsten Klassenarbeit.
  const zurProbe = (classTestId: number) => nav(`/sohn/probe/${classTestId}`);
  const sicht = useAsync<TodayResponse>(() => api.today(childId), [childId]);
  // Die Notenstufe je Fach (B-743) ist Beiwerk: scheitert ihr Abruf, erscheinen die Fachkarten ohne Stufenzeile – die
  // Tagessicht hängt nie an ihr. Darum ein eigener Abruf, dessen Fehler hier niemand meldet.
  const stufen = useAsync<SubjectLevel[]>(() => api.mySubjectLevels(), [childId]);
  // Die Warteschlange (B-220) ist ein zweiter Abruf neben der Tagessicht: scheitert er, bleibt die Startseite stehen und nur
  // der Block meldet den Fehler.
  const warteschlange = useAsync<QueueResponse>(() => api.queue(childId), [childId]);

  useEffect(() => {
    if (sicht.data) setStreak(sicht.data.currentStreak);
  }, [sicht.data, setStreak]);

  // `showPlaceholder`, nicht `loading`: ein `reload` (Truhe nach `daily_box_none`) hängte sonst die ganze Startseite aus.
  if (sicht.showPlaceholder) return <div className="sohn-body"><div className="loading">{t("home.loadingMission")}</div></div>;
  if (!sicht.data) return <div className="sohn-body"><div className="error-box">{sicht.error ?? t("home.error")}</div></div>;

  const today = sicht.data;
  if (today.positions.length === 0) {
    return (
      <div className="sohn-body">
        <LobOverlay childId={childId} />
        <InterestIntroCard />
        <MeldungsHinweis childId={childId} />
        <AbbuchungsHinweis childId={childId} />
        <TagesLob childId={childId} />
        <SparzielStart childId={childId} />
        <Mascot skin={skin} mood="sleepy" size={120} />
        <div className="card" style={{ textAlign: "center" }}>
          <div className="screen-title">{t("home.noMissionTitle")}</div>
          <p className="sub">{t("home.noMissionText")}</p>
        </div>
        {/* B-1415: Missionen und Ziele hängen am Kind, nicht am Plan – ohne Plan steht die Warteschlange nur, wenn sie etwas
            trägt; ein „Nichts offen“ unter „Noch keine Mission“ wäre doppelt. */}
        <MindestzeitKarte />
        {warteschlange.data && [warteschlange.data.today, warteschlange.data.thisWeek, warteschlange.data.overdue]
          .some((g) => bekannteEintraege(g).length > 0) && <Warteschlange queue={warteschlange.data} positions={[]} />}
        <NeuLadenFehler fehler={warteschlange.error} laedt={warteschlange.loading} onRetry={warteschlange.reload}
          text="queue.loadFailed" />
        <HausaufgabenKarte childId={childId} />
        <SchulAuftragKarte childId={childId} />
        <KlassenarbeitKarte childId={childId} zurProbe={zurProbe} />
        <HeuteAufwaermen childId={childId} />
        <MorgenKarte childId={childId} />
        {!ansicht && <button type="button" className="btn ghost" onClick={signOut}>{t("home.signOut")}</button>}
      </div>
    );
  }

  const mood = today.dutyDone ? "hyped" : today.goalsMet > 0 ? "happy" : "sleepy";
  // „Ziele heute“ und „Ziele diese Woche“ zählt der Server (B-1636) – dieselben Zahlen liest der Vater auf seiner Startseite.
  const tag = { met: today.dailyGoalsMet, total: today.dailyGoalsTotal };
  const woche = { met: today.weeklyGoalsMet, total: today.weeklyGoalsTotal };
  // Der Balken zählt dieselben Ziele wie Truhe und Bonus (B-612): der Server liefert sie aus derselben Auswahl wie
  // `rewardsUnlocked` – über alle Pläne gewählt (B-611); nachgerechnet liefe sie bei mehreren Plänen auseinander. Voll
  // muss er für die Truhe nicht sein: Tagesziele öffnen schon bei `rewardGoalsNeeded` (B-1562).
  const zielArt = truhenZiele(today.rewardCadence);
  const goalPct = today.rewardGoalsTotal > 0 ? Math.round((today.rewardGoalsMet / today.rewardGoalsTotal) * 100) : 0;

  const faecher = nachFach(today.positions);
  // Ein einziger START über alle Fächer: der Pfad je Fach hebt sonst in jedem Fach einen „nächsten“ Knoten hervor.
  const naechste = naechstePositionId(today.positions);
  // Die Pläne von heute, einmal je Plan in der Reihenfolge des Servers – die Fächer nennen schon die Abschnitte.
  const planTitel = [...new Set(today.positions.map((p) => p.planTitle).filter(Boolean))];

  return (
    <div className="sohn-body">
      <LobOverlay childId={childId} />
      <InterestIntroCard />
      <MeldungsHinweis childId={childId} />
      <AbbuchungsHinweis childId={childId} />
        <TagesLob childId={childId} />

      <div className="row">
        <Mascot skin={skin} mood={mood} size={84} />
        <div>
          <h1 className="screen-title" style={{ margin: 0, fontWeight: "inherit" }}>{t("home.dailyMission")}</h1>
          <div className="sub">{planTitel.join(" · ")}</div>
        </div>
      </div>

      {today.dutyDone ? (
        <div className="card" style={{ borderColor: "var(--lime)" }}>
          <span className="pill lime">{t("home.doneToday")}</span>
          {/* Der Skin-Name reist als Platzhalter; übersetzt wird er über die Skin-Id (B-304), wie im Skins-Shop. */}
          <p className="sub" style={{ marginTop: 6 }}>{t("home.doneText", { skin: skinText.name(skin) })}</p>
        </div>
      ) : (
        <div className="card">
          {tag.total > 0 && (
            <div className="row" style={{ marginBottom: 8 }}>
              <b style={{ fontSize: 13 }}>{t("home.goalsToday")}</b>
              <span className="sub" style={{ marginLeft: "auto" }}>{tag.met} / {tag.total}</span>
            </div>
          )}
          {woche.total > 0 && (
            <div className="row" style={{ marginBottom: 8 }}>
              <b style={{ fontSize: 13 }}>{t("home.goalsWeek")}</b>
              <span className="sub" style={{ marginLeft: "auto" }}>{woche.met} / {woche.total}</span>
            </div>
          )}
          <div className="bar lime"><i style={{ width: `${goalPct}%` }} /></div>
        </div>
      )}

      {/* Scheitert das Neuladen (etwa nach `daily_box_none`), bleibt die alte Übersicht stehen – der Fehler muss
          trotzdem sichtbar sein, sonst wartet das Kind auf einen Stand, der nie kommt. */}
      <NeuLadenFehler fehler={sicht.error} laedt={sicht.loading} onRetry={sicht.reload} />

      {/* B-1032: die Münzen des Tages als eine Summe, nicht als Folge kleiner „+1“. */}
      <MuenzenHeute muenzen={today.coinsToday} wiedergutgemacht={today.madeGoodCoins} />

      {/* B-220: was heute, diese Woche und schon überfällig ist – nach der Tagespflicht, vor den Fach-Pfaden. */}
      {/* B-5212: die Restzeit der Mindestübungszeit steht direkt über der Aufgabenliste. */}
      <MindestzeitKarte />
      {warteschlange.data && <Warteschlange queue={warteschlange.data} positions={today.positions} />}
      {/* B-1410: derselbe Kasten wie beim Neuladen der Tagessicht – er überlebt das Tippen auf „Nochmal versuchen“. */}
      <NeuLadenFehler fehler={warteschlange.error} laedt={warteschlange.loading} onRetry={warteschlange.reload}
        text="queue.loadFailed" />
      {/* B-1260/B-763: die Hausaufgaben, je Aufgabe mit Foto-Abgabe – vor dem Lernstoff, nach der Tagespflicht. */}
      <HausaufgabenKarte childId={childId} />
      <SchulAuftragKarte childId={childId} />

      {/* B-750: wofür das Kind gerade lernt – über dem Pfad, aber nach der Tagespflicht. */}
      <KlassenarbeitKarte childId={childId} zurProbe={zurProbe} />
      <HeuteAufwaermen childId={childId} />
      <MorgenKarte childId={childId} />

      {/* B-593: wofür das Kind spart – ein Streifen über dem Pfad, nicht im Lernfluss (Entscheidung 4). */}
      <SparzielStart childId={childId} />

      {/* B-606: je Fach ein Abschnitt mit seinem eigenen Pfad – als aufklappbarer Reiter, damit das zweite Fach nicht
          erst nach dem ganzen ersten kommt. Offen startet das Fach mit dem START – und ein einziges Fach immer. */}
      {/* Die Stufe findet ihre Karte über den Fachnamen: die Positionen tragen nur ihn. Der Server ordnet die Stufe dem
          Fach des Plans zu, nach derselben Regel wie die Karten (B-614); offen bleibt nur ein doppelter Fachname
          (zwei Fächer „Englisch“) – dort teilen sich beide ohnehin eine Karte, und sie zeigt die erste Stufe. */}
      {faecher.map((f, i) => (
        <FachKarte key={f.fach} id={`${titelPraefix}-fach-${i}`} farbe={i} titel={f.fach || t("home.noSubject")}
          positions={f.positions} naechsteId={naechste} einzig={faecher.length === 1}
          stufe={f.fach ? stufen.data?.find((s) => s.subjectName === f.fach) : undefined} />
      ))}

      {/* Der letzte Knoten des Pfads (B-527): erst die Pflicht, dann die Truhe, dann die Kür. */}
      {/* B-1562: wie viele Ziele noch fehlen, rechnet der Server mit (`rewardGoalsNeeded`) – die Schwelle hat keine Kopie hier. */}
      <Truhe box={today.dailyBox} heute={today.day} ziele={zielArt} freigeschaltet={today.rewardsUnlocked}
        fehlend={Math.max(0, today.rewardGoalsNeeded - today.rewardGoalsMet)}
        onVeraltet={sicht.reload} />

      {/* Nach dem Pfad, nicht davor: erst die Pflicht, dann die Kür. Offen liest der Server (`rewardsUnlocked`: die
          Belohnungsziele über alle Pläne, Tag oder Woche – B-535/B-611) statt es nachzurechnen; ein Plan ohne Pflicht hat
          nichts davor. Die Sperre hält der Server. */}
      <BonusEinstieg offen={today.rewardsUnlocked || today.goalsTotal === 0} ziele={zielArt}
        fehlend={Math.max(0, today.rewardGoalsNeeded - today.rewardGoalsMet)} />

      {/* B-781: nur Anzeige, nach Pflicht, Truhe und Kür – die Zeit ist kein Ziel. */}
      <LernzeitKarte sekunden={today.learnedSeconds} richtig={today.learnedCorrect} />
    </div>
  );
}

/** Anzahl der Reiterfarben in index.css (`.fach-karte.farbe-N`); danach beginnt die Reihe von vorn. */
const FACH_FARBEN = 5;

/**
 * Ein Fach der Startseite als aufklappbarer Reiter: im Kopf, was die Pflicht dieses Fachs noch will (heute/Woche, offene
 * Ziel-Münzen), aufgeklappt erst der Pflicht-Pfad, darunter – selbst zugeklappt – die Zusatzübungen ohne Takt.
 * Zugeklappt rendert der Inhalt nicht: ein verstecktes Fach soll weder Tab-Stopps noch Vorlesetext tragen.
 */
export function FachKarte({ id, farbe, titel, positions, naechsteId, einzig = false, stufe }: {
  id: string; farbe: number; titel: string; positions: PositionStatus[]; naechsteId: number | null;
  /** Das einzige Fach des Tages: Zuklappen trennt dann nichts, es kostet nur einen Tipp. */
  einzig?: boolean;
  /** Die Notenstufe dieses Fachs (B-743); fehlt sie (kein Vokabel-Fach, Abruf gescheitert), gibt es keine Stufenzeile. */
  stufe?: SubjectLevel;
}) {
  const { t, i18n } = useTranslation();
  const stand = fachStand(positions);
  const mitStart = naechsteId !== null && positions.some((p) => p.positionId === naechsteId);
  const [offen, setOffen] = useState(mitStart || einzig);
  // Nur Zusatz, keine Pflicht: dann ist der Zusatz der Inhalt, nicht ein zweites Zuklappen darin.
  const [zusatzOffen, setZusatzOffen] = useState(stand.pflicht.length === 0);
  const inhaltId = `${id}-inhalt`;
  const zusatzId = `${id}-zusatz`;
  const motiv = fachMotiv(titel);
  // Ein Fach mit eigenem Motiv trägt dessen Farbe (Englisch immer rot, egal an welcher Stelle); sonst die Reihenfarbe.
  const farbStil = motiv ? ({ "--fach": motiv.farbe[0], "--fach-2": motiv.farbe[1] } as CSSProperties) : undefined;

  return (
    <section className={`fach-karte farbe-${farbe % FACH_FARBEN}${offen ? " offen" : ""}`} style={farbStil}
      aria-labelledby={`${id}-name`}>
      <h2 className="fach-kopf-h">
        <button type="button" id={id} className="fach-kopf" aria-expanded={offen} aria-controls={inhaltId}
          onClick={() => setOffen((o) => !o)}>
          <FachHintergrund motiv={motiv} />
          <span id={`${id}-name`} className="fach-name">{titel}</span>
          {stufe && (
            <span className="fach-stufe" data-testid="fach-stufe">{notenstufeText(t, stufe.level, stufe.wordsToNextLevel, stufe.riseCountsFrom, i18n.language)}</span>
          )}
          <span className="fach-stand">
            {stand.heute.total > 0 && (
              <span className={`fach-chip${stand.heute.met === stand.heute.total ? " fertig" : ""}`}>
                {t("home.subjectToday", { met: stand.heute.met, total: stand.heute.total })}
              </span>
            )}
            {stand.woche.total > 0 && (
              <span className={`fach-chip${stand.woche.met === stand.woche.total ? " fertig" : ""}`}>
                {t("home.subjectWeek", { met: stand.woche.met, total: stand.woche.total })}
              </span>
            )}
            {stand.geschafft
              ? <span className="fach-chip fertig">{t("home.subjectDone")}</span>
              : stand.offeneMuenzen > 0 && <span className="fach-chip muenzen">{t("home.subjectCoins", { count: stand.offeneMuenzen })}</span>}
            {stand.pflicht.length === 0 && <span className="fach-chip">{t("home.subjectNoDuty")}</span>}
          </span>
          <span className="fach-pfeil" aria-hidden="true">▾</span>
        </button>
      </h2>
      <div id={inhaltId} className="fach-inhalt" hidden={!offen}>
        {offen && (
          <>
            {stand.pflicht.length > 0 && <Pfad positions={stand.pflicht} naechsteId={naechsteId} />}
            {stand.zusatz.length > 0 && (
              <div className="fach-zusatz">
                {stand.pflicht.length > 0 && (
                  <button type="button" className="fach-zusatz-kopf" aria-expanded={zusatzOffen} aria-controls={zusatzId}
                    onClick={() => setZusatzOffen((o) => !o)}>
                    <span>{t("home.extraTitle", { count: stand.zusatz.length })}</span>
                    <span className="sub">{t("home.extraHint")}</span>
                    <span className="fach-pfeil" aria-hidden="true">▾</span>
                  </button>
                )}
                <div id={zusatzId} hidden={!zusatzOffen}>
                  {zusatzOffen && <Pfad positions={stand.zusatz} naechsteId={naechsteId} />}
                </div>
              </div>
            )}
          </>
        )}
      </div>
    </section>
  );
}

/**
 * Das Motiv hinter dem Fachkopf: eine Flagge (Sprachen) oder ein Themenmuster, beides flach und nach rechts in die
 * Fachfarbe ausgeblendet. Rein dekorativ (`aria-hidden`).
 */
function FachHintergrund({ motiv }: { motiv: FachMotiv | null }) {
  if (motiv?.art === "flagge") {
    return <span className="fach-motiv flagge" aria-hidden="true" data-motiv={motiv.key} style={{ backgroundImage: svgUrl(motiv.svg) }} />;
  }
  return (
    <span className="fach-motiv muster" aria-hidden="true" data-motiv={motiv?.key ?? "sterne"}
      style={{ "--motiv-bild": svgUrl(motiv?.svg ?? STERNE), "--kachel": `${motiv?.kachel ?? 64}px` } as CSSProperties} />
  );
}

/**
 * Der Lernpfad (B-525): die Positionen des Plans als Knoten in Schlangenlinie, in der Reihenfolge des Servers und
 * gegliedert nach der Unit. Kein Knoten ist gesperrt – der Pfad zeigt, was dran ist, er erzwingt keine Reihenfolge.
 */
export function Pfad({ positions, jetzt = jetztGerade(), naechsteId }: {
  positions: PositionStatus[]; jetzt?: Date;
  /** Der nächste Knoten über mehrere Pfade hinweg (B-606); ohne Angabe der erste offene dieses Pfads. */
  naechsteId?: number | null;
}) {
  const { t } = useTranslation();
  const { skin } = useSohn();
  const naechste = naechsteId === undefined ? naechstePositionId(positions) : naechsteId;

  let lauf = 0;
  return (
    <>
      {abschnitte(positions).map((a, i) => (
        <section key={`${a.unitId}-${i}`} className="pfad-abschnitt" aria-label={a.title}>
          <div className="pfad-banner">
            <span>{t("pfad.section", { number: i + 1 })}</span>
            <b>{a.title}</b>
          </div>
          <div className="pfad-schlange">
            {a.positions.map((pos) => {
              const dx = SCHLANGE[lauf++ % SCHLANGE.length];
              const istNaechste = pos.positionId === naechste;
              return (
                <div key={pos.positionId} className={`pfad-zeile${istNaechste ? " mit-start" : ""}`} style={{ transform: `translateX(${dx}px)` }}>
                  {istNaechste && <span className="pfad-start" aria-hidden="true">{t("pfad.start")}</span>}
                  <Knoten pos={pos} naechste={istNaechste} jetzt={jetzt} />
                  {istNaechste && (
                    <div className="pfad-begleiter" style={dx > 0 ? { right: "calc(50% + 52px)" } : { left: "calc(50% + 52px)" }} aria-hidden="true">
                      <Mascot skin={skin} mood="happy" size={64} />
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </section>
      ))}
    </>
  );
}

function useFristText() {
  const { t } = useTranslation();
  return (f: Frist) => f.art === "sonntag" ? t("pfad.untilSunday") : t("pfad.hoursLeft", { count: f.stunden });
}

/**
 * Die Zeile zu einem offenen Pflichtziel: Frist und – nur wenn es einen gibt – der Malus. Am Knoten ist sie
 * `versteckt`: dort trägt der Vorlesename des Knopfs dasselbe schon, sie würde doppelt angesagt.
 */
function FristZeile({ pos, jetzt, versteckt = false }: { pos: PositionStatus; jetzt: Date; versteckt?: boolean }) {
  const { t } = useTranslation();
  const fristText = useFristText();
  const f = frist(pos, jetzt);
  if (!f) return null;
  return (
    <span className="pfad-frist" aria-hidden={versteckt || undefined}>
      <span aria-hidden="true">⏰ </span>{fristText(f)}
      {pos.penaltyCoins > 0 && <> · {t("pfad.penalty", { count: pos.penaltyCoins })}</>}
    </span>
  );
}

/** Kantenlänge des Knotens in px – muss zu `.pfad-knoten` in index.css passen. */
const KNOTEN = 104;
const RING_AUSSEN = 48;
const RING_INNEN = 41;
const RING_BREITE = 5;

/** Ein Fortschrittsring: leere Spur plus der gefüllte Bogen ab zwölf Uhr. */
function Ring({ r, anteil, farbe, klasse }: { r: number; anteil: number; farbe: string; klasse: string }) {
  const mitte = KNOTEN / 2;
  const umfang = 2 * Math.PI * r;
  return (
    <>
      <circle className={`${klasse}-bahn`} cx={mitte} cy={mitte} r={r} fill="none" strokeWidth={RING_BREITE} stroke="rgba(255,255,255,.14)" />
      {/* Erst ab einem Stand über 0: das runde Linienende malte bei 0 sonst einen Punkt. */}
      {anteil > 0 && (
        <circle
          className={klasse} cx={mitte} cy={mitte} r={r} fill="none" strokeWidth={RING_BREITE} stroke={farbe}
          strokeLinecap="round" strokeDasharray={`${umfang * anteil} ${umfang}`} transform={`rotate(-90 ${mitte} ${mitte})`}
        />
      )}
    </>
  );
}

/**
 * Ein Knoten des Pfads. B-686: der Tipp startet die Übung sofort – kein Blatt mit „Los“ und „Test“ mehr dazwischen. Er
 * führt ins Üben, an dessen Ende der Test angeboten wird; direkt in den Test nur, wenn heute nichts mehr zu üben ist
 * (`hauptweg`). Was das Blatt zusätzlich zeigte, steht schon am Knoten (Ring, Frist) bzw. im Kopf der Übung (Buchbezug).
 */
function Knoten({ pos, naechste, jetzt }: { pos: PositionStatus; naechste: boolean; jetzt: Date }) {
  const { t } = useTranslation();
  const { setPlanId } = useSohn();
  const fristText = useFristText();
  const ansichtAlsKind = useAnsichtAlsKind();
  const anteil = kennenlernAnteil(pos);
  const ziel = zielAnteil(pos);
  const erfuellt = pflichtErfuellt(pos);
  const f = frist(pos, jetzt);

  // Der Vorlesename trägt, was das Auge am Knoten sieht: Titel, „als Nächstes dran“ (das sichtbare START ist
  // Schmuck und versteckt), Takt, Stand, Frist und Preis.
  // B-5300: die Turm-Level, die die Pflicht dieser Position in ihrer Periode verlangt – nur wenn sie welche verlangt.
  const levelsText = (pos.levelsRequired ?? 0) > 0
    ? t("pfad.levels", { passed: Math.min(pos.levelsPassed ?? 0, pos.levelsRequired ?? 0), required: pos.levelsRequired })
    : null;
  const name = [
    pos.exerciseTitle,
    naechste ? t("pfad.next") : null,
    t(cadenceKey(pos.cadence)),
    erfuellt ? t("pfad.goalMet") : null,
    ziel !== null && ziel > 0 && !erfuellt ? t("pfad.goalProgress", { percent: Math.round(ziel * 100) }) : null,
    anteil !== null ? t("home.introduced", { count: pos.imprintedCount ?? 0, total: pos.poolSize }) : null,
    f ? fristText(f) : null,
    f && pos.penaltyCoins > 0 ? t("pfad.penalty", { count: pos.penaltyCoins }) : null,
    pos.taskReason ? t("pfad.reason", { reason: pos.taskReason }) : null,
    levelsText,
  ].filter(Boolean).join(", ");

  return (
    <>
      {/* B-606: die Startseite zeigt mehrere Pläne; Üben und Test spielen den gemerkten Plan – also erst den der Position merken. */}
      <Link
        to={spielPfad(hauptweg(pos), pos.positionId)}
        onClick={() => { if (pos.planId) setPlanId(pos.planId); }}
        className={`pfad-knoten${naechste ? " naechste" : ""}${erfuellt ? " erfuellt" : ""}${pos.cadence === "None" ? " frei" : ""}`}
        aria-label={name} aria-current={naechste ? "step" : undefined}
      >
        {(anteil !== null || ziel !== null) && (
          <svg className="pfad-ring" width={KNOTEN} height={KNOTEN} aria-hidden="true">
            {/* Außen der Weg durch den Stoff (gold), innen die laufende Pflicht (grün, voll genau mit dem Haken). */}
            {anteil !== null && <Ring r={RING_AUSSEN} anteil={anteil} farbe="var(--gold)" klasse="pfad-ring-anteil" />}
            {ziel !== null && <Ring r={RING_INNEN} anteil={ziel} farbe="var(--lime)" klasse="pfad-ring-ziel" />}
          </svg>
        )}
        <span className="pfad-kern" aria-hidden="true">{typeIcon(pos.exerciseType)}</span>
        {erfuellt && <span className="pfad-haken" aria-hidden="true">✓</span>}
      </Link>
      <span className="pfad-titel" aria-hidden="true">{pos.exerciseTitle}</span>
      {/* B-1206: warum die Aufgabe heute dran ist – nur an einer Aufgabe des geltenden (scharfen) Tagesplans. */}
      {pos.taskReason && <span className="pfad-grund" aria-hidden="true">{pos.taskReason}</span>}
      {levelsText && <span className="pfad-grund pfad-level" aria-hidden="true">{levelsText}</span>}
      <FristZeile pos={pos} jetzt={jetzt} versteckt />
      {/* B-4300: der Einstufungstest steht nur, solange der Server ihn zulässt (`placementOffered`) – ein Tipp führt nie in ein 409. In der Ansicht als Kind fehlt er: der Start ist dort geschlossen (`impersonation_read_only`). */}
      {pos.placementOffered && pos.planId && !ansichtAlsKind && (
        <Link to={`/sohn/einstufung/${pos.planId}/${pos.positionId}`} className="pfad-einstufung"
          aria-label={t("placement.offerName", { title: pos.exerciseTitle })}><span aria-hidden="true">🎯 </span>{t("placement.offer")}</Link>
      )}
    </>
  );
}

export type { TruhenZiele } from "./pfad";

/**
 * Ein gescheitertes Neuladen der Übersicht (Review B-527). Der Fehler überlebt den Start der Wiederholung
 * (`useGemerkterFehler`, B-216) – sonst hinge der Kasten samt Knopf im Moment des Tippens aus.
 */
export function NeuLadenFehler({ fehler, laedt, onRetry, text = "home.reloadFailed" }: {
  fehler: string | null; laedt: boolean; onRetry: () => void;
  /** Der Satz zum Fehler (B-1410): die Tagessicht sagt „Neu laden“, die Warteschlange „Was ansteht“. */
  text?: "home.reloadFailed" | "queue.loadFailed";
}) {
  const { t } = useTranslation();
  const gescheitert = useGemerkterFehler(fehler, laedt);
  return (
    <div role="alert">
      {gescheitert && (
        <div className="error-box">
          {t(text, { error: gescheitert })}{" "}
          <button type="button" className="btn ghost small" disabled={laedt} onClick={onRetry}>{t("home.retry")}</button>
        </div>
      )}
    </div>
  );
}

const ZU_TEXT = { tag: "truhe.closed", woche: "truhe.closedWeek", keine: "truhe.closedNone" } as const satisfies Record<TruhenZiele, string>;

/**
 * Die Tagestruhe am Ende des Pfads (B-527) in drei Zuständen: *bereit*, sobald eine wartet (leuchtet, Knopf, bei
 * mehreren die Zahl); *offen*, wenn die Truhe von **heute** geöffnet ist (Inhalt, „Heute geöffnet“); sonst *zu* (nur ein
 * Hinweis, kein Knopf). Ob die Ziele erfüllt sind, sagt der Server (`freigeschaltet` = `rewardsUnlocked`): verdient wird
 * die Truhe aber erst auf dem Schreibweg – beim Abschluss einer Runde oder eines Tests (`DailyBoxService`). Erfüllt und
 * noch nicht verdient sagt die Truhe darum genau das, statt „Schaffe deine Tagesziele“ neben erfüllten Zielen.
 * Eine ältere Truhe zeigt nach dem Öffnen ihren Inhalt, gilt aber nicht als „heute“. Den Inhalt
 * nennt der Server erst nach dem Öffnen – die Truhe kann ihn vorher gar nicht verraten.
 * `fehlend` (B-1562): so viele Tagesziele fehlen noch bis zur Truhe – sie öffnet schon vor dem letzten Ziel.
 */
export function Truhe({ box, heute, ziele, freigeschaltet, fehlend, onVeraltet }: {
  box: DailyBoxStatus; heute: string; ziele: TruhenZiele; freigeschaltet: boolean; fehlend: number; onVeraltet: () => void;
}) {
  const { t } = useTranslation();
  const { childId, refreshWallet } = useSohn();
  const errorMessage = useErrorMessage();
  const action = useAction(errorMessage);
  // Die Truhe bucht Münzen – in der Ansicht als Kind gesperrt (B-1442).
  const ansicht = useAnsichtAlsKind();
  const flaeche = useRef<HTMLElement | null>(null);
  const [geoeffnet, setGeoeffnet] = useState<DailyBoxOpened | null>(null);
  // Nach `daily_box_none` (Doppeltipp, zweiter Tab) wartet nichts mehr, bis die neu geladene Übersicht da ist.
  const [leer, setLeer] = useState(false);
  useEffect(() => { setLeer(false); }, [box]);

  const wartend = leer ? 0 : geoeffnet ? geoeffnet.waitingAfter : box.waiting;
  const inhalt = geoeffnet
    ? { coins: geoeffnet.coins, gems: geoeffnet.gems }
    : box.openedToday && box.coinsAwarded != null ? { coins: box.coinsAwarded, gems: box.gemsAwarded ?? 0 } : null;
  const heuteOffen = box.openedToday || geoeffnet?.day === heute;
  const zustand = wartend > 0 ? "bereit" : heuteOffen ? "offen" : "zu";

  async function oeffnen() {
    let leerGemeldet = false;
    const res = await action.runFor(async () => {
      try {
        return await api.openDailyBox(childId);
      } catch (e) {
        leerGemeldet = e instanceof ApiError && e.code === "daily_box_none";
        throw e;
      }
    });
    if (!res) {
      // Die Truhe ist schon offen: nicht weiter leuchten lassen, und den wahren Stand vom Server holen.
      if (leerGemeldet) { setLeer(true); onVeraltet(); }
      return;
    }
    setGeoeffnet(res);
    refreshWallet();
    // Der Knopf verschwindet mit dem Öffnen; ohne Fokus-Landung fiele der Fokus auf `body` (Muster B-231).
    flaeche.current?.focus();
  }

  return (
    <section ref={flaeche} tabIndex={-1} className={`truhe ${zustand}`} aria-label={t("truhe.title")}>
      {/* Der Schlüssel startet das Wackeln bei jedem Öffnen neu; ohne Bewegung bleibt nur der Deckel offen. */}
      <div key={geoeffnet ? `${geoeffnet.day}-${geoeffnet.waitingAfter}` : "kiste"}
        className={`truhe-kiste${geoeffnet && !prefersReducedMotion() ? " oeffnet" : ""}`} aria-hidden="true">
        {zustand === "zu" ? "🔒" : zustand === "bereit" ? "🎁" : "📭"}
      </div>
      {/* Live-Regionen stehen immer im DOM und tragen ihren Text nur bedingt (B-134) – sonst sagt sie niemand an. */}
      <div className="truhe-inhalt" role="status">
        {inhalt ? (inhalt.gems > 0 ? t("truhe.content", inhalt) : t("truhe.contentCoins", inhalt)) : null}
      </div>
      {zustand === "zu" && <p className="sub">{freigeschaltet ? t("truhe.comesNext")
        : ziele === "tag" && fehlend > 0 ? t("truhe.closedMissing", { count: fehlend }) : t(ZU_TEXT[ziele])}</p>}
      {zustand === "offen" && <span className="pill lime">{t("truhe.opened")}</span>}
      {zustand === "bereit" && (
        <>
          <b>{t("truhe.ready")}</b>
          {wartend > 1 && <span className="truhe-zahl">{t("truhe.waiting", { count: wartend })}</span>}
          <button type="button" className="btn gold" disabled={action.busy || ansicht} onClick={oeffnen}>{t("truhe.open")}</button>
          <AnsichtGesperrt />
        </>
      )}
      <div role="alert">{action.message && !action.message.ok ? <div className="error-box">{action.message.text}</div> : null}</div>
    </section>
  );
}
