import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { SCHOOL_TYPES } from "../lib/labels";
import { useExerciseTypes } from "../lib/exerciseTypes";
import { ListenAusfall } from "../components/ListenAusfall";
import type { CategoryResponse, GrammarTopicResponse, SchoolType, SeriesUnitResponse, SubjectResponse, TextbookSeriesResponse } from "../lib/types";

/**
 * Faceted Filter für die Katalog-Übungssuche (Fach, Lehrwerk-Unit, Klasse, Schulart, Typ, Art, Grammatik-Thema,
 * Freitext).
 * Ersetzt das unübersichtliche flache Pulldown beim Zusammenstellen eines Lehrplans. Die Komponente
 * ist zustandslos: der Aufrufer hält den {@link ExerciseFilter} und führt die eigentliche Suche aus.
 *
 * Seit B-106 hängt jede Übung an einer Lehrwerk-Unit statt an einem Kapitel. Die Reihe ist seit B-513 selbst ein
 * Filter (`seriesId`, alle Units der Reihe) – vorher war sie nur Zwischenstufe, und eine Reihe ohne Unit filterte
 * nichts. Die Komponente darf nur mit einem **leeren** `value.seriesUnitId` gestartet werden; ein vorbelegter Aufruf
 * ließe „Unit" einen Wert zeigen, während „Reihe" auf „– alle –" stünde und das Feld gesperrt bliebe.
 */
export interface ExerciseFilter {
  subjectId?: number;
  /** Lehrwerk-Reihe, alle ihre Units (B-513). */
  seriesId?: number;
  seriesUnitId?: number;
  grade?: number;
  schoolType?: SchoolType;
  categoryId?: number;
  type?: string;
  search?: string;
  /** Grammatik-Thema (B-155): die achte Facette, einwertig wie die sieben davor; hängt wie die Art am Fach. */
  grammarTopicId?: number;
}



export function ExerciseFilterBar({ value, onChange, subjects }: {
  value: ExerciseFilter;
  onChange: (next: ExerciseFilter) => void;
  subjects: SubjectResponse[];
}) {
  // Die Reihe filtert selbst (B-513) und gibt die Units zur Auswahl vor; Arten hängen am gewählten Fach.
  const seriesId = value.seriesId ?? "";
  const types = useExerciseTypes();
  const series = useAsync<TextbookSeriesResponse[]>(
    () => api.textbookSeries(value.subjectId ? { subjectId: value.subjectId } : {}), [value.subjectId]);
  const units = useAsync<SeriesUnitResponse[]>(
    () => (seriesId ? api.seriesUnits(seriesId) : Promise.resolve([])), [seriesId]);
  const categories = useAsync<CategoryResponse[]>(
    () => (value.subjectId ? api.categories(value.subjectId) : Promise.resolve([])), [value.subjectId]);
  const topics = useAsync<GrammarTopicResponse[]>(
    () => (value.subjectId ? api.grammarTopics(value.subjectId) : Promise.resolve([])), [value.subjectId]);

  // Vier Auswahllisten, ein Kasten (B-1800): der erste gescheiterte Abruf steht für alle, „Erneut laden“ wiederholt die gescheiterten.
  const facetten = [series, units, categories, topics];

  const set = (patch: Partial<ExerciseFilter>) => onChange({ ...value, ...patch });
  // Fachwechsel macht die fachabhängigen Facetten (Reihe/Unit, Art) hinfällig → mit zurücksetzen.
  const setSubject = (subjectId?: number) => {
    onChange({ ...value, subjectId, seriesId: undefined, seriesUnitId: undefined, categoryId: undefined, grammarTopicId: undefined });
  };
  const hasFilter = value.subjectId != null || value.seriesId != null || value.seriesUnitId != null || value.grade != null
    || value.schoolType != null || value.categoryId != null || value.type != null || (value.search ?? "") !== ""
    || value.grammarTopicId != null;

  return (
    <div className="row" style={{ gap: 8, alignItems: "flex-end", flexWrap: "wrap" }}>
      <ListenAusfall was="Die Filter-Auswahl (Reihen, Units, Arten, Grammatik-Themen)" fehler={series.error ?? units.error ?? categories.error ?? topics.error}
        laedt={facetten.some((f) => f.loading)} onRetry={() => facetten.forEach((f) => { if (f.error) f.reload(); })}
        schluessel={`${value.subjectId ?? ""}|${seriesId}`} style={{ flexBasis: "100%" }} />
      <div className="field" style={{ minWidth: 150 }}>
        <label>Fach</label>
        <select aria-label="Fach-Filter" value={value.subjectId ?? ""}
          onChange={(e) => setSubject(e.target.value ? Number(e.target.value) : undefined)}>
          <option value="">– alle –</option>
          {subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
        </select>
      </div>
      <div className="field" style={{ minWidth: 150 }}>
        <label>Reihe</label>
        <select aria-label="Reihe-Filter" value={seriesId}
          onChange={(e) => set({ seriesId: e.target.value ? Number(e.target.value) : undefined, seriesUnitId: undefined })}>
          <option value="">– alle –</option>
          {series.data?.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
        </select>
      </div>
      <div className="field" style={{ minWidth: 150 }}>
        <label>Unit</label>
        <select aria-label="Unit-Filter" value={value.seriesUnitId ?? ""} disabled={!seriesId}
          onChange={(e) => set({ seriesUnitId: e.target.value ? Number(e.target.value) : undefined })}>
          <option value="">– alle –</option>
          {units.data?.map((u) => <option key={u.id} value={u.id}>{u.label}</option>)}
        </select>
      </div>
      <div className="field" style={{ maxWidth: 110 }}>
        <label>Klasse</label>
        <input type="number" min={1} max={13} aria-label="Klassenstufe-Filter" value={value.grade ?? ""}
          onChange={(e) => set({ grade: e.target.value ? Number(e.target.value) : undefined })} />
      </div>
      <div className="field" style={{ minWidth: 140 }}>
        <label>Schulart</label>
        <select aria-label="Schulart-Filter" value={value.schoolType ?? ""}
          onChange={(e) => set({ schoolType: (e.target.value || undefined) as SchoolType | undefined })}>
          <option value="">– alle –</option>
          {SCHOOL_TYPES.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
      </div>
      <div className="field" style={{ minWidth: 140 }}>
        <label>Typ</label>
        <select aria-label="Typ-Filter" value={value.type ?? ""}
          onChange={(e) => set({ type: e.target.value || undefined })}>
          <option value="">– alle –</option>
          {types.all.map((t) => <option key={t.type} value={t.type}>{t.label}</option>)}
        </select>
      </div>
      <div className="field" style={{ minWidth: 140 }}>
        <label>Art</label>
        <select aria-label="Art-Filter" value={value.categoryId ?? ""} disabled={!value.subjectId}
          onChange={(e) => set({ categoryId: e.target.value ? Number(e.target.value) : undefined })}>
          <option value="">– alle –</option>
          {categories.data?.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
        </select>
      </div>
      {/* Sichtbar beschriftet wie die Facetten daneben (B-155, AK 11) – nicht nur ein Platzhalter. */}
      <div className="field" style={{ minWidth: 170 }}>
        <label>Grammatik-Thema</label>
        <select aria-label="Grammatik-Thema-Filter" value={value.grammarTopicId ?? ""} disabled={!value.subjectId}
          onChange={(e) => set({ grammarTopicId: e.target.value ? Number(e.target.value) : undefined })}>
          <option value="">– alle –</option>
          {topics.data?.map((t) => <option key={t.id} value={t.id}>{t.label}</option>)}
        </select>
      </div>
      <div className="field" style={{ flex: "1 1 160px" }}>
        <label>Suche (Titel/Beschreibung)</label>
        <input aria-label="Freitext-Filter" value={value.search ?? ""}
          onChange={(e) => set({ search: e.target.value || undefined })} placeholder="Stichwort…" />
      </div>
      {hasFilter && (
        <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }}
          onClick={() => onChange({})}>Filter zurücksetzen</button>
      )}
    </div>
  );
}
