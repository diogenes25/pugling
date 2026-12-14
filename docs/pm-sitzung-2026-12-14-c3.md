---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf 2026-12-14, Runde 3, Spur c – Vater-Web-Robustheit und Web-Push

Rolle: Vater, Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.
Branch `claude/nl-1214c-c-vaterweb-9c9c78`, nichts gepusht, nichts nach main gemergt.

## Ergebnis

| Story | Stand | Bemerkung |
|---|---|---|
| [B-3204](backlog/B-3204-web-push-server-abo-und-versand.md) | `in-arbeit`, wartet auf Handy | Server komplett, Migration `PushErinnerung`; echte Zustellung nicht belegt |
| [B-3205](backlog/B-3205-web-push-service-worker-und-abo-knopf.md) | `in-arbeit`, wartet auf Handy | Handler per `importScripts`, Abo-Knopf Kind und Vater, Sammelzeilen-Schalter |
| [B-1841](backlog/B-1841-web-push-erinnerung.md) | `in-arbeit` | Dach über B-3204/B-3205 |
| [B-1801](backlog/B-1801-gescheitertes-nachladen-nimmt-formulare-mit.md) | `abgenommen` (Ersatz Vitest) | Review nachgeholt, Wurzel-Wechsel der Senke behoben |
| [B-1800](backlog/B-1800-stumme-lesefehler-im-vater-web.md) | `in-arbeit` | Teil 2 (40 Auswahlfelder) nicht angefasst |
| [B-1850](backlog/B-1850-rueckmeldung-e2e-runde-laedt-unter-volllast.md), [B-1852](backlog/B-1852-schreibsperre-fenster-test-flackert-unter-last.md) | `idee` | nicht reproduziert, kein neuer Ansatzpunkt; keine Volllast-Suite gefahren (Auftrag) |

Migration: **`PushErinnerung`** (`20261214201108`), nur additiv; an einer Kopie geprobt (Altzeile bleibt, `PushDigest = 0`).

## Zähler (Fünfer-Zähler je Sprint)

- Server (B-3204): 2 (SSRF über DNS-Namen; Tracker/zu breiter `catch`). Doku-Zeile in `CLAUDE.md` und 🟢-Hinweise ohne Zählung.
- Oberfläche (B-3205): 4 (offene Weiterleitung, `navigate()`-Rückfall, verwaistes Abo, Live-Regionen-Wächter rot).
- B-1801-Nachprüfung: 1 (Wurzel der Senke).
- Vorhergesagt, ohne Zählung: `SchemaGuardTests` +2 (FK Account→Abo/Log), `FullRunTouchedActions` 382 → 386.

## Betroffene Bestandstests

Keiner geändert außer den vorhergesagten Zeilen. Mitgelaufen: `ConventionGuardTests`, `SchemaGuardTests`, `ContractDocumentTests` (schrieb `docs/openapi/v1.json` neu), Vitest-Wächter `liveRegions`, `lesefehler` (fing den ersten Entwurf des Schalters: Live-Region nach `return null`). Volle Release-Suite nicht gefahren (Auftrag).

## Für den Koordinator

- `EndpointCoverageGuard.FullRunTouchedActions`: meine Spur hat **+4** auf 382 gesetzt; bei mehreren Spuren die Summe neu bilden.
- `docs/openapi/v1.json` ist erzeugt – bei Merge-Konflikt neu erzeugen lassen (`ContractDocumentTests`), nicht von Hand mischen.
- Migrationen anderer Spuren: der Snapshot musste nach `migrations remove` aus Git zurückgeholt werden (der Designer des Vorgängers war nicht der Merge-Stand) – bei einer zweiten Migration in derselben Runde **nicht** `remove` benutzen.
- Vor dem echten Betrieb: `Reminders:Subject` setzen (`mailto:…`), HTTPS vor der App, Schlüsseldatei `vapid-p256.pkcs8` liegt im Schlüsselordner neben der DB (Backup, nie ins Repo).

## Offene Punkte (Vater/Handy)

1. Handy-Probe: Abo einschalten, Erinnerung um 18 Uhr bekommen, Klick öffnet die App, 21-Uhr-Ruhe, Sammelzeile (HTTPS über Tailscale; iOS nur aus dem Home-Bildschirm).
2. Die Kindzeile nennt den Betrag **pro offener Aufgabe**; bei mehreren offenen Aufgaben ist der Gesamtbetrag höher – Wortlaut bei Gelegenheit prüfen.

## Ideen (nicht gebaut)

- Mutationsknöpfe auf stehenden Zeilen nach gescheitertem Nachladen (Shop-Aktivierung, Belohnungen): sperren, solange `stale`/Fehler – aus dem Review von B-1801.
- Wächter „früh zurückkehren ohne `{ausfall}` im Inhalt“ (Absichtserklärung heute).
- Abo-Schlüssel nach einem VAPID-Wechsel: ein bestehendes Browser-Abo mit altem Schlüssel wird wiederverwendet.

## Retro (Vorschlag, nicht gelandet)

- Ein zweiter Review der Server-Seite fand SSRF erst über die DNS-Ebene; ein Wächter „ausgehende HttpClients tragen einen `ConnectCallback` oder stehen auf der Liste“ würde die nächste Ausgangs-Verbindung (WebUntis!) prüfen lassen. Erst messen, ob `WebUntisConnector` betroffen ist.
- `dotnet ef migrations remove` ist in einem gemergten Baum gefährlich (siehe oben) – in `backend/Pugling.Api/CLAUDE.md` vermerken.
