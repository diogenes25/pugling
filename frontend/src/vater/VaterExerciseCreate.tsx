import { useEffect, useId, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api, errorMessage } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { useAction } from "../lib/useAction";
import { StatusBanner } from "../components/StatusBanner";
import { ExercisePreviewModal } from "./ExercisePreviewModal";
import { FieldLabel, InfoHint } from "../components/InfoHint";
import { SCHOOL_TYPES } from "../lib/labels";
import { LANGUAGES } from "../lib/languages";
import type {
  CreateExercisePayload, ExerciseTypeKey, PartOfSpeech, SchoolType, SubjectResponse,
  TextbookSeriesResponse, SeriesUnitResponse, VocabTagResponse, VocabularyResponse,
} from "../lib/types";
import { POS, POS_LABEL } from "../lib/vocab";
// Die typ-spezifische Inhalts-Maschinerie ist mit dem Bearbeiten-Dialog geteilt: Schreiben (buildTypeConfig)
// und Zurücklesen (configToEditorState) müssen zueinander passen, sonst verliert Bearbeiten Inhalte.
import {
  AUTHORABLE_TYPES, ArticleRequiredCheck, ConfigEditor, DefaultStageSelect, RecognitionField, buildTypeConfig,
  contentProblem, emptyExtra, emptyRow, hasDefaultStage, type Row,
} from "./exerciseConfig";
import { useExerciseTypes } from "../lib/exerciseTypes";
import { GrammarTopicPicker } from "../components/GrammarTopicChips";
import { prefillGrammarTopics } from "./grammarTopicPrefill";
import { ListenAusfall } from "../components/ListenAusfall";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { RepeatedTextFields, nonEmpty } from "../components/RepeatedTextFields";
import { parseVocabList } from "../lib/vocabList";

/**
 * Eine Übung anlegen – **nur** das.
 *
 * Anlegen und Verwalten lagen zusammen mit Katalog und Lückentext-Store auf einer Route und sogar in
 * einem `<form>` (Anmerkung 11: „das ist mir zu unaufgeräumt"). Erstellen ist ein abgeschlossener
 * Vorgang; die Bestandsliste ist eine Daueraufgabe. Siehe docs/vater-informationsarchitektur-plan.md.
 *
 * Fach, Reihe und Unit sind hier reine **Auswahl**. Das Anlegen von Fach/Reihe/Unit saß früher als
 * „Neues Fach" / „Neues Kapitel" gleichberechtigt neben den Pulldowns – prominent für etwas, das man
 * selten tut, und dazu am falschen Ort: der Katalog ist unter allen Vätern geteilt. Fach hat seine
 * eigene Seite (`/vater/katalog`), Reihe/Unit ihre eigene (`/vater/lehrwerke`); hier steht nur der Weg
 * dorthin. Seit B-106 hängt jede Übung zwingend an einer Lehrwerk-Unit statt an einem Kapitel –
 * Katalogisierung ist Pflicht.
 */
export function VaterExerciseCreate() {
  // Reihe/Unit kommen aus der Verwaltung mit (`+ Neue Übung` reicht sie als Query durch), damit der
  // Vater seine Auswahl nicht zweimal trifft.
  const [params] = useSearchParams();
  // Namen der Kästchen-Gruppen (B-236): die Überschrift benennt die Gruppe per `aria-labelledby`.
  const groupId = useId();
  const [subjectId, setSubjectId] = useState<number | "">(Number(params.get("subjectId")) || "");
  const [seriesId, setSeriesId] = useState<number | "">(Number(params.get("seriesId")) || "");
  const [seriesUnitId, setSeriesUnitId] = useState<number | "">(Number(params.get("seriesUnitId")) || "");

  const subjects = useAsync<SubjectResponse[]>(() => api.subjects(), []);
  const series = useAsync<TextbookSeriesResponse[]>(
    () => api.textbookSeries(subjectId ? { subjectId: Number(subjectId) } : {}), [subjectId]);
  const units = useAsync<SeriesUnitResponse[]>(
    () => (seriesId ? api.seriesUnits(Number(seriesId)) : Promise.resolve([])), [seriesId]);

  // Routen-Segment und Anzeigename der Typen kommen vom Server (Typ-Manifest), nicht aus einer Tabelle hier.
  const types = useExerciseTypes();
  const typeLabel = types.label;

  const [type, setType] = useState<ExerciseTypeKey>("Vocabulary");
  // Routen-Segment des gewählten Typs. `null`, solange das Manifest lädt oder der Server den Typ nicht
  // führt – dann bleibt das Anlegen gesperrt, statt gegen eine geratene Route zu posten. WARUM es gesperrt
  // ist, sagt das `ListenAusfall`-Banner über dem Formular (B-215) – vorher saß der Creator vor einem
  // grauen Knopf ohne Grund.
  const route = types.route(type);
  const [title, setTitle] = useState("");
  // Aus einer Schul-Hausaufgabe (B-655) reist ihr Text als Beschreibung mit – nie als Titel, der steht im Katalog.
  const [description, setDescription] = useState(() => params.get("description") ?? "");
  /*
   * 20, nicht 10: seit B-45 erbt eine neue Position diesen Wert als Zielbelohnung, und der Vorgabewert der
   * Position ist 20. Eine unberührte Vorbelegung muss ihn reproduzieren – sonst zöge jede Übung, deren
   * Creator das Feld nie angefasst hat, jede neue Position still von 20 auf 10. Genau die stille
   * Verschlechterung, die Entscheidung 4 der Story verhindern wollte, nur durch die andere Tür.
   */
  const [rewardPoints, setRewardPoints] = useState(20);
  const [gradeMin, setGradeMin] = useState<number | "">("");
  const [gradeMax, setGradeMax] = useState<number | "">("");
  const [source, setSource] = useState("");
  const [schoolTypes, setSchoolTypes] = useState<SchoolType[]>([]);
  // Lern-Standards, die eine Lehrplan-Position von dieser Übung erbt (Hybrid-Prinzip).
  const [defaultUseLeitner, setDefaultUseLeitner] = useState(false);
  const [defaultRequireTypedTest, setDefaultRequireTypedTest] = useState(false);
  // Standard-Abfrageform (nur Vokabeln): "" = Verfahrens-Standard, sonst TestStage-Wert (z. B. 6 = Multiple-Choice).
  const [defaultStage, setDefaultStage] = useState<number | "">("");
  const [defaultItemCount, setDefaultItemCount] = useState<number | "">("");
  // Grammatik-Themen (B-155): aus der Unit vorbelegt, nicht vererbt – die Regel steht in `grammarTopicPrefill.ts`.
  const [grammarTopicIds, setGrammarTopicIds] = useState<number[]>([]);
  const prefilledFor = useRef<number | null>(null);
  const selectedSubjectId = series.data?.find((s) => s.id === seriesId)?.subjectId ?? null;
  const unitTopicIds = units.data?.find((u) => u.id === seriesUnitId)?.grammarTopicIds;
  useEffect(() => {
    // Erst, wenn die Themen der Unit da sind: sonst belegte ein noch leerer Ladestand die Auswahl mit nichts vor.
    if (seriesUnitId !== "" && unitTopicIds === undefined) return;
    const unitId = seriesUnitId === "" ? null : seriesUnitId;
    if (unitId === prefilledFor.current) return;
    setGrammarTopicIds((current) => prefillGrammarTopics({
      unitId, previousUnitId: prefilledFor.current, unitTopicIds: unitTopicIds ?? [], current,
    }));
    prefilledFor.current = unitId;
  }, [seriesUnitId, unitTopicIds]);
  // Startzustand der Freigabe. Vorbelegt mit dem Server-Default (`true`) – das Feld ändert ihn nicht,
  // es macht ihn nur sichtbar, damit „für alle zuweisbar" eine Entscheidung ist statt einer Nebenwirkung.
  const [executePublic, setExecutePublic] = useState(true);

  // Typ-spezifisch: Zeilen + Extra-Felder (Richtung/Trägertext/Anweisung/Sprachen …).
  const [rows, setRows] = useState<Row[]>([emptyRow("Vocabulary")]);
  const [extra, setExtra] = useState<Row>(emptyExtra("Vocabulary"));
  // Vokabel-Übung: Store-Referenzen (per Id) statt inline-Wörter (Verknüpfung über Übungen hinweg).
  // Key wird nur für die Anzeige mitgeführt; ans Backend geht die vocabularyId.
  const [vocabRefs, setVocabRefs] = useState<{ key: string; vocabularyId: number }[]>([]);

  const [error, setError] = useState<string | null>(null);
  const [okMsg, setOkMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  // Testmodus („Ausprobieren"): die frisch angelegte Übung gleich durchspielen.
  const [preview, setPreview] = useState<{ id: number; title: string } | null>(null);
  const [justCreated, setJustCreated] = useState<{ id: number; title: string } | null>(null);

  // Beim Typwechsel den Editor zurücksetzen (eine leere Zeile + passende Extra-Defaults).
  useEffect(() => {
    setRows([emptyRow(type)]);
    setVocabRefs([]);
    setDefaultStage("");
    setDefaultItemCount("");
    setExtra(emptyExtra(type));
  }, [type]);

  function patchRow(i: number, patch: Row) {
    setRows((rs) => rs.map((r, idx) => (idx === i ? { ...r, ...patch } : r)));
  }
  function addRow() { setRows((rs) => [...rs, emptyRow(type)]); }
  function removeRow(i: number) { setRows((rs) => (rs.length > 1 ? rs.filter((_, idx) => idx !== i) : rs)); }

  function toggleSchool(s: SchoolType) {
    setSchoolTypes((cur) => (cur.includes(s) ? cur.filter((x) => x !== s) : [...cur, s]));
  }

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setError(null); setOkMsg(null);
    if (!seriesId) { setError("Bitte eine Lehrwerk-Reihe wählen."); return; }
    if (!seriesUnitId) { setError("Bitte eine Unit wählen."); return; }
    if (!title.trim()) { setError("Bitte einen Titel angeben."); return; }
    // Die Meldung kommt aus der Typ-Prüfung: sie nennt, WAS fehlt (bei zwölf Typen sagt ein
    // Sammelsatz wie „Inhalt angeben" zu wenig).
    const problem = contentProblem(type, rows, extra, vocabRefs.length);
    if (problem) { setError(problem); return; }
    if (!route) { setError("Diesen Übungstyp kennt der Server nicht."); return; }

    setBusy(true);
    try {
      // orderIndex ans Ende der EIGENEN Übungen setzen – nicht der (evtl. mitgezählten) geteilten Bibliothek.
      const own = await api.searchExercises({
        seriesUnitId: Number(seriesUnitId),
        mineOnly: true, take: 1,
      });
      const payload: CreateExercisePayload = {
        title: title.trim(),
        description: description.trim() || null,
        orderIndex: own.total + 1,
        rewardPoints,
        // Store-Referenzen (per Id) statt inline-Wörter → dieselbe Vokabel bleibt über Übungen verknüpft.
        config: buildTypeConfig(type, rows, extra, { vocabRefs }),
        gradeMin: gradeMin === "" ? null : Number(gradeMin),
        gradeMax: gradeMax === "" ? null : Number(gradeMax),
        schoolTypes: schoolTypes.length > 0 ? schoolTypes.join(", ") : undefined,
        source: source.trim() || null,
        defaultUseLeitner,
        defaultRequireTypedTest,
        defaultStage: hasDefaultStage(type) && defaultStage !== "" ? Number(defaultStage) : null,
        defaultItemCount: defaultItemCount === "" ? null : Number(defaultItemCount),
        executePublic,
        grammarTopicIds,
      };
      const created = await api.createExercise(Number(seriesId), Number(seriesUnitId), route, payload);
      setOkMsg(`Übung „${payload.title}" angelegt.`);
      setJustCreated({ id: created.id, title: payload.title });
      setTitle("");
      setDescription("");
      setRows([emptyRow(type)]);
      setVocabRefs([]);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  /** Zurück in die Verwaltung – mit derselben Auswahl, damit die Liste gleich dieselbe Unit zeigt. */
  const manageParams = new URLSearchParams();
  if (subjectId) manageParams.set("subjectId", String(subjectId));
  if (seriesId) manageParams.set("seriesId", String(seriesId));
  if (seriesUnitId) manageParams.set("seriesUnitId", String(seriesUnitId));
  const manageHref = `/vater/exercises${manageParams.size > 0 ? `?${manageParams}` : ""}`;

  return (
    // Der Testmodus-Dialog steht bewusst NEBEN dem Formular, nicht darin: er bringt ein eigenes `<form>`
    // mit, und verschachtelte Formulare sind ungültiges HTML – ein Knopf darin könnte das äußere Formular
    // abschicken und dabei eine zweite Übung anlegen.
    <>
    <div className="row" style={{ alignItems: "center", gap: 8 }}>
      <h2 className="h-section">Übung anlegen</h2>
      <Link to={manageHref} className="btn ghost inline-btn"
        style={{ width: "auto", marginLeft: "auto", textDecoration: "none", textAlign: "center" }}>
        ← Übungen verwalten
      </Link>
    </div>

    {/* Ohne Manifest keine Route, ohne Route kein Anlegen – der Grund gehört vor das Formular (B-215). */}
    <ListenAusfall was="Die Übungstypen" fehler={types.error} laedt={types.loading} onRetry={types.reload} />
    {/* Fach, Reihen und Units speisen die Auswahl unten: ein Kasten für die ersten gescheiterten Abrufe (B-1800). */}
    <ListenAusfall was="Die Fächer, Reihen und Units" fehler={subjects.error ?? series.error ?? units.error}
      laedt={subjects.loading || series.loading || units.loading}
      onRetry={() => { for (const q of [subjects, series, units]) if (q.error) q.reload(); }} schluessel={`${subjectId}|${seriesId}`} />

    <form onSubmit={submit} style={{ display: "flex", flexDirection: "column", gap: 18 }}>
      {/* Fach (nur Filter) & Lehrwerk-Reihe/Unit – Auswahl, nicht Anlegen (das gehört in den Katalog). */}
      <section className="card">
        <h3 style={{ marginTop: 0 }}>Lehrwerk-Reihe &amp; Unit</h3>
        <div className="form-grid">
          <div className="field">
            <label htmlFor="ex-subject">Fach <span className="muted">(filtert nur die Reihen)</span></label>
            <select id="ex-subject" aria-label="Fach" value={subjectId}
              onChange={(e) => { setSubjectId(e.target.value ? Number(e.target.value) : ""); setSeriesId(""); setSeriesUnitId(""); }}>
              <option value="">– alle –</option>
              {subjects.data?.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="ex-series">Reihe</label>
            <select id="ex-series" aria-label="Reihe" value={seriesId}
              onChange={(e) => { setSeriesId(e.target.value ? Number(e.target.value) : ""); setSeriesUnitId(""); }}>
              <option value="">– wählen –</option>
              {series.data?.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
            </select>
          </div>
          <div className="field">
            <label htmlFor="ex-unit">Unit</label>
            <select id="ex-unit" aria-label="Unit" value={seriesUnitId} disabled={!seriesId}
              onChange={(e) => setSeriesUnitId(e.target.value ? Number(e.target.value) : "")}>
              <option value="">– wählen –</option>
              {units.data?.map((u) => <option key={u.id} value={u.id}>{u.label}</option>)}
            </select>
          </div>
        </div>
        <p className="muted" style={{ fontSize: 13, marginBottom: 0 }}>
          Fehlt eine Reihe oder Unit? Beides legst du unter <Link to="/vater/lehrwerke">📕 Lehrwerke</Link> an – sie
          gelten für <strong>alle</strong> Väter und gehören darum nicht ins Anlege-Formular.
        </p>
      </section>

      {/* Typ & Metadaten */}
      <section className="card">
        <div className="form-grid">
          <div className="field">
            <label htmlFor="ex-type">Übungstyp</label>
            <select id="ex-type" aria-label="Übungstyp" value={type} onChange={(e) => setType(e.target.value as ExerciseTypeKey)}>
              {AUTHORABLE_TYPES.map((t) => <option key={t} value={t}>{typeLabel(t)}</option>)}
            </select>
          </div>
          <div className="field"><label htmlFor="ex-title">Titel</label><input id="ex-title" value={title} onChange={(e) => setTitle(e.target.value)} placeholder="z. B. Vokabeln Unit 1" /></div>
          <div className="field"><FieldLabel htmlFor="ex-points" topic="exercisePoints">Punkte</FieldLabel><input id="ex-points" type="number" min={0} value={rewardPoints} onChange={(e) => setRewardPoints(Number(e.target.value))} /></div>
          <div className="field"><label htmlFor="ex-grade-min">Klasse von</label><input id="ex-grade-min" type="number" min={1} max={13} value={gradeMin} onChange={(e) => setGradeMin(e.target.value === "" ? "" : Number(e.target.value))} /></div>
          <div className="field"><label htmlFor="ex-grade-max">Klasse bis</label><input id="ex-grade-max" type="number" min={1} max={13} value={gradeMax} onChange={(e) => setGradeMax(e.target.value === "" ? "" : Number(e.target.value))} /></div>
          <div className="field"><FieldLabel htmlFor="ex-source" topic="exerciseSource">Quelle (Lehrbuch)</FieldLabel><input id="ex-source" value={source} onChange={(e) => setSource(e.target.value)} placeholder="z. B. Green Line 1, Unit 1" /></div>
        </div>
        <div className="field" style={{ marginTop: 10 }}>
          <label htmlFor="ex-description">Beschreibung <span className="muted">(optional)</span></label>
          <textarea id="ex-description" value={description} onChange={(e) => setDescription(e.target.value)} rows={2}
            placeholder="Worum geht es, worauf achten? Hilft beim Wiederfinden im Lehrplan-Bau." />
        </div>
        <GrammarTopicPicker subjectId={selectedSubjectId} topicIds={grammarTopicIds} onChange={setGrammarTopicIds} disabled={busy} id="ex-grammar-topics" />
        <div className="field" style={{ marginTop: 10 }} role="group" aria-labelledby={`${groupId}-schools`}>
          <FieldLabel id={`${groupId}-schools`} topic="exerciseSchoolTypes">Schularten</FieldLabel>
          <div className="row" style={{ gap: 14, flexWrap: "wrap" }}>
            {SCHOOL_TYPES.map((s) => (
              <label key={s} className="checkline"><input type="checkbox" checked={schoolTypes.includes(s)} onChange={() => toggleSchool(s)} /> {s}</label>
            ))}
          </div>
        </div>
        <div className="field" style={{ marginTop: 10 }} role="group" aria-labelledby={`${groupId}-standards`}>
          <label><span id={`${groupId}-standards`}>Lern-Standards</span> <span className="muted">(Lehrplan-Positionen erben diese, können sie aber übersteuern)</span></label>
          <div className="row" style={{ gap: 14, flexWrap: "wrap" }}>
            <label className="checkline"><input type="checkbox" checked={defaultUseLeitner} onChange={(e) => setDefaultUseLeitner(e.target.checked)} /> Leitner-Kasten</label>
            <label className="checkline"><input type="checkbox" checked={defaultRequireTypedTest} onChange={(e) => setDefaultRequireTypedTest(e.target.checked)} /> nur getippte Tests</label>
          </div>
        </div>
        <div className="field" style={{ marginTop: 10, maxWidth: 220 }}>
          <FieldLabel htmlFor="ex-default-item-count" topic="defaultItemCount">Standard-Menge</FieldLabel>
          <input id="ex-default-item-count" type="number" min={1} value={defaultItemCount}
            placeholder="alle" onChange={(e) => setDefaultItemCount(e.target.value === "" ? "" : Number(e.target.value))} />
        </div>
        {hasDefaultStage(type) && (
          <div className="field" style={{ marginTop: 10, maxWidth: 300 }}>
            <FieldLabel topic="defaultStage">Standard-Abfrageform</FieldLabel>
            <DefaultStageSelect stages={types.stages(type)} value={defaultStage} onChange={setDefaultStage} />
          </div>
        )}
        {/*
          Freigabe-Startzustand (B-11). Der Haken schreibt nur, was der Server ohnehin voreinstellt – der
          Gewinn ist, dass der Creator die Entscheidung *sieht*: bisher entstand jede Übung stillschweigend
          öffentlich, und wer sie privat halten wollte, musste sie erst anlegen und dann in der Verwaltung
          zurückziehen.

          Bewusst KEIN zweiter Dauer-Schalter: nachträglich umentschieden wird ausschließlich über
          „Zurückziehen"/„Wieder freigeben" in der Verwendungs-Anzeige. Zwei Bedienelemente für dasselbe
          Merkmal laufen in Text und Verhalten auseinander – darum spricht die Beschriftung hier vom
          Startzustand, nicht von einer Einstellung.
        */}
        <div className="field" style={{ marginTop: 10 }} role="group" aria-labelledby={`${groupId}-release`}>
          {/* Gruppen-Überschrift, darum `span` statt `label`: sie beschriftet kein Eingabefeld – das tut
              die Checkbox-Zeile darunter selbst; die Gruppe trägt sie als Namen (B-236). Wo die Entscheidung
              später umgestoßen wird, steht nur im Popover: zweimal formuliert wären es irgendwann zwei Aussagen. */}
          <span className="label-row group-label" id={`${groupId}-release`}>Freigabe <span className="muted">(Startzustand)</span></span>
          <span className="label-row">
            <label className="checkline">
              <input type="checkbox" checked={executePublic} onChange={(e) => setExecutePublic(e.target.checked)} /> Für andere Betreuer zuweisbar
            </label>
            <InfoHint topic="exerciseExecutePublic" />
          </span>
        </div>
      </section>

      {/* Typ-spezifischer Inhalts-Editor */}
      <section className="card">
        <h3 style={{ marginTop: 0 }}>Inhalt · {typeLabel(type)}</h3>
        {type === "Vocabulary"
          ? <VocabRefPicker selected={vocabRefs} setSelected={setVocabRefs} extra={extra} setExtra={setExtra} />
          : <ConfigEditor type={type} rows={rows} extra={extra} setExtra={setExtra}
              patchRow={patchRow} addRow={addRow} removeRow={removeRow} />}
      </section>

      <div className={`live-region${error ? " banner err" : ""}`} role="status" aria-live="polite">{error}</div>
      <div className={`live-region${okMsg ? " banner ok row" : ""}`} role="status" aria-live="polite"
        style={{ alignItems: "center", gap: 10 }}>
        {okMsg && <>
          <span>{okMsg}</span>
          {justCreated && (
            <button type="button" className="btn ghost inline-btn" style={{ width: "auto", marginLeft: "auto" }}
              onClick={() => setPreview(justCreated)}>🧪 Ausprobieren</button>
          )}
          <Link to={manageHref} className="btn ghost inline-btn"
            style={{ width: "auto", textDecoration: "none", textAlign: "center" }}>Verwalten</Link>
        </>}
      </div>

      <button type="submit" className="btn" style={{ width: "auto", alignSelf: "flex-start" }} disabled={busy || !route}>
        {busy ? "…" : "Übung anlegen"}
      </button>
    </form>

    {preview && <ExercisePreviewModal exerciseId={preview.id} title={preview.title} onClose={() => setPreview(null)} />}
    </>
  );
}

// How many pairs of a pasted list go to the store per request (B-452).
const LIST_SLICE = 50;

/** Vokabel-Inhalt: wählt Store-Vokabeln (Komplextyp) per Id statt inline-Wörter; erlaubt „einfach anlegen". */
export function VocabRefPicker({ selected, setSelected, extra, setExtra }: {
  selected: { key: string; vocabularyId: number }[];
  setSelected: (updater: (k: { key: string; vocabularyId: number }[]) => { key: string; vocabularyId: number }[]) => void;
  extra: Row;
  setExtra: (updater: (e: Row) => Row) => void;
}) {
  const [search, setSearch] = useState("");
  // Feste Suchparameter zum Finden der Store-Vokabeln (zusätzlich zum Freitext): Wortart + Tags.
  const [posFilter, setPosFilter] = useState<PartOfSpeech | "">("");
  const [tagFilter, setTagFilter] = useState<string[]>([]);
  // Sprach-Kombination des Stores: Vokabeln sind sprachgebunden – ohne Filter mischt der Store alle Sprachen
  // (z. B. französische Vokabeln in einer englischen Übung). Standard en→de, frei umstellbar.
  // Das Sprachpaar steht in `extra`, nicht lokal: es wandert mit in die Config, damit der Server später
  // inline ergänzte Wörter im Store anlegen kann (der Item-Endpunkt braucht die Sprachcodes).
  const src = extra.sourceLang || "en";
  const tgt = extra.targetLang || "de";
  const setSrc = (v: string) => setExtra((x) => ({ ...x, sourceLang: v }));
  const setTgt = (v: string) => setExtra((x) => ({ ...x, targetLang: v }));
  const store = useAsync<VocabularyResponse[]>(
    () => api.vocabulary({
      search: search.trim() || undefined,
      sourceLanguage: src, targetLanguage: tgt,
      partOfSpeech: posFilter || undefined,
      tags: tagFilter.length > 0 ? tagFilter : undefined,
    }).then((r) => r.items),
    [search, src, tgt, posFilter, tagFilter]);
  const tagOptions = useAsync<VocabTagResponse[]>(() => api.vocabTags(), []);
  const [qWord, setQWord] = useState("");
  const [qTrans, setQTrans] = useState("");
  // Gleichwertige Übersetzungen gleich beim Anlegen (B-71) – sonst müsste der Vater dafür extra in den Store.
  const [qAlts, setQAlts] = useState<string[]>([]);
  const action = useAction();

  const toggle = (v: VocabularyResponse) =>
    setSelected((cur) => (cur.some((s) => s.key === v.key)
      ? cur.filter((s) => s.key !== v.key)
      : [...cur, { key: v.key, vocabularyId: v.id }]));
  const removeKey = (key: string) => setSelected((cur) => cur.filter((s) => s.key !== key));

  /*
   * B-277: Ohne Schlüssel legt das Store-POST für ein schon vorhandenes Paar einen `_2`-Eintrag an, und die Variante
   * hinge am Duplikat statt an dem Eintrag, den `/vater/vokabeln` zeigt. `reuseExisting` lässt den Server entscheiden,
   * ob es das Wort schon gibt – nur sein Schlüssel faltet Groß/Klein, Akzente und ß so, wie der Store es tut. Eine andere
   * Übersetzung ist ein Homonym und bekommt ihren eigenen Eintrag (B-65, Entscheidung 6); neue Varianten ergänzt der
   * Server zu den vorhandenen.
   */
  async function quickAdd() {
    if (!qWord.trim() || !qTrans.trim()) return;
    const v = await action.runFor(() => api.createVocabulary({
      sourceLanguage: src, targetLanguage: tgt, word: qWord.trim(), translation: qTrans.trim(),
      translationAlternatives: nonEmpty(qAlts) ?? null, reuseExisting: true,
    }));
    if (!v) return;
    // A reused word can sit beyond the store list's one page; without its label the chip would show the raw key.
    setPastedLabels((cur) => ({ ...cur, [v.key]: `${v.word}→${v.translation}` }));
    setSelected((cur) => (cur.some((s) => s.key === v.key) ? cur : [...cur, { key: v.key, vocabularyId: v.id }]));
    setQWord(""); setQTrans(""); setQAlts([]); store.reload();
  }

  /*
   * B-452: a whole list at once. The store answers per pair with id and key, and `reuseExisting` makes a word that is
   * already there come back instead of a `_2` copy (same rule as `quickAdd`) - so pasting a list twice selects the same
   * entries. Sent in slices, so the button can say how far it is and a failing request costs one slice, not the list.
   */
  const [listOpen, setListOpen] = useState(false);
  const [listText, setListText] = useState("");
  const [listProgress, setListProgress] = useState<string | null>(null);
  const listToggle = useRef<HTMLButtonElement>(null);
  // The store list is one page; a pasted pair that is not on it would otherwise show as its raw key.
  const [pastedLabels, setPastedLabels] = useState<Record<string, string>>({});
  const parsed = parseVocabList(listText);
  async function addList() {
    const pairs = parsed.pairs;
    if (pairs.length === 0) return;
    const done = await action.runFor(async () => {
      const all: { key: string; vocabularyId: number; label: string }[] = [];
      const failed: string[] = [];
      // What a thrown slice leaves behind: the earlier slices are in the store already and must end up selected.
      let broke: string | null = null;
      for (let from = 0; from < pairs.length && broke === null; from += LIST_SLICE) {
        const slice = pairs.slice(from, from + LIST_SLICE);
        setListProgress(`${from}/${pairs.length}`);
        try {
          const results = await api.createVocabularyBatch(slice.map((p) => ({
            sourceLanguage: src, targetLanguage: tgt, word: p.word, translation: p.translation,
            translationAlternatives: p.alternatives.length > 0 ? p.alternatives : null, reuseExisting: true,
          })));
          for (const r of results) {
            const pair = slice[r.index];
            if (r.id != null && r.key) all.push({ key: r.key, vocabularyId: r.id, label: `${pair.word}→${pair.translation}` });
            else failed.push(pair.word);
          }
        } catch (e) {
          broke = `ab „${slice[0].word}“ nicht angelegt (${errorMessage(e)}) – „anlegen & wählen“ noch einmal setzt fort`;
        }
      }
      return { all, failed, broke };
    });
    setListProgress(null);
    if (!done) return;
    setPastedLabels((cur) => ({ ...cur, ...Object.fromEntries(done.all.map((a) => [a.key, a.label])) }));
    const chosen = new Set(done.all.map((a) => a.key)).size;
    setSelected((cur) => {
      const have = new Set(cur.map((s) => s.key));
      const fresh = done.all.filter((a) => !have.has(a.key) && (have.add(a.key), true));
      return [...cur, ...fresh.map(({ key, vocabularyId }) => ({ key, vocabularyId }))];
    });
    store.reload();
    if (done.failed.length === 0 && done.broke === null) {
      action.succeed(`${chosen} Vokabeln aus der Liste gewählt.`);
      setListText(""); setListOpen(false);
      // The button that was clicked is gone with the panel; the toggle is where the user came from.
      listToggle.current?.focus();
      return;
    }
    const parts = [
      `${chosen} gewählt`,
      done.failed.length > 0 ? `${done.failed.length} vom Vokabelspeicher abgelehnt: ${done.failed.join("; ")}` : null,
      done.broke,
    ].filter(Boolean);
    action.fail(parts.join(" · "));
  }

  const byKey = new Map((store.data ?? []).map((v) => [v.key, v]));
  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
      {/* Sprach-Kombination des Stores + Richtung des Erkennens. Der Sprachfilter verhindert, dass fremdsprachige
          Vokabeln (z. B. Französisch) in einer Übung anderer Sprache auftauchen. */}
      <div className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
        <div className="field" style={{ maxWidth: 180 }}>
          <label>Quellsprache</label>
          <select aria-label="Quellsprache" value={src} onChange={(e) => setSrc(e.target.value)}>
            {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
          </select>
        </div>
        <span style={{ fontSize: 20, alignSelf: "center", paddingBottom: 4 }} aria-hidden>→</span>
        <div className="field" style={{ maxWidth: 180 }}>
          <label>Zielsprache</label>
          <select aria-label="Zielsprache" value={tgt} onChange={(e) => setTgt(e.target.value)}>
            {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
          </select>
        </div>
        <RecognitionField value={extra.direction} onChange={(direction) => setExtra((x) => ({ ...x, direction }))} />
      </div>
      <ArticleRequiredCheck checked={extra.articleRequired === true}
        onChange={(v) => setExtra((x) => ({ ...x, articleRequired: v }))} />

      {selected.length > 0 && (
        <div className="tokenlist">
          {selected.map((sel) => {
            const v = byKey.get(sel.key);
            return <span className="token" key={sel.key}>{v ? `${v.word}→${v.translation}` : pastedLabels[sel.key] ?? sel.key}<button type="button" aria-label="Entfernen" onClick={() => removeKey(sel.key)}>×</button></span>;
          })}
        </div>
      )}

      {/* Feste Suchparameter: Wortart + Tags (zusätzlich zur Freitextsuche). */}
      <div className="row" style={{ gap: 10, alignItems: "center", flexWrap: "wrap" }}>
        <label className="row" style={{ gap: 6, alignItems: "center", fontSize: 13 }}>
          <span className="muted">Wortart</span>
          <select aria-label="Wortart-Filter" value={posFilter} onChange={(e) => setPosFilter(e.target.value as PartOfSpeech | "")}>
            <option value="">– alle –</option>
            {POS.map((p) => <option key={p} value={p}>{POS_LABEL[p]}</option>)}
          </select>
        </label>
        <span className="row" style={{ gap: 6, alignItems: "center", fontSize: 13 }}>
          <span className="muted">Tags</span>
          {tagFilter.map((name) => (
            <span className="chip" key={name}>{name}
              <button type="button" aria-label={`Tag ${name} entfernen`} onClick={() => setTagFilter((cur) => cur.filter((t) => t !== name))}
                style={{ background: "none", border: "none", color: "inherit", cursor: "pointer", padding: 0, fontSize: 14, lineHeight: 1 }}>×</button>
            </span>
          ))}
          <select aria-label="Tag-Filter hinzufügen" value=""
            onChange={(e) => { const n = e.target.value; if (n) setTagFilter((cur) => (cur.includes(n) ? cur : [...cur, n])); }}>
            <option value="">+ Tag…</option>
            {(tagOptions.data ?? []).filter((t) => !tagFilter.includes(t.name)).map((t) => <option key={t.id} value={t.name}>{t.name}</option>)}
          </select>
        </span>
      </div>
      <ListenAusfall was="Die Tags des Stores" fehler={tagOptions.error} laedt={tagOptions.loading} onRetry={tagOptions.reload} />
      <input placeholder="Store durchsuchen…" value={search} onChange={(e) => setSearch(e.target.value)} aria-label="Vokabel-Store durchsuchen" />
      {/* B-1800: scheitert der Store, steht der Kasten – ein leeres Raster läse der Vater als „Keine Treffer“. */}
      <LadenOderAusfall abfrage={store} was="Die Vokabeln des Stores" schluessel={`${search}|${src}|${tgt}|${posFilter}|${tagFilter.join(",")}`} />
      {inhaltBereit(store) && (
        <div style={{ maxHeight: 240, overflowY: "auto", display: "grid", gridTemplateColumns: "repeat(auto-fill,minmax(200px,1fr))", gap: 6 }}>
          {(store.data ?? []).map((v) => (
            <label key={v.id} className="checkline" style={{ padding: 6, border: "1px solid var(--stroke)", borderRadius: 8 }}>
              <input type="checkbox" checked={selected.some((s) => s.key === v.key)} onChange={() => toggle(v)} />
              <span>{v.word} <span className="muted">→ {v.translation}</span></span>
            </label>
          ))}
          {(store.data?.length ?? 0) === 0 && <span className="muted">Keine Treffer.</span>}
        </div>
      )}

      <div className="row" style={{ gap: 6, alignItems: "flex-end" }}>
        <div className="field" style={{ flex: 1 }}><label htmlFor="vp-word">Neu: Wort</label>
          <input id="vp-word" value={qWord} onChange={(e) => setQWord(e.target.value)} /></div>
        <div className="field" style={{ flex: 1 }}><label htmlFor="vp-translation">Übersetzung</label>
          <input id="vp-translation" value={qTrans} onChange={(e) => setQTrans(e.target.value)} /></div>
        <div className="field" style={{ flex: 1 }}>
          <span className="label-row group-label">Auch richtig <span className="muted">(optional)</span></span>
          <RepeatedTextFields label="Auch richtig" scope="neues Wort" values={qAlts}
            onChange={setQAlts} placeholder="zählt auch als richtig" addLabel="+ Variante" />
        </div>
        <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={action.busy} onClick={quickAdd}>+ anlegen &amp; wählen</button>
      </div>
      <div>
        <button ref={listToggle} type="button" className="btn ghost inline-btn" style={{ width: "auto" }} aria-expanded={listOpen}
          onClick={() => setListOpen((o) => !o)}>📋 Liste einfügen</button>
        {listOpen && (
          <div className="field" style={{ marginTop: 8 }}>
            <FieldLabel htmlFor="vp-list" topic="vocabListPaste">Vokabelliste</FieldLabel>
            <textarea id="vp-list" rows={8} value={listText} onChange={(e) => setListText(e.target.value)}
              placeholder="la ville ; die Stadt" />
            <div className="row" style={{ gap: 8, alignItems: "center", marginTop: 6, flexWrap: "wrap" }}>
              {/* No live region: the text changes with every keystroke. The pairs are shown, not just counted - a
                  list read at the wrong separator looks right as a number and wrong as words. */}
              <span className="muted">
                {parsed.pairs.length} {parsed.pairs.length === 1 ? "Paar" : "Paare"} erkannt
                {parsed.pairs.length > 0 && `, z. B. ${parsed.pairs.slice(0, 2).map((p) => `${p.word} → ${p.translation}`).join(" | ")}`}
                {parsed.rejected.length > 0 && ` · ${parsed.rejected.length} ${parsed.rejected.length === 1 ? "Zeile" : "Zeilen"} ohne Trenner übersprungen: ${parsed.rejected.slice(0, 3).join(" | ")}${parsed.rejected.length > 3 ? " …" : ""}`}
              </span>
              <button type="button" className="btn inline-btn" style={{ width: "auto", marginLeft: "auto" }}
                disabled={action.busy || parsed.pairs.length === 0} onClick={addList}>
                {action.busy ? `Lege an… ${listProgress ?? ""}` : `${parsed.pairs.length} als ${src}→${tgt} anlegen & wählen`}
              </button>
            </div>
          </div>
        )}
      </div>
      <StatusBanner message={action.message} />
      <p className="muted" style={{ margin: 0 }}>{selected.length > 0 ? `${selected.length} gewählt. ` : ""}Vokabeln kommen aus dem Store (Komplextyp) und bleiben über Übungen hinweg verknüpft.</p>
    </div>
  );
}
