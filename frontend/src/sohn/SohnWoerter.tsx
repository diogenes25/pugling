import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import type { Paged } from "../lib/uiTypes";
import type { WordMastery } from "../lib/types";
import { useSohn } from "./SohnApp";
import { ordneNachWissen, WortZeile } from "./WortZeile";

/**
 * Die Wörter des Kindes mit ihrem Wissensgrad, schwächste zuerst (B-1158, Entscheidungen 5 und 7). Gezeigt wird die
 * Vorgabe (die Bedeutung), die Lösung erst auf Antippen. Der Server liefert nur Wörter, die das Kind schon beantwortet hat –
 * ein ungesehenes Wort steht nicht da. Die Bausteine liegen in `WortZeile.tsx`.
 *
 * Grenze: der Server schneidet nach der Beherrschung bei 500 Wörtern, und diese Seite ordnet nur, was sie bekommt. Bei mehr
 * als 500 Wörtern können schwache Wörter fehlen, die nach dem Wissensgrad oben stünden – darum sagt die Zeile „die ersten N
 * von M“ und nicht „die schwächsten“.
 */
export function SohnWoerter() {
  const { t } = useTranslation();
  const { childId } = useSohn();
  // Bis an die Server-Obergrenze (MaxTake = 500); mehr Wörter meldet die Zeile unten, statt zu tun, als gäbe es keine.
  const words = useAsync<Paged<WordMastery>>(() => api.childWordMastery(childId, { take: 500 }), [childId]);
  const [offen, setOffen] = useState<ReadonlySet<number>>(new Set());

  const toggle = (id: number) => setOffen((prev) => {
    const next = new Set(prev);
    if (!next.delete(id)) next.add(id);
    return next;
  });

  if (words.loading && words.data === null) return <div className="sohn-body"><div className="loading">{t("words.loading")}</div></div>;
  // Ein gescheitertes Lesen hat einen Weg zurück: ohne Knopf bliebe dem Kind nur der Neustart der App. (`ListenAusfall` ist
  // der Vater-Baustein mit festem deutschem Text; die Arcade spricht über `t()`.)
  if (words.error) return (
    <div className="sohn-body">
      <div className="error-box" role="alert">
        {t("words.loadFailed")} {words.error}
        <button type="button" className="btn ghost small" style={{ width: "auto", marginLeft: 8 }}
          disabled={words.loading} onClick={words.reload}>{t("words.retry")}</button>
      </div>
    </div>
  );
  const loaded = ordneNachWissen(words.data?.items ?? []);
  const total = words.data?.total ?? loaded.length;

  return (
    <div className="sohn-body">
      <span className="screen-title">{t("words.title")}</span>
      <p className="sub">{t("words.sub")}</p>
      {loaded.length === 0
        ? <div className="loading">{t("words.empty")}</div>
        : <div className="card">
            {loaded.map((w) => (
              <WortZeile key={w.vocabularyId} word={w} offen={offen.has(w.vocabularyId)} onToggle={() => toggle(w.vocabularyId)} />
            ))}
          </div>}
      {total > loaded.length && <p className="sub">{t("words.truncated", { shown: loaded.length, total })}</p>}
      <Link to="/sohn/progress" className="btn ghost" style={{ textDecoration: "none" }}>{t("words.back")}</Link>
    </div>
  );
}
