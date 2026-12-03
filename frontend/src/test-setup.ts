import { cleanup, configure } from "@testing-library/react";
import { afterEach } from "vitest";
// Die Übersetzungen einmal laden: Komponenten der Arcade rufen `useTranslation`, und ohne Instanz lieferte
// react-i18next nur Schlüssel (B-294).
import "./lib/i18n";

/**
 * Räumt das DOM nach jedem Testfall ab (eingehängt über `setupFiles` in `vitest.config.ts`).
 *
 * React Testing Library registriert dieses `afterEach` **selbst**, aber nur, wenn ein globales
 * `afterEach` existiert – also unter `globals: true`. Diese Konfiguration setzt das bewusst nicht
 * (die 21 bestehenden Tests importieren `describe`/`it`/`expect` ausdrücklich aus `vitest`, und zwei
 * Schreibweisen für denselben Test sind eine zu viel). Ohne die Zeile hier bleibt jedes gerenderte
 * Bauteil zwischen den Fällen stehen: `getByText` findet dann zwei Treffer, und die **Reihenfolge**
 * der Fälle entscheidet über Grün – die teuerste Sorte Flake, weil sie einzeln ausgeführt verschwindet.
 *
 * Die Datei liegt unter `src/`, damit `tsc -b` sie mitprüft (`tsconfig.json` prüft nur `src`).
 * Bewacht von `test-setup.test.tsx` – wer sie aushängt, bekommt Rot statt eines stillen Flakes.
 */
afterEach(cleanup);

/**
 * Mehr Geduld für `findBy…`/`waitFor` als RTLs Vorgabe von 1 s. Der volle Lauf rendert ganze Vater-Seiten in parallelen
 * Workern; gemessen (Backlog-Lauf 2026-11-14) brauchten einzelne Fälle unter Last bis 2,4 s und fielen sporadisch,
 * einzeln waren sie 8 von 8 Mal grün. Länger warten macht keinen Fall grün, der fehlschlagen soll – ein fehlendes
 * Element bleibt rot, nur später.
 */
configure({ asyncUtilTimeout: 4000 });

/**
 * happy-dom kennt `document.compatMode` nicht; jeder Browser meldet für eine Seite mit Doctype `CSS1Compat`. KaTeX
 * (`MathText`, B-638) liest die Eigenschaft und wirft ohne sie „doesn't work in quirks mode“ – die Tests sähen dann nur
 * den Quelltext-Rückfall, nie eine gesetzte Formel.
 */
if (!("compatMode" in document)) Object.defineProperty(document, "compatMode", { configurable: true, get: () => "CSS1Compat" });
