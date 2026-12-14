import { useRef } from "react";
import { useTranslation } from "react-i18next";
import { useGemerkterFehler } from "../lib/useGemerkterFehler";
import type { LeseAbfrage } from "../components/LadenOderAusfall";

/**
 * Platzhalter und Ausfall einer Leseabfrage der Arcade (B-1740) – das Gegenstück zu `LadenOderAusfall` mit übersetztem Text:
 * `ListenAusfall` spricht fest Deutsch, die Arcade spricht über `t()`. Dieselbe Regel: der Ausfall hat Vorrang und überlebt den
 * Start der Wiederholung (`useGemerkterFehler`, B-216), der Knopf sperrt sich während sie läuft. Die Stelle zeigt ihren Inhalt unter
 * `inhaltBereit(abfrage)` daneben.
 */
export function SohnLadenOderAusfall({ abfrage, platzhalter }: {
  abfrage: LeseAbfrage;
  /** Der Text der ersten Ladung, übersetzt („Lade Wörter…"). */
  platzhalter: string;
}) {
  const { t } = useTranslation();
  const gescheitert = useGemerkterFehler(abfrage.error, abfrage.loading);
  const kasten = useRef<HTMLDivElement>(null);
  if (gescheitert) {
    return (
      <div className="error-box" role="alert" tabIndex={-1} ref={kasten}>
        {t("loadError.text")} {gescheitert}
        <button type="button" className="btn ghost small" style={{ width: "auto", marginLeft: 8 }}
          disabled={abfrage.loading} onClick={() => { kasten.current?.focus(); abfrage.reload(); }}>
          {abfrage.loading ? t("loadError.loading") : t("loadError.retry")}
        </button>
      </div>
    );
  }
  if (abfrage.loading && abfrage.data === null) return <div className="loading">{platzhalter}</div>;
  return null;
}
