---
tags: [typ/story, status/in-arbeit, bereich/gamification, rolle/student, rolle/supervisor]
aliases: [Web-Push, Push-Erinnerung]
status: in-arbeit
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

## Entscheidungen (Nachtlauf 2/C, nach Empfehlung des Agenten)

1. **Zeitpunkt: 18:00 deutscher Zeit, höchstens einmal je Tag und Kind**, nur wenn heute noch eine Pflicht offen ist und der Plan nicht pausiert (`DutyCalendar.InPause`); Konfiguration `Reminders:Hour` in `appsettings`. Begründung: nach der Schule, vor dem Abendessen; ein Malus-Satz („noch 6 Std., sonst −20 Münzen“) wirkt nur, solange noch Zeit ist.
2. **Ruhezeit 21:00–07:00 im Server-Takt:** nichts außerhalb des Fensters, auch nicht nachgeholt am nächsten Morgen (ein Morgen-Ping für gestern wäre Lärm).
3. **Der Vater bekommt denselben Weg**, aber nur eine Sammelzeile „noch nicht geübt: Friedrich, Theodor“ und nur, wenn er es in seinem Profil eingeschaltet hat (Standard aus).
4. **Technik:** eigener Service Worker über `injectManifest`, VAPID-Schlüssel neben der DB (wie der Schlüsselbund), ein WebPush-Paket, Tabelle `PushSubscription` (Konto, Endpoint, Schlüssel, `CreatedAt`; ein Konto mehrere Geräte), ein Schritt im `DailyPlanTimer`; HTTPS über Tailscale. Ein totes Abo (410) wird gelöscht.
5. **Geteilt, weil lokal nicht abnehmbar:** [B-3204](B-3204-web-push-server-abo-und-versand.md) (Server: Tabelle + Migration, Abo-Endpunkte, Versand, Zeitfenster – mit einem Sender-Stub testbar), [B-3205](B-3205-web-push-service-worker-und-abo-knopf.md) (Frontend: Service Worker, Abo-Knopf, Einstellungsschalter des Vaters; Abnahme am Handy).

## Verlauf (Nachtlauf 2/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–5, `idee → gegrillt`. Nicht gebaut: ein WebPush-NuGet-Paket und der Service Worker lassen sich in dieser Spur weder aus dem Netz laden noch am Handy abnehmen; die Teilung macht den Server-Teil danach mit Stub baubar.

- **2026-12-14** (Nachtlauf 3/C) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Beide Teile gebaut ([B-3204](B-3204-web-push-server-abo-und-versand.md), [B-3205](B-3205-web-push-service-worker-und-abo-knopf.md)); Abnahme nur am echten Handy. Entscheidung 4 (injectManifest) ersetzt durch `importScripts` (B-3205 Entscheidung 2).

- **2026-12-16** (Nachtlauf 1216b/f) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: die im Auftrag genannten offenen Punkte („WebPush-NuGet-Paket“, „Service Worker“) sind **keine** offenen Punkte mehr – B-3204 Entscheidung 7 baut RFC 8291/8292 bewusst aus dem Framework (kein Paket), `public/push-sw.js` + `PushSchalter` stehen (B-3205); `PushErinnerungTests` 7/7 grün (Release, gezielt). Gebaut wurde daher nichts Neues; einziger Fund: `PushController.cs` war nicht `dotnet format`-sauber (Zeile 56, Objektinitialisierer) – behoben, ohne Verhaltensänderung. Offen bleibt allein die Zustellung am echten Handy über HTTPS (Tailscale, `Reminders:Subject`): Story bleibt `in-arbeit`, `wartet_auf` Handy-Probe.

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nicht angefasst: der Server-Teil (B-3204) und der Service Worker mit Abo-Knopf (B-3205) stehen seit 12-14, die Probe ist die Zustellung am echten Handy über HTTPS – ohne Handy nicht prüfbar. Bleibt `in-arbeit`.

- **2026-12-18** (Nachtlauf Push + Karten) — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Server (`PushController`, `PushReminderService`, `WebPushCrypto`) und Frontend (`push-sw.js`, `PushSchalter`) stehen unverändert; `PushErinnerungTests` + `WebPushCryptoTests` + `SammelkartenTests` 42/42 grün (Release, gezielt). Nichts gebaut: der Rest ist die Zustellung am echten Handy über HTTPS (`Reminders:Subject`), nicht ohne Gerät prüfbar. Bleibt `in-arbeit`, `wartet_auf` Handy-Probe.
