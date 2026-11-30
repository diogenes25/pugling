import { ListenAusfall } from "../components/ListenAusfall";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import type { Homework, SchoolAccount } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";

/** So viele Hausaufgaben zeigt die Kontrolle – etwa zwei Schulwochen mit allen Fächern. */
const TAKE = 40;

/** Der Stand einer Hausaufgabe in den Worten des Vaters. */
export function zustandText(h: Homework): string {
  switch (h.status) {
    case "Accepted": return `angenommen (+${h.rewardCoins} Münzen)`;
    case "Submitted": return "„Ja“ vom Kind – wartet auf Annahme";
    case "Rework": return "zurückgegeben";
    default: return h.penaltyCharged ? `kein „Ja“ – Malus −${h.penaltyCoins} gebucht` : "offen";
  }
}

/** Wann der Timer zuletzt lief, oder dass er noch nie lief. */
function importText(account: SchoolAccount): string {
  return account.lastImportOn ? `zuletzt übernommen am ${formatDate(account.lastImportOn)}` : "noch nie automatisch übernommen";
}

/*
 * Die Hausaufgaben-Kontrolle (B-1260) im Reiter „Schule“: werktags ab 14 Uhr übernimmt der Server die neuen
 * WebUntis-Aufgaben je Fach als Hausaufgabe, fällig heute; das Kind sagt „Ja“ (= Abgabe), der Vater nimmt an und bucht
 * damit die Münzen. „Jetzt übernehmen“ macht dasselbe sofort – ein zweiter Klick findet nichts Neues.
 */
export function HausaufgabenKontrolle({ childId, account, onImported }: {
  childId: number; account: SchoolAccount; onImported: () => void;
}) {
  const liste = useAsync<Homework[]>(() => api.childHomework(childId, TAKE), [childId]);
  const importAction = useAction();
  const accept = useAction();
  // Die Zeilen tragen ihr Kind: im Ladefenster nach einem Kindwechsel gehörten sie sonst zum vorigen (B-170).
  const rows = (liste.data ?? []).filter((h) => h.childId === childId);

  async function importNow() {
    const result = await importAction.runFor(() => api.importChildSchoolHomework(childId));
    onImported();
    if (!result) return;
    if (result.created.length === 0) importAction.succeed("Nichts Neues in WebUntis.");
    else importAction.succeed(`${result.taken} Aufgaben in ${result.created.length} Fächern übernommen.`);
    liste.reload();
  }

  async function annehmen(h: Homework) {
    if (await accept.run(() => api.acceptChildHomework(childId, h.id), "Angenommen, Münzen gebucht.")) liste.reload();
  }

  return (
    <div style={{ marginTop: 16 }}>
      <h4>Hausaufgaben-Kontrolle</h4>
      <p className="sub">
        Montag bis Freitag ab 14 Uhr legt Pugling aus den neuen WebUntis-Aufgaben je Fach eine Hausaufgabe an, fällig am selben
        Tag. Dein Kind bestätigt sie in der App mit „Ja, erledigt“; ohne „Ja“ bis Tagesende kommt der Malus. Die Münzen gibt
        es, wenn du annimmst. · {importText(account)}
      </p>
      <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={importAction.busy} onClick={importNow}>
        {importAction.busy ? "Übernehme…" : "Jetzt übernehmen"}
      </button>
      <StatusBanner message={importAction.message} />

      <ListenAusfall was="Die Hausaufgaben" fehler={liste.error} laedt={liste.loading} onRetry={liste.reload} schluessel={childId} />
      {liste.loading && liste.data === null && <p className="muted">Lade…</p>}
      {liste.data !== null && rows.length === 0 && <p className="muted">Noch keine Hausaufgaben.</p>}
      {rows.length > 0 && (
        <ul className="list" aria-label="Hausaufgaben-Kontrolle">
          {rows.map((h) => (
            <li key={h.id} className="item">
              <div>
                <strong>{h.subjectName ?? "ohne Fach"}</strong> · fällig {formatDate(h.dueOn)} · <span
                  className={h.status === "Accepted" || h.status === "Submitted" ? "token ok" : h.penaltyCharged ? "token warn" : "token"}>
                  {zustandText(h)}
                </span>
              </div>
              <div style={{ whiteSpace: "pre-line" }}>{h.text}</div>
              {h.status === "Submitted" && (
                <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} disabled={accept.busy}
                  onClick={() => annehmen(h)} aria-label={`${h.subjectName ?? "Hausaufgabe"} vom ${formatDate(h.dueOn)} annehmen`}>
                  Annehmen
                </button>
              )}
            </li>
          ))}
        </ul>
      )}
      <StatusBanner message={accept.message} />
    </div>
  );
}
