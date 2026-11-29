import { useEffect, useRef, useState, type CSSProperties } from "react";
import { prefersReducedMotion } from "../lib/ui";

/** Dauer des Zählens: kurze Sprünge schnell, große nie länger als eine knappe Sekunde. */
function dauerFuer(schritt: number): number {
  return Math.min(900, 350 + Math.abs(schritt) * 25);
}

/*
 * Zählt sichtbar vom alten zum neuen Wert, sobald sich `value` ändert – damit der Sohn SIEHT, dass er etwas bekommen
 * hat, statt dass die Zahl stumm umspringt. `ready` hält das Zählen zurück, bis der echte Wert da ist: der Sprung vom
 * Platzhalter 0 auf den geladenen Kontostand ist keine Belohnung und soll nicht bei jedem Seitenaufruf feiern.
 * `puls` zählt jede gefeierte Änderung; als `key` am Symbol startet er dessen Animation neu.
 */
export function useCountUp(value: number, ready = true): { shown: number; puls: number } {
  const [shown, setShown] = useState(value);
  const [puls, setPuls] = useState(0);
  // Der Wert, bei dem die Anzeige zuletzt angekommen ist (oder gerade ankommt) – und ob er schon ein echter war.
  const ziel = useRef(value);
  const stand = useRef(value);
  const warBereit = useRef(ready);

  useEffect(() => {
    const zeigen = (n: number) => { stand.current = n; setShown(n); };
    const vorher = warBereit.current;
    warBereit.current = ready;
    if (value === ziel.current) return;
    ziel.current = value;
    if (!ready || !vorher || prefersReducedMotion() || typeof requestAnimationFrame !== "function") {
      zeigen(value);
      return;
    }
    setPuls((p) => p + 1);
    const von = stand.current;
    const dauer = dauerFuer(value - von);
    const start = performance.now();
    let frame = 0;
    const tick = (jetzt: number) => {
      const t = Math.min(1, (jetzt - start) / dauer);
      // Ease-out: schnell los, sanft ankommen – wie ein Zählwerk, das ausläuft.
      zeigen(Math.round(von + (value - von) * (1 - (1 - t) ** 3)));
      if (t < 1) frame = requestAnimationFrame(tick);
    };
    frame = requestAnimationFrame(tick);
    // Ein neuer Wert mitten im Zählen übernimmt vom gerade gezeigten Stand; beim Abhängen bleibt nichts zurück.
    return () => cancelAnimationFrame(frame);
  }, [value, ready]);

  // Ohne `ready` gilt der Wert selbst – der Zustand zieht im Effekt nach.
  return { shown: ready ? shown : value, puls };
}

/**
 * Ein Zähler-Chip der Arcade (Münzen, Gems, Serie): Symbol + Zahl. Ändert sich der Wert, zählt die Zahl hoch bzw.
 * herunter und das Symbol hüpft einmal. Der Vorlesename (`label`) trägt immer den Endwert, nie einen Zwischenstand.
 */
export function CountChip({ icon, value, ready = true, label, className, style }: {
  icon: string;
  value: number;
  ready?: boolean;
  label?: string;
  className?: string;
  style?: CSSProperties;
}) {
  const { shown, puls } = useCountUp(value, ready);
  return (
    <span className={`chip${className ? ` ${className}` : ""}`} style={style} aria-live="polite">
      <span key={puls} className={puls > 0 ? "chip-symbol huepft" : "chip-symbol"} aria-hidden="true">{icon}</span>
      <b key={`z${puls}`} className={puls > 0 ? "tabnum zaehlt" : "tabnum"} aria-label={label}>{shown}</b>
    </span>
  );
}
