/** Die Felder einer Position, aus denen der Lehrwerk-Bezug entsteht (B-590). */
export type LehrwerkFelder = { seriesName?: string | null; seriesUnitLabel?: string | null; bookPages?: string | null };

/**
 * „Reihe · Unit · S. 42“ für den Vater-Plan (B-590) – dieselbe Angabe, die das Kind im Kopf der Runde sieht (B-588), damit der
 * Vater die Position im Schulbuch wiederfindet. Fehlt ein Teil (Übung ohne Seite, Reihe ohne Namen), steht der Rest;
 * ohne alles `null`, nie ein leerer Punkt-Strich. Anders als beim Kind (nur mit Seite) zeigt der Vater auch „Reihe · Unit“ allein:
 * er sucht die Position im Buch, nicht die Seite. Deutsch fest verdrahtet, weil die Vater-Oberfläche kein `t()` nutzt.
 */
export function lehrwerkBezug(pos: LehrwerkFelder): string | null {
  const teile = [pos.seriesName, pos.seriesUnitLabel, pos.bookPages?.trim() ? `S. ${pos.bookPages.trim()}` : null]
    .map((t) => t?.trim()).filter((t): t is string => !!t);
  return teile.length > 0 ? teile.join(" · ") : null;
}
