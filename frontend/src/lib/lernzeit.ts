/**
 * Die Lernzeit eines Tages (B-781), wie der Server sie rechnet: Lücken zwischen Antworten je Runde, je Lücke auf eine
 * Minute gedeckelt. Hier steht nur die Darstellung – dieselbe Zahl sieht der Vater in der Auswertung.
 */

/** Ganze Minuten, mindestens eine, sobald überhaupt Zeit gezählt wurde; 0 ohne Zeit. */
export const lernMinuten = (sekunden: number): number => (sekunden <= 0 ? 0 : Math.max(1, Math.round(sekunden / 60)));

/**
 * Richtige Antworten je aktive Minute, eine Nachkommastelle – das Tempo als Gegenprobe gegen Absitzen. `null`, solange
 * weniger als eine Minute gezählt ist: ein Tempo aus wenigen Sekunden wäre Rauschen.
 */
export function tempoJeMinute(richtig: number, sekunden: number): number | null {
  if (sekunden < 60) return null;
  return Math.round((richtig / (sekunden / 60)) * 10) / 10;
}
