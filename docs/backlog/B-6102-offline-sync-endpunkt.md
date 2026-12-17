---
tags: [typ/story, status/idee, bereich/turmspiel]
aliases: []
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: "backend"
migration: "ja"
vertragsbruch: nein
quelle: "Teilung von B-5210 (Nachtlauf a, 2026-12-17)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-6102 · Offline-Paket: idempotenter Sync rechnet mit dem echten Grader nach

Sync-Endpunkt nimmt den Ausgangskorb eines Pakets entgegen, rechnet jede Antwort mit dem echten Grader nach und bucht Lernstand, Münzen (Tagesdeckel), Trophäen, Gems wie online; doppeltes Senden bucht nichts doppelt (Paket-/Antwort-Id). Zeit-Refactor: der Service fragt „jetzt“/„heute“ direkt ab. Plausibilitätsprüfung und gedeckelter Box-Anstieg als Schadensbegrenzung.

Teil der Teilung von [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md); Entscheidungen des Vaters dort (Münzen wie heute, Paket 72 h, volle Variante). Nicht geschätzt; die Reihenfolge ist B-6101 → B-6102 → B-6103.

## Verlauf

- **2026-12-17** — angelegt durch Teilung von B-5210 (Nachtlauf a). Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten.
