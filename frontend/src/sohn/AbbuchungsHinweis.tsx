import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { LearningDad, type DadAction } from "../components/LearningDad";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { signedAmount } from "../lib/labels";
import { useErrorMessage } from "../lib/chromeText";
import type { PenaltyNotice } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAnsichtAlsKind } from "./AnsichtAlsKind";

/**
 * B-773: wie sehr Learning Dad sich über die verpassten Tage ärgert. Eine Abbuchung = wütend, zwei bis drei = Monster,
 * ab vier Kampfansage. Gezählt wird, was die Karte ohnehin listet (Anzahl gebuchter Malusse), nicht die Münzhöhe:
 * Der Ärger wächst mit der Zahl der verpassten Pflichten, nicht mit dem Preis einer einzelnen.
 */
export function dadReaktion(anzahl: number): DadAction {
  if (anzahl >= 4) return "starts-fight";
  if (anzahl >= 2) return "become-monster";
  return "become-angry";
}

/**
 * Was beim Öffnen nach verpassten Tagen abgebucht wurde (B-1692, Vater-Entscheidung: Summe, aufklappbar, verschwindet
 * nach dem Bestätigen). Der Server bucht die Malusse erst beim nächsten Login; ohne diese Karte sähe das Kind sie nur am
 * Kontostand. Die Karte zeigt, was der Server liefert, und bestätigt bis zur neuesten gezeigten Id – ein Malus, der
 * inzwischen dazukam, bleibt stehen. Scheitert das Laden, erscheint nichts: die Karte ist kein Pflichtweg.
 */
export function AbbuchungsHinweis({ childId }: { childId: number }) {
  const { t } = useTranslation();
  const action = useAction(useErrorMessage());
  // In der Ansicht als Kind (B-1442) blendet „Verstanden" die Karte nur aus: bestätigt hat sie das Kind nicht.
  const ansicht = useAnsichtAlsKind();
  const [hinweis, setHinweis] = useState<PenaltyNotice | null>(null);

  useEffect(() => {
    let aktiv = true;
    api.myPenaltyNotice().then((n) => { if (aktiv) setHinweis(n); }, () => {});
    return () => { aktiv = false; };
  }, [childId]);

  const bis = hinweis?.upToEntryId;
  async function verstanden() {
    if (bis == null) return;
    if (ansicht || await action.run(() => api.markPenaltyNoticeSeen(bis))) setHinweis(null);
  }

  // Die Region steht immer da (B-134): eine Karte, die erst mit ihrer Region entsteht, wird nicht angesagt.
  return (
    <div role="status" aria-live="polite">
      {hinweis && bis != null && (
        <div className="card abbuchungs-hinweis">
          {/* Der Betrag als Menge, nicht als negative Zahl: „-40 Münzen“ läse der Screenreader als „Bindestrich 40“. */}
          <div className="abbuchungs-kopf">
            {/* Dekoration: die Aussage steht als Text daneben; bei „Bewegung reduzieren“ zeigt der Clip sein Standbild. */}
            <LearningDad action={dadReaktion(hinweis.entries.length)} size="xs" alt="" playKey={bis} />
            <p style={{ margin: 0 }}><strong>{t("abbuchung.title", { count: -hinweis.total })}</strong></p>
          </div>
          {/* Kompakt über dem Pfad (B-220): Anzahl im Aufklapper, Aufklapper und Knopf in einer Zeile. */}
          <div className="abbuchungs-zeile">
            <details>
              <summary>{t("abbuchung.details", { count: hinweis.entries.length })}</summary>
              <ul className="abbuchungs-liste">
                {/* Dieselbe Schreibweise wie im Konto (`signedAmount`, B-425): typografisches Minus und Münzsymbol. */}
                {hinweis.entries.map((e) => (
                  <li key={e.id}><span>{e.reason}</span> <b className="tabnum" style={{ color: "var(--danger,#ff6b6b)" }}>{signedAmount(e.amount, "Coins")}</b></li>
                ))}
              </ul>
            </details>
            <button type="button" className="btn small" disabled={action.busy} onClick={verstanden}>{t("abbuchung.ok")}</button>
          </div>
          <StatusBanner message={action.message} />
        </div>
      )}
    </div>
  );
}
