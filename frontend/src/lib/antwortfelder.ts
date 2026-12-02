/*
 * B-625: ein Wortlisten-Eintrag mit mehreren Formen („quel / quelle / quels / quelles") wird in je ein Feld getippt. Die
 * Karte nennt die Zahl der Felder (`answerFields`) und auf der Kästchenstufe je Feld eine Maske (`answerPatterns`); was
 * ein Teil ist, weiß nur der Server.
 *
 * Die Antwortfläche reicht wie bisher EINEN Wert nach oben – bei mehreren Feldern die Felder mit einem Trennzeichen, das
 * niemand tippt. So bleiben Üben, Test, Bonus und Mischrunde bei ihrem einen `wert`, und erst beim Absenden wird daraus
 * die Nutzlast mit den Teilen einzeln (`givenParts`) und dem verbundenen Text (`givenAnswer`, so speichert der Server).
 */

/** Trennt die Felder im Wert der Antwortfläche. Ein Steuerzeichen: es kommt über keine Tastatur ins Feld. */
export const FELDTRENNER = "\u001f";

/** Die Felder eines Werts, immer genau `anzahl` lang (fehlende sind leer). */
export function felderAus(wert: string, anzahl: number): string[] {
  const teile = wert.split(FELDTRENNER);
  return Array.from({ length: anzahl }, (_, i) => teile[i] ?? "");
}

/** Der Wert aus seinen Feldern. */
export function wertAus(felder: readonly string[]): string {
  return felder.join(FELDTRENNER);
}

/** Steht in irgendeinem Feld etwas? Ein `trim()` allein sähe das Trennzeichen als Inhalt. */
export function hatEingabe(wert: string): boolean {
  return wert.split(FELDTRENNER).some((f) => f.trim() !== "");
}

/** Die Zahl der Felder einer Karte: mehr als eins nur, wo der Server sie nennt. */
export function feldAnzahl(karte: { answerFields?: number | null }): number {
  return karte.answerFields != null && karte.answerFields > 1 ? karte.answerFields : 1;
}

/**
 * Die Antwort, wie sie zum Server geht: bei mehreren Feldern die Teile einzeln und verbunden mit „ / “ – so schreibt
 * auch die Wortliste ihre Formen, und so steht die Antwort im Verlauf. Bei einem Feld der Text wie bisher.
 */
export function antwortNutzlast(wert: string, karte: { answerFields?: number | null }):
  { givenAnswer: string; givenParts?: string[] } {
  const anzahl = feldAnzahl(karte);
  if (anzahl === 1) return { givenAnswer: wert };
  const felder = felderAus(wert, anzahl).map((f) => f.trim());
  return { givenAnswer: felder.join(" / "), givenParts: felder };
}
