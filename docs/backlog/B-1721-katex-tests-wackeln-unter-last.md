---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/entwickler]
aliases: [KaTeX-Tests wackeln unter Last]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-c.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1721 · Formel-Tests fallen im vollen Vitest-Lauf unter Last

Gemessen im Nachtlauf Spur c vom 2026-12-11, während drei Nachbarspuren parallel bauten (21 dotnet/node-Prozesse): zwei volle
Vitest-Läufe, je **1 rot von 2018** – einmal `src/sohn/Wissensgrad.test.tsx` „WortZeile – Formeln (B-1495) › setzt die Formel
der Vorgabe und der Lösung“, einmal `src/sohn/Formeln.test.tsx` „setzt die Formel im Aufgabentext“. Einzeln und zu viert
(`Formeln`, `Wissensgrad`, `VaterAuswertung.problemwoerter`, `PlanPositions.bericht`) 26/26 grün; ein voller Lauf ohne die
Last derselben Stunde war 2018/2018 grün.

Vermutung (ungeprüft): `MathText` lädt KaTeX per dynamischem `import()`, die Tests warten mit dem `waitFor`-Vorgabewert
(1000 ms) auf `.katex` – unter Last dauert der erste Import länger. Zu klären: ob ein vorgeladenes KaTeX im Test-Setup oder ein
längeres `waitFor` je Formel-Test die richtige Reparatur ist (ein Vorladen würde den Quelltext-Zwischenstand unprüfbar machen).

## Ist-Stand am Code (gemessen 2026-12-12, Spur b, Stand `b38015cb`)

**Die Vermutung trifft nicht zu.** Gemessen mit einer Wegwerf-Datei (`render(<MathText text="$a^2$" />)`, Zeit bis `.katex`):
ruhend 83/149/206 ms, neben einem vollen Vitest-Lauf 158/193/222/236 ms – der erste Import ist weit von 1000 ms entfernt.

**Die Ursache steht in `MathText.tsx:45-58`:** sobald KaTeX geladen ist, schreibt `katex.render` die Formel **sofort** in den
Knoten, den Quelltext nimmt erst der nächste Render weg (`setGesetzt(true)` aus einem `then`-Rückruf, also geplant, nicht
synchron). Dazwischen stehen Formel **und** Quelltext im DOM. Ein Test, der auf `.katex` wartet und danach „kein `$`“ zusichert,
fällt, wenn sein `waitFor`-Versuch genau in diese Lücke trifft – unter Last wird die Lücke länger:

- `Formeln.test.tsx:38-40` (`formelIn` wartet auf `.katex`, dann `not.toContain("$")`) und `Wissensgrad.test.tsx:99-101`
  (wartet auf zwei Annotationen, dann `not.toContain("$")`) – die beiden Funde der Story, dieselbe Form.
- **Nachgemessen in diesem Lauf:** im vollen Vitest-Lauf neben der Messung fiel `MathTextLaden.test.tsx:25`
  („zeigt den Quelltext, bis KaTeX geladen ist“: `.katex` da, `.formel-quelle` noch da) – 1 rot von 2023, dieselbe Lücke an einer
  dritten Stelle.

Im Browser ist dieselbe Lücke ein Bild lang sichtbar möglich: Formel und Quelltext nebeneinander, bis React nachzieht.

## Entscheidungen

1. **Die Reparatur sitzt im Baustein, nicht in den Tests.** `Formel` setzt die Formel und nimmt den Quelltext im **selben**
   Commit weg: der Lade-Rückruf setzt nur einen Zustand (`katex`), gezeichnet wird in der Layout-Wirkung, deren
   `setGesetzt` React vor dem Zeichnen synchron nachzieht. Begründung: 17 Testdateien warten auf `.katex`; eine Senke statt
   34 Wartestellen, und der Ein-Bild-Doppelstand im Browser geht mit weg. Kosten: `Formel` bekommt einen Zustand mehr.
2. **Kein längeres `waitFor` und kein vorgeladenes KaTeX im Test-Setup.** Begründung: beides behandelt eine Ladezeit, die
   gemessen nicht das Problem ist; das Vorladen machte zudem den Quelltext-Zwischenstand unprüfbar (Story). Kosten: keine.
3. **Ein Regressionstest, der die Lücke selbst beobachtet** (`MutationObserver` in `MathTextLaden.test.tsx`: nie `.katex` und
   `.formel-quelle` zugleich), statt auf Last zu hoffen. Begründung: rot unter dem alten Baustein ohne Last. Kosten: keine.

## Akzeptanzkriterien

1. Nach dem Laden stehen nie Formel und Quelltext zugleich im DOM. *Rot, wenn:* das Setzen und das Wegnehmen wieder in zwei
   Schritten geschehen.
2. Vor dem Laden steht der Quelltext (Bestandsfall `MathTextLaden.test.tsx` „zeigt den Quelltext …“). *Rot, wenn:* die
   Stelle leer bleibt.
3. Die aktuelle Formel gewinnt, das Abhängen vor dem Laden wirft nicht, ein KaTeX-Fehler lässt den Quelltext stehen
   (Bestandsfälle `MathTextLaden.test.tsx`, `MathText.test.tsx`). *Rot, wenn:* einer davon fällt.
4. Ist KaTeX schon geladen, steht eine geänderte **und** eine neu eingehängte Formel ohne Quelltext-Zwischenstand.
   *Rot, wenn:* der Baustein erst auf den Lade-Rückruf wartet.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `MathTextLaden.test.tsx` (neu: AK 1), Bestand `MathText.test.tsx`; Mutante je AK; danach zwei volle
  Läufe.

## Verlauf

- **2026-12-11** — angelegt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)); außerhalb des Sprint-Diffs, ohne
  Zählung.
- **2026-12-12** — Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)): gemessen, Vermutung widerlegt, Ursache am Code
  gefunden (Abschnitt „Ist-Stand“); allein gegrillt (Defekt, Freigabe 1), geschätzt XS.
- **2026-12-12** — gebaut (Spur b, Sprint 1). Rote Probe vor dem Fix: der neue Fall „zeigt nie Formel und Quelltext zugleich“
  (`MathTextLaden.test.tsx`) rot in 3 von 3 Läufen ohne Last (erwartet rot, gemessen 3/3); die 3 Bestandsfälle der Datei grün.
  Nach dem Fix: die 17 Dateien mit Formel-Zusicherungen 307/307; zwei volle Vitest-Läufe je 2025/2025 (vorher gemessen
  1 rot von 2018 bzw. 2023 je Lauf unter Last).
  - AK 1 → „zeigt nie Formel und Quelltext zugleich“ (unter `<StrictMode>`, Review-🟢), Mutante K1 (Quelltext erst eine
    Mikroaufgabe später weg) rot.
  - AK 2 → „zeigt den Quelltext, bis KaTeX geladen ist“, K2 (Quelltext nur nach dem Setzen) rot.
  - AK 3 → „ersetzt eine geänderte Formel sofort“ (`MathText.test.tsx`), K3 (Wirkung hängt nicht an `tex`) rot; „verträgt das
    Abhängen“ und „setzt … die aktuelle Formel“ grün (nicht eigens mutiert: React 18 meldet ein `setState` nach dem Abhängen
    nicht mehr, der Fall wäre ohne die `lebt`-Sperre grün – Absichtserklärung wie schon in der Datei vermerkt).
  - AK 4 → neu „setzt eine neu eingehängte Formel sofort, wenn KaTeX schon geladen ist“, K5 (Anfangszustand ohne das geladene
    Modul) rot. **Eigener Fund** (zählt, Freigabe 11): K5 lief zuerst `ungemessen` – AK 4 hing nur am Fall „geänderte Formel“,
    eine neu eingehängte hatte keinen Test. Test ergänzt, Probe wiederholt.
  - Probe nach der letzten Änderung (`mutant-probe.py`, Build `tsc -b`, Stand `f71344f6` + Arbeitsbaum, 10:58): K1, K2, K3, K5
    rot am benannten Test, Grundlinie danach grün.
- **2026-12-12** — `frontend-reviewer`: sauber, keine 🔴/🟡. 🟢 neuer Fall ohne `<StrictMode>` → behoben (ohne Zählung).
  `web-design-guidelines` nicht gefahren: sichtbar ändert sich nur, dass der Ein-Bild-Doppelstand entfällt.
- **2026-12-12** — **abgenommen** (Spur b, Sprint 1, Commit `6744bb31`). Rollengang maschinell: `e2e/formel.spec.ts` (Sohn auf der Karte, Vater im Editor und im Testmodus) 2/2 passed im echten
  Chromium, nach der letzten Änderung (Server und Vite auf 5202/5302). Der Wackel-Beleg selbst sind die zwei vollen
  Vitest-Läufe je 2025/2025.
