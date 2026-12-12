import { ListenAusfall } from "./ListenAusfall";
import { useGemerkterFehler } from "../lib/useGemerkterFehler";

/** Was die Senke von einer Abfrage braucht – `useAsync` liefert es, ein Hand-Lader kann es nachbauen. */
export interface LeseAbfrage {
  data: unknown;
  loading: boolean;
  error: string | null;
  reload: () => void;
}

/** Ob die Stelle ihren Inhalt zeigt: weder Fehler noch eine erste Ladung (dann steht `LadenOderAusfall` an ihrer Stelle). */
export function inhaltBereit(abfrage: LeseAbfrage): boolean {
  return !abfrage.error && !(abfrage.loading && abfrage.data === null);
}

/**
 * Platzhalter und Ausfall einer Leseabfrage an EINER Stelle (B-369, Entscheidung 1: der Ausfall hat Vorrang).
 *
 * Die alte Form `x.loading && x.data === null ? „Lade…" : x.error ? <Banner> : Inhalt` stellt den Platzhalter vor den Ausfall.
 * Nach einer gescheiterten ersten Ladung setzt „Erneut laden" `loading` – und „Lade…" verdrängte den Kasten samt Knopf, der
 * Fokus fiele unter dem Finger weg (B-216). Hier gewinnt der Ausfall, solange sein Fehler gilt (`useGemerkterFehler` hält ihn
 * über den Start der Wiederholung); der Knopf darin sperrt sich mit „Lädt…".
 *
 * Die Stelle zeigt ihren Inhalt unter `inhaltBereit(x)` daneben. Über schon geladenen Daten steht ein gemerkter Ausfall während
 * der Wiederholung über den alten Zeilen – sie verschwinden nicht, nur weil ein `reload` läuft.
 */
export function LadenOderAusfall({ abfrage, was, schluessel, platzhalter = "Lade…" }: {
  abfrage: LeseAbfrage;
  /** Satzanfang wie bei `ListenAusfall`: „Die Belohnungen". */
  was: string;
  /** Wofür ein Fehler gilt (siehe `ListenAusfall`); Abfragen ohne wechselnde Abhängigkeiten lassen ihn weg. */
  schluessel?: unknown;
  /** Der Text der ersten Ladung, wo die Stelle einen eigenen hat („Lade Wörter…"). */
  platzhalter?: string;
}) {
  const gescheitert = useGemerkterFehler(abfrage.error, abfrage.loading, schluessel);
  if (gescheitert) {
    return <ListenAusfall was={was} fehler={abfrage.error} laedt={abfrage.loading} onRetry={abfrage.reload} schluessel={schluessel} />;
  }
  if (abfrage.loading && abfrage.data === null) return <div className="loading">{platzhalter}</div>;
  return null;
}
