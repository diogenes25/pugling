import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import type { LootLine, LootSummary, MiniChestLoot, TodayResponse } from "../lib/types";

/**
 * B-1154: was eine Runde gebracht hat, als ein Bild am Rundenende. Alle Zahlen kommen vom Server – die Beute der Runde
 * (`loot` aus `end`/Submit) oder die Server-Summe der Runde plus der Tagesstand (`today`). Keine Abzüge (Entscheidung 6),
 * die Truhe wird nur angekündigt (Entscheidung 5), und das Bild ist nie leer (Entscheidung 4).
 */
export interface BeuteDaten {
  /** Münzen der Runde; `null` zeigt keine Münz-Kachel (die Probe zahlt nichts). */
  coins: number | null;
  gems: number;
  lines: LootLine[];
  chestEarned: boolean;
  /** Ziele bis zur Truhe; 0 oder `null`: nichts anzukündigen. */
  goalsToChest: number | null;
  /** Serie nach der Runde (mit heute, sobald der Tag geschafft ist). */
  streakAfter: number | null;
  /** Serie bis gestern – trägt „heute noch offen“, solange der Tag nicht zählt. */
  streakBefore: number | null;
  /** Karten, die die Runde neu eingeführt hat (der Server sagt es je Karte). */
  introduced: number;
  /** Die Münzen des ganzen Tages (B-1032), vom Server; `null`, wenn der Tagesstand fehlt. */
  coinsToday?: number | null;
  /** Die Mini-Kisten der Runde (B-779), in der Reihenfolge, in der sie fielen. */
  chests?: MiniChestLoot[];
}

/** Die Beute einer Übungsrunde oder eines Tests – direkt aus der Server-Antwort. */
export function beuteAusLoot(loot: LootSummary, introduced = 0): BeuteDaten {
  return {
    coins: loot.coins, gems: loot.gems, lines: loot.lines, chestEarned: loot.chestEarned,
    goalsToChest: loot.goalsToChest, streakAfter: loot.streakAfter, streakBefore: loot.streakBefore, introduced,
    coinsToday: loot.coinsToday, chests: loot.chests,
  };
}

/**
 * Mischrunde, Bonus und Probe: die Server-Summe der Runde (`coins`, `null` bei der Probe) und der Tagesstand. Diese Runden
 * verdienen keine Truhe – sie zeigen nur, wie weit sie noch ist; ohne Tagesstand fehlen Serie und Truhe einfach.
 */
export function beuteAusTag(coins: number | null, today: TodayResponse | null): BeuteDaten {
  const offen = today && !today.dailyBox.claimedToday ? Math.max(0, today.rewardGoalsNeeded - today.rewardGoalsMet) : 0;
  return {
    coins, gems: 0, lines: [], chestEarned: false, goalsToChest: today ? offen : null,
    streakAfter: today?.currentStreak ?? null, streakBefore: null, introduced: 0,
    coinsToday: today?.coinsToday ?? null,
  };
}

// Die Arten, die eine Runde buchen kann, mit eigenem Namen; der Rest heißt „Bonus“.
const ARTEN = ["Base", "Combo", "Speed", "Goal", "Mission", "Achievement", "RemediationBonus", "ObjectiveCoins",
  "ObjectiveGems"] as const;
const artVon = (kind: string): (typeof ARTEN)[number] | "other" =>
  (ARTEN as readonly string[]).includes(kind) ? (kind as (typeof ARTEN)[number]) : "other";

export function BeuteBild({ beute, onChest }: { beute: BeuteDaten; onChest: () => void }) {
  const { t } = useTranslation();
  const { coins, gems, lines, chestEarned, goalsToChest, streakAfter, streakBefore, introduced, coinsToday } = beute;
  const chests = beute.chests ?? [];
  // Die Kisten stehen mit ihrer Seltenheit in der eigenen Liste; als Zeile nach Art wiederholte sie nur die Summe.
  const zeilen = lines.filter((l) => l.kind !== "MiniChest" && l.kind !== "MiniChestGems");
  // Die Tagessumme nur, wenn sie mehr sagt als die Kachel der Runde (B-1032).
  const tagesSumme = coinsToday != null && coinsToday > 0 && coinsToday !== coins ? coinsToday : null;
  const serieOffen = (streakAfter ?? 0) === 0 && (streakBefore ?? 0) > 0;
  const serie = serieOffen ? streakBefore! : streakAfter ?? 0;
  const zeigtSonst = (coins ?? 0) > 0 || gems > 0 || chestEarned || (goalsToChest ?? 0) > 0 || serie > 0 || introduced > 0;
  return (
    <div className="beute" aria-label={t("beute.title")} role="group">
      {introduced > 0 && <p className="sub" style={{ textAlign: "center" }}>{t("practice.introduced", { count: introduced })}</p>}
      {(coins !== null && coins > 0 || gems > 0) && (
        <div className="reward">
          {coins !== null && coins > 0 && <div className="card">🪙<span style={{ color: "var(--gold)" }}>+{coins}</span></div>}
          {gems > 0 && <div className="card">💎<span>+{gems}</span></div>}
        </div>
      )}
      {tagesSumme !== null && <p className="sub" style={{ textAlign: "center" }}>{t("coinsToday.total", { count: tagesSumme })}</p>}
      {/* Die Arten, sobald mehr als das Lernen selbst drin ist – sonst wiederholte die Zeile nur die Münz-Kachel. */}
      {zeilen.some((l) => l.kind !== "Base") && (
        <ul className="beute-zeilen">
          {zeilen.map((l) => (
            <li key={l.kind}>
              {t(`beute.kind.${artVon(l.kind)}`)}{" "}
              <b>+{l.amount} {l.currency === "Gems" ? "💎" : "🪙"}</b>
            </li>
          ))}
        </ul>
      )}
      {chests.length > 0 && (
        <ul className="beute-zeilen" aria-label={t("beute.miniChests")}>
          {chests.map((c, i) => (
            <li key={i} data-testid="mini-kiste">
              🎁 {t("beute.miniChest")} <b>+{c.coins} 🪙{c.gems > 0 ? ` +${c.gems} 💎` : ""}</b>{" "}
              <span className="sub">({t(`beute.rarity.${c.rarity}`)})</span>
            </li>
          ))}
        </ul>
      )}
      {chestEarned ? (
        <div className="beute-truhe">
          <p className="vtitle win" style={{ fontSize: "1.2em" }}>{t("beute.chestEarned")}</p>
          <button type="button" className="btn gold" onClick={onChest}>{t("beute.toChest")}</button>
        </div>
      ) : (goalsToChest ?? 0) > 0 && <p className="sub">{t("beute.goalsToChest", { count: goalsToChest! })}</p>}
      {serie > 0 && (
        <p className="sub">{serieOffen ? t("beute.streakOpen", { count: serie }) : t("beute.streak", { count: serie })}</p>
      )}
      {!zeigtSonst && <p className="sub">{t("beute.fallback")}</p>}
    </div>
  );
}

/**
 * Das Bild für Mischrunde, Bonus und Probe: die Server-Summe der Runde plus der Tagesstand des Kindes (Serie, Ziele bis zur
 * Truhe). Ohne `childId` (Bauteil-Test) oder ohne Antwort fehlt nur der Tagesstand – nie eine erfundene Zahl.
 */
export function TagesBeute({ coins, childId, onChest }: { coins: number | null; childId?: number; onChest: () => void }) {
  // Ein schlichter Effekt statt `useAsync`: der Tagesstand ist Beiwerk – scheitert er, fehlt nur dieser Teil, ohne Meldung.
  const [today, setToday] = useState<TodayResponse | null>(null);
  useEffect(() => {
    if (childId == null) return;
    let alive = true;
    api.today(childId).then((d) => { if (alive) setToday(d); }, () => {});
    return () => { alive = false; };
  }, [childId]);
  return <BeuteBild beute={beuteAusTag(coins, today)} onChest={onChest} />;
}
