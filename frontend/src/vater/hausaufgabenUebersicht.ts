import type { SchoolHomework, SchoolHomeworkCheck } from "../lib/types";

/*
 * Die Hausaufgaben-Übersicht des Vaters: was ein Kind aus der Schule aufhat, was es aufhatte und nicht erledigt hat, und
 * was erledigt ist. „Erledigt“ heißt: in WebUntis abgehakt **oder** vom Vater abgehakt – WebUntis lässt gemachte Aufgaben
 * oft offen stehen, darum steht sein Haken darüber. Das „verpasst“ rechnet der Server (Lerntag-Kalender, Haken); hier wird
 * nur sortiert, nicht neu bewertet.
 */

/** Ob die Aufgabe als erledigt gilt – durch WebUntis oder den Haken eines Betreuers. */
export const istErledigt = (h: SchoolHomework): boolean => h.completed || h.checkedAt != null;

/** Die drei Gruppen der Übersicht, je nach Fälligkeit sortiert. */
export interface Gruppen {
  /** Fällig vorbei, weder in WebUntis noch vom Vater abgehakt – das, worum er sich kümmern muss. */
  nichtErledigt: SchoolHomework[];
  /** Noch fällig (heute oder später) und nicht erledigt. */
  aktuell: SchoolHomework[];
  /** Erledigt, die jüngste Fälligkeit zuerst. */
  erledigt: SchoolHomework[];
}

export function gruppiere(rows: SchoolHomework[]): Gruppen {
  const nachFaelligkeit = [...rows].sort((a, b) => a.dueOn.localeCompare(b.dueOn) || a.id - b.id);
  return {
    // Älteste zuerst: was am längsten liegt, steht oben.
    nichtErledigt: nachFaelligkeit.filter((h) => h.missed),
    aktuell: nachFaelligkeit.filter((h) => !h.missed && !istErledigt(h)),
    erledigt: nachFaelligkeit.filter(istErledigt).reverse(),
  };
}

/** Die Zeile nach dem Haken: erledigt, also nicht mehr verpasst. */
export const mitHaken = (h: SchoolHomework, check: SchoolHomeworkCheck): SchoolHomework =>
  ({ ...h, checkedAt: check.checkedAt, checkedBy: check.checkedBy, missed: false });

/**
 * Die Zeile nach dem Zurücknehmen: sie gilt wieder, wie WebUntis sie führt – verpasst, wenn dort offen und die Fälligkeit
 * vor `heute` liegt (dieselbe Regel wie am Server, damit die Zeile ohne neuen Abruf an der richtigen Stelle steht).
 */
export const ohneHaken = (h: SchoolHomework, heute: string): SchoolHomework =>
  ({ ...h, checkedAt: null, checkedBy: null, missed: !h.completed && h.dueOn < heute });
