---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Runden-Fehlerzustand von Hand]
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1774 · Probeklausur und Mischrunde bauen ihren Fehlerkasten von Hand und bieten nach einem gescheiterten Start keinen neuen Versuch

`SohnProbe.tsx` (~Z. 576–624) kopiert `SohnMischrunde.tsx` (~Z. 100–230): beide Mutationen laufen über `useAction` (Doppel-POST gesperrt), aber jeder `catch` setzt zusätzlich `setError(…)`, `action.message` bleibt ungerendert, kein `StatusBanner`. Verhalten stimmt (`role="alert"`, Fokus auf den Kasten). Dazu: Scheitert der Start (POST), gibt es nur „Zur Startseite“ – ein „Erneut versuchen“, das `started.current` zurücksetzt, spart den Umweg über die Karte. Für beide Bildschirme zusammen lösen, etwa als gemeinsamer Runden-Helfer.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
