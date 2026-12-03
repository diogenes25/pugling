import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { AddPanel } from "../components/AddPanel";
import { FieldLabel } from "../components/InfoHint";
import { HausaufgabenKontrolle } from "./HausaufgabenKontrolle";
import { ListenAusfall } from "../components/ListenAusfall";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { ApiError, api, errorMessage } from "../lib/api";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import type { SchoolAccount, SchoolHomework } from "../lib/types";
import { confirmAction } from "../lib/ui";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { plusTage } from "./wizardFinish";

/*
 * Der WebUntis-Zugang eines Kindes und seine Hausaufgaben (B-655, API aus B-654), im Reiter „Schule“.
 *
 * Das Passwort geht nur hinein: die Antwort des Servers trägt es nie, und das Feld steht nach dem Speichern wieder leer.
 * Beim Ändern heißt ein leeres Passwortfeld „das gespeicherte bleibt“ – darum ist es nur beim ersten Einrichten Pflicht.
 * Hausaufgaben werden nur auf Knopfdruck abgerufen (jeder Abruf geht live an die Schule), nicht beim Öffnen des Reiters.
 */

/** Text der letzten Abruf-Meldung am Zugang – derselbe Satz wie an der Liste, aus der einen Code-Tabelle. */
function lastFetchText(account: SchoolAccount): string {
  if (!account.lastFetchAt) return "noch nicht abgerufen";
  const when = formatDateTime(account.lastFetchAt);
  return account.lastFetchError
    ? `zuletzt ${when}: ${errorMessage(new ApiError(0, account.lastFetchError, undefined, account.lastFetchError))}`
    : `zuletzt abgerufen ${when}`;
}

/** Wohin „Übung erstellen“ führt: das Fach nur, wenn die Schule es einem Pugling-Fach zuordnen konnte. */
export function exerciseFromHomeworkHref(h: SchoolHomework): string {
  const query = new URLSearchParams();
  if (h.subjectId != null) query.set("subjectId", String(h.subjectId));
  query.set("description", h.text);
  return `/vater/exercises/neu?${query.toString()}`;
}

export function SchulZugangSection({ childId }: { childId: number }) {
  const account = useAsync<SchoolAccount>(() => api.childSchoolAccount(childId), [childId]);
  const save = useAction();
  const fetchAction = useAction();

  const [server, setServer] = useState("");
  const [school, setSchool] = useState("");
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [studentId, setStudentId] = useState("");
  const heute = heuteImLerntag();
  const [from, setFrom] = useState(() => plusTage(heute, -7));
  const [to, setTo] = useState(() => plusTage(heute, 30));
  // Die Zeilen tragen das Kind, für das sie abgerufen wurden: nach einem Kindwechsel stehen sonst fremde Aufgaben da.
  const [homework, setHomework] = useState<{ childId: number; rows: SchoolHomework[] } | null>(null);

  // `stale`: nach einem Kindwechsel steht bis zur Antwort noch der Zugang des vorigen Kindes in `data` – Speichern und Löschen
  // wirkten dann mit dessen Werten auf das neue Kind (B-164). Bis dahin also nichts zeigen.
  const data = account.stale ? null : account.data;
  const configured = data?.configured === true;

  // Die gespeicherten Werte ins Formular – nie das Passwort, das kennt die Antwort nicht. Nur wenn sich der gespeicherte
  // Zugang ändert (Kind, Speichern, Löschen): ein Neuladen nach einem Abruf bringt nur „zuletzt …“ und darf eine laufende
  // Eingabe nicht überschreiben.
  const savedStamp = data ? `${childId}|${data.configured}|${data.updatedAt ?? ""}` : null;
  useEffect(() => {
    if (savedStamp === null) return;
    setServer(data?.server ?? "");
    setSchool(data?.school ?? "");
    setUserName(data?.userName ?? "");
    setStudentId(data?.studentId != null ? String(data.studentId) : "");
    setPassword("");
    // eslint-disable-next-line react-hooks/exhaustive-deps -- bewusst nur am gespeicherten Stand, siehe oben
  }, [savedStamp]);

  const studentIdNumber = Number(studentId);
  const incomplete = !server.trim() || !school.trim() || !userName.trim()
    || !Number.isInteger(studentIdNumber) || studentIdNumber <= 0 || (!configured && !password);

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    if (incomplete) return;
    const ok = await save.run(() => api.setChildSchoolAccount(childId, {
      server: server.trim(), school: school.trim(), userName: userName.trim(),
      password: password === "" ? null : password, studentId: studentIdNumber,
    }), "Schulzugang gespeichert.");
    if (!ok) return;
    setPassword("");
    // Die Liste gehörte zum alten Zugang (etwa einer anderen Schüler-ID) – sie gilt nicht mehr.
    setHomework(null);
    account.reload();
  }

  async function remove() {
    if (!confirmAction("Schulzugang dieses Kindes löschen? Das gespeicherte Passwort ist danach weg.")) return;
    if (!await save.run(() => api.removeChildSchoolAccount(childId), "Schulzugang gelöscht.")) return;
    setHomework(null);
    account.reload();
  }

  async function fetchHomework() {
    const rows = await fetchAction.runFor(() => api.childSchoolHomework(childId, from, to));
    // Ob gelungen oder nicht: der Zugang vermerkt den Abruf, die Zeile „zuletzt …“ zieht nach.
    account.reload();
    // Ein gescheiterter Abruf räumt die alte Liste ab: sie gehört zu einem anderen Zeitraum oder Zugang und sähe aktuell aus.
    setHomework(rows ? { childId, rows } : null);
  }

  const rows = homework?.childId === childId ? homework.rows : null;

  return (
    <section>
      <h3 className="h-section">Schulzugang (WebUntis)</h3>
      <p className="sub">
        Mit dem WebUntis-Zugang deines Kindes holt Pugling seine Hausaufgaben direkt aus der Schule – zum Ansehen und um
        daraus eine Übung zu machen. Gespeichert wird nur der Zugang, das Passwort verschlüsselt und nie wieder angezeigt.
      </p>

      <ListenAusfall was="Die Angaben zum Schulzugang" fehler={account.error} laedt={account.loading} onRetry={account.reload} schluessel={childId} />
      {data && (configured
        ? <p><strong>eingerichtet</strong> · Benutzer {data.userName} · {lastFetchText(data)}</p>
        : <p className="muted">Noch kein Schulzugang eingerichtet.</p>)}

      {data && (
        <AddPanel label={configured ? "Schulzugang ändern" : "Schulzugang einrichten"} defaultOpen={!configured}>
          <form className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }} onSubmit={submit}>
            <div className="field" style={{ maxWidth: 220 }}>
              <FieldLabel htmlFor="school-server" topic="schoolServer">Server <Pflicht /></FieldLabel>
              <input id="school-server" autoComplete="off" value={server} placeholder="nessa.webuntis.com"
                onChange={(e) => setServer(e.target.value)} />
            </div>
            <div className="field" style={{ maxWidth: 220 }}>
              <FieldLabel htmlFor="school-name" topic="schoolName">Schule <Pflicht /></FieldLabel>
              <input id="school-name" autoComplete="off" value={school} onChange={(e) => setSchool(e.target.value)} />
            </div>
            <div className="field" style={{ maxWidth: 200 }}>
              <FieldLabel htmlFor="school-user" topic="schoolUser">Benutzer <Pflicht /></FieldLabel>
              <input id="school-user" autoComplete="off" value={userName} onChange={(e) => setUserName(e.target.value)} />
            </div>
            <div className="field" style={{ maxWidth: 200 }}>
              <FieldLabel htmlFor="school-password" topic="schoolPassword">
                Passwort {configured ? <span className="muted">(leer = unverändert)</span> : <Pflicht />}
              </FieldLabel>
              {/* new-password: sonst füllt der Browser das gespeicherte Eltern-Passwort ungefragt in andere Felder. */}
              <input id="school-password" type="password" autoComplete="new-password" value={password}
                onChange={(e) => setPassword(e.target.value)} />
            </div>
            <div className="field" style={{ maxWidth: 140 }}>
              <FieldLabel htmlFor="school-student" topic="schoolStudentId">Schüler-ID <Pflicht /></FieldLabel>
              <input id="school-student" inputMode="numeric" autoComplete="off" value={studentId}
                onChange={(e) => setStudentId(e.target.value.trim())} />
            </div>
            <button type="submit" className="btn inline-btn" style={{ width: "auto" }} disabled={save.busy || incomplete}>
              Zugang speichern
            </button>
            {configured && (
              <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={save.busy}
                onClick={remove}>
                Zugang löschen
              </button>
            )}
          </form>
        </AddPanel>
      )}
      <StatusBanner message={save.message} />

      {configured && data && <HausaufgabenKontrolle childId={childId} account={data} onImported={account.reload} />}

      {configured && (
        <div style={{ marginTop: 16 }}>
          <h4>Hausaufgaben aus der Schule</h4>
          <div className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
            <div className="field" style={{ maxWidth: 170 }}>
              <label htmlFor="school-from">Von</label>
              <input id="school-from" type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
            </div>
            <div className="field" style={{ maxWidth: 170 }}>
              <label htmlFor="school-to">Bis</label>
              <input id="school-to" type="date" value={to} onChange={(e) => setTo(e.target.value)} />
            </div>
            <button type="button" className="btn inline-btn" style={{ width: "auto" }}
              disabled={fetchAction.busy || !from || !to || from > to} onClick={fetchHomework}>
              {fetchAction.busy ? "Rufe ab…" : "Hausaufgaben abrufen"}
            </button>
          </div>
          <StatusBanner message={fetchAction.message} />
          {rows && (rows.length === 0
            ? <p className="muted">Keine Hausaufgaben in diesem Zeitraum.</p>
            : (
              <ul className="list" aria-label="Hausaufgaben aus der Schule">
                {rows.map((h) => (
                  <li key={h.id} className="item">
                    <div>
                      <strong>{h.subject || "ohne Fach"}</strong> · fällig {formatDate(h.dueOn)}
                      {" · "}
                      {h.completed
                        ? <span className="token ok">✓ erledigt</span>
                        : h.checkedAt != null
                          ? <span className="token ok">✓ abgehakt{h.checkedBy ? ` von ${h.checkedBy}` : ""}</span>
                        : h.missed
                          ? <span className="token warn">⚠ verpasst</span>
                          : <span className="token">offen</span>}
                    </div>
                    {/* Fremder Text aus der Schule: als Text gerendert, nie als HTML. */}
                    <div style={{ whiteSpace: "pre-wrap" }}>{h.text}</div>
                    {h.remark && <div className="muted">Hinweis: {h.remark}</div>}
                    <Link to={exerciseFromHomeworkHref(h)}
                      aria-label={`Übung aus ${h.subject || "Aufgabe"}, fällig ${formatDate(h.dueOn)}, erstellen`}>
                      Übung daraus erstellen
                    </Link>
                  </li>
                ))}
              </ul>
            ))}
        </div>
      )}
    </section>
  );
}
