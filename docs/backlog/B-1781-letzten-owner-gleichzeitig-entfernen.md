---
tags: [typ/story, status/abgenommen, bereich/backend, rolle/creator]
aliases: [Zwei Owner entfernen sich gleichzeitig]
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

# B-1781 · Zwei Owner, die sich gleichzeitig gegenseitig entfernen, lassen die Übung ohne Owner

`ExerciseGrantsController.Remove` (`:99-112`) zählt die Owner (`:107`, „letzter Owner bleibt“) ohne Schreibsperre und löscht danach. Entfernen zwei Owner einander gleichzeitig, sehen beide zwei Owner, beide löschen – die Übung steht ohne Owner da (Invariante gebrochen, kein 500). Vorschlag: dieselbe Transaktionsklammer wie in `Add` (B-1733).

## Entscheidungen

1. `Remove` nimmt die Sperre vor `EnsureOwnerAsync` – Eigentum und Owner-Zahl werden beide unter ihr gelesen (Muster `Add`, B-1733).

## Akzeptanzkriterien

1. Owner A entfernt B, während B A entfernt: A `204`, B `403 not_owner`, genau A bleibt Owner.

## Verlauf

- **2026-12-13** — angelegt aus dem Review von Sprint 210 (Spur a, [Protokoll](../pm-sitzung-2026-12-13-a.md),
  `pugling-reviewer`, 🟢, außerhalb des Diffs), am Code gelesen, nicht nachgestellt.
- **2026-12-13** — Vater delegierte die Entscheidung an Claude: **bauen**, nach B-1780 (gebrochene Invariante „mindestens ein Owner“, die Senke B-1784 deckt sie nicht – es entsteht kein Fehler).
- **2026-12-13** — Sprint 211 (Spur a): ausformuliert, allein gegrillt (Freigabe 1, `Defekt`) und geschätzt (S); nachgestellt an `645d0979` mit `SchreibsperreNachzugTests`: beide `204`, die Übung ohne Owner.
- **2026-12-13** — AK 1 → `SchreibsperreNachzugTests` Z. 90. Rückspiel `ExerciseGrantsController` auf `HEAD` (Debug): genau dieser Fall rot (1/1).
- **2026-12-13** — `pugling-reviewer`: ohne Befund; Lock unter `EnsureOwnerAsync` statt davor ergäbe `409 last_owner` statt `403` – der Test unterscheidet es. Volle Suite `dotnet test Pugling.sln -c Release` nach dem letzten Code-Edit: **3619/3619**, exit 0 (18 min).
- **2026-12-13** — abgenommen (Spur a, Sprint 211). Rollengang an der Kopie (:5211, nach dem letzten Edit gestartet, per PID beendet): 29/29 Schritte: zweiten Owner eintragen `201`, entfernen `204`, letzten Owner entfernen `409 last_owner`.
