---
tags: [typ/story, status/abgenommen, bereich/gamification, rolle/student]
aliases: [Tagesstufen spät gebucht]
status: abgenommen
prio: P3
art: Verbesserung
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1772 · Tagesstufen der Leiter werden erst an der nächsten Truhe gebucht

`DailyBoxService` (~Z. 96) bucht `DaysComplete`/`StreakDays`, wenn die Truhe verdient ist (`RewardsUnlocked`, drei Ziele, B-1562). Das ist nicht dasselbe wie ein „vollständiger Tag“ in `CompleteChildDaysAsync`: ein Tag, der erst nach der Truhe vollständig wird, wird frühestens an der Truhe des nächsten Tags gebucht. Falsch gebucht wird nichts, nur `EarnedAt` kommt spät; die Anzeige überbrückt das über den Spitzenwert. Entweder im Kommentar festhalten oder an einer zweiten Naht buchen.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
- **2026-12-14** — Nachtlauf b: entschieden (im Kommentar festhalten, keine zweite Naht), Kommentar an `DailyBoxService`. **abgenommen** (reine Doku, Aufräumen).
