import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import type { LearnLevel } from "../lib/types";
import type { useCelebration } from "../components/Celebration";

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
 * Das Lern-Level der Kopfzeile samt Feier (B-1156). `refresh` lädt neu und feiert ein höheres Level genau einmal je Gerät.
 * In der Ansicht als Kind (B-1882, Muster `LobOverlay`/`AbbuchungsHinweis`) feiert der Vater nicht und schreibt auch die Marke
 * nicht – sonst verbrauchte er die Feier des Kindes. Der Aufstieg wird zusätzlich angesagt (B-1883): die Feier ist
 * `aria-hidden` und fällt bei „Bewegung reduzieren“ weg. Eine ältere Antwort überholt keine jüngere (B-1885).
 */
export function useLernLevel(childId: number, ansicht: boolean,
  celebrate: ReturnType<typeof useCelebration>["celebrate"]) {
  const { t } = useTranslation();
  // Sprachwechsel soll kein Neuladen auslösen: `t` liegt in einer Referenz, nicht in den Abhängigkeiten.
  const tRef = useRef(t);
  tRef.current = t;
  const [level, setLevel] = useState<LearnLevel | null>(null);
  const [ansage, setAnsage] = useState("");
  const lauf = useRef(0);
  useEffect(() => () => { lauf.current = -1; }, []);
  const refresh = useCallback(() => {
    const mein = ++lauf.current;
    api.learnLevel().then((l) => {
      if (lauf.current !== mein) return;
      setLevel(l);
      if (ansicht) return;
      const decision = levelUpDecision(readSeenLevel(childId), l.level);
      writeSeenLevel(childId, decision.seen);
      if (decision.celebrate) {
        celebrate("big", "⭐", tRef.current("hud.levelUpTitle", { level: l.level }), tRef.current("hud.levelUpSub"), "applause");
        setAnsage(tRef.current("hud.levelUpTitle", { level: l.level }));
      }
    }).catch(() => { /* Das Level ist Beiwerk wie der Kontostand */ });
  }, [childId, ansicht, celebrate]);
  return { level, ansage, refresh };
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
        {/* Der Füllstand steht erst mit dem geladenen Level da: ein Balken, der beim Laden von 0 % wächst, sähe nach verdienten XP aus (B-1885). */}
        <span className="level-bar">{level && <span data-testid="level-fill" style={{ width: `${anteil}%` }} />}</span>
      </span>
    </span>
  );
}
