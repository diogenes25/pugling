---
tags: [typ/story, status/geschaetzt, bereich/katalog, rolle/creator]
aliases: [Formeln im Vater-Web, Formel-Vorschau im Editor]
status: geschaetzt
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
