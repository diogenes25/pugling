# Merge der Nachtläufe a–f vom 2026-12-14 (Runde 3)

Worktree `merge-1214d` aus `main` (2ea70f4c). Gemergt in der Reihenfolge b, d, e, f, c, a.

## Spuren

| Spur | Branch | Stand |
|---|---|---|
| a Turm | `claude/nl-1214c-a-turm-eebe9c` | B-2100 abgenommen; B-1045 (b), B-1050 gebaut, Gerätebild offen |
| b Planer | `claude/nl-1214c-b-planer-bd5113` | B-781, B-3201/B-882, B-3100 gebaut (`in-arbeit`), Migration `HomeworkStoff` |
| c Vater-Web | `claude/nl-1214c-c-vaterweb-9c9c78` | Robustheit und Web-Push, Migration `PushErinnerung` |
| d Creator | `claude/nl-1214c-d-creator-5e565c` | Klausur-Scan/-Fehler, Klassen-Oberfläche, Migrationen `KlassenarbeitScans`, `KlassenarbeitFehler` |
| e Sohn-Üben | `claude/nl-1214c-e-ueben-5a8efd` | B-3600, B-3601, B-1740, B-1300 gebaut |
| f Belohnung | `claude/nl-1214c-f-beute-bb517d` | B-773 gebaut, B-1550 verworfen |

## Nähte

- Einziger Konflikt: `EndpointCoverageGuard.FullRunTouchedActions` (d: 389, c: 386, Basis 382). Summe 382+7+4 = **393**, vom Volllauf bestätigt.
- Keine doppelt gebaute Story.

## Funde und Reparaturen

- 🔴 Zwei Migrationstests (`AufbauStufeMigrationTests`, `ShopStockPerChildMigrationTests`) legten einen `Adult` über das aktuelle Modell an; es schreibt `PushDigest` (erst seit `PushErinnerung`). Neue Hilfe `LegacyAdultRow` (Roh-Zeile wie `LegacyChildRow`). Familie 4 (Test falsch aufgesetzt), erst im Merge sichtbar.
- 🟡 `PushSchalter`: Sammelzeilen-Schalter erschien auch nach gescheitertem Lesen. Jetzt erst nach gelesenem Serverwert; roter Test 1/5 ohne Fix.
- 🟡 Lernzeit: Missions-Minuten (`MetricsService`, Heartbeat) und Lernzeit (B-781, Antwortlücken, je 60 s gedeckelt) sind absichtlich zwei Zahlen; Kommentar ergänzt. Gespeicherte Tagesauswertungen alter Tage rechnen noch nach der Heartbeat-Definition.
- Nicht behoben, Vorschlag: `PushSchalter` spricht im Vater-Web über `t("push.*")` (nur durch `defaultNS: sohn` möglich); `DailyPlanRules.ChildReason` koppelt per Regex an den Text von `Reason` (ein Test über alle Varianten fehlt); Frei-Gate hängt an den fälligen Karten der Position, nicht am Planer-Budget.
- 🟢 aus dem Frontend-Review: `onFehler` löst ein volles Nachladen aus, „(0)“ in der Fehler-Überschrift während des Ladens, `?take=100` ohne `TruncationHint`.

## Prüfung am letzten Stand

- `dotnet test Pugling.sln -c Release`: 3852 von 3854 grün; die zwei roten sind oben repariert. Danach Migrations- und Schema-Tests: 40 von 40 grün (der Volllauf wurde nach der Reparatur **nicht** wiederholt, nur diese Auswahl).
- `tsc -b` sauber; `vitest run` 2246 von 2246 (ein Lastflake im ersten Lauf, allein grün).
- E2E auf Ports 5470/5471: full-flow, hausaufgabe, klassenarbeit-abweichung, klassenarbeit-countdown, beute: 5 von 5.
- Migrationen an einer Kopie von `pugling.db.bak-auto-20261214-205915` angewendet (bis `HomeworkStoff`): `integrity_check` ok, `foreign_key_check` leer, Zeilen gleich (5 Adults, 4 Children, 12 Homeworks, 260 PlanPositions).

## Offen

- Kein Browser-Rollengang für B-781, B-3201/B-882, B-1880, B-773, B-3100, Klausur-Scan, Klassen-Seite; darum keine Story außer B-2100 `abgenommen`.
- Nicht gebaut: B-1032, B-852, B-3101, B-3102, B-2301 (wartet auf B-3200), B-1448, B-1761, B-1762, B-641, B-642, B-1151, B-1155, B-1565, B-1566, B-600, B-587, B-3200, B-1157, B-779, B-594.
- Handy-Runden Turm, Datenläufe, B-763, B-1561 unverändert.

## Retro (Vorschlag)

- Eigentum je Story im Brief hat gehalten: keine Doppelbau.
- Ein Probestart (`dotnet run`) muss `--no-launch-profile` tragen, sonst überschreibt `launchSettings.json` den Port (Spur b lief 45 s auf 5200).
- Ein Reviewer, der selbst `dotnet test` startet, belastet den Volllauf; Reviewer nur lesend halten.
