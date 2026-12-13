import { useTranslation } from "react-i18next";
import type { LearnLevel } from "../lib/types";

/*
 * B-1156: das Lern-Level in der Kopfzeile. Der Server rechnet Level und XP aus dem gewerteten Lernen (nichts gespeichert,
 * nichts gebucht); hier stehen nur die Anzeige und die Regel, wann ein Level gefeiert wird.
 */

/** Schlüssel des zuletzt gefeierten Levels je Kind – je Gerät, wie die gesehenen Erfolge (`seenIds.ts`). */
export const levelSeenKey = (childId: number) => `pugling.learnLevel.${childId}`;

/**
 * Ob ein geladenes Level gefeiert wird, und welches Level danach als gesehen gilt. Beim allerersten Laden auf dem Gerät
 * (nichts gemerkt) wird still gemerkt: sonst feierte jedes neue Gerät das Level, das das Kind längst hat. Gemerkt wird das
 * höchste Level – ein zweites Gerät, das noch einen älteren Stand zeigt, setzt die Marke nicht zurück.
 */
export function levelUpDecision(seen: number | null, level: number): { celebrate: boolean; seen: number } {
  if (seen === null) return { celebrate: false, seen: level };
  return level > seen ? { celebrate: true, seen: level } : { celebrate: false, seen };
}

export function readSeenLevel(childId: number): number | null {
  try {
    const raw = localStorage.getItem(levelSeenKey(childId));
    const n = raw === null ? NaN : Number(raw);
    return Number.isInteger(n) ? n : null;
  } catch {
    return null;
  }
}

export function writeSeenLevel(childId: number, level: number): void {
  try {
    localStorage.setItem(levelSeenKey(childId), String(level));
  } catch {
    /* Ohne localStorage (Privatmodus) bleibt die Marke leer: es wird still gemerkt und nie gefeiert – lieber keine Feier
       als dieselbe bei jedem Laden. */
  }
}

/**
 * Der Level-Chip nach dem Avatar: Stern, Level und ein dünner Balken für den Fortschritt im Level. `level` ist `null`,
 * solange nichts geladen ist – dann steht kein Schein-Level da, nur der leere Chip.
 */
export function LevelChip({ level }: { level: LearnLevel | null }) {
  const { t } = useTranslation();
  const anteil = level && level.xpForNextLevel > 0 ? Math.min(100, Math.round((level.xpIntoLevel / level.xpForNextLevel) * 100)) : 0;
  return (
    <span className="chip level-chip" role="img"
      aria-label={level ? t("hud.level", { level: level.level, into: level.xpIntoLevel, span: level.xpForNextLevel }) : t("hud.levelLoading")}>
      <span aria-hidden="true">⭐</span>
      <span className="level-stack" aria-hidden="true">
        <b className="tabnum">{level ? level.level : "–"}</b>
        <span className="level-bar"><span data-testid="level-fill" style={{ width: `${anteil}%` }} /></span>
      </span>
    </span>
  );
}
