import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { LearningDad } from "../components/LearningDad";
import { api } from "../lib/api";
import { useAnsichtAlsKind } from "./AnsichtAlsKind";

export const tagesLobKey = (childId: number) => `pugling.dayPraise.${childId}`;

/** Der zuletzt gefeierte Pflichttag dieses Geräts, oder `null` (nie gefeiert oder kein localStorage). */
export function readPraisedDay(childId: number): string | null {
  try { return localStorage.getItem(tagesLobKey(childId)); } catch { return null; }
}

function writePraisedDay(childId: number, day: string): void {
  // Ohne localStorage (Privatmodus) feiert es bei jedem Laden: harmlos, kein Kontoeffekt.
  try { localStorage.setItem(tagesLobKey(childId), day); } catch { /* siehe oben */ }
}

/**
 * B-5206: Learning Dad klatscht, wenn der letzte Pflichttag voll erfüllt war – einmal je Tag und Gerät. Der Server nennt nur
 * den Tag und ob alles erfüllt war (zustandslos); „schon gefeiert“ merkt sich dieses Gerät. Ein zweites Gerät feiert nochmal.
 * Kein Kontoeffekt, nie Münzen. In der Ansicht als Kind feiert der Vater nicht und schreibt die Marke nicht – sonst verbrauchte er
 * die Feier des Kindes (Muster `AbbuchungsHinweis`). Scheitert das Laden, erscheint nichts.
 */
export function TagesLob({ childId }: { childId: number }) {
  const { t } = useTranslation();
  const ansicht = useAnsichtAlsKind();
  const [tag, setTag] = useState<string | null>(null);

  useEffect(() => {
    let aktiv = true;
    api.myDayPraise().then((p) => {
      if (!aktiv || !p?.allMet || readPraisedDay(childId) === p.day) return;
      if (!ansicht) writePraisedDay(childId, p.day);
      setTag(p.day);
    }, () => {});
    return () => { aktiv = false; };
  }, [childId, ansicht]);

  // Die Region steht immer da (B-134): eine Karte, die erst mit ihrer Region entsteht, wird nicht angesagt.
  return (
    <div role="status" aria-live="polite">
      {tag && (
        <div className="card abbuchungs-hinweis">
          <div className="abbuchungs-kopf">
            <LearningDad action="applause" size="xs" alt="" playKey={tag} />
            <p style={{ margin: 0 }}><strong>{t("tageslob.title")}</strong></p>
            <button type="button" className="btn small" onClick={() => setTag(null)}>{t("tageslob.ok")}</button>
          </div>
        </div>
      )}
    </div>
  );
}
