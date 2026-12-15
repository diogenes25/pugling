import { useState } from "react";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import type { LehrerAuftrag, SchulKlasse } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";

/** Server status codes of a completion row (`AssignmentStatus`), shown to the teacher in German. */
export const AUFTRAG_STATUS: Record<string, string> = {
  done: "erledigt",
  open: "offen",
  overdue: "Frist verpasst",
  pending: "noch kein Plan",
};

/** Wahl Fach → Reihe → Unit, danach die Frist: ein Auftrag verweist auf genau eine Unit (B-1761). */
function NeuerAuftrag({ klasse, onCreated }: { klasse: SchulKlasse; onCreated: () => void }) {
  const action = useAction();
  const faecher = useAsync(() => api.subjects());
  const [subjectId, setSubjectId] = useState("");
  const reihen = useAsync(() => (subjectId ? api.textbookSeries({ subjectId: Number(subjectId) }) : Promise.resolve([])), [subjectId]);
  const [seriesId, setSeriesId] = useState("");
  const units = useAsync(() => (seriesId ? api.seriesUnits(Number(seriesId)) : Promise.resolve([])), [seriesId]);
  const [unitId, setUnitId] = useState("");
  const [frist, setFrist] = useState("");

  async function anlegen(e: React.FormEvent) {
    e.preventDefault();
    if (!unitId || !frist) return;
    if (await action.run(() => api.createClassAssignment(klasse.id, Number(unitId), frist), "Auftrag erteilt.")) {
      setUnitId("");
      setFrist("");
      onCreated();
    }
  }

  return (
    <>
    <LadenOderAusfall abfrage={faecher} was="Die Fächer" />
    <LadenOderAusfall abfrage={reihen} was="Die Lehrwerke" />
    <LadenOderAusfall abfrage={units} was="Die Units" />
    <form className="row" style={{ alignItems: "end", flexWrap: "wrap" }} onSubmit={anlegen} aria-label={`Neuer Auftrag für ${klasse.name}`}>
      <label className="field">
        <span>Fach <Pflicht /></span>
        <select value={subjectId} onChange={(e) => { setSubjectId(e.target.value); setSeriesId(""); setUnitId(""); }}>
          <option value="">– wählen –</option>
          {(faecher.data ?? []).map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
        </select>
      </label>
      <label className="field">
        <span>Lehrwerk <Pflicht /></span>
        <select value={seriesId} disabled={!subjectId} onChange={(e) => { setSeriesId(e.target.value); setUnitId(""); }}>
          <option value="">– wählen –</option>
          {(reihen.stale ? [] : reihen.data ?? []).map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
        </select>
      </label>
      <label className="field">
        <span>Unit <Pflicht /></span>
        <select value={unitId} disabled={!seriesId} onChange={(e) => setUnitId(e.target.value)}>
          <option value="">– wählen –</option>
          {(units.stale ? [] : units.data ?? []).map((u) => <option key={u.id} value={u.id}>{u.label}</option>)}
        </select>
      </label>
      <label className="field">
        <span>Frist <Pflicht /></span>
        <input type="date" value={frist} onChange={(e) => setFrist(e.target.value)} />
      </label>
      <button className="btn" type="submit" disabled={action.busy || !unitId || !frist}>Auftrag erteilen</button>
      <StatusBanner message={action.message} />
    </form>
    </>
  );
}

/** Eine Auftragszeile mit der Erledigungssicht; Kinder zeigen sich nur unter dem Alias, den ihr Vater gewählt hat. */
function AuftragZeile({ klasse, auftrag, onChanged }: { klasse: SchulKlasse; auftrag: LehrerAuftrag; onChanged: () => void }) {
  const [offen, setOffen] = useState(false);
  const action = useAction();
  const zeilen = useAsync(() => (offen ? api.assignmentCompletions(klasse.id, auftrag.id) : Promise.resolve([])), [offen, auftrag.id, auftrag.done, auftrag.open]);
  const ausfall = <LadenOderAusfall abfrage={zeilen} was="Die Erledigung" />;

  async function nachziehen() {
    if (await action.run(() => api.materializeAssignment(klasse.id, auftrag.id), "Aufträge nachgezogen.")) onChanged();
  }

  return (
    <li className="card" aria-label={`Auftrag ${auftrag.unitLabel}`}>
      <strong>{auftrag.subjectName} · {auftrag.unitLabel}</strong>{" "}
      <span className="muted">· Frist {formatDate(auftrag.dueDate)}</span>
      <p>
        {auftrag.done} erledigt · {auftrag.open} offen · {auftrag.overdue} verpasst · {auftrag.pending} ohne Plan
      </p>
      <div className="row">
        <button type="button" className="btn ghost small" style={{ width: "auto" }} aria-expanded={offen}
          onClick={() => setOffen(!offen)} aria-label={`Erledigung zu ${auftrag.unitLabel} ${offen ? "verbergen" : "zeigen"}`}>
          {offen ? "Verbergen" : "Erledigung"}
        </button>
        {auftrag.pending > 0 && (
          <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy}
            onClick={() => void nachziehen()} aria-label={`Aufträge zu ${auftrag.unitLabel} nachziehen`}>Nachziehen</button>
        )}
      </div>
      {offen && (inhaltBereit(zeilen) ? (
        (zeilen.data ?? []).length === 0 ? <p className="muted">Noch keine Mitglieder.</p> : (
          <table className="tbl">
            <thead><tr><th>Kind</th><th>Stand</th><th>Bestanden</th></tr></thead>
            <tbody>
              {(zeilen.data ?? []).map((z) => (
                <tr key={z.alias}>
                  <td>{z.alias}</td>
                  <td>{AUFTRAG_STATUS[z.status] ?? z.status}{z.completedAt ? ` (${formatDate(z.completedAt)})` : ""}</td>
                  <td>{z.passed} / {z.positions}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )
      ) : ausfall)}
      <StatusBanner message={action.message} />
    </li>
  );
}

/** Aufträge einer Klasse (B-1761 ii): zugeklappt, damit die Klassenkarte nur ein Speichern trägt – und erst beim Aufklappen geladen. */
export function KlassenAuftraege({ klasse }: { klasse: SchulKlasse }) {
  const [offen, setOffen] = useState(false);
  return (
    <details onToggle={(e) => setOffen(e.currentTarget.open)}>
      <summary>Aufträge</summary>
      {offen && <AuftraegeInhalt klasse={klasse} />}
    </details>
  );
}

function AuftraegeInhalt({ klasse }: { klasse: SchulKlasse }) {
  const liste = useAsync<LehrerAuftrag[]>(() => api.classAssignments(klasse.id), [klasse.id]);
  const ausfall = <LadenOderAusfall abfrage={liste} was="Die Aufträge" />;
  return (
    <>
      {ausfall}
      {inhaltBereit(liste) && ((liste.data ?? []).length === 0 ? <p className="muted">Noch kein Auftrag erteilt.</p> : (
        <ul className="plain">
          {(liste.data ?? []).map((a) => <AuftragZeile key={a.id} klasse={klasse} auftrag={a} onChanged={liste.reload} />)}
        </ul>
      ))}
      <NeuerAuftrag klasse={klasse} onCreated={liste.reload} />
    </>
  );
}
