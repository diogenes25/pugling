import type { KnowledgeJump } from "./types";

/** Wie eine Antwort den Wissensgrad ihres Wortes bewegt hat (B-1158). */
export interface WissensSprung {
  von: number;
  nach: number;
}

/**
 * Der Sprung einer Antwort für die Anzeige. Gleiche Zahlen heißen, dass die Antwort den Wert nicht bewegt hat (eine
 * Wiederholung in der Runde, eine Lernkarte, die schon zählte) – dann gibt es nichts zu zeigen, kein „40 % → 40 %".
 */
export function wissensSprung(k: KnowledgeJump | null | undefined): WissensSprung | null {
  if (!k || k.from === k.to) return null;
  return { von: k.from, nach: k.to };
}

/** Ein Prozentwert, der in 0–100 bleibt: der Balken darf nie über seinen Rand laufen, was der Server auch schickt. */
export function klemmeProzent(p: number): number {
  return Math.min(100, Math.max(0, Math.round(p)));
}
