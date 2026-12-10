---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: offen
vertragsbruch: offen
quelle: Sprint 203, Emulator-Rollengang bzw. Review am 2026-12-10 (docs/pm-sitzung-2026-12-10-turmspiel.md)
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1627 · Turmspiel: Der Bild-Smoke zählt Engine-Fehler nicht und hat selbst einen

Seit der Retro von Sprint 203 zählt `smoke_level` Engine-Fehler als Abweichung (wie `smoke_writing` und
`run_tests`). `smoke_screens` nicht: Ein Lauf meldet heute `ERROR: Parameter "material" is null.` und endet trotzdem
mit „0 Abweichungen“. Erst die Meldung beheben, dann denselben Zähler einbauen; sonst wäre das Tor ab dem ersten
Lauf rot. `smoke_export.sh` fängt nur `SCRIPT ERROR`, nicht diese Meldung.

## Verlauf

- **2026-12-10** — angelegt aus Sprint 203; bewusst nicht im Sprint, weil das Sprint-Ziel ohne sie erreicht ist.
