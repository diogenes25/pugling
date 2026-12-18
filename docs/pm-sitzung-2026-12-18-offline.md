---
tags: [typ/protokoll, bereich/turmspiel]
---

# Nachtlauf 2026-12-18 – Spur „Offline-Paket-Server“

Branch `claude/nachtlauf-2026-12-18-offline-f309ae`. Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten.

## Ergebnis

| Story | Stand | Beleg |
|---|---|---|
| [B-6101](backlog/B-6101-offline-paket-endpunkt.md) Paket-Endpunkt | abgenommen (Ersatzbeleg: Integrationstests, kein Gerät) | `OfflinePackTests` 3; Lösungsfeld-Tor mit begründeter Ausnahme |
| [B-6102](backlog/B-6102-offline-sync-endpunkt.md) idempotenter Sync | abgenommen (Ersatzbeleg wie oben) | `OfflineSyncTests` 8; Migration `OfflineSync` |
| B-6103 Spiel/Web-Cache | `idee`, unberührt (game/ und Web nicht angefasst) | |
| B-7201, B-7202 | neu als `idee` | Freies Spiel im Paket; Client-Methoden, Impersonations-Test, Restrisiko |

## Nachtrag nach dem Merge-Review (Advisor)

Zähler 3 (Mindestzeit) und 4 (Run-Items an das Paket gebunden): Spielzeit eines Levels ≥ Antworten × 3 s (`MinSecondsPerAssignment`), damit das Tageslimit auch bei gleichen Zeitstempeln greift und so Trophäen/Gems eines Tages begrenzt; ein Level hat höchstens die 150 Wörter des Pakets. Rote Proben: Mindestzeit entfernt → 1 von 6 rot; Take(150) entfernt → 1 von 1 rot. Die Spielbarkeits-Prüfung bleibt eine Kopie von `TowerGameService.PlayableAsync` (Tagesparameter bräuchte eine Änderung dort; Kommentar im Code). Schema unberührt.

## Fünfer-Zähler: 4 von 5 (2 aus dem Lauf, 2 aus dem Merge-Review)

Reviewer `pugling-reviewer`: keine 🔴. 🟡 Zeitlimit offline nicht geprüft → behoben (Code + Test). 🟡 Position nicht auf Spielbarkeit am Spieltag geprüft → behoben (Code + Test). 🟡 Schreibantworten ohne Bindung an ein gelöstes Wort → als Restrisiko entschieden (B-6102 Entscheidung 5, B-7202), keine Code-Änderung. 🟢 Ablehnungsgründe in der DTO-Doku, gemeinsamer Id-Namensraum, UTC-Normalisierung → behoben, ohne Zählung. Vorhergesagt, ohne Zählung: `SchemaGuardTests` zwei Zeilen (`OfflineSyncRecord.ChildId`, `.TowerGameRunId`), `ProblemTextGuard` → deutscher Text in `GERMAN_PROBLEM_TEXT`.

## Rote Proben (Zahlen)

- Paket-Nonce aus der Wort-Referenz-Prüfung entfernt: 1 von 7 Sync-Tests rot (fremdes Paket).
- Tageszeit-Prüfung entfernt: 1 von 1 Test rot.
- Vorab-Idempotenzprüfung entfernt: 7 von 7 grün – **äquivalenter Mutant**, der Unique-Index (Kind, Client-Id) trägt die Invariante allein (Fang von `DbUpdateException` → `Duplicate`). Die Vorab-Prüfung spart nur Arbeit.

## Migration / Tests / Dateien

- Migration `20261218123600_OfflineSync`: nur `CreateTable` + zwei Indizes, kein Bestand betroffen; an keiner DB-Kopie geprobt (leere neue Tabelle), `SchemaGuardTests` grün.
- Bestandstests angepasst: `SchemaGuardTests` (zwei Zeilen), `ConventionGuardTests` (Ausnahme). Sonst keine. Lauf: Guard-/Tower-/Migration-/DocsCapture-/Contract-Filter 237 grün, Offline-Tests 11 grün; **volle Suite nicht gefahren** (Auftrag).
- Neue Routen: `GET …/offline/pack`, `POST …/offline/sync` – falls `EndpointCoverageGuard.FullRunTouchedActions` in der vollen Suite rügt: +2 (im gefilterten Lauf grün). `docs/openapi/v1.json` und `api-examples/index.md` nachgezogen. Frontend: eine Zeile in `GERMAN_PROBLEM_TEXT`, kein tsc/vitest gelaufen.
- `TowerGameService`/`TowerGameDtos` nicht angefasst (Merge-Konflikt vermieden).

## Retro-Vorschlag (nur Vorschlag)

Die Auszahlung beim Sync läuft über `EndAsync` mit dem Sync-Tag; falls Missionen/Level-Pflicht den Spieltag sehen sollen, braucht `EndAsync` einen Tagesparameter (Eingriff in `TowerGameService`, nach Merge der anderen Turmarbeit).
