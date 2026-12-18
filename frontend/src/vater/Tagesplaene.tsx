import { AddPanel } from "../components/AddPanel";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { ListenAusfall } from "../components/ListenAusfall";
import { LadenOderAusfall } from "../components/LadenOderAusfall";
import { api } from "../lib/api";
import { formatDate, formatDateTime, heuteImLerntag } from "../lib/datum";
import type { ChildResponse, DailyPlan, HomeworkExerciseRequest, DailyTask, DailyTaskCandidate, DailyTaskCandidates } from "../lib/types";
import { confirmAction } from "../lib/ui";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { useState } from "react";
import type { ActionState } from "../lib/useAction";

/*
 * Der Tagesplaner (B-734): je Lerntag ab 6 Uhr ein eingefrorener Plan aus festen Regeln – fällige Wiederholungen zuerst,
 * Gescheitertes eine Stufe leichter, Boden und Deckel aus den Leitplanken. Im **Schattenmodus** sieht nur der Vater die
 * Pläne; sie wirken nicht auf Pflicht, Malus und die App des Kindes. Die Woche im Schatten ist die Messung, ob die Regeln
 * plausibel planen – darum steht an jeder Aufgabe ihre Begründung, und jeder Plan sagt ausdrücklich, dass er nicht wirkt.
 */

/** Was der Schalter dem Vater sagt, wenn er nicht schalten kann – die Regel, mit der auch der Server ablehnt. */
export function planerSchalterHinweis(child: ChildResponse): string | null {
  const komplett = child.dailyTasksMin != null && child.dailyTasksMax != null
    && child.dailyNewWordsMin != null && child.dailyNewWordsMax != null;
  return komplett ? null : "Erst die Leitplanken setzen – ohne Boden und Deckel plant der Tagesplaner nicht.";
}

/**
 * Die Zeile über einem Plan: ob er wirkt. Ein Schattenplan heißt nie „wirksam“. Erschöpfend über den Modus: kommt mit
 * B-736 ein wirksamer Modus dazu, zwingt `tsc` hier zu einer Entscheidung, statt dass er still als Schatten beschriftet wird.
 */
export function planWirkung(plan: DailyPlan, childName: string): string {
  switch (plan.mode) {
    case "Shadow": return `Schattenplan – wirkt nicht auf Pflicht, Malus und die App von ${childName}.`;
    case "Enforced": return `Wirksamer Plan – seine Aufgaben sind die Pflicht des Tages von ${childName}.`;
    case "Off": return "Plan ohne Wirkung.";
    default: { const unbekannt: never = plan.mode; return unbekannt; }
  }
}

/** Der Status des Planers in Worten – erschöpfend aus demselben Grund wie {@link planWirkung}. */
function planerStatus(mode: ChildResponse["plannerMode"]): string {
  switch (mode) {
    case "Off": return "aus";
    case "Shadow": return "im Schattenmodus";
    case "Enforced": return "wirksam";
    default: { const unbekannt: never = mode; return unbekannt; }
  }
}

/**
 * Ob der eingetippte Name den Stichtag freigibt – dieselbe Regel wie am Server (B-737): der Name des Kindes, Groß-/Kleinschreibung
 * und Leerzeichen am Rand egal. Der Knopf bleibt gesperrt, solange sie nicht gilt.
 */
export function stichtagBestaetigt(child: ChildResponse, eingabe: string): boolean {
  return eingabe.trim().toLowerCase() === child.name.trim().toLowerCase();
}

/** Was eine dazulegbare Position heute verlangt (B-1204), z. B. „3 Wiederholungen, 0 neu“. */
export function dosisText(p: Pick<DailyTaskCandidate, "dueReviews" | "newWords" | "selectable">): string {
  // Eine wählbare wortlose oder ganz bekannte Position hat trotzdem eine Runde zu spielen (B-1820) – „0, 0 neu“ läse sich wie
  // „nichts“. Eine abgelehnte Zeile mit leerer Dosis sagt nicht „üben“: ihr Grund daneben widerspräche.
  if (p.dueReviews === 0 && p.newWords === 0) return p.selectable ? "üben, nichts fällig, nichts neu" : "nichts fällig, nichts neu";
  return `${p.dueReviews} ${p.dueReviews === 1 ? "Wiederholung" : "Wiederholungen"}, ${p.newWords} neu`;
}

/** Warum eine Position heute nicht wählbar ist – aus dem Code, den das Dazulegen beantworten würde. */
export function sperrGrund(code: string | null | undefined): string {
  if (code === "task_exists_for_position") return "hat heute schon eine Aufgabe";
  if (code === "task_has_nothing_to_do") return "noch kein Wort eingeführt, und heute ist keine neue Karte mehr frei";
  return "heute nicht wählbar";
}

/**
 * Die Rückfrage ab 18 Uhr (B-1204 Entscheidung 7): eine dazugelegte Aufgabe kostet offen am Tagesende den Malus wie jede andere.
 * Uhrzeit und Restzeit kommen vom Server (deutsche Zeit), nicht aus dem Browser.
 */
export function spaetFrage(d: Pick<DailyTaskCandidates, "hoursLeft" | "penaltyCoins">, kindName: string, titel: string): string {
  const rest = d.hoursLeft === 1 ? "noch 1 Stunde" : `noch ${d.hoursLeft} Stunden`;
  const kosten = d.penaltyCoins > 0
    ? `Bleibt sie offen, kostet das ${kindName} am Tagesende ${d.penaltyCoins} ${d.penaltyCoins === 1 ? "Münze" : "Münzen"}.`
    : "Offen kostet sie keinen Malus, zählt aber zur Pflicht und zur Serie.";
  return `Es ist nach 18 Uhr – bis Tagesende ${rest}. „${titel}“ trotzdem zum heutigen Plan von ${kindName} dazulegen? ${kosten}`;
}

function vermerk(t: DailyTask) {
  const von = dazugelegtVon(t);
  return von && <div className="sub" style={{ margin: 0 }}>{von}</div>;
}

/** Der Vermerk einer vom Vater dazugelegten Aufgabe (B-1204): „von dir“ für die eigene, sonst der Name des Erwachsenen. */
export function dazugelegtVon(t: Pick<DailyTask, "addedByAdultId" | "addedByName" | "addedByYou">): string | null {
  if (t.addedByAdultId == null) return null;
  return t.addedByYou ? "von dir dazugelegt" : `von ${t.addedByName || "einem anderen Betreuer"} dazugelegt`;
}

export function TagesplanerSection({ child, onSaved }: { child: ChildResponse; onSaved: () => void }) {
  const an = child.plannerMode !== "Off";
  const action = useAction();
  const hinweis = planerSchalterHinweis(child);
  // Die Pläne hängen am Schalter: nach dem Einschalten entsteht der heutige Plan beim ersten Lesen. Ausgeschaltet heißt
  // `null`, nicht „leer“: `useAsync` behält das Ergebnis über den Wechsel des Schalters, und ein `[]` aus dem ausgeschalteten
  // Stand stünde als „Noch kein Plan“ da, während der Server den heutigen gerade anlegt – bei einem Ladefehler für immer.
  // Ein Wechsel des Kindes hängt die Fläche neu ein (`key` im Kind-Hub), Daten eines anderen Kindes stehen hier nie.
  // Am Modus, nicht an „an“: der Stichtag (Schatten → scharf) löscht alle Tagespläne, und die Liste darf sie danach nicht zeigen.
  const plans = useAsync(() => (an ? api.childDailyPlans(child.id) : Promise.resolve(null)), [child.id, child.plannerMode]);
  const missing = useAsync(() => (an ? api.childMissingDailyPlans(child.id) : Promise.resolve(null)), [child.id, child.plannerMode]);
  const planListe = plans.data;
  // Eine Sperre für die ganze Liste: ein Streichen nach dem anderen, die Liste liest danach neu.
  const streichen = useAction();

  async function aufgabeStreichen(task: DailyPlan["tasks"][number]) {
    if (!confirmAction(`„${task.exerciseTitle}“ aus dem heutigen Plan von ${child.name} streichen? Sie zählt dann nicht mehr zur Pflicht und kostet keinen Malus.`)) return;
    await streichen.run(() => api.strikeDailyTask(child.id, task.id), `„${task.exerciseTitle}“ gestrichen.`);
    // Auch nach einem Fehler neu lesen: ein 409 (inzwischen begonnen oder von einem anderen Betreuer gestrichen) heißt,
    // die Zeile ist veraltet – sonst bliebe ein Knopf stehen, den der Server ablehnt.
    plans.reload();
  }
  const fehlTage = missing.data;

  async function schalten() {
    if (an && !confirmAction(`Tagesplaner für ${child.name} ausschalten? Es entstehen keine neuen Pläne mehr.`)) return;
    const ok = await action.run(() => api.updateChild(child.id, { plannerMode: an ? "Off" : "Shadow" }),
      an ? "Tagesplaner ausgeschaltet." : "Tagesplaner im Schattenmodus eingeschaltet.");
    if (ok) onSaved();
  }

  return (
    <section>
      <h3 className="h-section">Tagesplaner</h3>
      <p className="sub">
        Der Tagesplaner stellt ab 6 Uhr den Lerntag von {child.name} zusammen: fällige Wiederholungen zuerst, was am letzten
        Lerntag schiefging eine Stufe leichter, neue Karten im Rahmen der Leitplanken. Im Schattenmodus siehst nur du die
        Pläne – sie ändern nichts an Pflicht, Malus und der App von {child.name}.
      </p>
      <p>
        Status: <strong>{planerStatus(child.plannerMode)}</strong>
        {an && child.plannerSince && <> seit {formatDate(child.plannerSince)}</>}.
      </p>
      {/* Nach dem Stichtag gibt es kein Zurück (B-737): der Server lehnt das Ausschalten mit 409 ab, also kein Knopf dafür. */}
      {child.plannerMode === "Enforced" ? (
        <p className="sub">Seit dem Stichtag wirksam – der Tagesplaner lässt sich nicht mehr ausschalten.</p>
      ) : (
        <button type="button" className={an ? "btn ghost small" : "btn small"} style={{ width: "auto" }}
          disabled={action.busy || (!an && hinweis !== null)} onClick={schalten}>
          {an ? "Tagesplaner ausschalten" : "Im Schattenmodus einschalten"}
        </button>
      )}
      {!an && hinweis && <p className="sub">{hinweis}</p>}
      {child.plannerMode === "Shadow" && <StichtagSchritt child={child} action={action} onSaved={onSaved} />}
      <StatusBanner message={action.message} />

      {an && (
        <>
          <ListenAusfall was="Die Tage ohne Plan" fehler={missing.error} laedt={missing.loading} onRetry={missing.reload} schluessel={child.id} />
          {fehlTage && fehlTage.length > 0 && (
            <p className="banner info">
              Ohne Plan (der Server lief nicht): {fehlTage.map((d) => formatDate(d)).join(", ")}. Diese Tage zählen
              wie eine Pause – kein Malus, die Serie bleibt stehen.
            </p>
          )}
          <LadenOderAusfall abfrage={plans} was="Die Tagespläne" schluessel={child.id} />
          <StatusBanner message={streichen.message} />
          {planListe && planListe.length === 0 && (
            <p className="muted">Noch kein Plan – er entsteht an einem Lerntag ab 6 Uhr.</p>
          )}
          {(planListe ?? []).map((plan) => (
            <article key={plan.day} className="card" aria-label={`Tagesplan ${formatDate(plan.day)}`} style={{ marginTop: 12 }}>
              <h4 style={{ margin: "0 0 4px" }}>{formatDate(plan.day)}</h4>
              <p className="sub" style={{ margin: 0 }}>
                {planWirkung(plan, child.name)} Erstellt {formatDateTime(plan.createdAt)}; neue Karten: {plan.newWordsBudget}.
              </p>
              {plan.warnings.map((w) => <p key={w} className="sub">⚠ {w}</p>)}
              {/* B-1205: die eine freiwillige Bonusrunde – keine Aufgabe, ohne Preis; der Sohn sieht sie erst nach der Pflicht. */}
              {plan.bonus && <p className="sub">🎁 Bonusrunde (freiwillig, kostet nichts): {plan.bonus.exerciseTitle} – {plan.bonus.reason}</p>}
              {plan.mode === "Enforced" && plan.day === heuteImLerntag() && (
                <AddPanel label="Eigene Aufgabe dazulegen">
                  <AufgabeDazulegen child={child} onAdded={plans.reload}
                    stand={plan.tasks.map((t) => `${t.id}:${t.struckAt ?? ""}`).join()} />
                </AddPanel>
              )}
              {plan.tasks.length > 0 && (
                <table className="table" aria-label={`Aufgaben ${formatDate(plan.day)}`}>
                  <thead>
                    <tr><th>#</th><th>Fach</th><th>Übung</th><th>Wiederholungen</th><th>Neue Karten</th><th>Warum</th><th>Eingriff</th></tr>
                  </thead>
                  <tbody>
                    {plan.tasks.map((t) => (
                      <tr key={t.id} className={t.struckAt ? "muted" : undefined}>
                        <td>{t.order}</td>
                        <td>{t.subjectName || "–"}</td>
                        <td>{t.exerciseTitle}</td>
                        <td>{t.dueReviews}</td>
                        <td>{t.newWords}</td>
                        <td>{t.reason}</td>
                        <td>
                          {vermerk(t)}
                          {t.struckAt ? `gestrichen am ${formatDateTime(t.struckAt)}`
                            : t.strikable ? (
                              <button type="button" className="btn ghost small" style={{ width: "auto" }}
                                aria-label={`„${t.exerciseTitle}“ streichen`}
                                disabled={streichen.busy} onClick={() => aufgabeStreichen(t)}>
                                Streichen
                              </button>
                            ) : "–"}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </article>
          ))}
          <EntwurfFuerMorgen childId={child.id} childName={child.name} />
          <HausaufgabenOhneUebung childId={child.id} />
        </>
      )}
    </section>
  );
}

/**
 * Der Entwurf des nächsten Pflichttags (B-6200): der Server rechnet ihn bei jedem Lesen neu und speichert ihn nicht – er folgt also
 * der neuesten Hausaufgabe, bis der Tag beginnt; der Plan des Tages entsteht ab 6 Uhr und bleibt dann eingefroren. Ein Entwurf wirkt
 * nie auf Pflicht und Malus. Ein Ladefehler bleibt hier, er blockiert die Pläne darüber nicht.
 */
function EntwurfFuerMorgen({ childId, childName }: { childId: number; childName: string }) {
  const entwurf = useAsync(() => api.childNextDailyPlan(childId), [childId]);
  const plan = entwurf.data;
  return (
    <section aria-label="Entwurf für den nächsten Pflichttag">
      <ListenAusfall was="Der Entwurf" fehler={entwurf.error} laedt={entwurf.loading} onRetry={entwurf.reload} schluessel={childId} />
      {plan && (
        <article className="card" aria-label={`Entwurf ${formatDate(plan.day)}`} style={{ marginTop: 12 }}>
          <h4 style={{ margin: "0 0 4px" }}>Entwurf für {formatDate(plan.day)}</h4>
          <p className="sub" style={{ margin: 0 }}>
            Noch kein Plan: so käme der Tag für {childName}, wenn er jetzt begänne. Der Entwurf folgt der neuesten Hausaufgabe;
            der Plan entsteht ab 6 Uhr und bleibt dann stehen, spätere Änderungen kommen als Zusatz ohne Malus.
          </p>
          {plan.tasks.length === 0 && <p className="muted">Keine Aufgabe vorgesehen.</p>}
          {plan.tasks.length > 0 && (
            <ul className="list" aria-label={`Aufgaben im Entwurf ${formatDate(plan.day)}`}>
              {plan.tasks.map((t) => (
                <li key={`${t.exerciseId}-${t.order}`}>
                  {t.subjectName ? `${t.subjectName}: ` : ""}{t.exerciseTitle}
                  <div className="sub" style={{ margin: 0 }}>{t.reason}</div>
                </li>
              ))}
            </ul>
          )}
        </article>
      )}
    </section>
  );
}

/** Die Zeile eines Auftrags: der Stoff in Worten, soweit der Server ihn bestätigt hat. */
export function auftragText(r: Pick<HomeworkExerciseRequest, "wordFrom" | "wordTo" | "text" | "dueOn">): string {
  const stoff = r.wordFrom != null && r.wordTo != null ? `Wörter ${r.wordFrom}–${r.wordTo}` : "ganze Unit";
  return `${r.text} – ${stoff}, fällig am ${formatDate(r.dueOn)}`;
}

/**
 * Hausaufgaben mit bestätigter Unit, aber ohne spielbare Position (B-6200): der Auftrag für den KI-Creator. Bis eine Übung auf der
 * Unit in einem Plan steht, bleibt die Hausaufgabe beim Aufwärmen; die Liste leert sich von selbst.
 */
function HausaufgabenOhneUebung({ childId }: { childId: number }) {
  const auftraege = useAsync(() => api.childHomeworkExerciseRequests(childId), [childId]);
  const liste = auftraege.data;
  return (
    <section aria-label="Hausaufgaben ohne Übung">
      <ListenAusfall was="Die Hausaufgaben ohne Übung" fehler={auftraege.error} laedt={auftraege.loading} onRetry={auftraege.reload} schluessel={childId} />
      {liste && liste.length > 0 && (
        <>
          <h4 style={{ margin: "12px 0 4px" }}>Hausaufgaben ohne Übung</h4>
          <p className="sub">Zu diesen Hausaufgaben gibt es noch keine Übung im Plan – bis dahin bleibt es beim Aufwärmen.</p>
          <ul className="list" aria-label="Hausaufgaben ohne Übung">
            {liste.map((r) => <li key={r.homeworkId}>{auftragText(r)}</li>)}
          </ul>
        </>
      )}
    </section>
  );
}

/**
 * B-1204: der Vater legt zum heutigen scharfen Plan eine Position eines aktiven Plans dazu – Notbremse, keine Tagesmenge. Was sie
 * verlangt (fällige Wiederholungen, neue Karten nur aus dem Rest der Tagesobergrenze) und ob sie wählbar ist, rechnet der Server;
 * hier steht es nur. Eine Position mit gültiger Aufgabe oder ohne etwas zu tun ist ausgegraut, mit Grund. Nach dem Dazulegen –
 * auch nach einer Ablehnung – lesen Auswahl und Plan neu: ein 409 heißt, die Vorschau ist veraltet.
 */
function AufgabeDazulegen({ child, onAdded, stand }: { child: ChildResponse; onAdded: () => void; stand: string }) {
  // `stand` sind die Aufgaben des Plans samt Streich-Stempel: ein Streichen daneben gibt eine Position frei und Wörter zurück, die
  // Auswahl liest dann neu – sonst bliebe das „Streichen und wieder dazulegen“ (Entscheidung 5) bis zum Neuöffnen gesperrt.
  const kandidaten = useAsync(() => api.dailyTaskCandidates(child.id), [child.id, stand]);
  const [gewaehlt, setGewaehlt] = useState<number | null>(null);
  const dazulegen = useAction();
  const daten = kandidaten.data;
  const wahl = daten?.positions.find((p) => p.planPositionId === gewaehlt && p.selectable) ?? null;
  const gruppe = `dazulegen-${child.id}`;

  async function absenden() {
    if (!daten || !wahl) return;
    // Uhrzeit und Restzeit frisch vom Server: wer das Panel um 17:55 öffnet und um 18:05 klickt, wird trotzdem gefragt.
    const jetzt = await api.dailyTaskCandidates(child.id).catch(() => daten);
    if (jetzt.confirmLate && !confirmAction(spaetFrage(jetzt, child.name, wahl.exerciseTitle))) return;
    const ok = await dazulegen.run(() => api.addDailyTask(child.id, wahl.planPositionId), `„${wahl.exerciseTitle}“ dazugelegt.`);
    if (ok) setGewaehlt(null);
    kandidaten.reload();
    onAdded();
  }

  return (
    <div>
      <p className="sub">
        Die Aufgabe zählt zur Pflicht von {child.name} wie jede andere und steht am Ende der Liste. Fällige Wiederholungen
        kommen immer mit, neue Karten nur, soweit die Tagesobergrenze noch Platz hat.
      </p>
      <LadenOderAusfall abfrage={kandidaten} was="Die wählbaren Positionen" schluessel={child.id} />
      {daten && daten.positions.length === 0 && <p className="muted">Heute hat keine Position eines aktiven Plans eine Pflicht.</p>}
      {daten && daten.positions.length > 0 && (
        <fieldset style={{ border: 0, padding: 0, margin: 0 }}>
          <legend className="sub">Position wählen (neue Karten heute noch frei: {daten.newWordsLeft})</legend>
          {daten.positions.map((p) => (
            <label key={p.planPositionId} className={p.selectable ? "checkline" : "checkline muted"}>
              <input type="radio" name={gruppe} value={p.planPositionId} disabled={!p.selectable || dazulegen.busy}
                checked={gewaehlt === p.planPositionId} onChange={() => setGewaehlt(p.planPositionId)} />
              {p.subjectName ? `${p.subjectName}: ` : ""}{p.exerciseTitle} – {dosisText(p)}
              {!p.selectable && ` (${sperrGrund(p.blocked)})`}
            </label>
          ))}
        </fieldset>
      )}
      <button type="button" className="btn small" style={{ width: "auto", marginTop: 8 }}
        disabled={dazulegen.busy || !wahl} onClick={absenden}>
        Zum heutigen Plan dazulegen
      </button>
      <StatusBanner message={dazulegen.message} />
    </div>
  );
}

/**
 * Der Stichtag (B-737): nach der Schattenwoche schaltet der Vater den Planer scharf. Der Server löscht dabei in einem Schritt
 * Lernstand und Pläne des Kindes – Münzen, Gems, Skins, Shop und Kassenbuch bleiben. Weil es kein Zurück außer der
 * Datensicherung gibt, verlangt der Knopf den Namen des Kindes; den Modus danach liest die Fläche neu vom Server (`onSaved`).
 * Die Meldung trägt die Aktion der Planer-Fläche, damit sie nach dem Umschalten stehen bleibt, wenn dieser Schritt verschwindet.
 */
function StichtagSchritt({ child, action, onSaved }: { child: ChildResponse; action: ActionState; onSaved: () => void }) {
  const [eingabe, setEingabe] = useState("");
  const bereit = stichtagBestaetigt(child, eingabe);

  async function setzen() {
    if (!bereit) return;
    if (!confirmAction(`Stichtag für ${child.name} jetzt setzen? Lernstand und alle Pläne werden gelöscht – das lässt sich nicht rückgängig machen.`)) return;
    const ergebnis = await action.runFor(() => api.plannerCutoff(child.id, eingabe));
    if (!ergebnis) return;
    action.succeed(`Stichtag gesetzt – der Tagesplaner ist wirksam. Gelöscht: ${ergebnis.studyPlans} Pläne mit ${ergebnis.planPositions} `
      + `Positionen, ${ergebnis.itemProgress} Wort-Lernstände, ${ergebnis.testAttempts} Tests. Lege jetzt die neuen Pläne an.`);
    setEingabe("");
    onSaved();
  }

  return (
    <div className="card" style={{ marginTop: 12 }}>
      <h4 style={{ margin: "0 0 4px" }}>Stichtag: Tagesplaner scharf schalten</h4>
      <p className="sub">
        Ab dem Stichtag sind die Aufgaben des Tagesplans die Pflicht von {child.name}. Dafür werden Lernstand, Tests, Verlauf und
        alle Lehrpläne von {child.name} gelöscht und die Serie beginnt neu. Münzen, Gems, Skins, Shop-Käufe und das Kassenbuch
        bleiben. Heute gilt danach keine Pflicht mehr; ab dem nächsten Lerntag plant der Planer aus den Plänen, die du danach anlegst.
      </p>
      <p className="banner info">
        Es gibt kein Zurück außer der Datensicherung: Der Heimnetz-Start legt bei jedem Start eine Kopie
        (<code>pugling.db.bak-auto-…</code>) an. Setze den Stichtag nicht mitten in einer laufenden Klausurvorbereitung.
      </p>
      <label htmlFor={`stichtag-${child.id}`}>Zur Bestätigung den Namen „{child.name}“ eintippen <Pflicht /></label>
      <input id={`stichtag-${child.id}`} autoComplete="off" value={eingabe} onChange={(e) => setEingabe(e.target.value)} />
      <button type="button" className="btn red small" style={{ width: "auto", marginTop: 8 }}
        disabled={action.busy || !bereit} onClick={setzen}>
        Stichtag setzen
      </button>
    </div>
  );
}
