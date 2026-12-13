---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/vater]
aliases: [Schul-Hausaufgaben-Import verschluckt ein gelöschtes Fach]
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
entgangen_bei: [B-1733]
wartet_auf: ""
---

# B-1780 · Der Hausaufgaben-Import meldet still „0 übernommen“, wenn ein Fach dazwischen gelöscht wird

`SchoolHomeworkImportService.ImportAsync` (`:40-75`) ordnet WebUntis-Einträgen ein `SubjectId` zu und fügt die Hausaufgaben ohne Schreibsperre ein. Löscht der Vater das Fach dazwischen, trifft das Einfügen den Fremdschlüssel; `catch (DbUpdateException)` (`:70`) hält das für einen parallelen Import und meldet `0` übernommene Hausaufgaben. Der Import hat dann nichts übernommen und sagt nicht, warum; der nächste Lauf holt es nach, solange die Einträge im WebUntis-Fenster bleiben. In der Ausformulierung von B-1733 stand diese Stelle fälschlich als „kein Befund“ – der Fang deckt den 500, nicht das stille Verwerfen.

Vorschlag des Reviewers: Sperre vor der Fachauflösung nehmen (Muster B-1733), dann ist der Fang wieder nur für den parallelen Import da.

## Entscheidungen

1. Die Sperre beginnt **nach** dem WebUntis-Abruf – nie über einen HTTP-Aufruf hinweg (er kann Sekunden dauern und hielte jeden anderen Schreiber auf).
2. Unter der Sperre: die Prüfung „schon übernommen“ und ein zweiter Blick auf die Fächer. Ein inzwischen gelöschtes Fach wird `null`, der Fachname führt dann den Text – wie bei einem Eintrag, zu dem es nie ein Fach gab.
3. Der Fang der Unique-Kollision bleibt als zweites Netz für den parallelen Import; unter der Sperre sieht der zweite Lauf die Einträge schon als übernommen.

## Akzeptanzkriterien

1. Fach gelöscht zwischen Abruf und Speichern: `taken` 1, Hausaufgabe ohne Fach, Text beginnt mit dem Fachnamen.
2. Fach gelöscht, während der Import die Sperre hält: das Löschen wartet, `taken` 1, die Hausaufgabe steht.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟡, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, als erste des nächsten Sprints der Spur (stilles Verwerfen ist sichtbarer als ein 500 und wird von der Senke B-1784 nicht gedeckt, weil der Import den Fehler selbst fängt).
- **2026-12-13** — Sprint 211 (Spur a): ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S); nachgestellt an `645d0979` mit `SchulImportFensterTests`: AK 1 und 2 je `taken` **0** (gemeldet „0 übernommen“, nichts gespeichert).
- **2026-12-13** — AK 1 → `SchulImportFensterTests` Z. 70, AK 2 → Z. 90. Rückspiel `SchoolHomeworkImportService` auf `HEAD` (Debug): beide rot (erwartet 2, gemessen 2); Mutant „kein zweiter Blick auf die Fächer“ → nur AK 1 (1/1); Mutant „keine Sperre“ → AK 1 + 2 (2/2). AK 2 öffnete das Fenster zuerst vor der Sperre (der Abruf liest die Import-Tabelle schon, `SchoolHomeworkService.cs:116`) – korrigiert (Fund 1 Sprint 211, gezählt).
- **2026-12-13** — `pugling-reviewer`: 🟢 Fang verengt auf 2067/1555/787, frühe Rückgabe ohne Kandidaten vor der Sperre (behoben ohne Zählung). Volle Suite `dotnet test Pugling.sln -c Release` nach dem letzten Code-Edit: **3619/3619**, exit 0 (18 min).
- **2026-12-13** — abgenommen (Spur a, Sprint 211). Rollengang an der Kopie (:5211, nach dem letzten Edit gestartet, per PID beendet): 29/29 Schritte; der Import selbst ist dort nicht gelaufen (er riefe das echte WebUntis), stattdessen ein Blick auf die importierten Zeilen der Kopie: 10 Hausaufgaben aus 11 Einträgen, 7 davon schon heute ohne Fach – ein gelöschtes Fach landet in genau dieser bekannten Form.
