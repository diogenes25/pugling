---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [Formulare weg nach gescheitertem Nachladen]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1801 · Scheitert ein Nachladen, verschwinden Formulare und Zeilen hinter dem Kasten

Aus dem Grillen von [B-1745](B-1745-fruehe-rueckgabe-kasten-faellt-bei-wiederholung.md) (Entscheidung 2) und
[B-1744](B-1744-listenausfall-mit-platzhalter-daneben.md) (Entscheidung 1). Die Hausregel aus
[B-369](B-369-lesefehler-in-ternaer-form.md) Entscheidung 5 lässt einen Ausfall den Inhalt **ersetzen**, auch wenn schon Daten
geladen waren. In `VaterKind.tsx:66-71` sagt der Kommentar dagegen, ein Nachladen nach dem Speichern dürfe die Formulare nicht
aus dem DOM nehmen (B-184) – genau das tut ein **gescheitertes** Nachladen. Ebenso verlieren offene Zeilen-Editoren
(`InterestTagAdmin`, `PublisherAdmin`, `SeriesRow`/`UnitPanel` in `VaterLehrwerke`, `AssetRow` in `VaterMedia`) ihren Zustand.

**Frage an den Vater:** Soll ein gescheitertes Nachladen über geladenen Daten den Kasten **über** die stehenbleibende Fläche
setzen (Formulare behalten ihren Zustand, die Daten sind womöglich veraltet) – oder bleibt es beim Ersetzen (eindeutig, aber
Eingaben gehen verloren)? Kosten der ersten Variante: je frühe Rückgabe ein zweiter Kasten in jedem späteren `return`.

## Entscheidung (2026-12-13, vom Vater delegiert: „nach deiner Empfehlung“)

**Kasten über der stehenbleibenden Fläche.** Scheitert ein Nachladen über schon geladenen Daten, bleibt die Fläche samt
Formularen und offenen Zeilen-Editoren stehen; der Kasten „… konnten nicht geladen werden“ mit „Erneut laden“ steht darüber.
Nur wenn noch **nie** Daten da waren, ersetzt der Kasten die Fläche (wie bisher).

Begründung: verlorene Eingaben wiegen schwerer als womöglich veraltete Zeilen – der Kasten sagt ja, dass die Anzeige nicht
frisch ist. Das deckt sich mit der Absicht in `VaterKind.tsx` (B-184: ein Nachladen nimmt die Formulare nicht aus dem DOM).
Verworfen: beim Ersetzen bleiben (eindeutig, aber der Vater verliert Getipptes, sobald der Server kurz weg ist).

**Umsetzungsrichtung (fürs Ausformulieren, nicht verbindlich):** die Regel an der Senke, nicht je Seite – frühe Rückgaben
kehren nur noch bei `data === null` zurück; über geladenen Daten rendert die Seite `LadenOderAusfall` oben und den Inhalt
darunter. Das ändert B-369 Entscheidung 5 und B-1745 Entscheidung 2 bewusst; der Wächter `lesefehler.test.ts` und
`frontend/CLAUDE.md` ziehen mit. Mechanisch gleiche Stellen: die 9 frühen Rückgaben aus B-1745 und die F1-Stellen aus B-1744.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)); `art: Frage`, darum nicht gegrillt (Freigabe 1).
- **2026-12-13** — Frage nach Empfehlung entschieden (Vater delegiert): Kasten über der stehenden Fläche; bleibt `idee`, bis sie gegen den Code ausformuliert und
  gegrillt ist (die Frage selbst ist beantwortet).
- **2026-12-14** (Nachtlauf 2/C) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14; die Entscheidung vom 2026-12-13 gilt. Gegen den Code geprüft: 9 frühe Rückgaben über `useInhaltBereit`, rund 50 Inline-Stellen über `inhaltBereit`. Gebaut an der Senke: `inhaltBereit(x)` ist über passenden Daten (`data !== null && !stale`) wahr, auch bei Fehler; ohne Daten oder bei `stale` ersetzt die Senke die Fläche (Elternteil-Falle B-170 bleibt zu). `useInhaltBereit` entfällt; die 9 frühen Rückgaben (`VaterKind`, `VaterPlanDetail`, `PlanPositions`-Report, `ExerciseFeedbackPanel`, 5× `VaterLernstand`) setzen `{ausfall}` über den Inhalt. Wächter `lesefehler.test.ts` verliert das B-1745-Muster, `frontend/CLAUDE.md` nachgezogen. Tests: `LadenOderAusfall.test.tsx` 11/11 (Eingabe im Formular überlebt das gescheiterte Nachladen, `stale` ersetzt, erste Ladung ersetzt); Vitest voll 2186/2186. Rote Probe (`data !== null`-Zeile aus `inhaltBereit` entfernt): 2 von 11 fallen (erwartet ≥1). Bestandstest-Änderung: B-369-Fall „lässt geladene Zeilen … stehen“ (erwartete das Ersetzen beim Scheitern) und die B-1745-Fälle, vorab benannt. Rollengang: kein Browser; Ersatz Vitest. Review folgt.

- **2026-12-14** (Nachtlauf 3/C) — Review (`frontend-reviewer`) der Senken-Änderung: keine 🔴; 🟡 Wurzel-Wechsel (Senke wird beim Zweigwechsel neu montiert → `useGemerkterFehler` und Fokus gingen verloren) behoben: `PositionReportPanel`, `ExerciseFeedbackPanel`, `OpenFeedbackInbox` haben in jedem Zweig ein Fragment mit der Senke an erster Stelle; zwei weitere 🟡 (Inline-Stellen ohne eigenen Test, fehlende `stale`-Fälle) und die 🟢 (Wächter „früh zurück ohne `{ausfall}`“) als Absichtserklärung zurückgestellt – kein neuer Code. Bleibt abgenommen mit Ersatz Vitest (kein Browser-Rollengang). Frage der Mutationsknöpfe auf stehenden Zeilen nach gescheitertem Nachladen (Shop-Aktivierung): offen, als `idee` im Protokoll.
