import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ChildMaterialSection } from "./ChildMaterialSection";
import { SchulZugangSection } from "./SchulZugangSection";
import { KlassenBeitritt } from "./KlassenBeitritt";
import { NotenstufenSection } from "./NotenstufenSection";
import { LeitplankenSection, PauseSection, SupervisorsSection, TimetableSection } from "./ChildCarePanels";
import { TagesplanerSection } from "./Tagesplaene";
import { StatusBanner } from "../components/StatusBanner";
import { SavedNotice } from "../components/SavedNotice";
import { useAuth } from "../lib/auth";
import { Pflicht } from "../components/Pflicht";
import { FieldLabel } from "../components/InfoHint";
import { api } from "../lib/api";
import { useAction } from "../lib/useAction";
import { pinProblem } from "../lib/pin";
import { interestSlug } from "../lib/interests";
import { GENDERS, INTEREST_FACETS, SCHOOL_TYPES, interestFacetLabel } from "../lib/labels";
import { confirmAction } from "../lib/ui";
import { useAsync } from "../lib/useAsync";
import type {
  ChildInterestResponse, ChildrenDashboard, ChildResponse, ContentRating, ExtraTrainingOverview, Gender, InterestFacet,
  InterestTagResponse, SavingsGoal, SchoolType, StudyTimeResponse, SubjectResponse, TowerGameOverview, UpdateChildDto,
} from "../lib/types";
import { ListenAusfall } from "../components/ListenAusfall";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { VaterHausaufgaben } from "./VaterHausaufgaben";
import { SectionPanel, useActiveSection, type SectionTab } from "../components/SectionTabs";

/**
 * Die Reiter des Kind-Hubs. Gruppiert nach der Frage, die der Vater gerade hat – nicht nach dem Endpunkt:
 * „Schule" bündelt Buch, Fachlehrer und Stundenplan, weil sie gemeinsam beschreiben, was gerade dran ist.
 */
export const CHILD_TABS = [
  { key: "profil", label: "👤 Profil" },
  { key: "schule", label: "🎒 Schule" },
  { key: "hausaufgaben", label: "📚 Hausaufgaben" },
  { key: "interessen", label: "❤️ Interessen" },
  { key: "einstellungen", label: "⚙️ Einstellungen" },
  { key: "lerntage", label: "📅 Lerntage" },
  { key: "betreuer", label: "👥 Betreuer" },
] as const satisfies readonly SectionTab[];

/**
 * Das Profil eines Kindes – bis hierher nur über die API pflegbar, obwohl es die Grundlage der
 * Individualisierung ist. Zwei Dinge stehen hier, die anderswo nicht hingehören:
 *
 * 1. **Gewichtete Interessen.** Sie sind kein Freitext, sondern Verweise auf dieselbe Taxonomie, mit der
 *    auch die Bilder getaggt sind – nur deshalb kann der Server „welches Bild passt zu diesem Kind"
 *    überhaupt rechnen. Das Vorzeichen trägt die Hauptaussage: **negativ = Abneigung**, und die schließt
 *    Bilder hart aus, statt sie nur schlechter zu ranken.
 * 2. **Die Bild-Freigabe.** Sie ist die Achse, auf der die Zielgruppen-Trennung ruht; nur der Vater darf
 *    sie heben, und der Standard ist die strengste Stufe.
 */
export function VaterKind() {
  const childId = Number(useParams().childId);
  const child = useAsync<ChildResponse>(() => api.child(childId), [childId]);
  const interests = useAsync<ChildInterestResponse[]>(() => api.childInterests(childId), [childId]);
  const tags = useAsync<InterestTagResponse[]>(() => api.interestTags(), []);
  // Für Unterrichtsmaterial und Stundenplan: die Fächer des Katalogs.
  const subjects = useAsync<SubjectResponse[]>(() => api.subjects(), []);
  const muenzenHeute = useMuenzenHeute(childId);

  const me = child.data;
  const tab = useActiveSection(CHILD_TABS);

  /*
   * Auf `data` prüfen, nicht auf `loading` – aus demselben Grund wie beim Interessen-Editor weiter unten:
   * nach dem Speichern lädt der Datensatz neu, und ein Platzhalter nähme die Formulare für einen Moment
   * aus dem DOM. Sie verlören dabei ihren Zustand samt der Bestätigung, die der Nutzer gerade lesen soll.
   */
  // B-1801: scheitert ein Nachladen (nach dem Speichern), steht der Kasten über den Formularen – sie behalten ihren Zustand.
  const ausfall = <LadenOderAusfall abfrage={child} was="Die Angaben zum Kind" schluessel={childId} />;
  if (!inhaltBereit(child)) return ausfall;
  if (!me) return <div className="banner err">Kind nicht gefunden.</div>;

  return (
    <>
      {ausfall}
      <div className="row" style={{ marginBottom: 8, flexWrap: "wrap" }}>
        <h2 className="h-section">{me.name}</h2>
        <span className="pill">🪙 {me.coins}</span>
        <span className="pill">💎 {me.gems}</span>
        {muenzenHeute.pill}
        {/* `width: auto` ist Pflicht, nicht Kosmetik: `.btn` ist vollbreit: ohne die Angabe füllte der
            Zurück-Knopf die halbe Zeile und quetschte die Münz-/Gem-Anzeigen in den Umbruch. */}
        <AnsichtAlsKindKnopf child={me} />
      </div>
      {muenzenHeute.ausfall}
      {/* Die Rückkehr aus einer abgelaufenen Ansicht als Kind meldet sich hier (B-1442). */}
      <SavedNotice />

      <SparzielZeile childId={childId} />

      {/*
        Reiter statt einer langen Seite (B-534): je Reiter höchstens ein Speichern sichtbar. Die Reiterleiste
        selbst steht im Rahmen (`VaterKindRahmen`), damit sie auch auf Lernstand/Auswertung/Ziele da ist. Die
        Reiter bleiben eingehängt (`SectionPanel`): wer im Profil tippt und kurz in „Schule" nachsieht, findet
        seine ungespeicherte Eingabe beim Zurückkommen wieder.
      */}

      <SectionPanel section="profil" active={tab}><CoreDataSection child={me} onSaved={child.reload} /></SectionPanel>

      <SectionPanel section="schule" active={tab}>
        <NotenstufenSection childId={childId} childName={me.name} />
        {/* Die Fächer speisen die Fach-Auswahl in Unterrichtsmaterial UND Stundenplan (B-172) – scheitert
            der Abruf, fehlt dort die Auswahl. Beide stehen auf diesem Reiter, die Meldung also direkt davor. */}
        <ListenAusfall was="Die Fächer" fehler={subjects.error} laedt={subjects.loading} onRetry={subjects.reload} />
        {/* Klasse und Schulart entscheiden mit, welcher Fachlehrer passt: nach dem Speichern im Profil neu fragen. */}
        <ChildMaterialSection childId={childId} childName={me.name} subjects={subjects.data ?? []}
          kindStand={`${me.grade ?? "-"}:${me.schoolType}`} />
        <TimetableSection key={`timetable-${childId}`} childId={childId} subjects={subjects.data ?? []} />
        <SchulZugangSection childId={childId} />
        <KlassenBeitritt key={`klassen-${childId}`} childId={childId} />
      </SectionPanel>

      {/* B-762: anlegen, Abgaben mit Fotos ansehen, annehmen oder zur Nacharbeit zurückgeben – auch ohne Schulzugang. */}
      <SectionPanel section="hausaufgaben" active={tab}>
        <VaterHausaufgaben childId={childId} subjects={subjects.data ?? []} aktiv={tab === "hausaufgaben"} />
      </SectionPanel>

      <SectionPanel section="interessen" active={tab}>
        <section>
          <h3 className="h-section">Interessen</h3>
          <p className="sub">
            Steuern, welches Bild dein Kind zu einer Vokabel sieht. <strong>Minus-Werte sind Abneigungen</strong> –
            passende Bilder werden dann gar nicht erst gezeigt.
          </p>
          <ListenAusfall was="Die Interessen des Kindes" fehler={interests.error} laedt={interests.loading} onRetry={interests.reload} schluessel={childId} />
          <ListenAusfall was="Die Interessen-Vorschläge" fehler={tags.error} laedt={tags.loading} onRetry={tags.reload} />
          {/*
            Auf `data` prüfen, nicht auf `loading`: nach dem Speichern lädt die Liste neu, und ein
            Platzhalter würde den Editor kurz aus dem DOM nehmen. Er verlöre dabei seinen Zustand –
            samt der Bestätigung, die der Nutzer gerade lesen soll.
          */}
          {interests.showPlaceholder ? <div className="loading">Lade…</div> : interests.data === null ? null : (
            <InterestEditor
              childId={childId}
              current={interests.data}
              known={tags.data ?? []}
              onSaved={() => { interests.reload(); tags.reload(); }}
            />
          )}
        </section>
      </SectionPanel>

      <SectionPanel section="einstellungen" active={tab}>
        <RatingSection child={me} onSaved={child.reload} />
        {/* `key`: das Feld hält seinen Wert lokal – beim Wechsel des Kindes darf es nicht den Wert des vorigen tragen. */}
        <BonusSection key={me.id} child={me} onSaved={child.reload} />
        <StudyTimeSection key={`study-${me.id}`} child={me} />
        <TowerGameSection key={`tower-${me.id}`} child={me} onSaved={child.reload} />
      </SectionPanel>

      {/* Ein eigener Reiter (B-1020): unter „Einstellungen“ standen sonst drei „Speichern“ auf einer Fläche (B-534). */}
      <SectionPanel section="lerntage" active={tab}>
        <PauseSection childId={childId} childName={me.name} />
        {/* `key` nur am Kind, wie beim Bonus: die Felder ziehen den Serverstand selbst nach, ein Neu-Einhängen nähme die
            Bestätigung mit (B-1020). */}
        <LeitplankenSection key={`limits-${me.id}`} child={me} onSaved={child.reload} />
        {/* B-734: der Planer rechnet mit den Leitplanken darüber; im Schattenmodus sieht nur der Vater seine Pläne. */}
        <TagesplanerSection key={`planner-${me.id}`} child={me} onSaved={child.reload} />
      </SectionPanel>

      {/* Wer betreut das Kind – mit gemeinsamem Wallet. */}
      <SectionPanel section="betreuer" active={tab}><SupervisorsSection childId={childId} childName={me.name} /></SectionPanel>
    </>
  );
}

/**
 * „Als ‹Name› ansehen" (B-1442): öffnet die Arcade in diesem Tab mit dem Stand des Kindes von heute, ohne seine PIN.
 * Nichts davon zählt für das Kind; die eigene Sitzung bleibt angemeldet, „Beenden" führt hierher zurück.
 */
export function AnsichtAlsKindKnopf({ child }: { child: ChildResponse }) {
  const action = useAction();
  const { startImpersonation } = useAuth();
  const navigate = useNavigate();
  const open = async () => {
    const login = await action.runFor(() => api.impersonateChild(child.id));
    if (!login) return;
    startImpersonation(login);
    navigate("/sohn");
  };
  return (
    <>
      <button type="button" className="btn ghost small" style={{ width: "auto", marginLeft: "auto" }}
        onClick={() => { void open(); }} disabled={action.busy}>👀 Als {child.name} ansehen</button>
      <StatusBanner message={action.message} style={{ marginTop: 0, flexBasis: "100%" }} />
    </>
  );
}

/**
 * Die Stammdaten des Kindes. Sie gehören hierher, weil sie nach dem Anlegen sonst unerreichbar wären –
 * und zwei von ihnen sind mehr als Beschriftung:
 *
 * * **Die PIN** ist der Login des Kindes. Wird sie beim Anlegen weggelassen, kommt das Kind nicht in
 *   seine App; hier ist die einzige Stelle, an der sie nachgetragen oder geändert werden kann.
 * * **Klasse und Schulart** filtern die Übungssuche im Katalog und im Assistenten – eine falsche Klasse
 *   versteckt also passende Übungen.
 *
 * Die Freitext-Interessen sind absichtlich getrennt von den gewichteten Interessen weiter unten: sie sind
 * die Sprache des KI-Creators (Prosa fürs Modell), nicht das Vokabular der Bildauswahl.
 */
/**
 * Der Formular-Zustand aus dem Server-Stand. Auch die Rücksetz-Quelle nach dem Speichern: der `PATCH`
 * ignoriert `null` bei `birthYear`/`grade` (`HasValue`), ein geleertes Zahlenfeld ist also **kein** Löschen.
 * Ohne das Zurücksetzen stünde danach ein leeres Feld über einem gespeicherten Wert – die Anzeige würde lügen.
 */
function formStateOf(child: ChildResponse) {
  return {
    name: child.name,
    birthYear: child.birthYear?.toString() ?? "",
    grade: child.grade?.toString() ?? "",
    // Der Server kann bei Kindern eine Flags-Kombination liefern ("Realschule, Gymnasium"); für die
    // Auswahl zählt nur ein Einzelwert – Kombinationen fallen auf "None" zurück.
    schoolType: (SCHOOL_TYPES.includes(child.schoolType as SchoolType) ? child.schoolType : "None") as SchoolType | "None",
    gender: child.gender,
    interests: child.interests.join(", "),
    profileNotes: child.profileNotes ?? "",
  };
}

/** Exportiert für den Test (B-380). */
export function CoreDataSection({ child, onSaved }: { child: ChildResponse; onSaved: () => void }) {
  const nav = useNavigate();
  const [form, setForm] = useState(() => formStateOf(child));
  const [pin, setPin] = useState("");
  const action = useAction();

  function up<K extends keyof typeof form>(k: K, v: (typeof form)[K]) {
    setForm((f) => ({ ...f, [k]: v }));
  }

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    // Stumm (B-380, Entscheidung 4): der Knopf ist leer gesperrt, nur Enter im Feld kommt hier an.
    if (!form.name.trim()) return;

    // Nur Geändertes senden (PATCH-Semantik); ein leeres PIN-Feld heißt „unverändert", nicht „löschen".
    const initial = formStateOf(child);
    const dto: UpdateChildDto = {};
    if (form.name.trim() !== child.name) dto.name = form.name.trim();
    // Ein geleertes Zahlenfeld ist ein ausdrücklicher Löschwunsch – im PATCH gilt `null` als
    // „nicht angegeben", also braucht es den Clear-Schalter.
    const year = form.birthYear.trim() === "" ? null : Number(form.birthYear);
    if (year !== child.birthYear) { if (year === null) dto.clearBirthYear = true; else dto.birthYear = year; }
    const grade = form.grade.trim() === "" ? null : Number(form.grade);
    if (grade !== child.grade) { if (grade === null) dto.clearGrade = true; else dto.grade = grade; }
    /*
     * Gegen den **Anzeigewert** vergleichen, nicht gegen `child.schoolType`: bei einer Flags-Kombination
     * zeigt die Auswahl "None", und ein Vergleich mit dem Rohwert wäre immer „geändert" – jedes Speichern
     * (auch ein reines Umbenennen) hätte die Kombination auf None zurückgesetzt.
     */
    if (form.schoolType !== initial.schoolType) dto.schoolType = form.schoolType as SchoolType;
    if (form.gender !== child.gender) dto.gender = form.gender;
    const interests = form.interests.split(",").map((s) => s.trim()).filter(Boolean);
    if (interests.length !== child.interests.length
      || interests.some((x, i) => x !== child.interests[i])) dto.interests = interests;
    // Leerer Text als "" senden, nicht als null: `null` ignoriert der Server, "" löscht die Notiz wirklich.
    const notes = form.profileNotes.trim();
    if (notes !== (child.profileNotes ?? "")) dto.profileNotes = notes;
    const pinError = pinProblem(pin.trim());
    if (pinError) { action.fail(pinError); return; }
    if (pin.trim()) dto.pin = pin.trim();
    if (Object.keys(dto).length === 0) { action.succeed("Nichts zu speichern."); return; }

    const saved = await action.runFor(() => api.updateChild(child.id, dto),
      dto.pin ? "Gespeichert. Die neue PIN gilt ab dem nächsten Login des Kindes." : "Gespeichert.");
    if (!saved) return;
    setPin("");
    // Formular aus der Server-Antwort setzen, nicht aus der Eingabe: so zeigt es immer den echten Stand
    // (etwa einen getrimmten Namen), statt dem Nutzer seine eigene Eingabe als „gespeichert" zu bestätigen.
    setForm(formStateOf(saved));
    onSaved();
  }

  async function remove() {
    if (!confirmAction(
      `„${child.name}" wirklich löschen? Lehrpläne, Fortschritt, Punktekonto, Käufe und Auswertungen `
      + "dieses Kindes gehen mit verloren – auch für alle anderen Betreuer (Mutter, Oma …), die es "
      + "mitbetreuen. Die Übungen im Katalog bleiben erhalten.")) return;
    if (await action.run(() => api.deleteChild(child.id))) nav("/vater");
  }

  return (
    <section>
      <h3 className="h-section">Stammdaten</h3>
      <form onSubmit={submit} style={{ display: "flex", flexDirection: "column", gap: 10 }}>
        <div className="form-grid" style={{ alignItems: "end" }}>
          <div className="field"><label htmlFor="kd-name">Name <Pflicht /></label>
            <input id="kd-name" value={form.name} onChange={(e) => up("name", e.target.value)} /></div>
          <div className="field"><label htmlFor="kd-year">Geburtsjahr</label>
            <input id="kd-year" type="number" min={1990} max={2030} value={form.birthYear} onChange={(e) => up("birthYear", e.target.value)} /></div>
          <div className="field"><label htmlFor="kd-grade">Klasse</label>
            <input id="kd-grade" type="number" min={1} max={13} value={form.grade} onChange={(e) => up("grade", e.target.value)} /></div>
          <div className="field"><label htmlFor="kd-school">Schulart</label>
            <select id="kd-school" value={form.schoolType} onChange={(e) => up("schoolType", e.target.value as SchoolType)}>
              <option value="None">– keine Angabe –</option>
              {SCHOOL_TYPES.map((s) => <option key={s} value={s}>{s}</option>)}
            </select></div>
          <div className="field"><label htmlFor="kd-gender">Geschlecht</label>
            <select id="kd-gender" value={form.gender} onChange={(e) => up("gender", e.target.value as Gender)}>
              {GENDERS.map((g) => <option key={g.value} value={g.value}>{g.label}</option>)}
            </select></div>
          <div className="field"><label htmlFor="kd-pin">PIN <span className="muted">(leer = unverändert)</span></label>
            <input id="kd-pin" value={pin} onChange={(e) => setPin(e.target.value)} placeholder="z.B. 1111" /></div>
        </div>
        <div className="field">
          <label htmlFor="kd-interests">Interessen als Freitext <span className="muted">(kommagetrennt)</span></label>
          <input id="kd-interests" value={form.interests} onChange={(e) => up("interests", e.target.value)}
            placeholder="Fußball, Minecraft, Hunde" />
          <span className="sub">Damit kleidet der KI-Creator Aufgaben ein. Für die Bildauswahl zählen die gewichteten Interessen im Reiter „Interessen".</span>
        </div>
        <div className="field">
          <label htmlFor="kd-notes">Notizen zum Kind <span className="muted">(optional)</span></label>
          <textarea id="kd-notes" rows={2} value={form.profileNotes} onChange={(e) => up("profileNotes", e.target.value)}
            placeholder="z.B. Schwächen bei unregelmäßigen Verben, braucht kurze Einheiten." />
        </div>
        <div className="row" style={{ gap: 8 }}>
          <button type="submit" className="btn inline-btn" style={{ width: "auto" }} disabled={action.busy || !form.name.trim()}>{action.busy ? "Speichere…" : "Speichern"}</button>
        </div>
      </form>
      <StatusBanner message={action.message} style={{ marginTop: 10 }} />
      {/* Abgesetzt statt neben „Speichern": ein Fehlgriff zwischen den beiden kostet sonst das ganze Kind. */}
      <div className="danger-zone">
        <span className="sub" style={{ margin: 0 }}>Löscht Pläne, Fortschritt und Punktekonto dieses Kindes.</span>
        <button type="button" className="btn ghost inline-btn" style={{ width: "auto", marginLeft: "auto", color: "var(--mag, #c0392b)" }}
          disabled={action.busy} onClick={remove}>
          Kind löschen
        </button>
      </div>
    </section>
  );
}

const RATINGS: { value: ContentRating; label: string; hint: string }[] = [
  { value: "Everyone", label: "Für alle", hint: "Standard – nur uneingeschränkt kindgerechte Bilder." },
  { value: "Teen", label: "Ab ca. 12", hint: "Zusätzlich mildere Grusel-/Konflikt-Motive." },
  { value: "Mature", label: "Erwachsene", hint: "Auch drastische oder freizügige Darstellungen." },
];

/** Die Bild-Freigabe. Bewusst eine eigene, erklärte Auswahl statt eines beiläufigen Häkchens. */
function RatingSection({ child, onSaved }: { child: ChildResponse; onSaved: () => void }) {
  const [value, setValue] = useState<ContentRating>(child.allowedContentRating);
  const action = useAction();

  async function save(next: ContentRating) {
    setValue(next);
    if (await action.run(() => api.updateChild(child.id, { allowedContentRating: next }), "Freigabe gespeichert.")) {
      onSaved();
      return;
    }
    // Zurück auf den Serverstand: die Auswahl zeigte sonst eine Freigabe, die gar nicht gilt.
    setValue(child.allowedContentRating);
  }

  return (
    <section>
      <h3 className="h-section">Bild-Freigabe</h3>
      <div className="field" style={{ maxWidth: 320 }}>
        <label htmlFor="rating">Welche Bilder darf {child.name} sehen?</label>
        <select id="rating" value={value} disabled={action.busy} onChange={(e) => save(e.target.value as ContentRating)}>
          {RATINGS.map((r) => <option key={r.value} value={r.value}>{r.label}</option>)}
        </select>
      </div>
      <p className="sub">{RATINGS.find((r) => r.value === value)?.hint}</p>
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
    </section>
  );
}

/**
 * Der Tagesdeckel des Bonus-Trainings (B-533): wie viele Extra-Münzen das Kind am Tag mit zusätzlichen Übungen
 * verdienen darf. Leer = Vorgabe des Servers. Daneben der heutige Stand aus derselben Sicht, die das Kind hat –
 * so sieht der Vater die Wirkung, ohne zu rechnen.
 */
export function BonusSection({ child, onSaved }: { child: ChildResponse; onSaved: () => void }) {
  const own = child.bonusDailyCoinCap ?? null;
  const [value, setValue] = useState(own?.toString() ?? "");
  // Ein halb getipptes `1e` meldet das Zahlenfeld als leer – und leer heißt hier „Vorgabe“. Ohne diese Marke würde ein
  // Tippfehler den eigenen Deckel stillschweigend löschen.
  const [badInput, setBadInput] = useState(false);
  const today = useAsync<ExtraTrainingOverview>(() => api.extraTraining(child.id), [child.id, own]);
  const action = useAction();
  const cap = value.trim() === "" ? null : Number(value);
  const valid = !badInput && (cap === null || (Number.isInteger(cap) && cap >= 0 && cap <= 1000));

  async function save(next: number | null) {
    const dto: UpdateChildDto = next === null ? { clearBonusDailyCoinCap: true } : { bonusDailyCoinCap: next };
    if (await action.run(() => api.updateChild(child.id, dto), next === null ? "Vorgabe gilt wieder." : "Tagesdeckel gespeichert.")) {
      if (next === null) setValue("");
      onSaved();
    }
  }

  return (
    <section>
      <h3 className="h-section">Bonus-Training</h3>
      <p className="sub">
        Sobald genug Tagesziele erfüllt sind (drei, bei weniger Tageszielen alle, und in jedem Fach mindestens eins; Wochenziele zählen dafür nicht – ohne Tagesziele zählen alle Ziele), kann {child.name} Extra-Übungen zum
        aktuellen Thema spielen. Münzen gibt es nur für geprüfte Antworten (Tippen bringt mehr als Auswahl); jede weitere
        Runde derselben Übung am selben Tag zahlt die Hälfte der vorigen, die vierte nichts mehr. Vokabeln werden mit jeder
        Runde schwerer.
      </p>
      <ListenAusfall was="Der heutige Bonus-Stand" fehler={today.error} laedt={today.loading} onRetry={today.reload} schluessel={child.id} />
      {today.data && (
        <p className="sub">
          Bonus-Münzen heute: <strong>{today.data.coinsToday}</strong>
          {today.data.dailyCoinCap != null ? <> von {today.data.dailyCoinCap} 🪙</> : <> 🪙 (ohne Deckel)</>}
          {own === null && " – Vorgabe des Servers"}
        </p>
      )}
      <form className="row" style={{ alignItems: "flex-end", gap: 8, flexWrap: "wrap" }}
        onSubmit={(e) => { e.preventDefault(); if (valid && cap !== own) void save(cap); }}>
        <div className="field" style={{ maxWidth: 220, marginBottom: 0 }}>
          <FieldLabel htmlFor="bonus-cap" topic="bonusDailyCoinCap">Tagesdeckel (Münzen)</FieldLabel>
          <input id="bonus-cap" type="number" min={0} max={1000} step={1} inputMode="numeric" placeholder="Vorgabe"
            value={value} onChange={(e) => { setValue(e.target.value); setBadInput(e.target.validity.badInput); }}
            aria-invalid={!valid || undefined} />
        </div>
        <button type="submit" className="btn small" style={{ width: "auto" }} disabled={action.busy || !valid || cap === own}>Speichern</button>
        {own !== null && (
          <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy} onClick={() => save(null)}>
            Auf Vorgabe zurück
          </button>
        )}
      </form>
      {!valid && <p className="sub">Erlaubt sind ganze Zahlen von 0 bis 1000.</p>}
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
    </section>
  );
}

/**
 * Das Spielzeit-Limit des Handyspiels Vokabel-Türme (B-851): Minuten je Tag, leer = Vorgabe des Servers, 0 = aus.
 * Daneben der heutige Stand aus der Spiel-Sicht des Kindes, damit der Vater die Wirkung sieht.
 */
export function TowerGameSection({ child, onSaved }: { child: ChildResponse; onSaved: () => void }) {
  const own = child.towerGameMinutesPerDay ?? null;
  const [value, setValue] = useState(own?.toString() ?? "");
  // Wie beim Bonus-Deckel: ein halb getipptes Zahlenfeld meldet sich als leer, und leer hieße „Vorgabe“.
  const [badInput, setBadInput] = useState(false);
  const today = useAsync<TowerGameOverview>(() => api.towerGame(child.id), [child.id, own]);
  const action = useAction();
  const minutes = value.trim() === "" ? null : Number(value);
  const valid = !badInput && (minutes === null || (Number.isInteger(minutes) && minutes >= 0 && minutes <= 240));

  async function save(next: number | null) {
    const dto: UpdateChildDto = next === null ? { clearTowerGameMinutesPerDay: true } : { towerGameMinutesPerDay: next };
    if (await action.run(() => api.updateChild(child.id, dto), next === null ? "Vorgabe gilt wieder." : "Spielzeit gespeichert.")) {
      if (next === null) setValue("");
      onSaved();
    }
  }

  return (
    <section>
      <h3 className="h-section">Vokabel-Türme (Handyspiel)</h3>
      <p className="sub">
        Im Spiel weist {child.name} englische Wörter den passenden Türmen zu; jede Zuweisung zählt für den Lernstand.
        Ein gewonnenes Level bringt Münzen, mit eigenem Tagesdeckel.
      </p>
      <ListenAusfall was="Der heutige Spielstand" fehler={today.error} laedt={today.loading} onRetry={today.reload} schluessel={child.id} />
      {today.data && (
        <p className="sub">
          Heute gespielt: <strong>{Math.floor(today.data.playedSecondsToday / 60)}</strong> von{" "}
          {today.data.limitSeconds === 0 ? "0 Minuten (Spiel aus)" : <>{today.data.limitSeconds / 60} Minuten</>}
          {own === null && " – Vorgabe des Servers"} · Spiel-Münzen heute: {today.data.coinsToday} von {today.data.dailyCoinCap} 🪙
        </p>
      )}
      <form className="row" style={{ alignItems: "flex-end", gap: 8, flexWrap: "wrap" }}
        onSubmit={(e) => { e.preventDefault(); if (valid && minutes !== own) void save(minutes); }}>
        <div className="field" style={{ maxWidth: 220, marginBottom: 0 }}>
          <FieldLabel htmlFor="tower-minutes" topic="towerGameMinutesPerDay">Minuten je Tag</FieldLabel>
          <input id="tower-minutes" type="number" min={0} max={240} step={1} inputMode="numeric" placeholder="Vorgabe"
            value={value} onChange={(e) => { setValue(e.target.value); setBadInput(e.target.validity.badInput); }}
            aria-invalid={!valid || undefined} />
        </div>
        <button type="submit" className="btn small" style={{ width: "auto" }} disabled={action.busy || !valid || minutes === own}>Speichern</button>
        {own !== null && (
          <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy} onClick={() => save(null)}>
            Auf Vorgabe zurück
          </button>
        )}
      </form>
      {!valid && <p className="sub">Erlaubt sind ganze Zahlen von 0 bis 240.</p>}
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
    </section>
  );
}

/**
 * Die Mindestlernzeit je Tag und der Malus einer verpassten Zeit (B-5212). Beide Zahlen gehören zusammen und gehen als Ganzes
 * per PUT an den Server (`null` = Vorgabe); die Felder zeigen darum die geltenden Werte, nicht „leer = Vorgabe“. Der Malus
 * wird nur bei scharfem Tagesplaner abgebucht – der Abschnitt sagt es, damit „0 Münzen verloren“ nicht überrascht.
 */
export function StudyTimeSection({ child }: { child: ChildResponse }) {
  const stand = useAsync<StudyTimeResponse>(() => api.studyTime(child.id), [child.id]);
  const [minuten, setMinuten] = useState("");
  const [muenzen, setMuenzen] = useState("");
  const [badInput, setBadInput] = useState(false);
  const action = useAction();
  const data = stand.data;
  // Die Felder übernehmen den Serverstand, sobald er da ist und nach jedem Speichern.
  useEffect(() => {
    if (!data) return;
    setMinuten(String(data.requiredMinutes));
    setMuenzen(String(data.penaltyCoins));
  }, [data]);

  const ganz = (text: string, max: number) => {
    if (text.trim() === "") return null;
    const n = Number(text);
    return Number.isInteger(n) && n >= 0 && n <= max ? n : null;
  };
  const min = ganz(minuten, 600);
  const muenz = ganz(muenzen, 1000);
  const valid = !badInput && min !== null && muenz !== null;
  const unveraendert = !!data && min === data.requiredMinutes && muenz === data.penaltyCoins;

  async function save(dto: { dailyMinutes: number | null; penaltyCoins: number | null }, meldung: string) {
    if (await action.run(() => api.setStudyTime(child.id, dto), meldung)) stand.reload();
  }

  return (
    <section>
      <h3 className="h-section">Mindestlernzeit</h3>
      <p className="sub">
        {child.name} soll jeden Tag mindestens so lange in Pugling üben; das Turmspiel zählt nicht. Bleibt ein Tag darunter,
        kostet das Münzen – abgebucht beim nächsten Login, solange der Tagesplaner scharf ist.
      </p>
      <ListenAusfall was="Der heutige Stand der Lernzeit" fehler={stand.error} laedt={stand.loading} onRetry={stand.reload} schluessel={child.id} />
      {data && (
        <p className="sub">
          Heute geübt: <strong>{Math.floor(data.doneSeconds / 60)}</strong> von {data.requiredMinutes} Minuten
          {data.requiredMinutes === 0 && " (Mindestzeit aus)"}
        </p>
      )}
      <form className="row" style={{ alignItems: "flex-end", gap: 8, flexWrap: "wrap" }}
        onSubmit={(e) => { e.preventDefault(); if (valid && !unveraendert) void save({ dailyMinutes: min, penaltyCoins: muenz }, "Mindestlernzeit gespeichert."); }}>
        <div className="field" style={{ maxWidth: 200, marginBottom: 0 }}>
          <FieldLabel htmlFor="study-minutes" topic="studyMinimum">Minuten je Tag</FieldLabel>
          <input id="study-minutes" type="number" min={0} max={600} step={1} inputMode="numeric" value={minuten}
            onChange={(e) => { setMinuten(e.target.value); setBadInput(e.target.validity.badInput); }}
            aria-invalid={ganz(minuten, 600) === null || undefined} />
        </div>
        <div className="field" style={{ maxWidth: 200, marginBottom: 0 }}>
          <label htmlFor="study-coins">Malus je verpasstem Tag (Münzen)</label>
          <input id="study-coins" type="number" min={0} max={1000} step={1} inputMode="numeric" value={muenzen}
            onChange={(e) => { setMuenzen(e.target.value); setBadInput(e.target.validity.badInput); }}
            aria-invalid={ganz(muenzen, 1000) === null || undefined} />
        </div>
        <button type="submit" className="btn small" style={{ width: "auto" }} disabled={action.busy || !valid || unveraendert || !data}>Speichern</button>
        <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy || !data}
          onClick={() => void save({ dailyMinutes: null, penaltyCoins: null }, "Vorgabe gilt wieder.")}>
          Auf Vorgabe zurück
        </button>
      </form>
      {!valid && <p className="sub">Erlaubt sind ganze Zahlen: Minuten von 0 bis 600, Münzen von 0 bis 1000.</p>}
      <StatusBanner message={action.message} style={{ marginTop: 0 }} />
    </section>
  );
}

/** Skala grob halten: sie wird von einem Menschen gepflegt, nicht kalibriert. */
const WEIGHTS = [
  { value: 3, label: "★★★ Lieblingsthema" },
  { value: 2, label: "★★ mag es" },
  { value: 1, label: "★ ganz nett" },
  { value: -1, label: "✕ eher nicht" },
  { value: -3, label: "✕✕ auf keinen Fall" },
];

/**
 * Bearbeitet die Menge als Ganzes und schickt sie per PUT – genauso, wie der Server sie versteht.
 * Ein Eintrag lässt sich sonst nicht loswerden (PATCH kennt kein „weg").
 */
function InterestEditor({ childId, current, known, onSaved }: {
  childId: number;
  current: ChildInterestResponse[];
  known: InterestTagResponse[];
  onSaved: () => void;
}) {
  const [rows, setRows] = useState<ChildInterestResponse[]>(current);
  const [label, setLabel] = useState("");
  const [facet, setFacet] = useState<InterestFacet>("Franchise");
  const [weight, setWeight] = useState(2);
  const action = useAction();

  // Nach dem Speichern liefert der Server die kanonische Menge (Slugs, aufgelöste Synonyme) – übernehmen.
  useEffect(() => { setRows(current); }, [current]);

  function add(e: React.FormEvent) {
    e.preventDefault();
    const text = label.trim();
    if (!text) return;
    // Nach DERSELBEN Regel wie der Server (interestSlug spiegelt InterestSlug.From): „Brawl Stars" und
    // „brawl-stars" sind ein Eintrag. Ein reiner toLowerCase-Vergleich ließ beide durch – der PUT lief
    // dann in den Unique-Index, und der Slug diente hier zugleich als React-Key und als Griff der
    // Ändern-/Entfernen-Handler, die damit zwei Zeilen als eine behandelten.
    const slug = interestSlug(text);
    if (!slug) {
      action.fail(`„${text}" ergibt kein verwertbares Schlagwort – nimm einen Namen mit Buchstaben oder Zahlen.`);
      return;
    }
    if (rows.some((r) => r.slug === slug || interestSlug(r.label) === slug)) {
      action.fail(`„${text}" steht schon in der Liste.`);
      return;
    }
    // tagId 0 = noch nicht angelegt; der Server legt beim Speichern an (create-if-missing).
    setRows([...rows, { tagId: 0, slug, label: text, facet, weight, createdAt: "" }]);
    setLabel(""); action.clear();
  }

  async function save() {
    const ok = await action.run(() => api.setChildInterests(childId, rows.map((r) => ({
      weight: r.weight,
      // Bekannte Tags per Id (eindeutig), neue per Label – der Server legt sie an bzw. trifft ein Synonym.
      tagId: r.tagId > 0 ? r.tagId : null,
      label: r.tagId > 0 ? null : r.label,
      facet: r.tagId > 0 ? null : r.facet,
    }))), "Interessen gespeichert.");
    if (ok) onSaved();
  }

  const likes = rows.filter((r) => r.weight > 0).sort((a, b) => b.weight - a.weight);
  const dislikes = rows.filter((r) => r.weight < 0);
  // Vorschläge aus dem gemeinsamen Vokabular: was schon an Bildern hängt, führt garantiert zu Treffern.
  const suggestions = known
    .filter((t) => t.mediaCount > 0 && !rows.some((r) => r.slug === t.slug))
    .slice(0, 8);

  return (
    <>
      <form className="form-grid" style={{ alignItems: "end" }} onSubmit={add}>
        <div className="field">
          <label htmlFor="int-label">Interesse</label>
          <input id="int-label" value={label} onChange={(e) => setLabel(e.target.value)} placeholder="z.B. Pokémon" />
        </div>
        <div className="field">
          <FieldLabel htmlFor="int-facet" topic="interestFacet">Art</FieldLabel>
          <select id="int-facet" value={facet} onChange={(e) => setFacet(e.target.value as InterestFacet)}>
            {INTEREST_FACETS.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
          </select>
        </div>
        <div className="field">
          <FieldLabel htmlFor="int-weight" topic="interestWeight">Wie sehr?</FieldLabel>
          <select id="int-weight" value={weight} onChange={(e) => setWeight(Number(e.target.value))}>
            {WEIGHTS.map((w) => <option key={w.value} value={w.value}>{w.label}</option>)}
          </select>
        </div>
        <button type="submit" className="btn inline-btn" style={{ width: "auto" }}>Hinzufügen</button>
      </form>

      {suggestions.length > 0 && (
        <p className="sub" style={{ marginTop: 8 }}>
          Dafür gibt es schon Bilder:{" "}
          {suggestions.map((t) => (
            <button
              key={t.id} type="button" className="btn ghost small" style={{ width: "auto", marginRight: 6 }}
              onClick={() => setRows([...rows, { tagId: t.id, slug: t.slug, label: t.label, facet: t.facet, weight: 2, createdAt: "" }])}
            >+ {t.label}</button>
          ))}
        </p>
      )}

      <InterestList title="Mag" empty="Noch nichts eingetragen." rows={likes} setRows={setRows} all={rows} />
      <InterestList title="Mag nicht" empty="Nichts ausgeschlossen." rows={dislikes} setRows={setRows} all={rows} />

      <div className="row" style={{ marginTop: 12, gap: 8 }}>
        <button type="button" className="btn" style={{ width: "auto" }} disabled={action.busy} onClick={save}>
          {action.busy ? "Speichere…" : "Interessen speichern"}
        </button>
      </div>
      <StatusBanner message={action.message} style={{ marginTop: 10 }} />
    </>
  );
}

function InterestList({ title, empty, rows, setRows, all }: {
  title: string; empty: string;
  rows: ChildInterestResponse[];
  setRows: (r: ChildInterestResponse[]) => void;
  all: ChildInterestResponse[];
}) {
  return (
    <div style={{ marginTop: 12 }}>
      <h4 className="h-section" style={{ fontSize: "1rem" }}>{title}</h4>
      {rows.length === 0 ? <p className="muted">{empty}</p> : (
        <table className="table">
          <thead><tr><th>Thema</th><th>Art</th><th>Wie sehr</th><th /></tr></thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.slug}>
                <td>{r.label}</td>
                <td className="muted">{interestFacetLabel(r.facet)}</td>
                <td>
                  <select
                    aria-label={`Gewichtung für ${r.label}`}
                    value={r.weight}
                    onChange={(e) => setRows(all.map((x) => x.slug === r.slug ? { ...x, weight: Number(e.target.value) } : x))}
                  >
                    {WEIGHTS.map((w) => <option key={w.value} value={w.value}>{w.label}</option>)}
                  </select>
                </td>
                <td style={{ textAlign: "right" }}>
                  <button
                    type="button" className="btn ghost small" style={{ width: "auto" }}
                    aria-label={`${r.label} entfernen`}
                    onClick={() => setRows(all.filter((x) => x.slug !== r.slug))}
                  >Entfernen</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

/**
 * Die Münzen des Tages als Kopfzahl (B-955): dieselbe Zahl mit demselben Wort wie auf der Startseite – die Summe aller verdienten
 * Münzen (`ChildDay.coinsToday`), darum aus demselben Tagesüberblick statt einer eigenen Rechnung. Die Abschnitte darunter
 * zählen nur ihren Teil und heißen darum „Bonus-Münzen heute“ und „Spiel-Münzen heute“.
 *
 * Ein Hook mit zwei Teilen, weil sie an zwei Orten stehen: die Zahl als Pille in der Kopfzeile, ein gescheiterter Abruf als
 * Kasten darunter – in der Zeile risse er die Pillen vom Zurück-Link.
 */
export function useMuenzenHeute(childId: number): { pill: React.ReactNode; ausfall: React.ReactNode } {
  const daily = useAsync<ChildrenDashboard>(() => api.childrenDaily(), [childId]);
  const tag = daily.data?.children.find((c) => c.childId === childId);
  return {
    pill: tag ? <span className="pill">Münzen heute: {tag.coinsToday}</span> : null,
    ausfall: <ListenAusfall was="Die Münzen von heute" fehler={daily.error} laedt={daily.loading} onRetry={daily.reload}
      schluessel={childId} style={{ marginBottom: 8 }} />,
  };
}

/**
 * Das Sparziel des Kindes (B-593), nur lesend: was es sich ausgesucht hat und wie weit es noch ist. Gesetzt wird es vom
 * Kind; der Vater bewegt es über seinen Shop (Preis, Bestand, Angebot aus). Ohne Ziel steht nichts da.
 */
export function SparzielZeile({ childId }: { childId: number }) {
  const goal = useAsync<SavingsGoal | undefined>(() => api.childSavingsGoal(childId), [childId]);
  const g = goal.data;
  // `stale`: nach dem Wechsel zu einem anderen Kind stünde sonst kurz das Ziel des vorigen da (B-170).
  // Ein Ausfall darf nicht wie „kein Sparziel gesetzt“ aussehen (B-1800).
  if (goal.error) return <ListenAusfall was="Das Sparziel" fehler={goal.error} laedt={goal.loading} onRetry={goal.reload} schluessel={childId} />;
  if (!g || goal.stale) return null;
  const coins = g.missingCoins ?? 0;
  const gems = g.missingGems ?? 0;
  const fehlt = !g.available ? "nicht mehr verfügbar"
    : coins === 0 && gems === 0 ? "genug gespart"
    : [coins > 0 ? `noch ${coins} ${coins === 1 ? "Münze" : "Münzen"}` : null,
      gems > 0 ? `${coins > 0 ? "und" : "noch"} ${gems} ${gems === 1 ? "Gem" : "Gems"}` : null,
      g.daysAtPace != null && coins > 0 ? `– im bisherigen Tempo etwa ${g.daysAtPace} ${g.daysAtPace === 1 ? "Tag" : "Tage"}` : null]
      .filter(Boolean).join(" ");
  return <p className="sub" data-testid="sparziel-kind">🎯 Sparziel: <strong>{g.title}</strong> · {fehlt}</p>;
}
