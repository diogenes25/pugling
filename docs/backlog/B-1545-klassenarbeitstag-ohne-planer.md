---
tags: [typ/story, status/verworfen, bereich/lehrplan, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Klassenarbeitstag ohne Planer]
status: verworfen
prio: P2
art: Frage
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04.md
grund: "entschieden 2026-12-14: der scharfe Planer ist die Antwort, kein zweiter Mechanismus ohne Planer"
ersetzt_durch: []
---

# B-1545 · Am Tag der Klassenarbeit steht das Fach der Arbeit nicht vorn, solange der Planer aus ist

Gesehen am 2026-12-04 an der Kopie der echten DB, in Friedrichs Sohn-App (375 px):

- Friedrich schreibt **heute** Englisch, „19 von 209 Wörtern sicher“. Die Englisch-Pflicht ist seit dem 23.11. an jedem
  Tag verpasst (Auswertung).
- Oben auf der Startseite steht die aufgeklappte Gruppe „Überfällig“ mit drei **freiwilligen** Französisch-Stapeln (20,
  58 und 8 Karten). Die Klassenarbeit kommt danach als Zeile, der Lernpfad beginnt erst bei ~1430 px, und dort steht
  Französisch vor Englisch.
- Der Tagesplaner, der eine nahe Arbeit nach vorn ziehen soll (B-248, B-680), steht bei allen Kindern auf `Off`
  (`Children.PlannerMode`, keine einzige Zeile in `DailyPlans`).

Frage an den Vater: Ist das gewollt, solange er den Planer nicht einschaltet (dann reicht [B-1202](B-1202-planer-nach-dem-stichtag-ausschalten.md)
als Voraussetzung), oder soll die Startseite auch **ohne** Planer am Tag einer Klassenarbeit deren Fach vorziehen und
freiwillige überfällige Karten anderer Fächer zuklappen?

## Entscheidungen

1. **Keine Sonderregel „Fach der Arbeit vorn“ ohne Planer.** Begründung: Der Planer zieht die nahe Arbeit nach vorn (B-248, B-680,
   B-1449) und ist seit B-737 scharf schaltbar; ein zweiter Weg für die Startseite ohne Planer doppelte die Regel und liefe auseinander.
   Der sichtbare Teil des Fundes (freiwillige „Überfällig“-Karten vor der Pflicht) ist [B-1637](B-1637-ueberfaellig-freiwillig-schiebt-pflicht-unter-den-rand.md).
   Kosten: solange ein Kind den Planer nicht scharf hat, bleibt die Reihenfolge der Startseite die des Lernpfads.

## Verlauf

- **2026-12-04** — angelegt im PM-Loop (Rollengang Sohn an der Kopie).
- **2026-12-14** — Frage entschieden, nichts zu bauen → `verworfen`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
