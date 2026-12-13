---
tags: [typ/story, status/idee, bereich/backend, rolle/vater]
aliases: [Ziel anlegen oder ändern neben Ziel löschen]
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
entgangen_bei: [B-1742]
wartet_auf: ""
---

# B-1783 · Ziel anlegen oder ändern, während es gelöscht wird, endet in einer NullReferenceException

`ObjectiveService.CreateAsync` und `UpdateAsync` (`:199`, `:226`) speichern und werten danach mit `EvaluateOneAsync(…)` aus; das Ergebnis wird mit `eval!` dereferenziert. Löscht ein zweiter Tab das Ziel zwischen Speichern und Auswerten, ist `eval` null → 500. `AddKeyResultAsync` macht es schon richtig (null → 404). Vorschlag: `eval is null` → nicht gefunden.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, nach B-1781 (NullReferenceException, kein Fremdschlüssel – die Senke B-1784 fängt sie nicht).
