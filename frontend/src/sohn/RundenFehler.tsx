import { useEffect, useRef, type ReactNode } from "react";
import { ApiError } from "../lib/api";

/*
 * Der Fehlerzustand einer Runde (Probeklausur, Mischrunde, B-1774): ein abgewiesener Start, eine abgewiesene Antwort oder
 * Abgabe lässt sich am Platz nicht heilen – der Kasten steht statt der Karte, nimmt beim Erscheinen den Fokus (damit ein
 * Screenreader ihn als Ziel ansagt) und darunter steht der Weg zurück.
 */
export function RundenFehler({ text, zurueck, nochmal }: {
  text: string;
  zurueck: ReactNode;
  /** Ein neuer Versuch an Ort und Stelle (B-1790) – nur, wo er etwas ändern kann; ohne ihn steht nur der Weg zurück. */
  nochmal?: { name: string; onClick: () => void; busy: boolean };
}) {
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => { box.current?.focus(); }, [text]);
  return (
    <div className="sohn-body">
      <div className="error-box" role="alert" tabIndex={-1} ref={box}>{text}</div>
      {nochmal && <button type="button" className="btn gold" disabled={nochmal.busy} onClick={nochmal.onClick}>{nochmal.name}</button>}
      {zurueck}
    </div>
  );
}

/** Der Text, den eine Runden-Seite statt der Karte zeigt: die letzte Rückmeldung ihrer Aktion, wenn sie ein Fehler war. */
export function rundenFehlerText(message: { ok: boolean; text: string } | null): string | null {
  return message && !message.ok ? message.text : null;
}

/**
 * Ob ein neuer Versuch etwas ändern kann (B-1790): ohne Antwort des Servers (Netz weg) oder wenn er überlastet bzw. kurz
 * gestört antwortet (5xx, 408, 429). Eine fachliche Absage (`no_checkable_content`, Runde von gestern, gesperrt …) sagt beim
 * nächsten Versuch dasselbe – dort bekäme das Kind eine Schleife ohne Ausgang.
 */
export function istVoruebergehend(e: unknown): boolean {
  if (!(e instanceof ApiError)) return true;
  return e.status >= 500 || e.status === 408 || e.status === 429;
}
