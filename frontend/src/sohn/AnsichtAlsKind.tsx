import { createContext, useContext } from "react";
import { useTranslation } from "react-i18next";

/**
 * „Ansicht als Kind" (B-1442) in der Arcade: ein Supervisor sieht die Oberfläche mit dem Stand des Kindes und spielt
 * Übungen und Tests, ohne dass etwas davon zählt. Der Server sperrt jeden anderen Schreibweg ohnehin
 * (`impersonation_read_only`); die Arcade zeigt diese Knöpfe darum gesperrt **mit Hinweis**, statt den Vater erst in
 * eine Fehlermeldung laufen zu lassen.
 *
 * Ein eigener Kontext statt eines Felds am Sohn-Kontext: Bausteine, die Tests ohne Shell rendern, sehen so den Normalfall
 * (`false`), ohne dass jeder Test einen Wert dafür erfinden muss.
 */
const AnsichtContext = createContext(false);

export const AnsichtAlsKindProvider = AnsichtContext.Provider;

/** Läuft gerade eine Ansicht als Kind? */
export function useAnsichtAlsKind(): boolean {
  return useContext(AnsichtContext);
}

/** Das Band oben in der Arcade: wer hier zusieht, dass nichts zählt, und der Weg zurück. */
export function AnsichtBanner({ name, onEnd }: { name: string; onEnd: () => void }) {
  const { t } = useTranslation();
  return (
    // Keine Live-Region: das Band steht vom ersten Bild an da und ändert sich nicht – es gibt nichts anzusagen.
    <div className="ansicht-banner">
      <span><span aria-hidden="true">👀 </span>{t("ansicht.banner", { name })}</span>
      <button type="button" className="chip" onClick={onEnd}>{t("ansicht.end")}</button>
    </div>
  );
}

/** Der Satz unter einem Knopf, den die Ansicht als Kind sperrt – nur dort sichtbar. */
export function AnsichtGesperrt() {
  const { t } = useTranslation();
  if (!useAnsichtAlsKind()) return null;
  return <p className="muted small ansicht-gesperrt">{t("ansicht.locked")}</p>;
}
