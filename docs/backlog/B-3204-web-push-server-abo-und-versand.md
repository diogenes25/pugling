---
tags: [typ/story, status/ausformuliert, bereich/gamification, rolle/student, rolle/supervisor]
aliases: []
status: ausformuliert
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-1841-web-push-erinnerung.md (Teilung Nachtlauf 2/C)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3204 · Web push server abo und versand

Server-Teil von [B-1841](B-1841-web-push-erinnerung.md): Tabelle `PushSubscription` (+ Migration), `POST/DELETE …/push-subscriptions` (Konto-eigen), `IPushSender` mit Stub im Test, Schritt im `DailyPlanTimer` nach Entscheidungen 1–3 (18 Uhr, Ruhezeit, einmal je Tag und Kind, Pause), 410 löscht das Abo, VAPID-Schlüssel neben der DB. Tests: nur mit offener Pflicht, nicht doppelt am Tag, nicht in der Pause, Ruhezeit.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) aus B-1841; Entscheidungen dort.
