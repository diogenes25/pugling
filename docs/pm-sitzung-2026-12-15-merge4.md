# Merge Runde 4 (2026-12-15)

Fünf Spuren in `merge-1215` gemergt (Reihenfolge D, B, C, A, E), danach `main` per Fast-Forward. Nichts gepusht.

## Spuren

| Spur | Branch | Ergebnis |
|---|---|---|
| A Planer | `nl-1215-a-planer` | abgenommen: B-3100, B-3201, B-882, B-781, B-3102, B-1448, B-2301 (Fassung A), B-3101/B-4100; Migration `PrepReminder` |
| B Üben | `nl-1215-b-ueben` | abgenommen: B-3200 (B-2302), B-773, B-1300, B-1880, B-1151, B-2301 (Fassung B); B-1155 verworfen; B-587 Server gebaut (`PositionPlacement`), Oberfläche B-4300; B-600 nicht angefasst |
| C Lehrer | `nl-1215-c-lehrer` | abgenommen: B-1761, B-1762, B-3202/B-3203/B-3300, B-3600/B-3601; Migration `LehrerAuftrag`; B-641/B-642 nicht gebaut |
| D Belohnung | `nl-1215-d-belohnung` | abgenommen: B-594 (`PenaltyMadeGood`, `StreakShield`), B-1032; in-arbeit: B-779 (Mini-Kiste), B-1157 (a) (`CollectedCards`); B-1045/B-1050 ohne Godot nicht gefahren |
| E Turm | `nl-1215-e-turm` | B-852 abgenommen (`TowerLevelsPerTest`), B-1740 Rollengang grün; Handy-Abnahme B-851/B-1622/B-1811/B-1626 offen |

## Nähte

1. **B-3200 doppelt gebaut** (A und B, gleiche Routen `warm-up/{id}/runs|check`): Fassung von Spur B behalten (eigener Controller/Service, keine Tabelle); Spur As Routen, Service-Methoden, Konstruktor-Parameter und Frontend-Modus entfernt. Der Auto-Merge hätte beide Fassungen lautlos nebeneinander gelassen (doppelte Route = Laufzeitfehler).
2. **B-2301 in zwei Fassungen** (A: `PrepReminder` + Warteschlangen-Art `prep`; B: `?today=true` + Karte „Heute zum Aufwärmen“). Beide bleiben; der Link der Warteschlange zeigt auf `/sohn/warmup/{id}`. Folge: zwei Einstiege für dieselbe Übung am Schultag – bei der Abnahme entscheiden, welcher bleibt (Frontend-Reviewer 🟡).
3. `PositionPracticeController`: `pointFree` (B-1761) umschließt jetzt die Mini-Kiste (B-779); Lehrer-Aufträge zahlen weder Basis noch Kiste.
4. Zähler: `UnpaginatedArrayGetCount` 46 (41 + A 1 + C 4); `FullRunTouchedActions` ohne Änderung nötig (Volllauf grün).
5. `AnsichtAlsKindMigrationTests` kannte `PlacedOn` nicht (Testaufbau, Familie 4) – Spalte per Roh-SQL ergänzt.
6. Auswertung: Spur As stille Abfrage `childTargetStatus` mit `ListenAusfall` versorgt, Ratsche B-1800 bleibt bei 40.
7. Spur D hatte ein `test-b.log` eingecheckt – entfernt.

## Prüfungen am letzten Stand

- `dotnet build Pugling.sln -c Release`: 0 Fehler; `has-pending-model-changes`: keine.
- Volllauf allein: 3891/3891 grün (13 min 41 s). Der Exit-Code war 1 wegen `Test Assembly Cleanup Failure` nach den Tests (Aufräumen, kein Test; auch im ersten Lauf), Ursache nicht untersucht.
- Vitest 2277/2277, `tsc -b` sauber. E2E auf Ports 55500/55501: 13/13 (full-flow, streak-schutz-kauf, tagessumme-karte, b1740, beute, hausaufgabe, klassenarbeit-abweichung/-countdown, lehrer-konto, schul-hausaufgabe).
- Migrationsprobe an Kopie von `pugling.db.bak-auto-20261215-185033` (stand auf `DailyPlanBonus`): zwölf Migrationen bis `CollectedCards`, `integrity_check` ok, `foreign_key_check` leer, Zeilenzahlen unverändert, neue Tabellen leer.
- Reviewer: Backend kein 🔴/🟡; Frontend kein 🔴, 🟡 tote `bonus.warmUp*`-Schlüssel (behoben) und doppelter Einstieg (offen, s. o.).

## Vorfälle

- **Handy-Läufe gegen das Heimnetz:** Spur E fuhr zwei Handy-Runden (Läufe 54, 56) gegen den Heimnetz-Server statt der Wegwerf-API (die App meldete sich mit gespeicherter PIN selbst an). Auf der echten DB liegen vermutlich zwei Turm-Testläufe; der Vater prüft/bereinigt.
- Spur A: ein Abschluss-Commit landete kurz auf `main` im Haupt-Checkout, per `reset --mixed` zurück (main stand unverändert auf e8b93e63). Dabei entstand das Verzeichnis `C:\c\Users\…` (falscher Connection-String), von Hand zu löschen.

## Offen

Rollengang B-779, B-1157 (a); Album-Oberfläche B-1157 (b)/(c); B-4300 (Einstufungstest-Oberfläche); B-600; B-641/B-642; B-1045/B-1050 (Godot fehlt); Handy-Abnahme B-851/B-1622/B-1811/B-1626; Frage an den Vater aus B-4502 (punktfrei auch im Bonus-Training?); B-2301 Einstieg wählen.

## Retro (nur Vorschlag)

- Ein Eigentums-Satz im Brief genügte nicht: A (Rollengang „B-3200“) baute B-3200 mit, weil es als „Rollengang für gebaute Stories“ galt, obwohl es nur auf Bs Branch existierte. Rollengang-Aufträge nur für Stories nennen, die **auf `main`** liegen.
- Handy-Freigabe nur mit Haken: Server-URL der App vorher prüfen (`adb reverse` fällt bei USB-Abbruch weg).
- Ratschen-Tests (`lesefehler`, Array-GET-Pin) im Brief als Pflichtlauf nennen.
