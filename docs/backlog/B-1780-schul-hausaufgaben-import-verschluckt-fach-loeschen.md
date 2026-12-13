---
tags: [typ/story, status/idee, bereich/backend, rolle/vater]
aliases: [Schul-Hausaufgaben-Import verschluckt ein gelöschtes Fach]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-a.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1733]
wartet_auf: ""
---

# B-1780 · Der Hausaufgaben-Import meldet still „0 übernommen“, wenn ein Fach dazwischen gelöscht wird

`SchoolHomeworkImportService.ImportAsync` (`:40-75`) ordnet WebUntis-Einträgen ein `SubjectId` zu und fügt die Hausaufgaben ohne Schreibsperre ein. Löscht der Vater das Fach dazwischen, trifft das Einfügen den Fremdschlüssel; `catch (DbUpdateException)` (`:70`) hält das für einen parallelen Import und meldet `0` übernommene Hausaufgaben. Der Import hat dann nichts übernommen und sagt nicht, warum; der nächste Lauf holt es nach, solange die Einträge im WebUntis-Fenster bleiben. In der Ausformulierung von B-1733 stand diese Stelle fälschlich als „kein Befund“ – der Fang deckt den 500, nicht das stille Verwerfen.

Vorschlag des Reviewers: Sperre vor der Fachauflösung nehmen (Muster B-1733), dann ist der Fang wieder nur für den parallelen Import da.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟡, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, als erste des nächsten Sprints der Spur (stilles Verwerfen ist sichtbarer als ein 500 und wird von der Senke B-1784 nicht gedeckt, weil der Import den Fehler selbst fängt).
