---
tags: [typ/story, status/idee, bereich/supervisor, rolle/supervisor, rolle/student]
aliases: [Vorbereitungs-Pflicht endet mit der Arbeit]
status: idee
prio: P1
art: Wunsch
groesse: ""
wo: beides
migration: ""
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1694 · Eine Vorbereitungs-Pflicht endet mit ihrer Klassenarbeit

**Vater-Entscheidung vom 2026-12-11** („Tageslast kleiner machen“, Empfehlung „Altlasten beenden + Regel“): Die
Vorbereitungen auf eine Klassenarbeit sollen nach der Arbeit von selbst enden, statt als Pflicht weiterzulaufen.

**Beobachtet** an der DB-Kopie vom 2026-12-11: Friedrichs sechs „Leicht“-Positionen für den Contrôle am 8.12. (Plan 15,
Pos. 264–269, Tagesziel) und Theodors zehn Englisch-Wochenziele für die Arbeit am 7.12. (Plan 13, Pos. 104–107,
256–261) liefen am 11.12. noch als Pflicht: bei Friedrich 6 von 11 Tageszielen, bei Theodor 10 von 11 Wochenzielen.
Angelegt haben sie die Skripte `scripts/friedrich-controle-leicht-2026-12-07.ps1` und
`scripts/theodor-englischarbeit-2026-12-06.ps1`, ohne Enddatum und ohne Bezug zur Klassenarbeit
(`PlanPosition.SourceKlassenarbeitId` ist bei allen leer). Beendet wurden sie am 2026-12-11 von Hand
(`scripts/tageslast-2026-12-11.ps1`).

Zu klären beim Ausformulieren: Gibt es schon einen Weg, auf dem eine Vorbereitung an ihre Arbeit gebunden ist
(`SourceKlassenarbeitId`, `ClassTestPrepService`), und endet die dort schon? Dann ist die Lücke, dass Skripte und
Hand-Anlage ihn nicht nehmen. Sonst eine Regel am Server: Eine Position mit Bezug zu einer Arbeit hat ab dem Tag nach
der Arbeit keine Pflicht mehr.

## Verlauf

- **2026-12-11** — angelegt (PM-Sitzung 2026-12-11) aus der Vater-Entscheidung zu B-1638.
