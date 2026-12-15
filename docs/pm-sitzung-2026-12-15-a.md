# PM-Sitzung 2026-12-15 – Spur A (Planer/Auswertung), Runde 4

Branch `claude/nl-1215-a-planer-d0af7a`. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidungen nach Empfehlung des Agenten.

## Stand
- B-3100, B-3201, B-3200, B-3102: Rollengang grün, abgenommen.
- B-3101: Stand je Fach grün, in-arbeit (Heute-Blick → Idee B-4100).
- B-882: Start-Stufe grün, Beförderungs-Pfad nicht erreicht, in-arbeit.
- B-781: AK 6 nicht reproduziert (Kopiersperre/Treiber), in-arbeit.
- B-1448 (P1): nicht gebaut, ausformuliert.

## Entscheidungen
1. Aufwärmlauf zustandslos (keine Tabelle, keine Migration), nur für die Vorab-Übung der Morgen-Karte, sonst 404.
2. Tagesziel = ceil(Rest / Lerntage bis Klassenarbeit), heute zählt, Prüftag nicht.

## Rote Proben
Mutanten „Kalendertage" und „Vorab-Prüfung entfernt": 2 von 3 gefilterten Tests fielen, erwartet 2.

## Zähler
Migrationen: keine. `UnpaginatedArrayGetCount` 41→42 (nicht vorhergesagt, 1 Fund). Rollengang-Funde mit Codeänderung: leeres Profil (`stoffFaecher`), Einzahl. `FullRunTouchedActions` voraussichtlich bis +3 (2 warm-up, 1 target-status), Volllauf nicht gemessen. Betroffene Bestandstests: `MorgenKarte.test.tsx`.

## Retro-Vorschlag
Neue Listen-GETs beim Planen gegen den Array-GET-Pin prüfen.
