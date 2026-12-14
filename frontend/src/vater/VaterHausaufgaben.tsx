import { useEffect, useRef, useState, type FormEvent } from "react";
import { AddPanel } from "../components/AddPanel";
import { ListenAusfall } from "../components/ListenAusfall";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import { hausaufgabeName } from "../lib/hausaufgabe";
import type { Homework, HomeworkPhoto, HomeworkStoff, SubjectResponse } from "../lib/types";
import { confirmAction } from "../lib/ui";
import { useAction, type ActionMessage } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";

/** So viele Hausaufgaben zeigt die Liste – etwa zwei Schulwochen mit allen Fächern. */
const TAKE = 40;

/** Der Stand einer Hausaufgabe in den Worten des Vaters. */
export function zustandText(h: Homework): string {
  switch (h.status) {
    case "Accepted": return `angenommen (+${h.rewardCoins} Münzen)`;
    case "Done": return "vom Kind erledigt (aus der Schule, ohne Münzen)";
    case "Submitted": return "abgegeben – wartet auf dich";
    case "Rework": return "zur Nacharbeit zurückgegeben";
    default:
      if (h.penaltyCharged) return `nicht abgegeben – Malus −${h.penaltyCoins} gebucht`;
      // B-1590: Fällt die Frist in eine Pause, bucht der Server keinen Malus – die Liste verspricht ihn dann auch nicht.
      return h.penaltyWaived ? "offen – kein Malus (Pause)" : "offen";
  }
}

/*
 * Die Hausaufgaben eines Kindes (B-762) im Kind-Hub: von Hand anlegen, die Abgaben mit ihren Fotos ansehen, annehmen
 * (bucht die Münzen einmal) oder mit einer Zeile Begründung zur Nacharbeit zurückgeben. Das Foto zeigt die Upload-Zeit
 * des Servers daneben – der Blick des Vaters ist der Schutz gegen ein altes Foto (B-687 Entscheidung 4). WebUntis-Aufgaben
 * (B-1260) landen in derselben Liste.
 *
 * `aktiv` sagt, ob der Reiter offen ist (B-1322): Der Kind-Hub hängt seine Reiter nur aus der Sicht, nicht aus. Beim
 * Öffnen lädt die Liste neu, damit ein Import aus dem Reiter „Schule“ ankommt; die Fotos holt sie nur, solange sie offen ist.
 */
export function VaterHausaufgaben({ childId, subjects, aktiv = true }: {
  childId: number; subjects: readonly SubjectResponse[]; aktiv?: boolean;
}) {
  const liste = useAsync<Homework[]>(() => api.childHomework(childId, TAKE), [childId]);
  const warAktiv = useRef(aktiv);
  const { reload } = liste;
  useEffect(() => {
    if (aktiv && !warAktiv.current) reload();
    warAktiv.current = aktiv;
  }, [aktiv, reload]);
  // Die Zeilen tragen ihr Kind: im Ladefenster nach einem Kindwechsel gehörten sie sonst zum vorigen (B-170).
  const rows = (liste.data ?? []).filter((h) => h.childId === childId);
  // „Gelöscht“ steht über der Liste: die Zeile geht samt ihrer eigenen Meldung (B-1323). Sie trägt ihr Kind wie die Zeilen
  // und weicht der nächsten Änderung an einer Zeile, die ihre eigene Meldung bringt.
  const [geloescht, setGeloescht] = useState<{ childId: number; message: ActionMessage } | null>(null);

  return (
    <section>
      <h3 className="h-section">Hausaufgaben</h3>
      <p className="sub">
        Dein Kind gibt eine Hausaufgabe mit einem bis fünf Fotos vom Heft ab. Ohne Abgabe bis zum Ende des Fälligkeitstags
        kostet sie den Malus; die Münzen gibt es, wenn du annimmst. Die Fotos sieht nur ihr beide – 30 Tage nach der
        Annahme löscht Pugling sie. Hausaufgaben aus der Schule bestätigt dein Kind mit „Ja, erledigt“ – ohne Foto, ohne
        deine Annahme und ohne Münzen; der Malus bei Versäumnis bleibt, außer die Frist liegt in einer Pause.
      </p>
      {/* Leerfall offen (B-534). `key`: `defaultOpen` gilt nur beim Einhängen – vor dem ersten Laden wüsste es nichts. */}
      <AddPanel key={liste.data === null ? "laedt" : "geladen"} label="Neue Hausaufgabe"
        defaultOpen={liste.data !== null && rows.length === 0}>
        <AnlegeFormular childId={childId} subjects={subjects} onCreated={() => { setGeloescht(null); liste.reload(); }} />
      </AddPanel>

      <StatusBanner message={geloescht?.childId === childId ? geloescht.message : null} />
      <ListenAusfall was="Die Hausaufgaben" fehler={liste.error} laedt={liste.loading} onRetry={liste.reload} schluessel={childId} />
      {liste.loading && liste.data === null && <p className="muted">Lade…</p>}
      {liste.data !== null && rows.length === 0 && <p className="muted">Noch keine Hausaufgaben.</p>}
      {rows.length > 0 && (
        <ul className="list" aria-label="Hausaufgaben">
          {rows.map((h) => <HausaufgabeZeile key={h.id} h={h} childId={childId} fotos={aktiv}
            onChanged={() => { setGeloescht(null); liste.reload(); }}
            onDeleted={(name) => { setGeloescht({ childId, message: { ok: true, text: `${name} gelöscht.` } }); liste.reload(); }} />)}
        </ul>
      )}
    </section>
  );
}

function AnlegeFormular({ childId, subjects, onCreated }: {
  childId: number; subjects: readonly SubjectResponse[]; onCreated: () => void;
}) {
  const [text, setText] = useState("");
  const [dueOn, setDueOn] = useState(() => heuteImLerntag());
  const [subjectId, setSubjectId] = useState("");
  const save = useAction();

  async function anlegen(e: FormEvent) {
    e.preventDefault();
    if (!text.trim() || !dueOn) return;
    const dto = { text: text.trim(), dueOn, subjectId: subjectId ? Number(subjectId) : null };
    if (await save.run(() => api.createChildHomework(childId, dto), "Hausaufgabe angelegt.")) {
      setText("");
      onCreated();
    }
  }

  return (
    <form onSubmit={anlegen} className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
      <div className="field" style={{ maxWidth: 200 }}>
        <label htmlFor="hw-subject">Fach</label>
        <select id="hw-subject" value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
          <option value="">– ohne Fach –</option>
          {subjects.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
        </select>
      </div>
      <div className="field" style={{ flex: "1 1 260px" }}>
        <label htmlFor="hw-text">Aufgabe <Pflicht /></label>
        <input id="hw-text" value={text} maxLength={2000} onChange={(e) => setText(e.target.value)}
          placeholder="z. B. S. 12 Nr. 3 a–c" />
      </div>
      <div className="field" style={{ maxWidth: 170 }}>
        <label htmlFor="hw-due">Fällig am <Pflicht /></label>
        <input id="hw-due" type="date" value={dueOn} onChange={(e) => setDueOn(e.target.value)} />
      </div>
      <button type="submit" className="btn inline-btn" style={{ width: "auto" }} disabled={save.busy || !text.trim() || !dueOn}>
        Anlegen
      </button>
      <StatusBanner message={save.message} />
    </form>
  );
}

/** Der Stoff als Satz (B-3100): „Unit 3 – Growing up, Wörter 1–5“, ohne Bereich die ganze Unit. */
export function stoffText(s: HomeworkStoff): string {
  return s.wordFrom != null && s.wordTo != null ? `${s.unitLabel}, Wörter ${s.wordFrom}–${s.wordTo}` : `${s.unitLabel} (ganze Unit)`;
}

function HausaufgabeZeile({ h, childId, fotos, onChanged, onDeleted }: {
  h: Homework; childId: number; fotos: boolean; onChanged: () => void; onDeleted: (name: string) => void;
}) {
  const accept = useAction();
  const rework = useAction();
  const remove = useAction();
  const stoff = useAction();
  const [note, setNote] = useState("");
  const [nacharbeit, setNacharbeit] = useState(false);
  const busy = accept.busy || rework.busy || remove.busy || stoff.busy;
  // Ohne Fach die erste Textzeile: fachlose WebUntis-Importe eines Tages hießen sonst alle gleich (B-761).
  const name = `${hausaufgabeName(h) ?? "Hausaufgabe"} vom ${formatDate(h.dueOn)}`;

  // B-3100: nur die Bestätigung des Vaters zählt; der Vorschlag aus dem Text wird erst hier zur Zuordnung.
  async function stoffSetzen(s: HomeworkStoff | null) {
    const dto = s ? { seriesUnitId: s.seriesUnitId, wordFrom: s.wordFrom ?? null, wordTo: s.wordTo ?? null }
      : { seriesUnitId: null, wordFrom: null, wordTo: null };
    if (await stoff.run(() => api.setChildHomeworkStoff(childId, h.id, dto), s ? "Stoff bestätigt." : "Stoff entfernt.")) onChanged();
  }

  async function annehmen() {
    if (await accept.run(() => api.acceptChildHomework(childId, h.id), "Angenommen, Münzen gebucht.")) onChanged();
  }

  async function zurueckgeben(e: FormEvent) {
    e.preventDefault();
    if (!note.trim()) return;
    if (await rework.run(() => api.reworkChildHomework(childId, h.id, note.trim()), "Zur Nacharbeit zurückgegeben.")) {
      setNote("");
      setNacharbeit(false);
      onChanged();
    }
  }

  // Eine vertippte Aufgabe kostete das Kind sonst den Malus; Gebuchtes bleibt im Ledger (Server, DELETE).
  async function loeschen() {
    if (!confirmAction(`${name} löschen? Die Fotos gehen mit; schon gebuchte Münzen oder ein Malus bleiben.`)) return;
    if (await remove.run(() => api.deleteChildHomework(childId, h.id))) onDeleted(name);
  }

  return (
    <li className="item">
      <div>
        <strong>{h.subjectName ?? "ohne Fach"}</strong> · fällig {formatDate(h.dueOn)} · <span
          className={h.status === "Accepted" || h.status === "Submitted" || h.status === "Done" ? "token ok" : h.penaltyCharged ? "token warn" : "token"}>
          {zustandText(h)}
        </span>
      </div>
      <div style={{ whiteSpace: "pre-line" }}>{h.text}</div>
      {h.stoff ? (
        <p className="sub">
          Stoff: {stoffText(h.stoff)}{" "}
          <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={busy}
            onClick={() => stoffSetzen(null)} aria-label={`Stoff von ${name} entfernen`}>Entfernen</button>
        </p>
      ) : h.stoffSuggestion && (
        <p className="sub">
          Vorschlag aus dem Text: {stoffText(h.stoffSuggestion)} – zählt erst, wenn du es bestätigst.{" "}
          <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={busy}
            onClick={() => stoffSetzen(h.stoffSuggestion!)} aria-label={`Vorschlag für ${name} übernehmen`}>Übernehmen</button>
        </p>
      )}
      {h.reworkNote && h.status !== "Accepted" && h.status !== "Done" && <p className="sub">Deine Notiz: {h.reworkNote}</p>}
      {h.submissions.map((s) => (
        <div key={s.id} style={{ marginTop: 6 }}>
          <p className="sub">
            Abgabe am {formatDateTime(s.submittedAt)}{s.inTime ? "" : " (nach der Frist)"}
            {s.photos.length === 0 && (h.fromSchool ? " – „Ja, erledigt“ (aus der Schule, ohne Foto)" : " – ohne Foto (vor der Foto-Pflicht)")}
          </p>
          {fotos && s.photos.length > 0 && (
            <div className="row" style={{ gap: 8, flexWrap: "wrap" }}>
              {s.photos.map((p, i) => <AbgabeFoto key={p.id} childId={childId} homeworkId={h.id} photo={p}
                alt={`Foto ${i + 1} der Abgabe ${name}`} />)}
            </div>
          )}
        </div>
      ))}
      <div className="row" style={{ gap: 8, marginTop: 6, flexWrap: "wrap" }}>
        {h.status === "Submitted" && (
          <>
            <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={busy}
              onClick={annehmen} aria-label={`${name} annehmen`}>
              Annehmen
            </button>
            {!nacharbeit && (
              <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={busy}
                onClick={() => setNacharbeit(true)} aria-label={`${name} zur Nacharbeit zurückgeben`}>
                Nacharbeit…
              </button>
            )}
          </>
        )}
        <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={busy}
          onClick={loeschen} aria-label={`${name} löschen`}>
          Löschen
        </button>
      </div>
      {h.status === "Submitted" && nacharbeit && (
        <form onSubmit={zurueckgeben} className="row" style={{ gap: 8, alignItems: "flex-end", flexWrap: "wrap", marginTop: 6 }}>
          <div className="field" style={{ flex: "1 1 240px" }}>
            <label htmlFor={`hw-note-${h.id}`}>Was fehlt? <Pflicht /></label>
            <input id={`hw-note-${h.id}`} value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
          </div>
          <button type="submit" className="btn inline-btn" style={{ width: "auto" }} disabled={busy || !note.trim()}>
            Zurückgeben
          </button>
          <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={busy}
            onClick={() => { setNacharbeit(false); setNote(""); }}>
            Abbrechen
          </button>
        </form>
      )}
      <StatusBanner message={accept.message ?? rework.message ?? remove.message ?? stoff.message} />
    </li>
  );
}

/**
 * Ein Abgabe-Foto, geholt mit dem Token (nie über eine öffentliche Adresse, B-761). Ein Klick öffnet es groß im selben
 * Fenster; die Upload-Zeit steht darunter. Ein gelöschtes Foto sagt, warum es fehlt; eines, das sich nicht laden ließ, bietet
 * „Nochmal laden“ (B-1323).
 */
export function AbgabeFoto({ childId, homeworkId, photo, alt }: {
  childId: number; homeworkId: number; photo: HomeworkPhoto; alt: string;
}) {
  const [versuch, setVersuch] = useState(0);
  // Das Ergebnis trägt seinen Schlüssel: nach einem Wechsel des Fotos (oder einem neuen Versuch) gilt es nicht mehr, und
  // weder das alte Bild noch der alte Fehler bleiben stehen (B-1323).
  const schluessel = `${childId}/${homeworkId}/${photo.id}/${versuch}`;
  const [stand, setStand] = useState<{ schluessel: string; url: string | null; fehler: boolean } | null>(null);
  const [gross, setGross] = useState(false);
  const geloescht = photo.deletedAt != null;

  useEffect(() => {
    if (geloescht) return;
    let alive = true;
    let objectUrl: string | null = null;
    api.childHomeworkPhoto(childId, homeworkId, photo.id).then(
      (u) => { if (alive) { objectUrl = u; setStand({ schluessel, url: u, fehler: false }); } else URL.revokeObjectURL(u); },
      () => { if (alive) setStand({ schluessel, url: null, fehler: true }); },
    );
    return () => { alive = false; if (objectUrl) URL.revokeObjectURL(objectUrl); };
  }, [childId, homeworkId, photo.id, geloescht, schluessel]);

  const aktuell = stand?.schluessel === schluessel ? stand : null;
  const zeit = <span className="sub">hochgeladen {formatDateTime(photo.uploadedAt)}</span>;
  if (geloescht) return <span className="sub">Foto gelöscht am {formatDate(photo.deletedAt!)} (30 Tage nach der Annahme)</span>;
  if (aktuell?.fehler) {
    return (
      <span className="sub">
        Foto ließ sich nicht laden · {zeit}{" "}
        <button type="button" className="btn ghost small" style={{ width: "auto" }} onClick={() => setVersuch((v) => v + 1)}
          aria-label={`${alt} nochmal laden`}>
          Nochmal laden
        </button>
      </span>
    );
  }
  const url = aktuell?.url ?? null;
  return (
    <figure style={{ margin: 0 }}>
      {url ? (
        <button type="button" className="btn ghost" style={{ width: "auto", padding: 0 }} onClick={() => setGross(!gross)}
          aria-expanded={gross} aria-label={gross ? `${alt} verkleinern` : `${alt} groß zeigen`}>
          <img src={url} alt={alt} style={{ display: "block", maxWidth: gross ? "min(100%, 900px)" : 160, height: "auto" }} />
        </button>
      ) : <span className="muted">Lade Foto…</span>}
      <figcaption>{zeit}</figcaption>
    </figure>
  );
}
