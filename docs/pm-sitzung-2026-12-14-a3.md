# PM-Sitzung 2026-12-14, Nachtlauf 3/a (Spur Turmspiel)

Branch `claude/nl-1214c-a-turm-eebe9c`. Keine Migration, kein Backend-Code, kein Push, kein Merge, keine Handy-/Heimnetz-Probe. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidungen nach Empfehlung des Agenten, in den Stories als `## Entscheidungen`.

## Sprint-Ziel

Das Ergebnis-Bild und die ersten Läufe erklären sich besser; ein Smoke misst das Gemalte statt des Geplanten.

## Iterationen

| Story | Stand | Commit |
|---|---|---|
| B-1045 (b) Ergebnis: Chips + Balken (Trophäenstufe, Spiel-Truhe) | gebaut, am Gerät offen (Etappe c Sterne), bleibt `gegrillt` | 7fc29fc2 |
| B-2100 Schilder-Smoke misst Gemaltes | abgenommen; fand 2 echte Fehlplanungen (Ring 2,5 px, Pfeilspitze) | 7ba2c04f |
| B-1050 Einführung in den Bannern der ersten Läufe | Einführung gebaut, Optik/Pfeil offen, `in-arbeit` | bac506e5 |
| B-1035, B-1032, B-852, B-851 | grill/Prüfung am Code, Entscheidungen, nicht gebaut (Gründe in den Stories) | d7d012cd |

## Nachschau

- Regeltests 207 → 222 grün; `smoke_screens` 0 Abweichungen (Ergebnis-Text-Erwartung angepasst); `smoke_level --only=_store/_upgrade_at_tower/_waves` 0 Abweichungen. Volles `smoke_level` nicht gefahren.
- Rote Proben mit Zahlen: B-1045 (Trophäenrest 20 → 30; geöffnete Truhe 1,0 → 0,0; Anteil 0,25 → 0,2308), B-2100 (`encloses` → `false`: 2 rot; Versatz weg: 1 rot; am Smoke vorher 2 von 18/17 Flächen außerhalb, danach 0), B-1050 (`<` → `<=`: 2 rot; Welle 1 → 0: 2 rot).
- Gefundene Fallen: ein Parse-Fehler (`total` verdeckt Feld) blieb den Regeltests verborgen, weil sie `result.gd` nicht laden – erst `smoke_screens` zeigte es. Python-Edits auf CRLF-Dateien unter Windows haben Zeilenenden gemischt; `newline=''` benutzen.
- Nicht gemessen: Bild des Ergebnisses (Chips/Balken) und die Einführungs-Texte am Gerät.

## Fünfer-Zähler

Gezählte Funde (Fix ändert Code/Tests): 1 (Parse-Fehler `total`, selbst gefunden); die zwei Plan-Lücken aus B-2100 sind das Ergebnis der Story, kein Review-Fund. Kein Halt.

## Review

Kein Reviewer-Agent gelaufen (kein C#, nur GDScript); Selbst-Check durch Regeltests und Smokes.

## Betroffene Bestandstests

`smoke_screens` (Ergebnis-Erwartung), `smoke_level._check_signs_apart` (neue Prüfung). Keine Backend-/Frontend-Tests betroffen, keine neuen Routen/Pflichtzeilen.

## Retro (nur Vorschläge)

- Ein Bildschirm, den nur ein Smoke lädt, braucht den Smoke im Takt der Arbeit, nicht am Ende.
- Messen, was gemalt wird, statt was geplant ist, deckt Planfehler auf, die kein Regeltest sieht (B-2100).
