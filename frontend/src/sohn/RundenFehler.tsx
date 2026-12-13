import { useEffect, useRef, type ReactNode } from "react";

/*
 * Der Fehlerzustand einer Runde (Probeklausur, Mischrunde, B-1774): ein abgewiesener Start, eine abgewiesene Antwort oder
 * Abgabe lässt sich am Platz nicht heilen – der Kasten steht statt der Karte, nimmt beim Erscheinen den Fokus (damit ein
 * Screenreader ihn als Ziel ansagt) und darunter steht der Weg zurück.
 */
export function RundenFehler({ text, zurueck }: { text: string; zurueck: ReactNode }) {
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => { box.current?.focus(); }, [text]);
  return (
    <div className="sohn-body">
      <div className="error-box" role="alert" tabIndex={-1} ref={box}>{text}</div>
      {zurueck}
    </div>
  );
}

/** Der Text, den eine Runden-Seite statt der Karte zeigt: die letzte Rückmeldung ihrer Aktion, wenn sie ein Fehler war. */
export function rundenFehlerText(message: { ok: boolean; text: string } | null): string | null {
  return message && !message.ok ? message.text : null;
}
