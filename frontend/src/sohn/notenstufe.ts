import type { TFunction } from "i18next";
import { arcadeDatum, heuteImLerntag, jetztGerade, tagDanach } from "../lib/datum";

/**
 * Der Satz zur Notenstufe eines Fachs auf der Fachkarte (B-743). Eine reine Funktion, weil die Regel eine Produktregel
 * ist, die im JSX leicht rutscht (B-682 Entscheidung 3, B-683 Entscheidung 3):
 *
 * - Stufe 1 bis 3 heißen „Einser-“, „Zweier-“, „Dreier-Stand“ – die Note steht nur dort, wo sie positiv wirkt.
 * - Stufe 4 bis 6 tragen **kein** Stufenwort, nur das nächste Ziel („noch N Wörter sicher bis zur nächsten Stufe“).
 * - Ein Abstieg sieht genauso aus wie jede andere Stufe: neue Stufe, Weg zurück – nie „abgestiegen“. Darum nimmt die
 *   Funktion die vorige Stufe gar nicht erst an.
 *
 * `wordsToNext` kommt vom Server (live gezählt); `0` heißt „erreicht“, `null` steht auf der besten Stufe. Ab wann die
 * erreichte Stufe zählt, sagt der Server (`riseCountsFrom`): meist morgen, nach einer Klausur, die die Stufe gesenkt hat,
 * erst nach sieben Tagen besserem Lernstand (B-745). Steht dort nicht morgen, nennt der Satz den Tag – sonst verspräche
 * er eine Hebung, die der Anker zurückhält.
 */
/** Die drei benannten Stufen; jede weitere hat bewusst keinen Schlüssel – es gibt kein „Vierer-Stand“ zu übersetzen. */
const STAND = ["home.levelStand1", "home.levelStand2", "home.levelStand3"] as const;

export function notenstufeText(
  t: TFunction, level: number, wordsToNext: number | null | undefined, riseCountsFrom?: string | null,
  language = "de", heute: string = heuteImLerntag(jetztGerade()),
): string {
  const ziel = wordsToNext == null
    ? null
    : wordsToNext === 0
      ? riseCountsFrom && riseCountsFrom !== tagDanach(heute)
        ? t("home.levelReachedOn", { date: arcadeDatum(riseCountsFrom, language) })
        : t("home.levelReached")
      : t("home.levelGoal", { count: wordsToNext });
  if (level >= 1 && level <= 3) {
    const stand = t(STAND[level - 1]);
    return ziel ? `${stand} · ${ziel}` : stand;
  }
  return ziel ?? t("home.levelKeepGoing");
}
