---
tags: [typ/story, status/idee, bereich/doku, bereich/belohnung]
aliases: [Einzug ohne Grenze in CLAUDE.md]
status: idee
prio: P3
art: Defekt
groesse: XS
wo: doku
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1303]
wartet_auf: ""
---

# B-1320 · Die Domänen-Doku nennt beim Einziehen die Grenze nicht mehr

## User Story

Als **Entwickler** möchte ich in `backend/Pugling.Api/CLAUDE.md` lesen, dass das Einziehen auf −1000…1000 (nie 0) begrenzt ist und
einen Grund verlangt, damit ich die Regel nicht erst im Controller suchen muss.

## Ist-Stand am Code

- B-1303 AK 3 verlangt den Einzug in `backend/Pugling.Api/CLAUDE.md` **„mit Grenze und Pflicht-Grund“**. Commit `aabb9b91` hatte beides,
  `e68e863c` hat den Satz wegen des Dateibudgets auf „das **Einziehen** (negativer Betrag mit Pflicht-Grund, B-1302) nimmt zurück“
  gekürzt (`backend/Pugling.Api/CLAUDE.md:170`). Die Grenze −1000…1000 steht dort nicht mehr.
- Die Regel selbst steht im Code (`Controllers/Supervisor/ChildrenController.cs:387`, Grenze und 0-Sperre) und im Wiki
  (`wiki/05-punkte-und-bonus.md`, Abschnitt „Verschenken und Einziehen“).

## Akzeptanzkriterien

1. `backend/Pugling.Api/CLAUDE.md` nennt beim Einziehen die Grenze (oder verweist ausdrücklich auf den Wiki-Abschnitt, der sie nennt).
   *Rot, wenn* die Datei weiter nur „negativer Betrag mit Pflicht-Grund“ sagt.
2. `.claude/scripts/context-budget.sh` bleibt im Budget.

## Verlauf

- **2026-12-02** — angelegt in der Nachschau des Nachtlaufs (Retro Sprint A, Protokoll `pm-sitzung-2026-12-02-nachtlauf.md`):
  Entgleitung von B-1303 AK 3, gefunden beim Nachlesen von `e68e863c` gegen den AK-Text.
