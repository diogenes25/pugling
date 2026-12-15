# PM-Sitzung 2026-12-15, Nachtlauf Runde 4, Spur B (Sohn-Üben)

Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.

## Stand

| Story | Ergebnis |
|---|---|
| B-3200 Aufwärmlauf ohne Münzen | **abgenommen** (a1e85413). Rote Proben: Backend 1/7, Frontend 1/39; Browser-Rollengang auf 55100/55101 (Wegwerf-DB), zwei Textfunde behoben |
| B-2302 Vorab-Übung in der Karte | **abgenommen** (Link steht, über B-3200 spielbar) |
| B-1155 lautes Feedback | **verworfen**: im Üben schon vorhanden (Ton, Haptik, Combo, „+N 🪙“) |
| B-1151 Fehlübersetzung filtert Scheibe | gebaut (fda741b7), `in-arbeit`: Rote Probe 1/2; Einbau im `BriefingBuilder` ohne eigenen Fall |
| B-2301 Vorab-Übung als Planer-Aufgabe | nicht gebaut (Migration `PrepReminder` + Warteschlangen-Lesestelle + Kind-UI); Weg über `warm-up` steht jetzt |
| B-587 Einstufungstest | Server gebaut (12509dfe, Migration `PositionPlacement`, `PlacementTests`, rote Probe 1/1), `in-arbeit`; Oberfläche als B-4300 `idee`; Migration nicht an DB-Kopie probiert |
| B-600 Eingabearten | nicht angefasst (offene Produktfrage: Ablenker der Regelaufgabe) |
| B-773 Dad bei verfehltem Vortag | **abgenommen**: Rollengang im Browser grün, Frontend-Review 🟡 (Standbild-Test) behoben, rote Probe 1/7 |
| B-1300 Begründung in Kindersprache | **abgenommen**: Rollengang im Browser grün (Kind-Label ohne Boden/Stufe/Prozent) |
| B-1880 Lern-Level über den Stichtag | **abgenommen**: Rollengang grün (5 XP vor/nach dem Stichtag, Vater-Karte nennt sie) |

## Zähler

- `EndpointCoverageGuard.FullRunTouchedActions` **+4** (warm-up `runs`/`check`, placement `start`/`check`). Eine Migration (`PositionPlacement`), ein neuer 409-Code `placement_unavailable` mit deutschem Text.
- Fünfer-Zähler: 0 Funde mit Reviewer-Einstufung; ein eigener Fund (überflüssiges `using`, rot im Build) ohne Zählung (Kosmetik).
- Betroffene Bestandstests: `MorgenKarte.test.tsx` (Router + Link), `SohnBonus.test.tsx` (nur ergänzt).
- Reviewer-Agenten und Vollsuite nicht gefahren.

## Retro-Vorschlag (nicht gelandet)

- Wegwerf-Dateien des Rollengangs (`rg.log`, Schlüsselordner, Vite-Log) lagen im Arbeitsbaum und gerieten per `git add -A` kurz in einen Commit; Rollengang-Ausgaben außerhalb des Repos ablegen (`$TEMP`) oder per Ignore-Muster abdecken.
- Eine laufende eigene API sperrt die Debug-DLLs und lässt `dotnet test` scheitern; vor Tests stoppen.

## Nachtrag (zweite Hälfte)

- **B-1151 abgenommen** (7d481853): Integrationstest `FeedbackBriefingTests.Eine_gemeldete_Fehluebersetzung_kommt_nicht_in_die_Wortscheibe`, rote Probe 1/14.
- **B-2301 abgenommen** ohne Tabelle und ohne Migration (Entscheidungen 5–6 der Story): Query `today` an der bestehenden Route, Aufwärmlauf akzeptiert heute oder morgen, Karte „Heute zum Aufwärmen“; Rollengang grün. Zähler: keine neue Route, `FullRunTouchedActions` unverändert (+4 bleibt Gesamtvorhersage der Spur).
- Offen in der Spur: B-587 Oberfläche (B-4300), B-600.
