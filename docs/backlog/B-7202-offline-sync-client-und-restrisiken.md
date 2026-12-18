---
tags: [typ/story, status/idee, bereich/turmspiel]
aliases: []
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "backend"
migration: "nein"
vertragsbruch: nein
quelle: "Nachtlauf Offline 2026-12-18 (Folge aus B-6101/B-6102)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-7202 · Offline-Sync: Client-Methoden, Impersonations-Test, Restrisiko Schreibantworten

Drei Reste aus B-6101/B-6102: (1) `Pugling.Client`-Methoden für Pack und Sync (Konvention); (2) ein Test, dass die Ansicht als Kind weder Paket noch Sync darf (der Guard `!IsImpersonating` ist ungeprüft); (3) Schreibantworten an ein im Sync gelöstes Wort binden oder das Restrisiko (Box-Anstieg je Wort und Tag ohne Spiel) bewusst belassen.

## Verlauf

- **2026-12-18** — angelegt im Nachtlauf Offline (Idee, nicht gebaut).
