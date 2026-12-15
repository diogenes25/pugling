import { useState } from "react";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import type { SchulKlasse } from "../lib/types";
import { confirmAction } from "../lib/ui";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { KlassenAuftraege } from "./KlassenAuftraege";

/** Längster Klassenname, den der Server annimmt (B-1760). */
export const KLASSENNAME_MAX = 80;

/**
 * „Meine Klassen" (B-3300, API aus B-1760): ein Lehrer legt eine Klasse an und gibt den Beitrittscode weiter; die Eltern lösen ihn
 * beim Kind ein (Reiter „Schule"). Der Lehrer sieht nur die Zahl der Mitglieder – die Kinder zeigen sich ihm nur unter dem Namen,
 * den ihr Vater beim Beitritt wählt. Ein neuer Code macht den alten sofort ungültig, die Mitglieder bleiben.
 */
export function VaterKlassen() {
  const klassen = useAsync<SchulKlasse[]>(() => api.myClasses());
  const action = useAction();
  const [name, setName] = useState("");

  async function anlegen(e: React.FormEvent) {
    e.preventDefault();
    if (!name.trim()) return;
    if (await action.run(() => api.createClass(name.trim()), "Klasse angelegt.")) {
      setName("");
      klassen.reload();
    }
  }

  async function neuerCode(k: SchulKlasse) {
    if (!confirmAction(`Neuen Code für „${k.name}“ ausstellen? Der alte Code gilt dann nicht mehr; die Mitglieder bleiben.`)) return;
    if (await action.run(() => api.renewClassCode(k.id), "Neuer Code ausgestellt.")) klassen.reload();
  }

  async function loeschen(k: SchulKlasse) {
    if (!confirmAction(`Klasse „${k.name}“ löschen? Die ${k.memberCount} Mitgliedschaften enden; die Kinder und ihre Familien bleiben unberührt.`)) return;
    if (await action.run(() => api.deleteClass(k.id), "Klasse gelöscht.")) klassen.reload();
  }

  return (
    <section aria-label="Meine Klassen">
      <h2 className="h-section">Meine Klassen</h2>
      <p className="sub">
        Gib den Code der Klasse an die Eltern weiter – sie lösen ihn beim Kind ein. Du siehst nur, wie viele Kinder beigetreten sind.
      </p>
      <LadenOderAusfall abfrage={klassen} was="Die Klassen" />
      {inhaltBereit(klassen) && (
        (klassen.data ?? []).length === 0 ? <p className="muted">Noch keine Klasse angelegt.</p> : (
          <ul className="plain">
            {(klassen.data ?? []).map((k) => (
              <li key={k.id} className="card" aria-label={`Klasse ${k.name}`}>
                <strong>{k.name}</strong>{" "}
                <span className="muted">· {k.memberCount} {k.memberCount === 1 ? "Mitglied" : "Mitglieder"} · angelegt {formatDate(k.createdAt)}</span>
                <p>Beitrittscode: <code aria-label={`Beitrittscode ${k.joinCode.split("").join(" ")}`}>{k.joinCode}</code></p>
                <div className="row">
                  <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy}
                    onClick={() => void neuerCode(k)} aria-label={`Neuen Code für ${k.name} ausstellen`}>Neuer Code</button>
                  <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy}
                    onClick={() => void loeschen(k)} aria-label={`Klasse ${k.name} löschen`}>Löschen</button>
                </div>
                <KlassenAuftraege klasse={k} />
              </li>
            ))}
          </ul>
        )
      )}
      <form className="row" style={{ alignItems: "end" }} onSubmit={anlegen} aria-label="Neue Klasse">
        <label className="field" style={{ flex: 1 }}>
          <span>Name der Klasse <Pflicht /></span>
          <input value={name} maxLength={KLASSENNAME_MAX} onChange={(e) => setName(e.target.value)} placeholder="z. B. 8b Latein" />
        </label>
        <button className="btn" type="submit" disabled={action.busy || !name.trim()}>Klasse anlegen</button>
      </form>
      <StatusBanner message={action.message} />
    </section>
  );
}
