---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator]
aliases: [Formeln im Vater-Web, Formel-Vorschau im Editor]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Teilung von B-638 im Nachtlauf f, 2026-12-03 (faktisch XL)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-10"
---

# B-1461 · Formeln in der Vater-Vorschau und im Editor

Zweiter Teil von [B-638](B-638-formeln-in-aufgabentext-anzeigen.md). B-638 setzt `$…$` mit dem Baustein `MathText` im Sohn-Web;
dieser Teil trägt die zweite User Story von B-638: der Creator/Vater sieht dieselbe Formel in der Vorschau und beim
Anlegen im Editor.

## User Story

Als **Creator/Vater** möchte ich eine Formel in der Vorschau und im Editor gesetzt sehen, damit ich beim Anlegen sehe,
was das Kind sieht.

## Entscheidungen

Übernommen aus B-638 (Entscheidungen 2–4, bestätigt 2026-11-19): `$…$` mit der Pandoc-Regel, KaTeX über `MathText`
ohne `dangerouslySetInnerHTML`, eine Vorschauzeile unter einem Editor-Feld **nur**, wenn der Text ein gepaartes `$…$`
enthält.

## Akzeptanzkriterien

Je Kriterium die Änderung, die es rot macht (AK 3 und 4 aus B-638).

1. Eine Formel erscheint in der Vater-Vorschau (`ExercisePreviewModal`: Aufgabentext, Optionen, Auflösung) gesetzt.
   *Rot, wenn:* eine der Stellen Rohtext zeigt.
2. Ein Editor-Feld mit gepaartem `$…$` zeigt eine gesetzte Vorschauzeile, eines ohne `$` keine. *Rot, wenn:* die
   Vorschauzeile fehlt oder bei Text ohne `$` erscheint.
3. E2E `formel.spec.ts`: Vater legt per Editor einen Lückentext mit `$x^2 - 6x + 8 = 0$` an, sieht die Vorschauzeile
   und `.katex` in der Vorschau; Sohn sieht die Formel auf der Karte.

## Schätzung

**Größe: M** — der Baustein steht nach B-638; offen ist die Zahl der Editor-Felder (`exerciseConfig.tsx`, nicht gezählt)
und die fünf Stellen in `ExercisePreviewModal`. Keine Migration, kein Vertragsbruch, nur `frontend/src/vater/`.

## Verlauf

- **2026-12-03** — aus B-638 abgeteilt (Nachtlauf f, Sprint 2): B-638 ist mit Sohn- und Vater-Web faktisch XL; der
  Sohn-Teil wird zuerst gebaut, weil er den Baustein liefert. Status `geschaetzt` übernommen (Entscheidungen bestätigt,
  Größe neu geschätzt: M).
- **2026-12-04** — Nachprüfung vor dem Bau (Nachtlauf j, Basis f3c4c208): `MathText` steht; `Passage`, `ClozePrompt`,
  `CueBox`, `RevealAlternatives` setzen schon. Roh im `ExercisePreviewModal` waren zehn Stellen (Aufgabe/Hinweis der
  Nur-ansehen-Sicht, Listen-Anweisung, Aufgabe/Hinweis je Karte, Auswahlknöpfe, Auflösung, im Ergebnis Anweisung,
  Aufgabe, gegebene Antwort, Lösung). Im Editor gab es keine Vorschau. Status `in-arbeit`.
- **2026-12-04** — gebaut: Baustein `FormelVorschau` (nur bei gepaartem `$…$`, `hasMath`). Er steht unter Lückentext,
  Anweisung, Lesetext, Schreibauftrag und jedem Feld von `RepeatedTextFields`; bei `RowField` steht er als benannte
  Zeile am Zeilenende (`.zeilen-vorschau`, Befund aus dem Rollengang: eine Vorschau im Feld verschob die Eingabefelder
  der unten ausgerichteten Zeile). Kriterium (Aufsatz) und die Birkenbihl-Felder zeigen keine Vorschau
  (`formel={false}`), weil das Kind sie nie gesetzt sieht. Das Eingabefeld zeigt per `aria-describedby` auf seine
  Vorschau. Alle zehn Modal-Stellen laufen über `MathText`. Tests: `ExercisePreviewModal.test.tsx` (5 Fälle, je Stelle
  eine eigene Annotation), `FormelEditor.test.tsx` (20), E2E `formel.spec.ts` Test 2 (AK 3).
- **2026-12-04** — Belege: Vitest 1831 grün, `tsc -b`/`vite build` `exit=0`, E2E `formel.spec.ts` 2 passed. Mutanten
  M1–M11, E1–E8, E6b, F2, F3a, F3b und M6 gegen die E2E alle rot am benannten Fall; E6 erst ungemessen (Import
  verwaist), als E6b rot nachgemessen. Tabellen in `docs/pm-sitzung-2026-12-04-j.md`. Rollengang Vater im Browser
  gegen den Kopie-Server, Sohn über E2E. `frontend-reviewer`: 3 🟡 (E2E-Schritt 3 trug nichts Neues, Vorschau unter
  Feldern ohne `MathText` beim Kind, kein `aria-describedby`) behoben, 🟢 `ClozePrompt` als B-1510 abgelegt.
- **2026-12-04** — Re-Review der drei Fixes durch den `frontend-reviewer`: keine neuen 🔴/🟡. Ein 🟢 bleibt
  liegen, ohne Zählung (`aria-describedby` an den vier Einzelfeldern, deren Vorschau ohnehin direkt im DOM folgt).
  **abgenommen** (Commit 70ec84ad).
- **2026-12-10** — nachgeschaut (Retro Nachtlauf Spur d, [Protokoll](../pm-sitzung-2026-12-09-d.md)): kein Defekt entkommen; die Review-🟢 dazu (Lücken-Vorschau `{{n}}`, `aria-describedby` an vier Feldern) liefen als Aufräumen B-1543.
