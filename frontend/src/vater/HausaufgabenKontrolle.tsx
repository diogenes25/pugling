import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { formatDate } from "../lib/datum";
import type { SchoolAccount } from "../lib/types";
import { useAction } from "../lib/useAction";

/** Wann der Timer zuletzt lief, oder dass er noch nie lief. */
function importText(account: SchoolAccount): string {
  return account.lastImportOn ? `zuletzt übernommen am ${formatDate(account.lastImportOn)}` : "noch nie automatisch übernommen";
}

/*
 * Der WebUntis-Import (B-1260) im Reiter „Schule“: werktags ab 14 Uhr übernimmt der Server die neuen WebUntis-Aufgaben je
 * Fach als Hausaufgabe, fällig heute. „Jetzt übernehmen“ macht dasselbe sofort – ein zweiter Klick findet nichts Neues.
 * Die Liste mit den Abgabe-Fotos, Annehmen und Nacharbeit steht seit B-762 im Reiter „Hausaufgaben“ – eine Liste, nicht zwei.
 */
export function HausaufgabenKontrolle({ childId, account, onImported }: {
  childId: number; account: SchoolAccount; onImported: () => void;
}) {
  const importAction = useAction();

  async function importNow() {
    const result = await importAction.runFor(() => api.importChildSchoolHomework(childId));
    onImported();
    if (!result) return;
    if (result.created.length === 0) importAction.succeed("Nichts Neues in WebUntis.");
    else importAction.succeed(`${result.taken} Aufgaben in ${result.created.length} Fächern übernommen – zu sehen im Reiter „Hausaufgaben“.`);
  }

  return (
    <div style={{ marginTop: 16 }}>
      <h4>Hausaufgaben-Import</h4>
      <p className="sub">
        Montag bis Freitag ab 14 Uhr legt Pugling aus den neuen WebUntis-Aufgaben je Fach eine Hausaufgabe an, fällig am selben
        Tag. Dein Kind bestätigt sie in der App mit „Ja, erledigt“ – ohne Foto und ohne Münzen; ohne Bestätigung bis Tagesende
        kommt der Malus. Was erledigt ist: Reiter „Hausaufgaben“. · {importText(account)}
      </p>
      <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={importAction.busy} onClick={importNow}>
        {importAction.busy ? "Übernehme…" : "Jetzt übernehmen"}
      </button>
      <StatusBanner message={importAction.message} />
    </div>
  );
}
