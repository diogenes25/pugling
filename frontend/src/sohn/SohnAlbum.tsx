import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAction } from "../lib/useAction";
import { useErrorMessage } from "../lib/chromeText";
import { useAsync } from "../lib/useAsync";
import { inhaltBereit } from "../components/LadenOderAusfall";
import type { CardAlbum, CollectedCardView } from "../lib/types";
import { SohnLadenOderAusfall } from "./SohnAusfall";
import { useSohn } from "./SohnApp";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";

/** Pill colour per rarity: common is quiet, rare and epic stand out. */
const RARITY_PILL: Record<CollectedCardView["rarity"], string> = { Common: "cyan", Rare: "gold", Epic: "mag" };

/**
 * B-1157 (stages b and c): the card album. A card is won by learning (the server decides), nothing here buys or changes one;
 * the only action is claiming the one-off coins of a completed page. Per unit "N of M" from the server's numbers; the child
 * sees only its own cards. A shiny card is marked in words (✨ + label), not by colour alone.
 */
export function SohnAlbum() {
  const { t } = useTranslation();
  const { childId } = useSohn();
  const album = useAsync<CardAlbum>(() => api.cardAlbum(childId), [childId]);
  const data = album.data;
  const { refreshWallet } = useSohn();
  const action = useAction(useErrorMessage());
  // Die Ansicht als Kind (Vater am Kindergerät) bucht keine Münzen (B-1442).
  const ansicht = useAnsichtAlsKind();
  // Seiten, deren Bonus in dieser Sitzung geholt wurde: sofort „geholt“, ohne das Album neu zu laden.
  const [geholt, setGeholt] = useState<ReadonlySet<number>>(new Set());

  async function bonusHolen(unitId: number) {
    const res = await action.runFor(() => api.claimCardSetBonus(childId, unitId));
    if (!res) {
      // Auf einem anderen Gerät schon geholt (oder die Seite hat sich geändert): den wahren Stand holen, damit der Knopf nicht
      // bei jedem Klick wieder in dieselbe Absage führt.
      album.reload();
      return;
    }
    action.succeed(t("album.bonusDone", { coins: res.coins }));
    setGeholt((s) => new Set(s).add(unitId));
    refreshWallet();
  }

  return (
    <div className="sohn-body">
      <span className="screen-title">{t("album.title")}</span>
      <p className="sub">{t("album.intro")}</p>
      <SohnLadenOderAusfall abfrage={album} platzhalter={t("album.loading")} />
      {inhaltBereit(album) && data && (
        <>
          <p className="sub"><b>{t("album.total", { count: data.collected })}</b></p>
          {data.units.length === 0 && <div className="loading">{t("album.empty")}</div>}
          {data.units.map((u) => (
            <section key={u.unitId} className="card" aria-label={u.label} style={{ margin: "10px 0" }}>
              <div className="row">
                <strong>{u.label}</strong>
                <span className="pill lime" style={{ marginLeft: "auto" }}>
                  {t("album.unitProgress", { collected: u.collected, total: u.total })}
                </span>
              </div>
              {u.complete && (u.bonusClaimed || geholt.has(u.unitId)
                ? <p className="sub"><span className="pill lime">{t("album.bonusClaimed")}</span></p>
                : (
                  <div className="row" style={{ gap: 8, margin: "8px 0 0" }}>
                    <span aria-hidden="true">🎉 </span><b>{t("album.setComplete")}</b>
                    <button type="button" className="btn gold" style={{ marginLeft: "auto" }}
                      disabled={action.busy || ansicht} onClick={() => bonusHolen(u.unitId)}>
                      {t("album.bonusClaim", { coins: u.bonusCoins })}
                    </button>
                    <AnsichtGesperrt />
                  </div>
                ))}
              <ul style={{ listStyle: "none", padding: 0, margin: "8px 0 0" }}>
                {u.cards.map((c) => (
                  <li key={c.id} className="row" style={{ gap: 8, padding: "4px 0" }}>
                    <span>
                      {c.shiny && <span aria-hidden="true">✨ </span>}<b>{c.word}</b> <span className="sub">{c.meaning}</span>
                      {c.shiny && <span className="pill gold" style={{ marginLeft: 6 }}>{t("album.shiny")}</span>}
                    </span>
                    <span className={`pill ${RARITY_PILL[c.rarity]}`} style={{ marginLeft: "auto" }}>{t(`album.rarity.${c.rarity}`)}</span>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </>
      )}
      <div role="alert">{action.message && !action.message.ok ? <div className="error-box">{action.message.text}</div> : null}</div>
      <div role="status">{action.message?.ok ? <div className="sub">{action.message.text}</div> : null}</div>
      <Link to="/sohn/progress" className="btn ghost" style={{ textDecoration: "none" }}>{t("album.back")}</Link>
    </div>
  );
}
