import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { inhaltBereit } from "../components/LadenOderAusfall";
import type { CardAlbum, CollectedCardView } from "../lib/types";
import { SohnLadenOderAusfall } from "./SohnAusfall";
import { useSohn } from "./SohnApp";

/** Pill colour per rarity: common is quiet, rare and epic stand out. */
const RARITY_PILL: Record<CollectedCardView["rarity"], string> = { Common: "cyan", Rare: "gold", Epic: "mag" };

/**
 * B-1157 (stage b): the card album. Read-only: a card is won by learning (the server decides), nothing here buys or
 * changes one. Per unit "N of M" from the server's numbers; the child sees only its own cards.
 */
export function SohnAlbum() {
  const { t } = useTranslation();
  const { childId } = useSohn();
  const album = useAsync<CardAlbum>(() => api.cardAlbum(childId), [childId]);
  const data = album.data;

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
              <ul style={{ listStyle: "none", padding: 0, margin: "8px 0 0" }}>
                {u.cards.map((c) => (
                  <li key={c.id} className="row" style={{ gap: 8, padding: "4px 0" }}>
                    <span><b>{c.word}</b> <span className="sub">{c.meaning}</span></span>
                    <span className={`pill ${RARITY_PILL[c.rarity]}`} style={{ marginLeft: "auto" }}>{t(`album.rarity.${c.rarity}`)}</span>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </>
      )}
      <Link to="/sohn/progress" className="btn ghost" style={{ textDecoration: "none" }}>{t("album.back")}</Link>
    </div>
  );
}
