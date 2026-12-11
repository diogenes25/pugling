---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P1
art: Wunsch
groesse: "S"
wo: "frontend"
migration: "nein"
vertragsbruch: "nein"
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
unverifiziert: false
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-12-11
---

# B-1568 · Prüfen und sichern: Friedrich sieht seine Münzen und kann im Shop einlösen

Friedrich hat laut Kopie 1047 Münzen und 276 Gems. Ob er damit etwas kaufen kann, ist nicht geprüft.

## User Story

Als Sohn möchte ich meine Münzen sehen und im Shop einlösen können, damit das Sammeln einen Gegenwert hat.

## Ist-Stand am Code (korrigiert)

- Der Kinder-Shop existiert: `GET /api/v1/student/me/shop`, Action `Shop` in `backend/Pugling.Api/Controllers/Student/MeController.cs:266–276`.
- Der Münzstand: `GET /api/v1/student/me/points` liefert `coins: 1047, gems: 276` (Kopie, 2026-12-08).
- Die Oberfläche liegt unter `/sohn/shop` (`frontend/src/sohn/SohnShop.tsx`, Navigation `SohnApp.tsx:232`). Nicht geprüft.
- **Korrektur:** Die frühere Notiz „kein Student-Shop-Endpunkt (404)“ war falsch. Ich hatte unter `children/3/shop-listings` und `supervisor/shop` gesucht. Die richtige Route ist `student/me/shop`.

## Die echte Lücke

Der Endpunkt existiert. Offen ist, ob die Oberfläche Münzstand und Angebot für Friedrich zeigt und ob Einlösen funktioniert. Das ist eine Prüfung, kein Neubau, solange der Befund nichts anderes sagt.

## Offene Punkte

1. **Entscheidung nötig:** Zuerst nur prüfen (Browser an der Kopie, Friedrich-Login). Bei Befund eigene Story. Empfehlung: nur prüfen.
2. Gibt es für Friedrich sichtbare Angebote? Der Vater hat Artikel angelegt; ob sie beim Kind ankommen, ist nicht bekannt.

## Entscheidungen

1. **Nur prüfen, nicht bauen.** Begründung: der Endpunkt existiert; erst der Befund entscheidet, ob etwas fehlt. Kosten: ein Befund kann eine weitere Story nach sich ziehen.
2. **Angebote sichtbar prüfen.** Teil der Prüfung, kein eigener Bau.

## Akzeptanzkriterien (Entwurf)

1. Im Browser sieht Friedrich 1047 Münzen und mindestens ein Angebot, oder der Befund ist festgehalten.
2. Ein Einlösen auf der Kopie bucht den richtigen Münzabzug.

## Schätzung

Größe: S. Wo: frontend (Prüfung der Oberfläche `/sohn/shop`), Backend unverändert. Keine Migration, kein Vertragsbruch.

Testweg: Browser-Probe an Port 5201 mit dem Kopie-Login von Friedrich: Münzstand, Angebotsliste, ein Einlösen mit Münzabzug. Ergebnis als Befund im Verlauf; bei Fehlern eigene Story.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-08** — ausformuliert. Der frühere Befund „kein Student-Shop-Endpunkt“ ist korrigiert: der Endpunkt existiert unter `student/me/shop`.
- **2026-12-08** — Offen: Der Nutzer hat noch nicht bestätigt, ob nur geprüft oder gleich gebaut wird.
- **2026-12-08** — Entscheidung vom Nutzer bestätigt (Empfehlung übernommen): nur prüfen. Gegrillt, geschätzt.
- **2026-12-08** — Befund der Prüfung (Kopie der echten DB, API `127.0.0.1:5202`, Vite `:5198`, Friedrich-Login über `auth/child`; `:5201` war von einem fremden Prozess belegt): **kein Fehler, kein Bau nötig.** (1) Münzstand sichtbar: Kopfzeile und Shop zeigen 980 🪙 / 276 💎 – gleich `GET student/me/points`. Die 1047 aus der Notiz waren der Stand vor dem Login; der Login rechnet den offenen Malus ab (−67), das ist gewollt. (2) Angebote sichtbar: neun Angebote (Zocken, Taschengeld, MetaQuest, TV) mit Preis, teure rot markiert, ausverkaufte mit „wieder da“. (3) Kauf „30 Minuten TV“ (130 🪙): Stand 980 → 850, API bestätigt 850, Angebot danach „AUSVERKAUFT, wieder da: 9.12.“, „Sachen (1)“. (4) Einlösen beantragt (30 Min): „Anfrage an Papa geschickt!“, Anfrage „WARTET“. Nebenbefund: Der Kauf fragt über `window.confirm` nach – die Browser-Ansicht beantwortet das mit „Abbrechen“, dort wurde die Rückfrage für die Probe auf „Ja“ gesetzt; am Gerät ist das der normale Dialog. AK 1 und AK 2 gelten damit am laufenden Produkt; Status bleibt `geschaetzt` bis zur Sprint-Abnahme.
- **2026-12-09** — Sprint-Abnahme im Nachtlauf a. Kein Code in dieser Story; der Befund der Prüfung vom 2026-12-08
  (Kopie der echten DB, Browser als Friedrich: Münzstand, neun Angebote, Kauf 980 → 850, Einlöse-Anfrage „WARTET“) trägt
  AK 1 und AK 2 am laufenden Produkt. An der Kopie vom 2026-12-09 zusätzlich gesehen: Kopfzeile zeigt den Stand des
  Wallets (1068 🪙 / 276 💎, nach der Truhe 1078 / 277 = `GET student/me/points`). Reviewer entfallen (keine Änderung,
  weder Backend noch Frontend). Suite `dotnet test Pugling.sln -c Release` 3446 grün (exit 0, an `5e6c952d`), Vitest 1885 grün (166 Dateien), `tsc -b` sauber, E2E `lernkarte-leichter`, `truhe`, `zwei-faecher` 3 passed. Commit der Abnahme: der Doku-Commit dieses Laufs. **Abgenommen.** Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
- **2026-12-11** — nachgeschaut (Nachtlauf a, Retro Sprint 1): Prüfpunkt `git log --stat` der Abnahme – die Story trägt keinen Code (Prüfauftrag), der Beleg ist der Befund im Verlauf (Kopfzeile = `student/me/points` vor und nach der Truhe). Kein Befund.
