---
tags: [typ/story, status/in-arbeit, bereich/gamification, rolle/student, rolle/supervisor]
aliases: []
status: in-arbeit
prio: P3
art: Wunsch
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-1841-web-push-erinnerung.md (Teilung Nachtlauf 2/C)
grund: ""
ersetzt_durch: []
wartet_auf: "Handy-Probe: echte Zustellung über HTTPS (Tailscale), Reminders:Subject setzen"
---

# B-3204 · Web push server abo und versand

Server-Teil von [B-1841](B-1841-web-push-erinnerung.md): Tabelle `PushSubscription` (+ Migration), `POST/DELETE …/push-subscriptions` (Konto-eigen), `IPushSender` mit Stub im Test, Schritt im `DailyPlanTimer` nach Entscheidungen 1–3 (18 Uhr, Ruhezeit, einmal je Tag und Kind, Pause), 410 löscht das Abo, VAPID-Schlüssel neben der DB. Tests: nur mit offener Pflicht, nicht doppelt am Tag, nicht in der Pause, Ruhezeit.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) aus B-1841; Entscheidungen dort.

## Entscheidungen (Nachtlauf 3/C, nach Empfehlung des Agenten)

6. **Route ohne Ebenen-Präfix: `api/v1/push/…`** (Abo-Endpunkte, Einstellungen, Sammelzeilen-Schalter). Dasselbe Konto abonniert das Handy des Kindes und das des Vaters; die Ressource gehört dem Konto, nicht einer Ebene – dritte Ausnahme neben `auth/` und `remarks/`, in `CLAUDE.md` eingetragen. Verworfen: je ein Endpunkt unter `student/` und `supervisor/` über einen Dienst (doppelte Fläche für dieselbe Sache). Kosten: nur der Digest-Schalter ist rollengebunden (`Roles.Supervisor`).
7. **Keine NuGet-Abhängigkeit: RFC 8291/8292 aus dem Framework** (`ECDiffieHellman`, `HKDF`, `AesGcm`, `ECDsa`). Ein Paket war im Heimnetz-Build nicht verfügbar und hätte eine weitere Lieferkette geöffnet; die Krypto ist eine Seite Code und gegen den **Vektor aus RFC 8291 Anhang A bytegenau** geprüft (Test `Verschluesselung_Trifft_Den_Vektor…`) plus eine unabhängige Entschlüsselung als Browser. Kosten: wir pflegen die Krypto selbst; Grenze: ein Datensatz je Nachricht, höchstens 3993 Byte.
8. **Erinnerung ist ein eigener Schritt** (`PushReminderService`), vom `DailyPlanTimer` je Takt gerufen, mit eigenem `try/catch` – nicht in der Kinderschleife des Planers (die kennt nur Kinder mit angeschaltetem Planer und keine Erwachsenen). „Offen“ ist die Regel der Abbuchung selbst: erzwungener Plan von heute, Aufgabe weder erledigt noch gestrichen, `DayOwesDuty` (kein Sonntag, keine Pause). Ein Kind ohne erzwungenen Plan bekommt nichts, weil auch nichts abgebucht würde.
9. **„Einmal am Tag“ steht in der Datenbank** (`PushReminderLog`, eindeutig je Konto, Art, Tag), geschrieben **vor** dem Senden – ein Neustart um 18:xx sendet nicht zweimal, ein fehlschlagendes Abo wird nicht alle 15 Minuten neu versucht. Der Eintrag entsteht nur, wenn das Konto ein Abo hat: ein Gerät, das um 19 Uhr abonniert, wird am selben Abend noch erinnert.
10. **Endpunkt-Regel gegen SSRF in zwei Schichten:** beim Abonnieren und Senden nur `https`, keine Zugangsdaten, keine Literal-Adresse aus privaten/besonderen Bereichen, kein `localhost`/dotloser Name; **zusätzlich** löst der Sende-Client den Namen selbst auf und verweigert, wenn **eine** Antwort privat ist (`ConnectCallback`) – ein fremder DNS-Name auf `10.x` oder die Metadaten-Adresse hilft sonst. Verworfen: feste Liste der Browser-Anbieter (bricht bei jedem neuen Anbieter still).
11. **Ein Gerät, eine Zeile:** `POST` ist ein Upsert je Endpunkt (kein 409); ein Endpunkt, der einem anderen Konto gehörte, wandert zum Anrufer (geteiltes Gerät). Ein Abo, das der Push-Dienst mit 404/410 abweist, wird gelöscht, jeder andere Fehler lässt es stehen.
12. **Vater-Sammelzeile nur für eigene Kinder** (`SupervisorLink`), Schalter `Adult.PushDigest` (Standard aus), eine Zeile „Noch nicht geübt: Namen“. Die Kindzeile nennt den Betrag pro offener Aufgabe.

## Verlauf (Nachtlauf 3/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: Tabellen `PushSubscriptions`, `PushReminderLogs`, Spalte `Adults.PushDigest` (Migration `PushErinnerung`, an einer Kopie geprobt: Zeile in `Adults` bleibt, `PushDigest = 0`, Tabellen und Indizes da), `PushController`, `WebPushCrypto`/`VapidKeys`/`IPushSender`/`WebPushSender`, `PushReminderService`, Schritt im `DailyPlanTimer`. Konfiguration `Reminders:{Enabled,Hour=18,QuietFrom=21,Subject}`. Tests: `PushErinnerungTests` (Abo-Endpunkte, 18-Uhr-Fenster, Ruhezeit, einmal je Tag, Pause/Sonntag/erledigt/gestrichen/Schattenplan, Sammelzeile, 410/Fehler) und `WebPushCryptoTests` (RFC-Vektor, Round-Trip, VAPID-Signatur, Endpunkt- und Adress-Regel, Schlüsseldatei) – 31 + 7 grün. Rote Proben: obere Fensterkante entfernt → 1 von 7 fällt (`Ruhezeit…`); `ConnectCallback` weg → 1 von 31 fällt (`Verbindung_Zu_Einem_Namen…`). Review (`pugling-reviewer`): 3 🟡 – SSRF über DNS-Namen, fehlgeschlagene Einfügung im Change-Tracker/zu breite `catch`, Route nicht in der Ausnahmeliste –, behoben (Zähler dieses Sprints: 2, die Doku-Zeile zählt nicht); 🟢: Schlüssel-Erstbyte, `TaskCanceled` beim Beenden, `sub` per Serializer – mit behoben. Wächter-Zeilen wie vorhergesagt: `SchemaGuardTests` +2 (FK Account→Abo, →Log), `FullRunTouchedActions` 382 → 386 (+4 Aktionen; **bei Merge mit anderen Spuren die Summe neu bilden**). **Nicht belegt:** eine echte Zustellung an einen Push-Dienst (der Sender ist im Test ein Stummel; die Krypto ist gegen den RFC-Vektor geprüft, der HTTP-Aufruf nicht gegen Google/Mozilla). Bleibt `in-arbeit`, `wartet_auf` Handy-Probe mit HTTPS (Tailscale) und gesetztem `Reminders:Subject`.

- **2026-12-18** (Nachtlauf Push + Karten) — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Server (`PushController`, `PushReminderService`, `WebPushCrypto`) und Frontend (`push-sw.js`, `PushSchalter`) stehen unverändert; `PushErinnerungTests` + `WebPushCryptoTests` + `SammelkartenTests` 42/42 grün (Release, gezielt). Nichts gebaut: der Rest ist die Zustellung am echten Handy über HTTPS (`Reminders:Subject`), nicht ohne Gerät prüfbar. Bleibt `in-arbeit`, `wartet_auf` Handy-Probe.
