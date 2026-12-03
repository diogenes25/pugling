import { useState } from "react";
import { Link } from "react-router-dom";
import { ListenAusfall } from "../components/ListenAusfall";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import type { ChildResponse, SchoolHomework } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { gruppiere, mitHaken, ohneHaken } from "./hausaufgabenUebersicht";
import { plusTage } from "./wizardFinish";

/*
 * Die Hausaufgaben aller Kinder aus WebUntis auf einen Blick: was sie aufhaben, was sie aufhatten und nicht erledigt haben,
 * und was erledigt ist. WebUntis lässt gemachte Aufgaben oft offen stehen – der Vater hakt sie hier als „gesehen, erledigt“
 * ab, und sein Haken steht über dem der Schule (der Server rechnet „verpasst“ danach). Beim Öffnen wird je Kind live
 * abgerufen: die Seite gibt es, um genau das zu sehen.
 */

/** Wie weit die Übersicht zurück- und vorausschaut: vier Wochen Rückstand reichen, um Liegengebliebenes zu sehen. */
const TAGE_ZURUECK = 28;
const TAGE_VORAUS = 28;

export function VaterHausaufgabenUebersicht() {
  const children = useAsync<ChildResponse[]>(() => api.children(), []);
  return (
    <section>
      <h2 className="h-section">Hausaufgaben</h2>
      <p className="muted">
        Die Hausaufgaben deiner Kinder aus WebUntis – die letzten vier Wochen und die nächsten vier. WebUntis zeigt
        gemachte Aufgaben oft als offen; hake sie hier ab, dann gelten sie als erledigt.
      </p>
      {children.loading && children.data === null ? <div className="loading">Lade…</div>
        : children.error ? <ListenAusfall was="Deine Kinder" fehler={children.error} laedt={children.loading} onRetry={children.reload} />
        : children.data?.length === 0 ? <p className="muted">Noch kein Kind angelegt.</p>
        : children.data?.map((c) => <KindHausaufgaben key={c.id} child={c} />)}
    </section>
  );
}

interface Abruf {
  childId: number;
  configured: boolean;
  rows: SchoolHomework[];
}

function KindHausaufgaben({ child }: { child: ChildResponse }) {
  const heute = heuteImLerntag();
  const abruf = useAsync<Abruf>(async () => {
    const account = await api.childSchoolAccount(child.id);
    if (!account.configured) return { childId: child.id, configured: false, rows: [] };
    const rows = await api.childSchoolHomework(child.id, plusTage(heute, -TAGE_ZURUECK), plusTage(heute, TAGE_VORAUS));
    return { childId: child.id, configured: true, rows };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- „heute“ wechselt nur über Mitternacht; ein Neuladen holt es nach
  }, [child.id]);
  const action = useAction();
  // Nach einem Haken wird nicht neu abgerufen (jeder Abruf geht live an die Schule): die Zeile nimmt die Antwort an.
  // Die Änderungen tragen den Abruf, zu dem sie gehören – nach einem Neuladen gilt wieder, was der Server sagt.
  const [geaendert, setGeaendert] = useState<{ abruf: Abruf; zeilen: Map<number, SchoolHomework> } | null>(null);

  const data = abruf.data?.childId === child.id ? abruf.data : null;
  const zeilen = data?.rows.map((h) => (geaendert?.abruf === data ? geaendert.zeilen.get(h.id) : undefined) ?? h) ?? [];

  function ersetze(h: SchoolHomework) {
    if (!data) return;
    setGeaendert((prev) => {
      const map = new Map(prev?.abruf === data ? prev.zeilen : []);
      map.set(h.id, h);
      return { abruf: data, zeilen: map };
    });
  }

  async function abhaken(h: SchoolHomework) {
    const check = await action.runFor(() => api.checkChildSchoolHomework(child.id, h.id));
    if (check) ersetze(mitHaken(h, check));
  }

  async function hakenWeg(h: SchoolHomework) {
    if (await action.run(() => api.uncheckChildSchoolHomework(child.id, h.id))) ersetze(ohneHaken(h, heute));
  }

  const g = gruppiere(zeilen);
  const gesperrt = action.busy || abruf.stale;

  return (
    <div style={{ marginTop: 20 }} aria-label={`Hausaufgaben von ${child.name}`} role="region">
      <h3>{child.name}</h3>
      {abruf.loading && data === null ? <div className="loading">Rufe die Hausaufgaben aus der Schule ab…</div>
        : abruf.error ? <ListenAusfall was={`Die Hausaufgaben von ${child.name}`} fehler={abruf.error} laedt={abruf.loading}
          onRetry={abruf.reload} schluessel={child.id} />
        : data && !data.configured ? (
          <p className="muted">
            Kein Schulzugang eingerichtet. <Link to={`/vater/kind/${child.id}?bereich=schule`}>WebUntis-Zugang einrichten</Link>
          </p>
        ) : data && (
          <>
            <StatusBanner message={action.message} />
            <Gruppe titel="Nicht erledigt" leer="Nichts liegen geblieben." rows={g.nichtErledigt} warn>
              {(h) => <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={gesperrt}
                onClick={() => abhaken(h)} aria-label={`${h.subject || "Aufgabe"}, fällig ${formatDate(h.dueOn)}, als erledigt abhaken`}>
                ✓ Gesehen, erledigt</button>}
            </Gruppe>
            <Gruppe titel="Aktuell auf" leer="Gerade nichts auf." rows={g.aktuell}>
              {(h) => <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={gesperrt}
                onClick={() => abhaken(h)} aria-label={`${h.subject || "Aufgabe"}, fällig ${formatDate(h.dueOn)}, als erledigt abhaken`}>
                ✓ Schon erledigt</button>}
            </Gruppe>
            <details>
              <summary>Erledigt ({g.erledigt.length})</summary>
              <Gruppe rows={g.erledigt} leer="Noch nichts erledigt.">
                {(h) => h.checkedAt != null
                  ? <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={gesperrt}
                    onClick={() => hakenWeg(h)} aria-label={`Haken bei ${h.subject || "Aufgabe"}, fällig ${formatDate(h.dueOn)}, entfernen`}>
                    Haken entfernen</button>
                  : null}
              </Gruppe>
            </details>
          </>
        )}
    </div>
  );
}

function Gruppe({ titel, leer, rows, warn, children }: {
  titel?: string;
  leer: string;
  rows: SchoolHomework[];
  warn?: boolean;
  children: (h: SchoolHomework) => React.ReactNode;
}) {
  return (
    <div style={{ marginTop: 10 }}>
      {titel && <h4>{titel} {rows.length > 0 && <span className={warn ? "token warn" : "token"}>{rows.length}</span>}</h4>}
      {rows.length === 0 ? <p className="muted">{leer}</p> : (
        <ul className="list" aria-label={titel ?? "Erledigt"}>
          {rows.map((h) => (
            <li key={h.id} className="item">
              <div>
                <strong>{h.subject || "ohne Fach"}</strong> · fällig {formatDate(h.dueOn)}
                {h.completed && <> · <span className="token ok">✓ in WebUntis</span></>}
                {h.checkedAt != null && <> · <span className="token ok">
                  ✓ abgehakt{h.checkedBy ? ` von ${h.checkedBy}` : ""} am {formatDateTime(h.checkedAt)}</span></>}
                {h.childConfirmedAt != null && !h.completed && h.checkedAt == null && <> · <span className="token">
                  Kind sagt: erledigt ({formatDateTime(h.childConfirmedAt)})</span></>}
              </div>
              {/* Fremder Text aus der Schule: als Text gerendert, nie als HTML. */}
              <div style={{ whiteSpace: "pre-wrap" }}>{h.text}</div>
              {h.remark && <div className="muted">Hinweis: {h.remark}</div>}
              {children(h)}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
