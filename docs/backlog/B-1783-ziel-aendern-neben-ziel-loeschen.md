---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/vater]
aliases: [Ziel anlegen oder ändern neben Ziel löschen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1742]
wartet_auf: ""
---

# B-1783 · Ziel anlegen oder ändern, während es gelöscht wird, endet in einer NullReferenceException

`ObjectiveService.CreateAsync` und `UpdateAsync` (`:199`, `:226`) speichern und werten danach mit `EvaluateOneAsync(…)` aus; das Ergebnis wird mit `eval!` dereferenziert. Löscht ein zweiter Tab das Ziel zwischen Speichern und Auswerten, ist `eval` null → 500. `AddKeyResultAsync` macht es schon richtig (null → 404). Vorschlag: `eval is null` → nicht gefunden.

## Entscheidungen

1. `eval is null` → nicht gefunden: `CreateAsync` und `UpdateAsync` geben dann `(null, null)`, der Controller antwortet `404` (`Create` brauchte dafür einen Zweig, er las `value!.Id`).
2. Löschen zwischen Lesen und Speichern in `UpdateAsync` ist schon abgedeckt: `DbUpdateConcurrencyException` → `409` über die Senke von B-1731. Keine Sperre nötig.

## Akzeptanzkriterien

1. Ziel anlegen, ein zweiter Tab löscht es vor der Auswertung: `404` + `204`.
2. Ziel ändern, ein zweiter Tab löscht es vor der Auswertung: `404` + `204`.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, nach B-1781 (NullReferenceException, kein Fremdschlüssel – die Senke B-1784 fängt sie nicht).
- **2026-12-13** — Sprint 211 (Spur a): ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S); nachgestellt an `645d0979` mit `SchreibsperreNachzugTests`: AK 1 und 2 je **500** (NullReferenceException).
- **2026-12-13** — AK 1 → `SchreibsperreNachzugTests` Z. 196, AK 2 → Z. 218 (Fenster nach dem Commit über `DeleteInWriteWindow.FireOnAnyCommand`). Rückspiel `ObjectiveService` auf `HEAD` (Debug): beide rot (2/2); `ObjectivesController` auf `HEAD`: nur AK 1 (1/1).
- **2026-12-13** — `pugling-reviewer`: 🟢 das Anlege-Fenster setzt voraus, dass ohne Etappen kein Befehl zwischen `INSERT` und Commit läuft – belassen. Volle Suite `dotnet test Pugling.sln -c Release` nach dem letzten Code-Edit: **3619/3619**, exit 0 (18 min).
- **2026-12-13** — abgenommen (Spur a, Sprint 211). Rollengang an der Kopie (:5211, nach dem letzten Edit gestartet, per PID beendet): 29/29 Schritte: Ziel anlegen `201`, ändern `200`, löschen `204`, gelöschtes ändern `404`.
