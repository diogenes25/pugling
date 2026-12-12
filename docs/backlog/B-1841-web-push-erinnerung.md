---
tags: [typ/story, status/idee, bereich/gamification, rolle/student, rolle/supervisor]
aliases: [Web-Push, Push-Erinnerung]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: beides
migration: ""
vertragsbruch: ""
quelle: B-592 (Entscheidung 1, 2026-12-12)
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-1841 · Erinnerung per Web-Push vor der Pflicht-Frist

Aus [B-592](B-592-erinnerung-vor-pflicht-frist.md) herausgelöst: eine Erinnerung, die das Kind (und den Vater) auch erreicht, wenn die
App nicht offen ist. Voraussetzungen laut Recherche vom 2026-12-12: eigener Service Worker statt nur Workbox-Precache
(`injectManifest`), VAPID-Schlüssel und ein WebPush-Paket, eine Abo-Tabelle (Migration), ein Schritt im `DailyPlanTimer`, HTTPS über
Tailscale (`docs/heimnetz.md`). Zeitpunkt (z. B. 18 Uhr deutscher Zeit, `appsettings`), Ruhezeiten und „höchstens einmal je Tag“ sind
die offenen Punkte aus B-592. Abnahme nur am echten Handy.

## Verlauf

- **2026-12-12** — angelegt aus B-592 Entscheidung 1 (im Auftrag des Nutzers); nicht recherchiert über die Angaben oben hinaus.
