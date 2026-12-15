/**
 * B-1032, Entscheidung 4: Beträge unter dieser Schwelle leuchten je Antwort nicht auf. Gebucht werden sie trotzdem sofort
 * (das Konto bleibt je Antwort); gezeigt werden sie gebündelt – als Rundensumme und als Tagessumme. Eine Folge einzelner „+1“
 * ist die häufigste Buchung und sagt dem Kind nichts über den Tag.
 */
export const KLEINBETRAG = 3;

/** Zeigt das Blatt/der Toast diese Antwort-Münzen einzeln? */
export const zeigtEinzeln = (muenzen: number): boolean => muenzen >= KLEINBETRAG;
