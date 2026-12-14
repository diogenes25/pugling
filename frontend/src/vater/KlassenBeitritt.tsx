import { useState } from "react";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import type { KlassenMitgliedschaft } from "../lib/types";
import { confirmAction } from "../lib/ui";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";

/** Längster Alias, den der Server annimmt (B-1760). */
export const ALIAS_MAX = 40;

/**
 * Die Klassen eines Kindes (B-3300, API aus B-1760), im Reiter „Schule": der Vater löst den Code seines Lehrers ein und wählt den
 * Namen, unter dem das Kind dem Lehrer erscheint – er allein entscheidet, wie viel vom Namen die Familie verlässt. Ein Austritt
 * beendet die Mitgliedschaft; der Lehrer sieht das Kind danach nicht mehr.
 */
export function KlassenBeitritt({ childId }: { childId: number }) {
  const mitgliedschaften = useAsync<KlassenMitgliedschaft[]>(() => api.childClassMemberships(childId), [childId]);
  const action = useAction();
  const [code, setCode] = useState("");
  const [alias, setAlias] = useState("");

  async function beitreten(e: React.FormEvent) {
    e.preventDefault();
    if (!code.trim() || !alias.trim()) return;
    if (await action.run(() => api.joinClass(childId, code.trim(), alias.trim()), "Beigetreten.")) {
      setCode("");
      setAlias("");
      mitgliedschaften.reload();
    }
  }

  async function austreten(m: KlassenMitgliedschaft) {
    if (!confirmAction(`Aus der Klasse „${m.className}“ austreten? ${m.teacherName} sieht das Kind danach nicht mehr.`)) return;
    if (await action.run(() => api.leaveClass(childId, m.id), "Ausgetreten.")) mitgliedschaften.reload();
  }

  return (
    <section aria-label="Klassen des Kindes" className="card">
      <h3 className="h-section">Klasse beitreten</h3>
      <LadenOderAusfall abfrage={mitgliedschaften} was="Die Klassen" schluessel={`klassen-${childId}`} />
      {inhaltBereit(mitgliedschaften) && (
        (mitgliedschaften.data ?? []).length === 0 ? <p className="muted">Noch in keiner Klasse.</p> : (
          <ul>
            {(mitgliedschaften.data ?? []).map((m) => (
              <li key={m.id}>
                <strong>{m.className}</strong> <span className="muted">({m.teacherName}) · der Lehrer sieht „{m.alias}“ · seit {formatDate(m.joinedAt)}</span>{" "}
                <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy}
                  onClick={() => void austreten(m)} aria-label={`Aus der Klasse ${m.className} austreten`}>Austreten</button>
              </li>
            ))}
          </ul>
        )
      )}
      <form className="row" style={{ alignItems: "end", flexWrap: "wrap" }} onSubmit={beitreten} aria-label="Klasse beitreten">
        <label className="field">
          <span>Code vom Lehrer <Pflicht /></span>
          <input value={code} autoCapitalize="characters" autoComplete="off" onChange={(e) => setCode(e.target.value)} />
        </label>
        <label className="field">
          <span>Name für den Lehrer <Pflicht /></span>
          <input value={alias} maxLength={ALIAS_MAX} onChange={(e) => setAlias(e.target.value)} placeholder="z. B. Vorname" />
        </label>
        <button className="btn" type="submit" disabled={action.busy || !code.trim() || !alias.trim()}>Beitreten</button>
      </form>
      <StatusBanner message={action.message} />
    </section>
  );
}
