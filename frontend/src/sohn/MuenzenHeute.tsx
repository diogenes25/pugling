import { useTranslation } from "react-i18next";

/**
 * „Heute +N 🪙“ (B-1032): die Münzen des Tages als eine Summe. Die Zahl rechnet der Server (`coinsToday`, dieselbe wie in der
 * Tagesübersicht des Vaters) – das Kind sieht nicht eine Folge kleiner „+1“, sondern was der Tag gebracht hat. Ohne Münzen
 * steht nichts da: eine „0“ wäre ein Vorwurf vor der ersten Antwort. `wiedergutgemacht` (B-594) ist, was der Server heute für den
 * Malus von gestern zurückgab; es zählt nicht in die Summe der verdienten Münzen.
 */
export function MuenzenHeute({ muenzen, wiedergutgemacht = 0 }: { muenzen: number; wiedergutgemacht?: number }) {
  const { t } = useTranslation();
  if (muenzen <= 0 && wiedergutgemacht <= 0) return null;
  return (
    <section className="card muenzen-heute" aria-label={t("coinsToday.label")}>
      <div className="row">
        <span aria-hidden="true">🪙</span>
        <b>{t("coinsToday.label")}</b>
        {muenzen > 0 && <span className="pill gold" style={{ marginLeft: "auto" }}>+{muenzen} 🪙</span>}
      </div>
      {/* B-594: die halbe Strafe von gestern, weil der Tag heute geschafft ist – eigene Zeile, kein verdientes Geld. */}
      {wiedergutgemacht > 0 && <p className="sub" style={{ margin: "6px 0 0" }}>{t("coinsToday.madeGood", { count: wiedergutgemacht })}</p>}
    </section>
  );
}
