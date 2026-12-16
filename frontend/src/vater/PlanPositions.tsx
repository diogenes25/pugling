import { useEffect, useId, useRef, useState } from "react";
import { AddPanel } from "../components/AddPanel";
import { ListenAusfall } from "../components/ListenAusfall";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { StatusBanner } from "../components/StatusBanner";
import { api, ApiError } from "../lib/api";
import { useAction, type ActionState } from "../lib/useAction";
import { confirmAction } from "../lib/ui";
import { useAsync } from "../lib/useAsync";
import { useExerciseTypes } from "../lib/exerciseTypes";
import { useGemerkterFehler } from "../lib/useGemerkterFehler";
import { TruncationHint } from "../components/ListControls";
import { MasteryPill } from "../components/MasteryPill";
import { MathText } from "../components/MathText";
import { FieldLabel, InfoHint } from "../components/InfoHint";
import { auswahlNachFilterwechsel, auswahlNachUmsortieren, NICHT_ZUWEISBAR_GRUND } from "./wizardSearch";
import type {
  CreatePositionDto, ExercisePreviewStage, ItemReport, KlassenarbeitResponse, LearningCheck, ExerciseSummary, GoalCadence, ItemScope,
  PlanAuftragsMarke, PositionReport, PositionResponse, Paged,
  PracticeOrder, ScoringTimeSlot, SubjectResponse, UpdatePositionDto,
} from "../lib/types";
import { ExerciseFilterBar, type ExerciseFilter } from "./ExerciseFilterBar";
import { ratingSummary } from "./ExerciseRatingPanel";
import { ExercisePreviewModal } from "./ExercisePreviewModal";
import { formatDate, heuteImLerntag } from "../lib/datum";
import { leiterText } from "./wizardFinish";
import { lehrwerkBezug } from "./lehrwerkBezug";
import { aufbauStufeText, aufstiegWartetText, geaenderteStufe, StartLevelField, StufeAendernField } from "./StartLevelField";

/*
 * Positions-UI des neuen Lehrplan-Modells: Ein Plan ist ein Container aus Katalog-Übungen. Jede
 * Position verweist auf eine globale Übung (der Inhalt bleibt dort) und trägt ihre EIGENEN Ziele
 * (Rhythmus + Schwelle), Punkte und Leitner-Einstellungen. Hier stellt der Vater den Plan „zusammen".
 */

const CADENCE_LABEL: Record<GoalCadence, string> = {
  None: "frei (kein Ziel, keine Punkte)", Daily: "Tagesziel", Weekly: "Wochenziel",
  UntilDone: "täglich, bis erledigt",
};
const CADENCES: GoalCadence[] = ["Daily", "Weekly", "UntilDone", "None"];

/**
 * B-636: „täglich, bis erledigt“ endet nur mit der letzten Nacharbeits-Aufgabe – ohne Nacharbeit endete sie nie, und der
 * Server lehnt sie ab. Darum gibt es den Rhythmus nur mit Nacharbeit, und wer die Nacharbeit abwählt, fällt aufs
 * Tagesziel zurück, statt einen Stand zu bauen, den erst das Speichern als Fehler meldet.
 */
export const cadencesFor = (remediation: boolean, staged = false): GoalCadence[] =>
  CADENCES.filter((c) => (c !== "UntilDone" || remediation) && !(staged && (c === "Daily" || c === "Weekly")));
/*
 * B-841 (B-704 AK 6): eine Position auf einem Aufbau-Weg trägt bis B-702 kein Tages- oder Wochenziel (der Server lehnt es
 * ab, B-848 E3) – nur „frei“ oder „bis erledigt“. Fällt eine Wahl weg, landet sie auf dem Rhythmus, den es noch gibt.
 */
export const withRemediation = (s: PositionSettings, remediation: boolean, staged = false): PositionSettings =>
  ({ ...s, remediation, cadence: !remediation && s.cadence === "UntilDone" ? (staged ? "None" : "Daily") : s.cadence });
/*
 * Der Wechsel auf einen Weg und zurück (B-841): ein Tages- oder Wochenziel, das der Weg verdrängt, wird gemerkt und kommt
 * zurück, sobald der Weg wegfällt (Stufe „ohne Weg“, andere Übung) – sonst entstünde still eine Position ohne Pflicht,
 * die der Vater nie gewählt hat. Hat er den Rhythmus inzwischen selbst gesetzt, gilt seiner.
 */
export function withStaged(s: PositionSettings, staged: boolean, verdraengt: GoalCadence | null):
  { settings: PositionSettings; verdraengt: GoalCadence | null } {
  if (staged) {
    return s.cadence === "Daily" || s.cadence === "Weekly"
      ? { settings: { ...s, cadence: "None" }, verdraengt: s.cadence }
      : { settings: s, verdraengt };
  }
  return verdraengt && s.cadence === "None"
    ? { settings: { ...s, cadence: verdraengt }, verdraengt: null }
    : { settings: s, verdraengt: null };
}
const ORDER_LABEL: Record<PracticeOrder, string> = {
  WeakestFirst: "Schwächste zuerst", Serial: "Reihenfolge", Random: "Zufällig", NewestWeighted: "Neue bevorzugt",
};
/**
 * Die Frage vor „Entfernen". Der Server nimmt nur eine Position ohne Übungs- und Testdaten heraus (sonst
 * `position_has_data`, dessen Text das sagt) – Übungs- oder Testdaten gehen also nie verloren.
 */
export const REMOVE_POSITION_QUESTION = "Diese Position wirklich aus dem Plan nehmen? Die Übung bleibt im Katalog.";

const ORDERS: PracticeOrder[] = ["WeakestFirst", "Serial", "Random", "NewestWeighted"];

// B-16: welche Inhalte der Übung die Position spielt. „Alle" ist die Vorgabe des Servers und selbst wählbar.
const SCOPE_LABEL: Record<ItemScope, string> = {
  All: "alle Inhalte", New: "nur neue", Old: "nur schon eingeführte",
};
const SCOPES: ItemScope[] = ["All", "New", "Old"];
/** Die erste Option des Stufen-Felds: `null` an der Position, der Standard der Übung gilt (B-16). */
export const STAGE_DEFAULT_LABEL = "Standard der Übung";

// Anzeigename der Typen aus dem Server-Manifest – eine dritte Kopie der Tabelle lief zwangsläufig
// aus dem Takt (das UI kannte sechs Typen, der Server führt zwölf).

/** Was die Plan-Seite über den Plan weiß: das Kind und das Fach, nach denen die Auswahl „Vorbereitung auf …“ filtert. */
export interface PlanKontext { childId: number; subjectId: number | null }

export function PlanPositions({ planId, plan }: { planId: number; plan?: PlanKontext }) {
  const positions = useAsync<PositionResponse[]>(() => api.positions(planId), [planId]);
  // B-1762: welche Positionen aus dem Auftrag einer Lehrerin stammen – ein Kennzeichen an der Zeile, kein Eingriff in die Position.
  const marken = useAsync<PlanAuftragsMarke[]>(() => api.planAssignmentMarks(planId), [planId]);
  const markeVon = (positionId: number) => marken.stale ? undefined : marken.data?.find((m) => m.positionId === positionId);
  /*
   * B-1694: die Arbeiten des Kindes für die Auswahl „Vorbereitung auf …“. Ohne Plan-Kontext (Tests, die nur die
   * Tabelle prüfen) gibt es die Auswahl nicht. Geladen wird **ohne** Statusfilter (B-1860): eine gebundene Arbeit, die
   * inzwischen benotet oder abgesagt ist, muss als Option da sein, sonst zeigte das Formular „keine“. Welche Arbeiten
   * neu wählbar sind, entscheidet `vorbereitungsAuswahl`. Eine Seite reicht: ein Kind hat nicht 500 Klassenarbeiten.
   */
  const arbeiten = useAsync<KlassenarbeitResponse[] | null>(
    () => (plan ? api.classTests(plan.childId, { take: 500 }).then((r) => r.items) : Promise.resolve(null)),
    [plan?.childId]);
  // Jede Arbeit bringt ihr Kind mit (B-170): im Ladefenster nach einem Planwechsel stehen sonst die des vorigen Kindes da.
  const vorbereitung = plan && arbeiten.data
    ? { arbeiten: arbeiten.data.filter((k) => k.childId === plan.childId), subjectId: plan.subjectId }
    : undefined;
  // **Eine** Aktion für die Zeilen: es lässt sich ohnehin nur eine Position auf einmal bearbeiten, und so steht
  // ihre Rückmeldung an einer Stelle statt in jeder Zeile. Das Hinzufügen hat seine eigene (siehe `AddPosition`).
  const action = useAction();

  return (
    <section>
      <h3 className="h-section">Übungen im Plan {positions.data ? `(${positions.data.length})` : ""}</h3>
      <p className="muted" style={{ marginTop: 0 }}>
        Jede Position verweist auf eine Katalog-Übung und trägt eigene Ziele, Punkte und Leitner-Einstellungen.
      </p>
      <StatusBanner message={action.message} />

      {/* B-183: ein gescheitertes Lesen bietet „Erneut laden". Der Platzhalter nur vor dem ersten Ergebnis
          (`showPlaceholder`), sonst tauschte die Wiederholung den Ausfall gegen „Lade…" (B-216). */}
      <ListenAusfall was="Die Positionen des Plans" fehler={positions.error} laedt={positions.loading}
        onRetry={positions.reload} schluessel={planId} />
      <ListenAusfall was="Die Herkunft der Positionen" fehler={marken.error} laedt={marken.loading}
        onRetry={marken.reload} schluessel={planId} />
      <ListenAusfall was="Die Klassenarbeiten des Kindes" fehler={arbeiten.error} laedt={arbeiten.loading}
        onRetry={arbeiten.reload} schluessel={plan?.childId} />
      {positions.showPlaceholder ? <div className="loading">Lade Positionen…</div> : positions.data === null ? null : (
        <div style={{ overflowX: "auto", marginTop: 12 }}>
          <table className="table">
            <thead><tr><th>#</th><th>Übung</th><th>Ziel</th><th className="num">Punkte</th><th>Leitner</th><th>Aktionen</th></tr></thead>
            <tbody>
              {positions.data?.map((p) => (
                <PositionRow key={p.id} planId={planId} pos={p} onChanged={positions.reload} action={action}
                  vorbereitung={vorbereitung} marke={markeVon(p.id)} />
              ))}
              {positions.data?.length === 0 && (
                <tr><td colSpan={6} className="muted">Noch keine Übungen im Plan – füge unten eine aus dem Katalog hinzu.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      {/* Unter dem Bestand und zugeklappt (B-534): das Anlege-Formular ist so groß wie die Tabelle und stand
          vorher davor. Ein leerer Plan öffnet es gleich – dort ist es der einzige nächste Schritt. Erst mit
          geladenem Bestand rendern, `defaultOpen` gilt nur beim Einhängen. */}
      {/* Bewusst kein Panel ohne Bestand: scheitert das Laden, bietet der ListenAusfall oben „Erneut laden" – ein Hinzufügen in einen Plan, dessen Inhalt unbekannt ist, wäre blind. */}
      {positions.data && (
        <AddPanel label="Übung aus dem Katalog" defaultOpen={positions.data.length === 0}>
          <AddPosition planId={planId} onAdded={positions.reload} vorbereitung={vorbereitung} />
        </AddPanel>
      )}
    </section>
  );
}

/*
 * Die Einstellungen einer Position an EINER Stelle – Anlegen und Bearbeiten müssen dieselben Felder mit
 * denselben Beschriftungen zeigen, sonst lernt der Vater die Bedeutung zweimal (und einmal falsch).
 *
 * `goalThreshold`/`itemCount` sind Strings, weil "" hier eine eigene Bedeutung hat: "Standard des
 * Verfahrens" bzw. „alle Inhalte" – eine 0 wäre eine Aussage, ein leeres Feld ist keine.
 */
export interface PositionSettings {
  cadence: GoalCadence;
  goalThreshold: string;
  itemCount: string;
  /** Tagesdosis neuer Inhalte (B-04); "" = keine Dosis – der Server kennt dafür die 0. */
  newItemsPerDay: string;
  orderStrategy: PracticeOrder;
  pointsGoalMet: number;
  penaltyCoins: number;
  /*
   * Bonus-Werte als Strings, weil "" hier „erben" heißt: die Position übernimmt dann den Bonus-Vorschlag
   * ihrer Übung (der Server setzt `?? sb?.… ?? Default` nur ein, wenn das Feld `null` ist). Eine Zahl zu
   * senden ist eine Aussage – und würde einen bewusst getunten Übungs-Vorschlag überschreiben.
   */
  newContentPoints: string;
  comboThreshold: string;
  comboBonusPoints: string;
  useLeitner: boolean;
  /** B-219: ein Ausrutscher senkt nur ein Fach, erst der zweite in Folge setzt auf Fach 1. Nur mit Leitner wirksam. */
  forgivingDemotion: boolean;
  /** B-624: im Üben zählt ein Fehler nur am Akzent halb (Kasten bleibt, keine Münzen); der Test bleibt streng. Standard an. */
  accentLenient: boolean;
  /** B-635: Nacharbeit – jede offene Aufgabe als Freitext, „leichter“ schaltbar, Runden bis alles frei getippt ist. */
  remediation: boolean;
  /** B-636: einmalige Münzen, wenn die letzte Aufgabe einer Nacharbeit „bis erledigt“ geschafft ist; 0 = keiner. */
  completionBonus: number;
  requireTypedTest: boolean;
  /** B-852: bestandene Vokabel-Türme-Level, die die Pflicht wie ein bestandener Test erfüllen; 0 = aus. Nie mit „nur getippte Tests“. */
  towerLevelsPerTest: number;
  /*
   * Die Abfrageform des Tests (B-16) als String: "" = „Standard der Übung" (`null`), sonst ein Wert aus den
   * Manifest-Stufen des Typs. Eine Zahl, die nicht in der Liste steht, ist im Formular gar nicht wählbar.
   */
  stage: string;
  /*
   * Die gespeicherte Stufe – nur, um beim Bearbeiten „zurück auf Standard" als `clearStage` zu senden: `null` heißt im
   * PATCH „nicht angegeben", die alte Stufe bliebe sonst stehen. `null` = keine gespeichert (oder Anlegen).
   */
  stageStored: number | null;
  /*
   * Dasselbe für „Inhalte" und „Bestehen ab %" (B-547): ein geleertes Feld heißt „alle" bzw. „Standard", im PATCH aber
   * „nicht angegeben". Ohne den gespeicherten Wert wüsste das Formular nicht, ob es `clearItemCount`/`clearGoalThreshold`
   * senden muss.
   */
  itemCountStored: number | null;
  goalThresholdStored: number | null;
  scope: ItemScope;
  /*
   * Tempo-Bonus wie die Combo (B-16, Entscheidung 8): "" heißt beim Anlegen „erbt den Vorschlag der Übung", beim
   * Bearbeiten „bleibt" (PATCH-`null`); 0 schaltet aus.
   */
  speedThresholdSeconds: string;
  speedBonusPoints: string;
  /*
   * Das Zeitfenster als drei Strings; alle drei leer heißt „kein eigenes Fenster" – dann gelten nur die
   * globalen Fenster des Servers. Das Formular stellt genau EIN Fenster ein, die Ablage ist eine Liste.
   */
  timeSlotStart: string;
  timeSlotEnd: string;
  timeSlotMultiplier: string;
  /*
   * Der Name des Fensters wird nicht abgefragt, aber mitgeführt: ein per API (KI-Creator) gesetztes
   * „Hausaufgaben" wäre nach einem beliebigen Positions-Edit sonst durch unseren Vorgabenamen ersetzt.
   */
  timeSlotName: string;
  /*
   * Die gespeicherte Liste im Wortlaut – aus zwei Gründen, die beide lautlos zuschlugen, weil das Formular
   * `timeSlots` bei JEDEM Speichern mitschickt (anders als `boxIntervalDays` & Co., die es weglässt):
   * 1. Der Server nimmt bis zu 24 Fenster, und API/KI-Creator setzen mehrere. Ohne die Liste ersetzte auch
   *    eine reine Punkte-Änderung sie durch das eine bearbeitete Fenster – Fenster 2..n waren weg.
   * 2. `<input type="time">` kennt keine Sekunden: ein gespeichertes „23:59:59.9999999" käme als „23:59"
   *    zurück und schrumpfte das Fenster beim Speichern um bis zu eine Minute.
   * `null` = die Position hat noch keine (Anlegen).
   */
  timeSlotStored: ScoringTimeSlot[] | null;
  /** B-1694: die Klassenarbeit, auf die die Position vorbereitet; `null` = keine, Pflicht ohne Ende. */
  sourceKlassenarbeitId: number | null;
  /** Der gespeicherte Bezug – nur, um „keine“ beim Bearbeiten als `clearSourceKlassenarbeit` zu senden (PATCH-`null` ließe ihn stehen). */
  sourceKlassenarbeitStored: number | null;
}

/** Die Daten für die Auswahl „Vorbereitung auf …“ (B-1694): alle Arbeiten des Kindes (B-1860) und das Fach des Plans. */
export interface VorbereitungsDaten { arbeiten: readonly KlassenarbeitResponse[]; subjectId: number | null }

/*
 * Die wählbaren Arbeiten (B-1694, Entscheidung 5): geplant, noch nicht geschrieben (ab heute im Lerntag) und im Fach des
 * Plans – wo beide eines tragen, wie es der Server prüft. Die schon gebundene Arbeit bleibt wählbar, auch wenn sie vorbei
 * ist, sonst zeigte die Auswahl beim Bearbeiten „keine“ und ein Speichern sähe aus wie ein Lösen.
 */
export function vorbereitungsAuswahl(daten: VorbereitungsDaten, gebunden: number | null, heute: string): KlassenarbeitResponse[] {
  return daten.arbeiten
    .filter((k) => k.id === gebunden || (k.status === "Planned" && k.scheduledDate > heute
      && (k.subjectId == null || daten.subjectId == null || k.subjectId === daten.subjectId)))
    .slice().sort((a, b) => a.scheduledDate.localeCompare(b.scheduledDate) || a.id - b.id);
}

/** Die Option einer Arbeit: Titel und Datum, damit zwei gleich benannte Arbeiten unterscheidbar sind. */
export const arbeitText = (k: Pick<KlassenarbeitResponse, "title" | "scheduledDate">) => `${k.title} am ${formatDate(k.scheduledDate)}`;

const NICHT_MEHR_GEPLANT: Partial<Record<KlassenarbeitResponse["status"], string>> = { Written: "geschrieben", Cancelled: "abgesagt" };

/**
 * Der Text einer Option. Eine gebundene Arbeit, die nicht mehr geplant ist (B-1860), sagt es, damit der Vater sieht,
 * warum dort keine neue Wahl entsteht.
 */
export function optionsText(k: Pick<KlassenarbeitResponse, "title" | "scheduledDate" | "status">): string {
  const zustand = NICHT_MEHR_GEPLANT[k.status];
  return zustand ? `${arbeitText(k)} (${zustand})` : arbeitText(k);
}

/** Die Anzeige an der Position (B-1694): bis wann sie Pflicht ist – nur, wo ein Ende gesetzt ist. */
export function pflichtBisText(pos: Pick<PositionResponse, "dutyUntil">): string | null {
  return pos.dutyUntil ? `Pflicht bis ${formatDate(pos.dutyUntil)}` : null;
}

/** Vorgabename, wenn das Fenster hier im Formular entsteht – der Server nutzt ihn nur zur Lesbarkeit. */
const TIME_SLOT_NAME = "Zeitfenster der Pflicht";

/** Obergrenze des Faktors – dieselbe Zahl bewacht der Server (`MaxMultiplier`). */
const MAX_MULTIPLIER = 10;

/** „13:00:00" → „13:00" – das Eingabefeld für Uhrzeiten arbeitet ohne Sekunden. */
const hhmm = (t: string) => t.slice(0, 5);

/** Trägt die Position ein eigenes Zeitfenster? (Alle drei Felder gefüllt.) */
const hasTimeSlot = (s: PositionSettings) =>
  s.timeSlotStart !== "" && s.timeSlotEnd !== "" && s.timeSlotMultiplier.trim() !== "";

/** Die gespeicherten Fenster jenseits des ersten: hier nicht bearbeitbar, aber unangetastet mitgeschrieben. */
const restSlots = (s: PositionSettings): ScoringTimeSlot[] => s.timeSlotStored?.slice(1) ?? [];

/*
 * „13:00" bleibt „13:00:00", solange die Anzeige den gespeicherten Wert nur gekürzt hat – nur ein wirklich
 * geänderter Wert überschreibt ihn. Sonst schnitte jedes Speichern die Sekunden ab (siehe `timeSlotStored`).
 */
const keptTime = (stored: string | undefined, shown: string) =>
  stored !== undefined && hhmm(stored) === shown ? stored : shown;

/*
 * Das Fenster in Vertragsform: das bearbeitete voran, dahinter die unberührten. `null` heißt „keins" und
 * leert die Liste beim Speichern – aber nur, wenn auch kein unberührtes mehr übrig ist.
 */
function timeSlotOf(s: PositionSettings): ScoringTimeSlot[] | null {
  const rest = restSlots(s);
  if (!hasTimeSlot(s)) return rest.length > 0 ? rest : null;
  const stored = s.timeSlotStored?.[0];
  return [{
    name: s.timeSlotName || TIME_SLOT_NAME,
    start: keptTime(stored?.start, s.timeSlotStart),
    end: keptTime(stored?.end, s.timeSlotEnd),
    multiplier: Number(s.timeSlotMultiplier),
  }, ...rest];
}

/** Dieselbe Grenze wie am Server (`MaxCompletionBonus`) – ohne sie käme die englische Server-Meldung an (B-652). */
export const MAX_COMPLETION_BONUS = 1000;
/** Dieselbe Grenze wie am Server (`TowerLevelsProblem`, B-852). */
export const MAX_TOWER_LEVELS = 5;

/** Was das Speichern einer Position vorab ablehnt – eine Stelle für beide Formulare (Hinzufügen, Bearbeiten). */
export function positionSettingsProblem(s: PositionSettings): string | null {
  // Ganzzahlig: der Vertrag nimmt `int`, eine Kommazahl käme als englischer Deserialisierungsfehler zurück.
  if (s.cadence === "UntilDone"
    && !(Number.isInteger(s.completionBonus) && s.completionBonus >= 0 && s.completionBonus <= MAX_COMPLETION_BONUS))
    return `Abschlussbonus: bitte eine ganze Zahl von 0 bis ${MAX_COMPLETION_BONUS}.`;
  if (!(Number.isInteger(s.towerLevelsPerTest) && s.towerLevelsPerTest >= 0 && s.towerLevelsPerTest <= MAX_TOWER_LEVELS))
    return `Level je Test: bitte eine ganze Zahl von 0 bis ${MAX_TOWER_LEVELS}.`;
  if (s.towerLevelsPerTest > 0 && s.requireTypedTest)
    return "Level je Test lässt sich nicht mit „nur getippte Tests“ verbinden: ein Level tippt nichts.";
  return timeSlotProblem(s);
}

/*
 * Warum das hier und nicht erst am Server scheitert: Halb gefüllt ist kein Fenster, sondern ein Versehen –
 * und „13 bis 13 Uhr" wäre ein Fenster, das nie zutrifft. Beides sähe nach „gespeichert" aus und würde
 * nichts tun. Der Server lehnt dieselben Fälle ab (validation_error); das hier ist die freundliche Fassung.
 */
export function timeSlotProblem(s: PositionSettings): string | null {
  const filled = [s.timeSlotStart, s.timeSlotEnd, s.timeSlotMultiplier.trim()].filter((v) => v !== "").length;
  if (filled === 0) return null;
  if (filled < 3) return "Zeitfenster: bitte von, bis und Faktor ausfüllen – oder alle drei leer lassen.";
  if (s.timeSlotStart >= s.timeSlotEnd) return "Zeitfenster: „von“ muss vor „bis“ liegen.";
  if (!(Number(s.timeSlotMultiplier) > 0)) return "Zeitfenster: der Faktor muss größer als 0 sein.";
  // Dieselbe Grenze wie am Server – ohne sie käme hier die englische Server-Meldung an.
  if (Number(s.timeSlotMultiplier) > MAX_MULTIPLIER) return `Zeitfenster: der Faktor darf höchstens ${MAX_MULTIPLIER} sein.`;
  return null;
}

/**
 * Womit das Punkte-Feld vorbelegt wird, wenn der Vater eine Übung anklickt (B-45).
 *
 * Gelesen wird `suggestedGoalPoints` – was eine Position **tatsächlich** erben würde. Der rohe
 * `rewardPoints` steht daneben und wird hier bewusst nicht angefasst: Die Grenze `(0, 200]` und der
 * Rückfall auf 20 sind eine Server-Regel (`GoalPointsPolicy`), und sie hier nachzurechnen hieße, dieselbe
 * Regel zweimal zu führen (B-192). Vorher las das Feld den rohen Wert – der Vater sah 100000 im Feld und
 * bekam beim Anlegen 20.
 *
 * `getippt` ist der Zustand, der vorher fehlte (B-191): Ohne ihn stand `current` für zweierlei zugleich –
 * „der Vater hat das getippt" und „die vorher angeklickte Übung hat das empfohlen" – und die zweite
 * Bedeutung trug den Wert von Übung A in Übung B, wo ihn niemand gesetzt hatte. Eine selbst getippte Zahl
 * bleibt jetzt **immer** stehen, nicht mehr nur bei einer schweigenden Übung.
 */
export function pointsFrom(
  ex: ExerciseSummary | undefined, current: number, getippt: boolean,
): number {
  if (getippt || !ex) return current;
  return ex.suggestedGoalPoints;
}

/**
 * Startwerte einer neuen Position.
 *
 * **Ohne Übung**, und das ist keine Nachlässigkeit: beim Aufbau des Formulars ist noch keine gewählt. Was
 * die Übung beiträgt, trägt der `onChange` der Trefferliste nach – vorher stand hier ein `ex`-Parameter,
 * den nie ein Aufrufer belegte, und ein Kommentar, der das Gegenteil behauptete.
 */
export function defaultSettings(): PositionSettings {
  return {
    cadence: "Daily", goalThreshold: "", itemCount: "", newItemsPerDay: "",
    orderStrategy: "WeakestFirst", pointsGoalMet: 20, penaltyCoins: 0,
    // Leer = Vorschlag der Übung übernehmen (siehe PositionSettings).
    newContentPoints: "", comboThreshold: "", comboBonusPoints: "",
    useLeitner: false, forgivingDemotion: false, accentLenient: true, remediation: false, completionBonus: 0, requireTypedTest: false, towerLevelsPerTest: 0,
    stage: "", stageStored: null, itemCountStored: null, goalThresholdStored: null, scope: "All", speedThresholdSeconds: "", speedBonusPoints: "",
    // Kein Fenster: eine Tageszeit ist eine Aussage über den Familienalltag, kein Vorschlag der Übung.
    timeSlotStart: "", timeSlotEnd: "", timeSlotMultiplier: "", timeSlotName: "", timeSlotStored: null,
    sourceKlassenarbeitId: null, sourceKlassenarbeitStored: null,
  };
}

/** Der gespeicherte Stand einer Position als Formular-Zustand. */
export function settingsFrom(pos: PositionResponse): PositionSettings {
  return {
    cadence: pos.cadence,
    goalThreshold: pos.goalThreshold?.toString() ?? "",
    itemCount: pos.itemCount?.toString() ?? "",
    newItemsPerDay: pos.newItemsPerDay > 0 ? pos.newItemsPerDay.toString() : "",
    orderStrategy: pos.orderStrategy,
    pointsGoalMet: pos.pointsGoalMet,
    penaltyCoins: pos.penaltyCoins,
    // Am gespeicherten Stand ist die Erbschaft längst aufgelöst – hier stehen konkrete Zahlen.
    newContentPoints: pos.newContentPoints.toString(),
    comboThreshold: pos.comboThreshold.toString(),
    comboBonusPoints: pos.comboBonusPoints.toString(),
    useLeitner: pos.useLeitner,
    forgivingDemotion: pos.forgivingDemotion ?? false,
    accentLenient: pos.accentLenient ?? true,
    remediation: pos.remediation ?? false,
    completionBonus: pos.completionBonus ?? 0,
    requireTypedTest: pos.requireTypedTest,
    towerLevelsPerTest: pos.towerLevelsPerTest ?? 0,
    stage: pos.stage?.toString() ?? "",
    stageStored: pos.stage ?? null,
    itemCountStored: pos.itemCount ?? null,
    goalThresholdStored: pos.goalThreshold ?? null,
    scope: pos.scope,
    speedThresholdSeconds: pos.speedThresholdSeconds.toString(),
    speedBonusPoints: pos.speedBonusPoints.toString(),
    // Bearbeitet wird nur das erste Fenster; die ganze Liste reist mit, damit das Speichern die übrigen
    // nicht verwirft und die Sekunden nicht abschneidet (siehe `timeSlotStored`).
    timeSlotStart: hhmm(pos.timeSlots?.[0]?.start ?? ""),
    timeSlotEnd: hhmm(pos.timeSlots?.[0]?.end ?? ""),
    timeSlotMultiplier: pos.timeSlots?.[0]?.multiplier?.toString() ?? "",
    timeSlotName: pos.timeSlots?.[0]?.name ?? "",
    timeSlotStored: pos.timeSlots ?? null,
    sourceKlassenarbeitId: pos.sourceKlassenarbeitId ?? null,
    sourceKlassenarbeitStored: pos.sourceKlassenarbeitId ?? null,
  };
}

/*
 * Dosis und Leitner-Kasten gehören zusammen (B-04): der Server lehnt eine Dosis ohne Kasten ab. Darum zieht eine
 * eingetragene Dosis das Häkchen mit, und ein abgewähltes Häkchen leert die Dosis – statt einen Stand zu bauen,
 * den erst das Speichern als Fehler meldet.
 */
export const withDose = (s: PositionSettings, dose: string): PositionSettings =>
  ({ ...s, newItemsPerDay: dose, useLeitner: s.useLeitner || Number(dose) > 0 });
export const withLeitner = (s: PositionSettings, useLeitner: boolean): PositionSettings =>
  ({ ...s, useLeitner, newItemsPerDay: useLeitner ? s.newItemsPerDay : "" });

/** Leeres Feld = `null` = „Standard bzw. Vorschlag der Übung übernehmen". */
const numOrNull = (v: string): number | null => (v.trim() === "" ? null : Number(v));

/*
 * Formular-Zustand in die Vertragsform (leere Felder werden zu `null` = Standard).
 *
 * Die Rückgabe ist ANNOTIERT, und das ist der Punkt: TypeScript prüft überzählige Eigenschaften nicht über
 * einen Spread. Ohne die Annotation fiele ein Tippfehler im Feldnamen erst zur Laufzeit als
 * `400 unknown_field` auf – hier fällt er im Typecheck.
 */
export function settingsToDto(s: PositionSettings): Omit<CreatePositionDto, "exerciseId"> {
  return {
    cadence: s.cadence,
    goalThreshold: s.goalThreshold.trim() === "" ? null : Number(s.goalThreshold),
    itemCount: s.itemCount.trim() === "" ? null : Number(s.itemCount),
    // Immer eine Zahl: im PATCH hieße `null` „nicht angegeben", und ein geleertes Feld ließe die alte Dosis stehen.
    newItemsPerDay: s.newItemsPerDay.trim() === "" ? 0 : Number(s.newItemsPerDay),
    orderStrategy: s.orderStrategy,
    pointsGoalMet: s.pointsGoalMet,
    penaltyCoins: s.penaltyCoins,
    newContentPoints: numOrNull(s.newContentPoints),
    comboThreshold: numOrNull(s.comboThreshold),
    comboBonusPoints: numOrNull(s.comboBonusPoints),
    useLeitner: s.useLeitner,
    forgivingDemotion: s.forgivingDemotion,
    accentLenient: s.accentLenient,
    remediation: s.remediation,
    // B-652: der Bonus zahlt nur bei „bis erledigt“; bei anderem Rhythmus ist das Feld verborgen, und ein verborgener
    // Wert würde unsichtbar gespeichert. Gespeichert wird, was zu sehen ist.
    completionBonus: s.cadence === "UntilDone" ? s.completionBonus : 0,
    requireTypedTest: s.requireTypedTest,
    towerLevelsPerTest: s.towerLevelsPerTest,
    stage: numOrNull(s.stage),
    scope: s.scope,
    speedThresholdSeconds: numOrNull(s.speedThresholdSeconds),
    speedBonusPoints: numOrNull(s.speedBonusPoints),
    timeSlots: timeSlotOf(s),
    sourceKlassenarbeitId: s.sourceKlassenarbeitId,
  };
}

/*
 * Beim Ändern braucht das geleerte Fenster einen ausdrücklichen Schalter: `null` heißt im Vertrag „nicht
 * angegeben" (der alte Wert bliebe stehen), und dann meldete das Formular „Gespeichert." während weiter
 * verdoppelt wird. Nur der PATCH kennt den Schalter – `CreatePositionDto` hat ihn nicht, und ein unbekanntes
 * Feld lehnt der Server mit `unknown_field` ab.
 */
export function settingsToUpdateDto(s: PositionSettings): UpdatePositionDto {
  return {
    ...settingsToDto(s),
    clearTimeSlots: timeSlotOf(s) === null,
    // B-16: dieselbe Lage bei der Stufe – „Standard der Übung" ist `null`, und das ließe die gespeicherte stehen.
    clearStage: s.stage === "" && s.stageStored !== null,
    // B-547: geleerte Felder kommen nur über den Schalter auf „alle Inhalte" bzw. „Standard" zurück.
    clearItemCount: s.itemCount.trim() === "" && s.itemCountStored !== null,
    clearGoalThreshold: s.goalThreshold.trim() === "" && s.goalThresholdStored !== null,
    // B-1694: „keine“ löst den Bezug nur über den Schalter.
    clearSourceKlassenarbeit: s.sourceKlassenarbeitId === null && s.sourceKlassenarbeitStored !== null,
  };
}

/**
 * Die Felder selbst. Präsentational: den Zustand hält der Aufrufer (Anlegen bzw. Zeile im Edit-Modus).
 *
 * `stages` sind die Manifest-Stufen des Übungstyps (B-16) – leer heißt: der Typ kennt keine Stufenwahl (oder das Manifest
 * lädt noch), und dann gibt es kein Stufen-Feld. Keine Liste im Frontend – alle Stufenfelder lesen das Manifest (B-599).
 */
/** B-635: Kann eine Position dieses Typs als Nacharbeit laufen? Das sagt das Manifest, keine Liste hier. */
function kannNacharbeit(types: ReturnType<typeof useExerciseTypes>, type: string): boolean {
  return types.byType.get(type)?.capabilities.includes("remediation") ?? false;
}

function PositionFields({ value, onChange, stages, nacharbeit = false, staged = false, vorbereitung }: {
  value: PositionSettings; onChange: (next: PositionSettings) => void; stages: readonly ExercisePreviewStage[];
  /** B-1694: die Arbeiten für „Vorbereitung auf …“; ohne sie (noch nicht geladen, kein Plan-Kontext) kein Feld. */
  vorbereitung?: VorbereitungsDaten;
  /** B-635: Der Typ kann leichter geschaltet werden (Manifest-Fähigkeit „remediation“) – nur dann gibt es den Schalter. */
  nacharbeit?: boolean;
  /** B-841: Die Position steht auf einem Aufbau-Weg – kein Tages- oder Wochenziel. */
  staged?: boolean;
}) {
  const uid = useId();
  const up = <K extends keyof PositionSettings>(k: K, v: PositionSettings[K]) => onChange({ ...value, [k]: v });
  /*
   * Der Zustand des Aufklapp-Blocks liegt hier und nicht am Wert: `open={hasTimeSlot(value)}` würde den Block
   * beim ersten Tippen wieder zuklappen, weil das erste gefüllte Feld noch kein vollständiges Fenster ist.
   * Offen startet er nur, wenn schon eines gespeichert ist.
   */
  const [slotOpen, setSlotOpen] = useState(() => hasTimeSlot(value));
  const auswahl = vorbereitung ? vorbereitungsAuswahl(vorbereitung, value.sourceKlassenarbeitId, heuteImLerntag()) : [];

  return (
    <div className="row" style={{ gap: 12, alignItems: "flex-end", flexWrap: "wrap" }}>
      <div className="field" style={{ maxWidth: 180 }}>
        <FieldLabel htmlFor={`${uid}-cadence`} topic="cadence">Ziel-Rhythmus</FieldLabel>
        <select id={`${uid}-cadence`} aria-label="Ziel-Rhythmus" value={value.cadence}
          onChange={(e) => up("cadence", e.target.value as GoalCadence)}>
          {cadencesFor(value.remediation, staged).map((c) => <option key={c} value={c}>{CADENCE_LABEL[c]}</option>)}
        </select>
      </div>
      {vorbereitung && (
        <div className="field" style={{ maxWidth: 260 }}>
          <FieldLabel htmlFor={`${uid}-vorbereitung`} topic="vorbereitungAuf">Vorbereitung auf …</FieldLabel>
          <select id={`${uid}-vorbereitung`} aria-label="Vorbereitung auf Klassenarbeit"
            value={value.sourceKlassenarbeitId ?? ""}
            onChange={(e) => up("sourceKlassenarbeitId", e.target.value === "" ? null : Number(e.target.value))}>
            <option value="">keine – Pflicht ohne Ende</option>
            {auswahl.map((k) => <option key={k.id} value={k.id}>{optionsText(k)}</option>)}
          </select>
        </div>
      )}
      {/* Der Server wertet die Schwelle als Bestehens-Prozentsatz des Abschlusstests aus (Standard 80). */}
      <div className="field" style={{ maxWidth: 140 }}>
        <FieldLabel htmlFor={`${uid}-pass`} topic="goalThreshold">Bestehen ab %</FieldLabel>
        <input id={`${uid}-pass`} aria-label="Bestehen ab Prozent" type="number" min={1} max={100}
          placeholder="80" value={value.goalThreshold} onChange={(e) => up("goalThreshold", e.target.value)} />
      </div>
      <div className="field" style={{ maxWidth: 130 }}>
        <FieldLabel htmlFor={`${uid}-count`} topic="itemCount">Inhalte</FieldLabel>
        <input id={`${uid}-count`} aria-label="Anzahl Inhalte" type="number" min={1} placeholder="alle"
          value={value.itemCount} onChange={(e) => up("itemCount", e.target.value)} />
      </div>
      <div className="field" style={{ maxWidth: 150 }}>
        <FieldLabel htmlFor={`${uid}-dose`} topic="newItemsPerDay">Neue Inhalte je Tag</FieldLabel>
        <input id={`${uid}-dose`} type="number" min={0} max={200} placeholder="alle sofort"
          value={value.newItemsPerDay}
          onChange={(e) => onChange(withDose(value, e.target.value))} />
      </div>
      <div className="field" style={{ maxWidth: 180 }}>
        <FieldLabel htmlFor={`${uid}-order`} topic="orderStrategy">Reihenfolge</FieldLabel>
        <select id={`${uid}-order`} aria-label="Reihenfolge" value={value.orderStrategy}
          onChange={(e) => up("orderStrategy", e.target.value as PracticeOrder)}>
          {ORDERS.map((o) => <option key={o} value={o}>{ORDER_LABEL[o]}</option>)}
        </select>
      </div>
      <div className="field" style={{ maxWidth: 180 }}>
        <FieldLabel htmlFor={`${uid}-scope`} topic="scope">Inhalte-Auswahl</FieldLabel>
        <select id={`${uid}-scope`} aria-label="Inhalte-Auswahl" value={value.scope}
          onChange={(e) => up("scope", e.target.value as ItemScope)}>
          {SCOPES.map((o) => <option key={o} value={o}>{SCOPE_LABEL[o]}</option>)}
        </select>
      </div>
      {stages.length > 0 && (
        <div className="field" style={{ maxWidth: 220 }}>
          <FieldLabel htmlFor={`${uid}-stage`} topic="stage">Stufe</FieldLabel>
          <select id={`${uid}-stage`} aria-label="Stufe" value={value.stage}
            onChange={(e) => up("stage", e.target.value)}>
            <option value="">{STAGE_DEFAULT_LABEL}</option>
            {stages.map((o) => <option key={o.value} value={String(o.value)}>{o.label}</option>)}
          </select>
        </div>
      )}
      {/* B-657: auch eine Position ohne Pflicht zahlt fürs Üben – nur Ziel-Punkte und Malus hängen an einer Pflicht. */}
      {value.cadence !== "None" && (
        <>
        <div className="field" style={{ maxWidth: 140 }}>
          <FieldLabel htmlFor={`${uid}-points`} topic="pointsGoalMet">Punkte (Ziel erreicht)</FieldLabel>
          <input id={`${uid}-points`} aria-label="Punkte bei erreichtem Ziel" type="number" min={0}
            value={value.pointsGoalMet} onChange={(e) => up("pointsGoalMet", Number(e.target.value))} />
        </div>
        {/* Der „Stick": verpasste Pflicht kostet Münzen. 0 = reine Belohnung; Schulden sind erlaubt. */}
        <div className="field" style={{ maxWidth: 150 }}>
          <FieldLabel htmlFor={`${uid}-penalty`} topic="penaltyCoins">Münz-Malus (versäumt)</FieldLabel>
          <input id={`${uid}-penalty`} aria-label="Münz-Malus bei gerissener Pflicht" type="number" min={0}
            value={value.penaltyCoins} onChange={(e) => up("penaltyCoins", Number(e.target.value))} />
        </div>
        {value.cadence === "UntilDone" && (
          <div className="field" style={{ maxWidth: 150 }}>
            <FieldLabel htmlFor={`${uid}-completion`} topic="completionBonus">Abschlussbonus <span aria-hidden="true">🪙</span></FieldLabel>
            <input id={`${uid}-completion`} type="number" min={0} max={MAX_COMPLETION_BONUS}
              value={value.completionBonus} onChange={(e) => up("completionBonus", Number(e.target.value))} />
          </div>
        )}
        </>
      )}
        {/* Leer lassen = Bonus-Vorschlag der Übung übernehmen (Platzhalter „erbt"). */}
        <div className="field" style={{ maxWidth: 130 }}>
          <FieldLabel htmlFor={`${uid}-new`} topic="newContentPoints">Punkte neuer Inhalt</FieldLabel>
          <input id={`${uid}-new`} aria-label="Punkte für neuen Inhalt" type="number" min={0} placeholder="erbt"
            value={value.newContentPoints} onChange={(e) => up("newContentPoints", e.target.value)} />
        </div>
        <div className="field" style={{ maxWidth: 150 }}>
          <FieldLabel htmlFor={`${uid}-combo-n`} topic="comboThreshold">Combo alle … Treffer</FieldLabel>
          <input id={`${uid}-combo-n`} aria-label="Combo-Schwelle" type="number" min={0} placeholder="erbt"
            value={value.comboThreshold} onChange={(e) => up("comboThreshold", e.target.value)} />
        </div>
        <div className="field" style={{ maxWidth: 140 }}>
          <FieldLabel htmlFor={`${uid}-combo-p`} topic="comboBonusPoints">Combo-Bonuspunkte</FieldLabel>
          <input id={`${uid}-combo-p`} aria-label="Combo-Bonuspunkte" type="number" min={0} placeholder="erbt"
            value={value.comboBonusPoints} onChange={(e) => up("comboBonusPoints", e.target.value)} />
        </div>
        <div className="field" style={{ maxWidth: 150 }}>
          <FieldLabel htmlFor={`${uid}-speed-s`} topic="speedThresholdSeconds">Tempo bis … Sek.</FieldLabel>
          <input id={`${uid}-speed-s`} aria-label="Tempo-Schwelle in Sekunden" type="number" min={0} placeholder="erbt"
            value={value.speedThresholdSeconds} onChange={(e) => up("speedThresholdSeconds", e.target.value)} />
        </div>
        <div className="field" style={{ maxWidth: 140 }}>
          <FieldLabel htmlFor={`${uid}-speed-p`} topic="speedBonusPoints">Tempo-Bonuspunkte</FieldLabel>
          <input id={`${uid}-speed-p`} aria-label="Tempo-Bonuspunkte" type="number" min={0} placeholder="erbt"
            value={value.speedBonusPoints} onChange={(e) => up("speedBonusPoints", e.target.value)} />
        </div>
      <span className="label-row">
        <label className="checkline">
          <input type="checkbox" checked={value.useLeitner}
            onChange={(e) => onChange(withLeitner(value, e.target.checked))} /> Leitner-Kasten
        </label>
        <InfoHint topic="useLeitner" />
      </span>
      {/* Nur mit Leitner sinnvoll (B-219): ausgegraut statt versteckt, damit der Zusammenhang sichtbar bleibt. */}
      <span className="label-row">
        <label className="checkline">
          <input type="checkbox" checked={value.forgivingDemotion} disabled={!value.useLeitner}
            onChange={(e) => up("forgivingDemotion", e.target.checked)} /> Ausrutscher verzeihen
        </label>
        <InfoHint topic="forgivingDemotion" />
      </span>
      <span className="label-row">
        <label className="checkline">
          <input type="checkbox" checked={value.accentLenient}
            onChange={(e) => up("accentLenient", e.target.checked)} /> Akzentfehler halb werten
        </label>
        <InfoHint topic="accentLenient" />
      </span>
      <span className="label-row">
        <label className="checkline">
          <input type="checkbox" checked={value.requireTypedTest} onChange={(e) => up("requireTypedTest", e.target.checked)} /> nur getippte Tests
        </label>
        <InfoHint topic="requireTypedTest" />
      </span>
      <div className="field" style={{ maxWidth: 150 }}>
        <FieldLabel htmlFor={`${uid}-tower-levels`} topic="towerLevelsPerTest">Level je Test <span aria-hidden="true">🏰</span></FieldLabel>
        <input id={`${uid}-tower-levels`} type="number" min={0} max={MAX_TOWER_LEVELS} value={value.towerLevelsPerTest}
          onChange={(e) => up("towerLevelsPerTest", Number(e.target.value))} />
      </div>
      {/* Ein schon gesetzter Schalter bleibt sichtbar, auch wenn das Manifest noch lädt – sonst ließe er sich nicht abschalten. */}
      {(nacharbeit || value.remediation) && (
        <span className="label-row">
          <label className="checkline">
            <input type="checkbox" checked={value.remediation}
              onChange={(e) => onChange(withRemediation(value, e.target.checked, staged))} /> Nacharbeit
          </label>
          <InfoHint topic="remediation" />
        </span>
      )}
      {/* Eingeklappt, damit die Felder nicht ein zwölftes Mal in die Zeile drängen – die meisten Pflichten
          brauchen kein eigenes Fenster. */}
      <details open={slotOpen} onToggle={(e) => setSlotOpen((e.currentTarget as HTMLDetailsElement).open)}
        style={{ width: "100%" }}>
        {/* Die Zusammenfassung nennt auch den halb gefüllten Zustand: „keins" wäre dort eine Lüge, und die
            Fehlermeldung verlangte dann Felder, die zugeklappt niemand sieht. */}
        <summary style={{ cursor: "pointer" }}>
          Zeitfenster (Punkte-Faktor)
          <span className="muted">
            {" · "}
            {hasTimeSlot(value) ? `${value.timeSlotStart}–${value.timeSlotEnd} ×${value.timeSlotMultiplier}`
              : timeSlotProblem(value) ? "unvollständig" : "keins"}
            {/* Die weiteren Fenster gehören in die Zusammenfassung: „13:00–15:00 ×2" allein läse sich als
                „das ist alles", und der Vater stellte einen Faktor ein, den ein späteres Fenster überstimmt. */}
            {restSlots(value).length > 0 ? ` (+${restSlots(value).length} weitere)` : ""}
          </span>
        </summary>
        <div className="row" style={{ gap: 12, alignItems: "flex-end", flexWrap: "wrap", marginTop: 8 }}>
          <div className="field" style={{ maxWidth: 150 }}>
            <FieldLabel htmlFor={`${uid}-slot-from`} topic="positionTimeSlot">von</FieldLabel>
            <input id={`${uid}-slot-from`} aria-label="Zeitfenster von" type="time"
              value={value.timeSlotStart} onChange={(e) => up("timeSlotStart", e.target.value)} />
          </div>
          <div className="field" style={{ maxWidth: 150 }}>
            <label htmlFor={`${uid}-slot-to`}>bis</label>
            <input id={`${uid}-slot-to`} aria-label="Zeitfenster bis" type="time"
              value={value.timeSlotEnd} onChange={(e) => up("timeSlotEnd", e.target.value)} />
          </div>
          <div className="field" style={{ maxWidth: 130 }}>
            <label htmlFor={`${uid}-slot-factor`}>Faktor</label>
            {/* `step="any"` statt einer Schrittweite: mit `step={0.1}` wies der Browser im Anlegen-Formular
                (ein `<form>`) „1,25" ab, während dieselbe Zahl beim Bearbeiten durchging – ein Wert, der je
                Maske gültig oder ungültig ist. Die Regel steht in `timeSlotProblem` und am Server. */}
            <input id={`${uid}-slot-factor`} aria-label="Zeitfenster-Faktor" type="number" min={0} max={MAX_MULTIPLIER} step="any"
              placeholder="z. B. 2" value={value.timeSlotMultiplier}
              onChange={(e) => up("timeSlotMultiplier", e.target.value)} />
          </div>
          {restSlots(value).length > 0 && (
            <p className="muted" style={{ width: "100%", margin: 0 }}>
              Diese Position hat {restSlots(value).length} weitere Zeitfenster (per API gesetzt). Sie bleiben beim
              Speichern erhalten – hier bearbeitest du nur das erste.
            </p>
          )}
        </div>
      </details>
    </div>
  );
}

/** Katalog-Übung über eine Filterleiste finden und als Position hinzufügen (übrige Werte erbt die Position). */
function AddPosition({ planId, onAdded, vorbereitung }: { planId: number; onAdded: () => void; vorbereitung?: VorbereitungsDaten }) {
  /*
   * Eine eigene Aktion samt Banner am Absende-Knopf: die Rückmeldung landet dort, wo gehandelt wurde. Mit der
   * geteilten Aktion der Zeilen stand „hinzugefügt" bzw. ein 409 über der Tabelle – in einem langen Plan außer Sicht,
   * und vom Knopf aus sah das Hinzufügen aus wie „nichts passiert".
   */
  const action = useAction();
  const subjects = useAsync<SubjectResponse[]>(() => api.subjects(), []);
  const types = useExerciseTypes();
  const typeLabel = types.label;
  const umfang = types.umfang;
  // B-424: die Übung, die der Vater gerade ausprobiert (Testmodus, nebenwirkungsfrei) – die Wahl bleibt davon unberührt.
  const [vorschau, setVorschau] = useState<{ id: number; title: string } | null>(null);
  const [filter, setFilter] = useState<ExerciseFilter>({});
  // B-270: gute Übungen dort finden, wo man sie auswählt. Nur zwei Reihenfolgen – die Katalog-Ordnung (Server-Vorgabe)
  // und „beste zuerst"; unbewertete stehen dabei hinten (Server-Regel aus B-12). Eine Richtung zum Umdrehen braucht es
  // hier nicht: wer die schlechtesten sucht, stellt keinen Plan zusammen.
  const [besteZuerst, setBesteZuerst] = useState(false);
  // Die Gesamtzahl wird mitgeführt: der Server liefert nur eine Seite, und eine still gekappte
  // Auswahlliste liest sich wie „mehr gibt es nicht".
  /*
   * Die Suchkriterien **einmal**, für zwei Verwendungen: als Abhängigkeiten der Abfrage und – gebündelt –
   * als Schlüssel, an dem hängt, ob die gezeigten Zeilen noch zum eingestellten Filter gehören. Zwei
   * handgepflegte Listen derselben acht Felder müssten übereinstimmen, und ein achtes Feld würde an
   * genau einer von beiden vergessen — dann ginge die Sperre nicht mehr auf oder gar nicht mehr an, ohne
   * dass es jemand sähe. Der Zwilling hat aus demselben Grund eine Quelle (`wizardSearchParams`).
   *
   * Normalisiert (`trim`, leer → `undefined`): Der Server trimmt die Freitextsuche selbst, ein Leerschlag
   * am Ende ist also dieselbe Suche mit derselben Antwort — er darf weder eine Abfrage auslösen noch die
   * Auswahl verwerfen.
   */
  const kriterien = planbauKriterien(filter, besteZuerst);
  const exercises = useAsync<Paged<ExerciseSummary>>(
    () => api.searchExercises(besteZuerst ? { ...filter, sort: "rating", dir: "desc" } : filter), kriterien);
  const [exerciseId, setExerciseId] = useState<number | "">("");
  const [auswahlHinweis, setAuswahlHinweis] = useState<string | null>(null);
  // Eigene Id-Wurzel: Der Grund für die gesperrte Liste braucht eine stabile Id, damit die Radiogruppe
  // ihn per `aria-describedby` dauerhaft benennen kann.
  const uid = useId();
  /*
   * Ab hier dieselbe Regel wie im Assistenten (B-169, `VaterWizard.tsx`) — diese Fläche ist sein Zwilling:
   * dieselbe Filterleiste, dieselben `ExerciseSummary`-Zeilen, dieselbe geblätterte Suche. Dort steht sie
   * seit B-169, hier fehlte sie (B-167).
   *
   * Ob die gezeigten Zeilen zu den eingestellten Kriterien gehören, sagt `exercises.stale` (B-164) – nicht `loading`:
   * das zöge „Kriterien geändert" und „dieselben Kriterien neu geladen" zusammen und deckte den **Fehlerzweig** nicht
   * (scheitert die neue Abfrage, fällt `loading` zurück, während die alten Zeilen stehen bleiben). Die Kriterien gehen
   * normalisiert in den Hook, darum ist „abc " dieselbe Suche wie „abc".
   */
  // B-540: der Auswahl-Schlüssel ohne Sortierung – ein Umsortieren ist dieselbe Suche und darf die Auswahl nicht leeren.
  const filterKey = planbauAuswahlSchluessel(filter);
  /** Der Schlüssel, für den die aktuelle Auswahl gilt – nach dem Effekt immer der aktuelle. */
  const geltenderFilterKey = useRef(filterKey);
  const zeilenVeraltet = exercises.stale;
  useEffect(() => {
    /*
     * Die Auswahl überlebte den Filterwechsel: Ihre Markierung verschwand mit der Zeile, `exerciseId`
     * blieb — und der Absende-Knopf blieb damit bedienbar. Der Vater legte so eine Position auf eine
     * Übung an, die er gar nicht mehr sah (B-167; das einzige Symptom mit Schreibwirkung).
     *
     * Dieselbe Funktion wie im Assistenten (B-161). Sie ist auf eine Liste geschnitten; eine
     * Einzelauswahl ist eine Liste mit höchstens einem Element. Stumm zu leeren wäre die andere Falle
     * (B-116) — darum der Hinweis.
     */
    const folge = auswahlNachFilterwechsel(
      exerciseId === "" ? [] : [exerciseId], geltenderFilterKey.current, filterKey);
    if (!folge) return;
    geltenderFilterKey.current = filterKey;
    // Die Rückgabe der geteilten Regel auswerten statt hart zu leeren: verfeinert sie ihre Antwort je
    // („behalte, was noch in der Liste steht"), zieht diese Aufrufstelle mit, statt still zurückzubleiben.
    setExerciseId(folge.selected[0] ?? "");
    // Nur überschreiben, wenn es etwas zu melden gibt: ein zweiter Tastendruck im Suchfeld hat nichts
    // mehr zu verlieren und darf die Meldung des ersten nicht wegwischen.
    if (folge.hinweis) setAuswahlHinweis(folge.hinweis);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterKey]);
  /*
   * B-540: nach jeder frisch geladenen Seite **derselben** Suche (Umsortieren, „Erneut suchen") bleibt die Auswahl nur,
   * wenn die Übung noch in der Liste steht – sonst zeigte sie auf eine unsichtbare Übung (B-167). Erst wenn die Daten zum
   * eingestellten Stand gehören (`!stale`), sonst prüfte der Effekt gegen die alte Seite. Nach einem Filterwechsel ist die
   * Auswahl schon leer; dann tut er nichts.
   */
  useEffect(() => {
    if (exercises.stale || !exercises.data || exerciseId === "") return;
    const folge = auswahlNachUmsortieren([exerciseId], exercises.data.items.map((x) => x.id));
    if (!folge.hinweis) return;
    setExerciseId(folge.selected[0] ?? "");
    setAuswahlHinweis(folge.hinweis);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [exercises.data, exercises.stale]);
  const [settings, setSettings] = useState<PositionSettings>(defaultSettings());
  /*
   * Hat der Vater die Zielpunkte SELBST gesagt? (B-191)
   *
   * Ohne diesen Zustand steht die Zahl im Feld für zweierlei – seine Eingabe und die Empfehlung der
   * zuletzt angeklickten Übung – und beim nächsten Übungswechsel gewinnt die falsche Lesart: Übung A
   * (100) gefolgt von Übung B (ohne Empfehlung) ergab eine Position mit 100 Münzen Zielbelohnung, die
   * weder B vorschlägt noch jemand getippt hat.
   *
   * Er liegt hier und nicht in `PositionSettings`: Das ist Bedien-, kein Positionszustand – er darf
   * `settingsToDto` nicht erreichen, und die Zeile im Bearbeiten-Modus braucht ihn gar nicht (dort ist
   * jeder Wert bereits eine gespeicherte Aussage).
   */
  const [punkteGetippt, setPunkteGetippt] = useState(false);
  // B-841: die Start-Stufe auf dem Aufbau-Weg der gewählten Übung; "" = ohne Weg. Gehört zur Übung und fällt mit ihr.
  const [startLevel, setStartLevel] = useState<number | "">("");
  // Das Ziel, das die Start-Stufe verdrängt hat – es kommt zurück, wenn der Weg wegfällt (`withStaged`).
  const [verdraengt, setVerdraengt] = useState<GoalCadence | null>(null);
  function stufeSetzen(next: number | "") {
    setStartLevel(next);
    const r = withStaged(settings, next !== "", verdraengt);
    setSettings(r.settings);
    setVerdraengt(r.verdraengt);
  }

  /*
   * B-596: die Übung, für die der Server eine kurze Vokabelliste abgewiesen hat. Erst dann fragt das Panel zurück
   * („Trotzdem zuweisen“) und schickt `allowShortList` – die Regel selbst bleibt beim Server. Erkannt am Code
   * `vocabulary_list_too_short` (B-1452), nicht an der Wortzahl der Zeile: eine kurze Liste, die aus einem anderen Grund
   * scheitert, bekäme sonst eine Rückfrage, deren zweiter Versuch am selben anderen Grund scheitert. An die Übung
   * gebunden: wählt der Vater eine andere, gilt die Rückfrage nicht mehr.
   */
  const [kurzeListeFuer, setKurzeListeFuer] = useState<number | null>(null);
  const kurzeListeHinweisId = useId();

  async function add(e: React.FormEvent) {
    e.preventDefault();
    await zuweisen(false);
  }

  async function zuweisen(allowShortList: boolean) {
    if (exerciseId === "") { action.fail("Bitte eine Übung aus der Liste wählen."); return; }
    const settingsProblem = positionSettingsProblem(settings);
    if (settingsProblem) { action.fail(settingsProblem); return; }
    const dto: CreatePositionDto = {
      exerciseId: Number(exerciseId), ...settingsToDto(settings),
      ...(startLevel === "" ? {} : { currentBuildLevel: startLevel }),
      ...(allowShortList ? { allowShortList: true } : {}),
    };
    // Nur die Ablehnung „Liste zu kurz“ öffnet die Rückfrage; jeder andere Fehler schließt sie wieder – sonst böte sie
    // nach einer falschen Stufe einen zweiten Versuch an, der am selben Grund scheitert. Ein zweiter Klick, den die Sperre
    // in `useAction` schluckt, lässt sie stehen (`lief` bleibt falsch).
    let lief = false;
    let zuKurz = false;
    const ok = await action.run(async () => {
      lief = true;
      try {
        return await api.addPosition(planId, dto);
      } catch (err) {
        zuKurz = err instanceof ApiError && err.code === "vocabulary_list_too_short";
        throw err;
      }
    }, "Übung als Position hinzugefügt.");
    if (!ok) {
      if (lief) setKurzeListeFuer(zuKurz && !allowShortList ? Number(exerciseId) : null);
      return;
    }
    setKurzeListeFuer(null);
    setExerciseId("");
    setStartLevel("");
    setVerdraengt(null);
    /*
     * Mit der Position endet auch die Aussage, die zu ihr gehoerte (Reviewer-Fund). Ohne dieses
     * Zuruecksetzen belegte KEINE weitere Uebung mehr vor: Position 2..n truegen die Zahl, die der Vater
     * fuer Position 1 getippt hat. Das widerspricht B-45s Akzeptanzkriterium 4 und der ausgelieferten
     * Feldhilfe ("Beim Hinzufuegen einer Uebung steht hier deren Empfehlung") - und es waere ein
     * Rueckschritt gegenueber dem Stand vor B-191, wo die Empfehlung der neuen Uebung gewann.
     */
    setPunkteGetippt(false);
    onAdded();
  }

  const results = exercises.data?.items ?? [];
  // Die gewählte Übung – ihr Typ bestimmt die Stufen im Formular (B-16).
  const gewaehlt = results.find((ex) => ex.id === exerciseId);
  // Der letzte Fehler überlebt den Start der Wiederholung (B-216) – wie im Zwilling (`VaterWizard.tsx`), und
  // nur die: unter einem anderen `filterKey` läuft eine andere Suche, nicht dieselbe noch einmal (B-227).
  const sucheGescheitert = useGemerkterFehler(exercises.error, exercises.loading, filterKey);
  // Ein gesperrter Knopf verliert in Chromium den Fokus – darum wandert er beim Klick auf den Kasten
  // (Begründung in `ListenAusfall.tsx`).
  const fehlerKasten = useRef<HTMLDivElement>(null);

  return (
    <>
    <form className="card" onSubmit={add} style={{ display: "flex", flexDirection: "column", gap: 10 }}>
      {/* Umfangreiche Filterleiste statt flachem Pulldown: Fach/Reihe/Unit/Klasse/Schulart/Typ/Art/Freitext. */}
      <ListenAusfall was="Die Fächer" fehler={subjects.error} laedt={subjects.loading} onRetry={subjects.reload} />
      <ExerciseFilterBar value={filter} onChange={setFilter} subjects={subjects.data ?? []} />

      <div className="field">
        {/* Die Zahl gehört zu einer Abfrage, nicht zu einem Bildschirm: Solange die Zeilen zum vorigen
            Filter gehören, wäre „(N Treffer)" die Zahl von vorhin — eine Aussage über einen Filter, der
            gar nicht mehr eingestellt ist. Dieselbe Wahrheit trägt auch die Sperre der Radios. */}
        <label>Übung aus dem Katalog{" "}
          <span className="muted">
            {sucheGescheitert ? "(Suche gescheitert)" : zeilenVeraltet ? "(Suche läuft…)" : `(${results.length} Treffer)`}
          </span>
        </label>
        <div className="row" style={{ gap: 6, alignItems: "center", margin: "4px 0" }}>
          <label className="muted" htmlFor={`${uid}-reihenfolge`} style={{ fontSize: 12 }}>Trefferliste sortieren</label>
          <select id={`${uid}-reihenfolge`} value={besteZuerst ? "rating" : "catalog"}
            onChange={(e) => setBesteZuerst(e.target.value === "rating")}>
            <option value="catalog">wie im Katalog</option>
            <option value="rating">beste Bewertung zuerst</option>
          </select>
        </div>
        {/* Der Fehlerzweig braucht seine eigene Fläche, nicht nur die Sperre: Scheitert die Suche, bleibt
            `zeilenVeraltet` **dauerhaft** wahr (`exercises.stale`: die Deps der Daten ziehen nur bei Erfolg nach,
            B-164). Ohne diesen Kasten stünde für immer „Suche läuft…" neben einer Liste, die nie
            wieder wählbar wird — und der einzige Ausweg wäre, blind am Filter zu drehen. `reload()` ist
            der Weg zurück: gelingt es, gehören die Daten wieder zur Suche, und die Sperre fällt. Derselbe Aufbau wie im
            Zwilling (`VaterWizard.tsx`). */}
        {sucheGescheitert && (
          <div className="banner err" role="alert" tabIndex={-1} ref={fehlerKasten}>
            Die Übungssuche ist gescheitert: {sucheGescheitert}
            <button type="button" className="btn ghost inline-btn" style={{ width: "auto", marginLeft: 8 }}
              disabled={exercises.loading} onClick={() => { fehlerKasten.current?.focus(); exercises.reload(); }}>
              {exercises.loading ? "Lädt…" : "Erneut suchen"}
            </button>
          </div>
        )}
        {/* Der Grund gehört als Text daneben, nicht als `title` an das gesperrte Element: der erscheint
            nicht (B-160). Die Live-Region steht **immer** im DOM, auch leer – entstünde sie zusammen mit
            ihrem Text, sagte kein Screenreader sie an (B-134, dieselbe Bauform wie `StatusBanner`). */}
        <div role="status" aria-live="polite">
          {/* Im Fehlerfall schweigt dieser Satz: dort steht der Kasten darüber, und „gleich wählbar" wäre
              dann eine Zusage, die nichts mehr einlöst. */}
          {zeilenVeraltet && !exercises.error && (
            <p id={`${uid}-veraltet`} className="muted" style={{ margin: "4px 0", fontSize: 12 }}>
              Liste gehört noch zum vorigen Filter.
            </p>
          )}
        </div>
        {/* Hinter dem stehenden Kasten kein „Lade…“ während „Erneut suchen“ (B-1744). */}
        {exercises.loading && exercises.data === null && !sucheGescheitert ? <div className="loading">Lade…</div> : (
          /* `aria-describedby` verbindet die Gruppe dauerhaft mit dem Grund – die Live-Region sagt ihn
             nur einmal an, und wer erst danach hierher navigiert, fände ihn sonst nicht mehr. */
          <div role="radiogroup" aria-label="Übung wählen"
            aria-describedby={zeilenVeraltet && !exercises.error ? `${uid}-veraltet` : undefined}
            style={{ maxHeight: 240, overflowY: "auto", border: "1px solid var(--stroke)", borderRadius: 8, display: "flex", flexDirection: "column" }}>
            {results.map((ex) => (
              // Der Knopf „Ausprobieren" steht neben dem Label, nicht darin (B-424): er darf die Wahl nicht ändern.
              <div key={ex.id} className="row"
                style={{ gap: 8, alignItems: "flex-start", padding: "6px 10px",
                  background: exerciseId === ex.id ? "rgba(140,220,120,.10)" : undefined,
                  borderBottom: "1px solid var(--stroke)" }}>
              <label className="row" style={{ gap: 8, alignItems: "flex-start", cursor: "pointer", flex: 1 }}>
                {/* Gesperrt, solange die Zeilen zum vorigen Filter gehören (B-167): ein Klick markiert
                    nicht nur, er schreibt die Lern-Standards dieser Übung ins Formular. Und gesperrt, wenn der Vater
                    die Übung nicht zuweisen darf (B-140) – der Server rechnet das (`canAssign`), der Grund steht
                    daneben; sonst sagte erst das Speichern `exercise_not_executable`. */}
                <input type="radio" name="add-position-exercise" disabled={zeilenVeraltet || !ex.canAssign}
                  aria-describedby={ex.canAssign ? undefined : `${uid}-gesperrt-${ex.id}`}
                  checked={exerciseId === ex.id}
                  // Nur die Werte übernehmen, die AUS der Übung kommen – das Pflichtziel und der Malus
                  // bleiben stehen (ein Übungswechsel ist keine Rücknahme).
                  //
                  // Die Zielpunkte gehören seit B-45 zur ersten Gruppe – aber nur, solange der Vater
                  // nichts gesagt hat: Eine selbst getippte Zahl bleibt seit B-191 IMMER stehen, nicht
                  // mehr nur dann, wenn die neue Übung keine brauchbare Empfehlung trägt. Der Malus bleibt
                  // ganz außen vor – für ihn gibt es keine Empfehlung, er ist eine Aussage des Vaters.
                  onChange={() => {
                    setExerciseId(ex.id);
                    // Eine Rückfrage gilt der Ablehnung, die sie ausgelöst hat – nach einem Wechsel fragt erst der Server neu.
                    setKurzeListeFuer(null);
                    setStartLevel("");
                    setVerdraengt(null);
                    setSettings((cur) => withRemediation({
                      // B-841: ein Ziel, das die Start-Stufe der vorigen Übung verdrängt hat, kommt zurück.
                      ...withStaged(cur, false, verdraengt).settings,
                      useLeitner: ex.defaultUseLeitner || Number(cur.newItemsPerDay) > 0,
                      requireTypedTest: ex.defaultRequireTypedTest,
                      itemCount: ex.defaultItemCount?.toString() ?? "",
                      pointsGoalMet: pointsFrom(ex, cur.pointsGoalMet, punkteGetippt),
                      // B-16, Entscheidung 7: die Stufen gehören zum Typ – eine der vorigen Übung wäre hier womöglich
                      // ungültig (validation_error) oder, schlimmer, gültig und ungewollt.
                      stage: "",
                      // B-635: die Nacharbeit gehört zum Typ wie die Stufe – ohne Leiter lehnte der Server sie ab.
                    }, cur.remediation && kannNacharbeit(types, ex.type)));
                  }}
                  style={{ marginTop: 3 }} />
                <span style={{ display: "flex", flexDirection: "column" }}>
                  <span>{ex.title} <span className="muted">· {typeLabel(ex.type)}</span>
                    {umfang(ex.type, ex.itemCount) && <span className="muted"> · {umfang(ex.type, ex.itemCount)}</span>}
                    {(ex.gradeMin != null || ex.gradeMax != null) &&
                      <span className="muted"> · Kl. {ex.gradeMin ?? "?"}–{ex.gradeMax ?? "?"}</span>}
                    {/* Nur die Art trägt ein Etikett, Typ/Klasse/Quelle nicht — und das ist Absicht (B-163):
                        der Typ kommt aus zwölf festen Werten, die man lernt, die Art erfindet jeder Creator
                        je Fach frei. Nur bei ihr kann der Leser die Achse grundsätzlich nicht kennen. Wer die
                        Fragmente hier glattzieht, nimmt genau diese Unterscheidung wieder weg. */}
                    {ex.categoryName && <span className="muted"> · Art: {ex.categoryName}</span>}
                    {ex.source && <span className="muted"> · {ex.source}</span>}
                    <span className="muted"> · {ratingSummary(ex.averageRating, ex.ratingCount)}</span>
                  </span>
                  {ex.description && <span className="muted" style={{ fontSize: 12 }}>{ex.description}</span>}
                  {/* Als Text, nicht als `title` (B-160). „Ausprobieren" bleibt daneben bedienbar – Lesen ist global. */}
                  {!ex.canAssign && (
                    <span id={`${uid}-gesperrt-${ex.id}`} className="pill mag" style={{ fontSize: 12, alignSelf: "flex-start" }}>
                      {NICHT_ZUWEISBAR_GRUND}
                    </span>
                  )}
                </span>
              </label>
              {/* Gesperrt wie das Radio (B-167): verschwände die Zeile bei offenem Dialog, fiele der Fokus beim Schließen ins Leere. */}
              <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={zeilenVeraltet}
                aria-label={`„${ex.title}" ausprobieren`} onClick={() => setVorschau({ id: ex.id, title: ex.title })}>🧪 Ausprobieren</button>
              </div>
            ))}
            {/* Nur wenn die Liste auch zum eingestellten Filter gehört: sonst stünde „Keine Treffer" neben
                „(Suche läuft…)" – zwei Aussagen über zwei verschiedene Abfragen in einem Blickfeld. Und nicht neben dem
                Kasten: `sucheGescheitert` statt `exercises.error`, weil „Erneut suchen" den Fehler schon räumt, während
                der Kasten noch steht (B-1744, wie im Zwilling `VaterWizard.tsx`). */}
            {results.length === 0 && !zeilenVeraltet && !sucheGescheitert && (
              <div className="muted" style={{ padding: "8px 10px" }}>Keine Treffer – Filter anpassen.</div>
            )}
          </div>
        )}
        {/* Aus demselben Grund wie die Trefferzahl: „Zeigt 20 von 143" gehörte zum vorigen Filter. Die Region
            bleibt dabei stehen und wird nur geleert – sonst entstünde sie mit dem neuen Hinweis zusammen, und
            gerade die Änderung, die der Vater mit dem Filter ausgelöst hat, bliebe stumm (B-134). */}
        <TruncationHint shown={results.length} total={zeilenVeraltet ? 0 : (exercises.data?.total ?? 0)} />
        <div role="status" aria-live="polite">
          {auswahlHinweis && <div className="banner info" style={{ marginTop: 6 }}>{auswahlHinweis}</div>}
        </div>
      </div>

      {/* Jede Änderung, die durch das Formular kommt, ist eine Aussage des Vaters – der Übungswechsel
          oben setzt `settings` dagegen direkt und läuft hier nicht durch. Damit braucht `PositionFields`
          keinen zusätzlichen Prop, und die Unterscheidung hängt an dem, was ohnehin verschieden ist:
          dem Weg, auf dem der Wert entsteht. */}
      {gewaehlt && (
        <StartLevelField exercise={gewaehlt} value={startLevel} disabled={action.busy}
          onChange={stufeSetzen} />
      )}
      <PositionFields value={settings} stages={gewaehlt ? types.stages(gewaehlt.type) : []} staged={!!gewaehlt && startLevel !== ""}
        vorbereitung={vorbereitung}
        nacharbeit={!!gewaehlt && kannNacharbeit(types, gewaehlt.type)} onChange={(next) => {
        if (next.pointsGoalMet !== settings.pointsGoalMet) setPunkteGetippt(true);
        setSettings(next);
      }} />

      <div className="row">
        {/* `zeilenVeraltet` gehört an das Element mit **Schreibwirkung**, nicht nur an die Radios: Solange
            die Liste zum vorigen Filter gehört, kann der Vater nicht sehen, worauf er die Position legt.
            Die Auswahl-Rücknahme darunter greift erst im Effekt – also einen Tick später als dieser
            Render, und das ist genau die Lücke, um die es in dieser Story geht. */}
        <button type="submit" className="btn inline-btn" style={{ width: "auto", marginLeft: "auto" }}
          disabled={action.busy || exerciseId === "" || zeilenVeraltet}>
          {action.busy ? "Füge hinzu…" : "+ Position hinzufügen"}
        </button>
      </div>
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
      {kurzeListeFuer !== null && kurzeListeFuer === exerciseId && gewaehlt && (
        <div className="row" style={{ alignItems: "center", gap: 8 }}>
          <span id={kurzeListeHinweisId} className="muted" style={{ fontSize: 13 }}>
            Ist „{gewaehlt.title}“ die ganze Unit, kannst du die kurze Liste trotzdem zuweisen.
          </span>
          <button type="button" className="btn secondary inline-btn" style={{ width: "auto" }}
            aria-describedby={kurzeListeHinweisId}
            disabled={action.busy || zeilenVeraltet} onClick={() => void zuweisen(true)}>
            Trotzdem zuweisen (kurze Liste)
          </button>
        </div>
      )}
      <p className="muted" style={{ margin: 0, fontSize: 12 }}>
        Leere Felder bedeuten den Standard: Bestehen ab 80 %, alle Inhalte – und bei den Bonus-Werten den
        <b> Vorschlag der Übung</b>. Beim Auswählen einer Übung übernimmt das Formular deren Lern-Standards.
      </p>
    </form>
    {/* Außerhalb des Formulars: ein Knopf im Dialog ohne `type` würde sonst die Position abschicken. */}
    {vorschau && <ExercisePreviewModal exerciseId={vorschau.id} title={vorschau.title} onClose={() => setVorschau(null)} />}
    </>
  );
}

/** Eine Positionszeile mit Inline-Bearbeiten (Ziel/Punkte/Leitner) und Entfernen (409-bewusst). */
/** Das Kennzeichen „von der Schule“ (B-1762): Klasse und Frist des Auftrags, aus dem die Position stammt. */
export function AuftragsMarke({ marke }: { marke: PlanAuftragsMarke }) {
  return <span className="pill" style={{ marginLeft: 8 }} title="Diese Position stammt aus einem Schulauftrag und zahlt keine Münzen.">
    von der Schule: {marke.className} · bis {formatDate(marke.dueDate)}
  </span>;
}

function PositionRow({ planId, pos, onChanged, action, vorbereitung, marke }: {
  planId: number; pos: PositionResponse; onChanged: () => void; action: ActionState; vorbereitung?: VorbereitungsDaten;
  marke?: PlanAuftragsMarke;
}) {
  const types = useExerciseTypes();
  const typeLabel = types.label;
  const [editing, setEditing] = useState(false);
  const [showReport, setShowReport] = useState(false);
  const [settings, setSettings] = useState<PositionSettings>(() => settingsFrom(pos));
  // B-3201: die Stufe einer gestuften Position im Bearbeiten-Formular; gesendet wird nur eine geänderte.
  const [stufe, setStufe] = useState<number | "">(pos.currentBuildLevel ?? "");
  // B-469/B-550: womit die Pflicht geprüft wird – der Server sagt es (`learningCheck`), die Zeile rechnet nichts nach.
  const lernkontrolle = lernkontrolleText(pos.learningCheck);
  // B-423, AK 7: die Stufenleiter nur lesbar – bearbeiten bleibt B-16. Namen aus dem Manifest, sonst „Stufe n".
  const leiter = leiterText(pos.stageSchedule, (st) => types.stages(pos.exerciseType).find((o) => o.value === st)?.label);

  function cancel() {
    setSettings(settingsFrom(pos));
    setStufe(pos.currentBuildLevel ?? "");
    setEditing(false);
  }

  /*
   * Beim Öffnen frisch aus der gespeicherten Position: die Zeile bleibt über ein Neuladen hinweg montiert (`key={p.id}`),
   * und ohne das stünden nach dem ersten Speichern die alten Merkwerte (`stageStored`, `itemCountStored` …) im Formular –
   * ein zweites „zurück auf Standard" schickte dann keinen Schalter, und „Gespeichert." stimmte nicht (B-547).
   */
  function beginEdit() {
    setSettings(settingsFrom(pos));
    setStufe(pos.currentBuildLevel ?? "");
    setEditing(true);
  }

  const bezug = lehrwerkBezug(pos);

  async function save() {
    const settingsProblem = positionSettingsProblem(settings);
    if (settingsProblem) { action.fail(settingsProblem); return; }
    const neueStufe = geaenderteStufe(pos.currentBuildLevel, stufe);
    const dto = { ...settingsToUpdateDto(settings), ...(neueStufe === undefined ? {} : { currentBuildLevel: neueStufe }) };
    if (!await action.run(() => api.updatePosition(planId, pos.id, dto), "Position gespeichert.")) return;
    setEditing(false);
    onChanged();
  }

  // B-882: dieselbe Stufe noch einmal zu senden, während ein Aufstieg wartet, lässt den Server sie sofort spielen.
  async function vorziehen() {
    if (pos.currentBuildLevel == null) return;
    const level = pos.currentBuildLevel;
    if (await action.run(() => api.updatePosition(planId, pos.id, { currentBuildLevel: level }), "Die höhere Stufe wird ab jetzt gespielt.")) onChanged();
  }

  async function remove() {
    if (!confirmAction(REMOVE_POSITION_QUESTION)) return;
    if (await action.run(() => api.deletePosition(planId, pos.id), "Position entfernt.")) onChanged();
  }

  if (!editing) {
    return (
      <>
        <tr>
          <td className="num">{pos.order + 1}</td>
          <td>
            {pos.exerciseTitle} <span className="muted">· {typeLabel(pos.exerciseType)}</span>
            {marke && <AuftragsMarke marke={marke} />}
            {bezug && <div className="muted" data-testid="lehrwerk-bezug">{bezug}</div>}
            {pos.inSchoolStuff && <span className="pill" data-testid="im-schulstoff">im Schulstoff</span>}
          </td>
          <td>
            {CADENCE_LABEL[pos.cadence]}
            {pos.goalThreshold != null && <span className="muted"> · bestehen ab {pos.goalThreshold}%</span>}
            {pos.itemCount != null && <span className="muted"> · {pos.itemCount} Inhalte</span>}
            {dosisText(pos) !== null && <span className="muted"> · {dosisText(pos)}</span>}
            {pflichtBisText(pos) && <>{" · "}<span className="pill amber">{pflichtBisText(pos)}</span></>}
            <span className="muted"> · {ORDER_LABEL[pos.orderStrategy]}</span>
            {leiter && <span className="muted"> · Stufen: {leiter}</span>}
            {lernkontrolle && (
              <>
                {" · "}
                <span className={TON_KLASSE[lernkontrolle.ton]}>{lernkontrolle.text}</span>
                <InfoHint topic="lernkontrolle" />
              </>
            )}
          </td>
          {/* B-657: eine freie Position zahlt fürs Üben wie jede andere; nur ein Ziel (und damit Ziel-Punkte) hat sie nicht. */}
          <td className="num">{pos.cadence !== "None" && <>Ziel {pos.pointsGoalMet} · </>}neu {pos.newContentPoints}
              {pos.penaltyCoins > 0 && <span className="pill amber"> · Malus −{pos.penaltyCoins}🪙</span>}
              {pos.cadence === "UntilDone" && (pos.completionBonus ?? 0) > 0 && <span className="muted"> · Abschluss +{pos.completionBonus}🪙</span>}
              {pos.comboThreshold > 0 && pos.comboBonusPoints > 0 && <span className="muted"> · Combo +{pos.comboBonusPoints}</span>}
              {pos.timeSlots?.map((s) => (
                <span key={`${s.start}-${s.end}`} className="muted">
                  {" · "}{hhmm(s.start)}–{hhmm(s.end)} ×{s.multiplier.toLocaleString("de-DE")}
                </span>
              ))}
          </td>
          <td>{pos.useLeitner ? <span className="pill lime">an · max {pos.maxBox}{pos.forgivingDemotion ? " · verzeihend" : ""}</span> : <span className="muted">aus</span>}
            {pos.build && <> <span className="pill cyan">{aufbauStufeText(pos.build)}</span></>}
            {/* B-882: ein bestandener Test hebt die Stufe sofort, gespielt wird sie ab dem nächsten Lerntag – der Vater sieht das und kann vorziehen. */}
            {pos.buildLevelFrom && (
              <> <span className="pill amber">{aufstiegWartetText(pos.buildLevelFrom)}</span>{" "}
                <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={vorziehen}>
                  Jetzt spielen</button></>
            )}
            {pos.remediation && <> <span className="pill cyan">Nacharbeit</span></>}
            {/* B-624: mild ist der Standard – sichtbar wird nur die seltene, bewusste Ausnahme. */}
            {pos.accentLenient === false && <> <span className="pill">Akzent streng</span></>}
            {pos.completedOn && <> <span className="pill lime">geschafft am {formatDate(pos.completedOn)}</span></>}</td>
          <td className="row" style={{ gap: 6, justifyContent: "flex-end" }}>
            <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }}
              aria-expanded={showReport} onClick={() => setShowReport((s) => !s)}>📊 Report</button>
            <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={beginEdit}>Bearbeiten</button>
            <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={remove}>Entfernen</button>
          </td>
        </tr>
        {showReport && (
          <tr>
            <td colSpan={6} style={{ background: "rgba(255,255,255,.02)" }}>
              <PositionReportPanel planId={planId} positionId={pos.id}
                stufenName={(st) => types.stages(pos.exerciseType).find((o) => o.value === st)?.label ?? `Stufe ${st}`} />
            </td>
          </tr>
        )}
      </>
    );
  }

  return (
    <tr>
      <td className="num">{pos.order + 1}</td>
      <td>{pos.exerciseTitle} <span className="muted">· {typeLabel(pos.exerciseType)}</span>{marke && <AuftragsMarke marke={marke} />}</td>
      <td colSpan={3}>
        {pos.currentBuildLevel != null && (
          <StufeAendernField exerciseId={pos.exerciseId} value={stufe} onChange={setStufe} disabled={action.busy} />
        )}
        <PositionFields value={settings} onChange={setSettings} stages={types.stages(pos.exerciseType)}
          staged={pos.currentBuildLevel != null} vorbereitung={vorbereitung}
          nacharbeit={kannNacharbeit(types, pos.exerciseType)} />
      </td>
      <td className="row" style={{ gap: 6, justifyContent: "flex-end" }}>
        <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={save}>OK</button>
        <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={cancel}>Abbrechen</button>
      </td>
    </tr>
  );
}

/**
 * B-597: Was die Zeile beim Schreiben bedeutet. Der Bericht zeigt die Karte in der Richtung der Übung; wo das Kind
 * schreibt, ist sie gedreht (es schreibt das Fremdwort), und die Vorwärtskarte einer „beides“-Liste wird nie geschrieben.
 */
export function schreibweise(it: Pick<ItemReport, "prompt" | "answer" | "turnedWhenWritten" | "recognitionOnly">): string | null {
  if (it.recognitionOnly) return "nur erkennen – geschrieben wird die Gegenkarte";
  if (it.turnedWhenWritten) return `geschrieben: ${it.answer} → ${it.prompt}`;
  return null;
}

/** Lern-Report der Position: je Inhalt „sitzt/sitzt nicht" (Box/Beherrschung) + Test-Trefferquote. */
export function PositionReportPanel({ planId, positionId, stufenName }: {
  planId: number; positionId: number; stufenName: (stage: number) => string;
}) {
  const report = useAsync<PositionReport>(() => api.positionReport(planId, positionId), [planId, positionId]);

  // B-1801: ein gescheitertes Nachladen über geladenen Daten setzt den Kasten über den Report, statt ihn zu ersetzen.
  const ausfall = <LadenOderAusfall abfrage={report} was="Die Angaben zur Position" platzhalter="Lade Report…" schluessel={`${planId}|${positionId}`} />;
  // Every branch has the same root (a fragment with the sink first): a reload that switches the branch must not remount the sink,
  // or its remembered error and its focus would be lost (B-1801 review).
  if (!inhaltBereit(report)) return <>{ausfall}</>;
  if (!report.data) return <>{ausfall}<div className="banner err">Report nicht verfügbar.</div></>;
  const r = report.data;

  // B-841: der Report zeigt die Inhalte der Stufe, die das Kind heute spielt – das sagt die Zeile über ihm.
  const stufe = r.build && <p className="sub" style={{ margin: "4px 2px" }}>{aufbauStufeText(r.build)}</p>;
  if (r.totalItems === 0) return <>{ausfall}{stufe}<div className="muted">Diese Übung hat keine einzeln auswertbaren Inhalte.</div></>;

  if (r.remediation) return <>{ausfall}{stufe}<NacharbeitReport report={r} stufenName={stufenName} /></>;

  return (
    <>
    {ausfall}
    <div style={{ padding: "6px 2px" }}>
      {stufe}
      <p className="muted" style={{ marginTop: 0 }}>
        {r.introducedItems}/{r.totalItems} eingeführt · {r.masteredItems} sitzen sicher (Box {r.maxBox})
      </p>
      <div style={{ overflowX: "auto" }}>
        <table className="table">
          {/* B-624, Entscheidung 6: „Akzent“ zählt die im Üben halb gewerteten Antworten – fehlt das Wort oder nur der Akzent? */}
          <thead><tr><th>Inhalt</th><th>Lösung</th><th>Beherrschung</th><th className="num">Test</th><th className="num" title="Antworten, die im Üben nur am Akzent falsch waren und halb zählten (der Test bleibt streng)">Akzent</th><th>Fällig</th></tr></thead>
          <tbody>
            {r.items.map((it) => { const sw = schreibweise(it); return (
              <tr key={it.itemIndex}>
                {/* B-1670: eine Mathe-Karte so, wie das Kind sie sieht – Formeln gesetzt, auch in der Schreibweise-Zeile. */}
                <td><MathText text={it.prompt} />{sw && <div className="muted" style={{ fontSize: 12 }}><MathText text={sw} /></div>}</td>
                <td className="muted"><MathText text={it.answer} /></td>
                <td><MasteryPill it={it} maxBox={r.maxBox} /></td>
                <td className="num">{it.testsSeen === 0 ? "—" : `${it.testsCorrect}/${it.testsSeen}`}</td>
                <td className="num">{it.accentSlips ? it.accentSlips : "—"}</td>
                <td className="muted">{it.dueOn ? formatDate(it.dueOn) : "—"}</td>
              </tr>
            ); })}
          </tbody>
        </table>
      </div>
    </div>
    </>
  );
}

/**
 * B-637: wie oft eine Nacharbeits-Aufgabe auf welcher Stufe gelöst wurde, in der Reihenfolge der Leiter (Freitext
 * zuerst, sortiert der Server). Leichter schalten kostet keine Münzen – hier sieht der Vater, wo es Hilfe brauchte.
 */
export function stufenZaehler(solved: readonly { stage: number; count: number }[], name: (stage: number) => string): string {
  return solved.length === 0 ? "—" : solved.map((c) => `${name(c.stage)} ×${c.count}`).join(" · ");
}

/**
 * B-637: die Auswertung einer Nacharbeit – je Aufgabe Vorgabe, Lösung, erledigt oder offen und die Hilfe-Stufen. Sie zeigt nur die Aufgaben des Pools – der Server liefert für Zeilen
 * dahinter `remediation: null`, und die werden nie abgefragt; als „offen“ gezählt, stünde eine fertige Nacharbeit auf
 * „2/3“ (B-667).
 */
export function NacharbeitReport({ report, stufenName }: { report: PositionReport; stufenName: (stage: number) => string }) {
  const aufgaben = report.items.filter((it) => it.remediation);
  const erledigt = aufgaben.filter((it) => it.remediation?.doneAt).length;
  return (
    <div style={{ padding: "6px 2px" }}>
      <p className="muted" style={{ marginTop: 0 }}>
        Nacharbeit: {erledigt}/{aufgaben.length} erledigt
        {report.completedOn && <> · geschafft am {formatDate(report.completedOn)}</>}
      </p>
      <div style={{ overflowX: "auto" }}>
        <table className="table">
          <thead><tr><th>Vorgabe</th><th>Lösung</th><th>Stand</th><th>Gelöst je Stufe</th></tr></thead>
          <tbody>
            {aufgaben.map((it) => (
              <tr key={it.itemIndex}>
                <td>{it.remediation?.cue != null ? <MathText text={it.remediation.cue} /> : <span className="muted">—</span>}</td>
                <td className="muted"><MathText text={it.answer} /></td>
                <td>{it.remediation?.doneAt
                  ? <span className="pill lime">erledigt {formatDate(it.remediation.doneAt)}</span>
                  : <span className="pill amber">offen</span>}</td>
                <td>{stufenZaehler(it.remediation?.solvedByStage ?? [], stufenName)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

/**
 * Was die Positionszeile zur Tagesdosis sagt – die Dosis, die das Spiel anwendet (`dailyDoseInForce`), nicht die
 * gespeicherte. Wertet die Liste als Menge, ruht die Dosis; die Zeile sagt das, statt „2 neue je Tag" zu versprechen
 * (B-480). Steht die Position heute im scharfen Tagesplan, gilt die Zahl der Aufgabe – auch 0 (B-1038).
 */
export function dosisText(
  pos: Pick<PositionResponse, "newItemsPerDay" | "dailyDoseInForce" | "taskNewWordsToday">,
): string | null {
  if (pos.taskNewWordsToday != null)
    return pos.taskNewWordsToday > 0
      ? `heute ${pos.taskNewWordsToday} neue laut Tagesplan`
      : "heute keine neuen laut Tagesplan";
  if (pos.dailyDoseInForce > 0) return `${pos.dailyDoseInForce} neue je Tag`;
  // Der Grund kommt vom Server (die Übung wertet als Menge, `GradesAsSet`) – der Satz nennt ihn so, nicht über einen Typ.
  return pos.newItemsPerDay > 0 ? "Tagesdosis ruht (die Übung wertet als Menge)" : null;
}

/** Wie laut die Zeile die Lernkontrolle sagt: neutral, gelb (schwach) oder rot (Ziel nicht erreichbar). */
export type LernkontrollTon = "neutral" | "warnung" | "fehler";

const TON_KLASSE: Record<LernkontrollTon, string> = { neutral: "muted", warnung: "pill amber", fehler: "pill mag" };

/**
 * Was die Positionszeile über die Lernkontrolle sagt (B-469, Entscheidung 2; B-550). Die Art bestimmt der Server
 * (`PositionResponse.learningCheck`) – aus Typ, Stufe, Stufenplan und „nur getippt“. Die Zeile übersetzt sie nur: eine
 * Ableitung hier (vorher aus Manifest und Häkchen) übersah die Stufenleiter und warnte bei ihr grundlos (B-550).
 *
 * `null` heißt: nichts sagen – der Server liefert es nur bei unbekanntem Typ, und dort wäre jeder Satz geraten.
 */
export function lernkontrolleText(check: LearningCheck | null | undefined): { text: string; ton: LernkontrollTon } | null {
  if (!check) return null;
  switch (check.kind) {
    case "Typed": return { text: "Test getippt", ton: "neutral" };
    case "SelfAssessed": return { text: "Test, Selbsteinschätzung zählt", ton: "warnung" };
    case "Ladder": {
      const tag = check.typedFromDay;
      // Ohne Tag (der Vertrag erlaubt `null`) nur die Reihenfolge – kein erfundener Tag.
      return tag != null && tag > 1
        ? { text: `Selbsteinschätzung bis Tag ${tag - 1}, ab Tag ${tag} getippt`, ton: "neutral" }
        : { text: "Erst Selbsteinschätzung, dann getippt", ton: "neutral" };
    }
    case "Playthrough": return { text: "zählt Durchspielen", ton: "warnung" };
    case "NoTest": return { text: "kein Test – zählt Durchspielen", ton: "warnung" };
    case "Unreachable":
      return {
        text: "Ziel nicht erreichbar: nur getippte Tests zählen, aber an manchen Tagen wird per Selbsteinschätzung geprüft",
        ton: "fehler",
      };
  }
}

/**
 * Der Auswahl-Schlüssel des Planbaus (B-540): dieselben Felder wie {@link planbauKriterien}, aber **ohne** Sortierung –
 * eine andere Reihenfolge ist dieselbe Treffermenge, die Auswahl fällt dort nicht pauschal (das regelt
 * `auswahlNachUmsortieren` je geladener Seite). Aus derselben Quelle gebaut, damit kein Filterfeld an nur einer Stelle
 * fehlen kann. Dient auch dem gemerkten Suchfehler: er überlebt ein Umsortieren, die Suche ist dieselbe.
 */
export function planbauAuswahlSchluessel(filter: ExerciseFilter): string {
  return JSON.stringify(planbauKriterien(filter, false));
}

/**
 * Die Abhängigkeiten der Übungssuche im Planbau – jede Facette des Filters und die Reihenfolge. Eigene Funktion, damit ein
 * Test prüft, dass **jedes** Feld von `ExerciseFilter` darin steht: ein vergessenes ließe den Filter wechseln, ohne dass
 * die Abfrage neu liefe – so geschehen mit dem Grammatik-Thema (B-155) und beinahe mit der Reihe (B-518).
 */
export function planbauKriterien(filter: ExerciseFilter, besteZuerst: boolean): unknown[] {
  return [
    filter.subjectId, filter.seriesId, filter.seriesUnitId, filter.grade, filter.schoolType, filter.categoryId,
    filter.type || undefined, filter.search?.trim() || undefined,
    filter.grammarTopicId,
    // Die Reihenfolge gehört dazu: die Liste ist eine Seite, und eine andere Sortierung zeigt andere Zeilen (B-270).
    besteZuerst,
  ];
}

