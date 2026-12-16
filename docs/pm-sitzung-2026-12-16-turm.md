# Sitzungslog Nachtlauf 2026-12-16, Spur A (Turm)

Branch `nachtlauf/2026-12-16-turm`, Port 5201 (nicht gebraucht). Keine Migration von dieser Spur.

## B-5216 (Rest)

Ist-Stand gegen die Story geprüft: Backend steht (`22f391dc`, Migration `TowerFreeRun` auf main, 7 Tests). Nicht geändert. Offen und **angehalten** (keine Entscheidung im Dialog, Godot ungeprüft): Strike-Schutz durch einen Freilauf, Schreibrunde/Pflicht „Türme wachsen nur durch Schreiben“ im Freilauf, Godot-Eintrag mit Id −1 (Handy-Runde). Die Godot-Folge ist als „ungeprüft, braucht Handy“ im Verlauf von B-5216 geführt; keine eigene Datei, weil nichts Neues dazukommt. Stufe bleibt `in-arbeit`.

## B-5208 – gebaut, `in-arbeit`

Befund am Code bestätigt. Commit `84f1493f`. `TowerGameService` reicht `PositionProgressService.CadenceOn` durch. Test `An_Planer_Tagen_Zaehlt_Das_Spiel_Die_Periode_Der_Aufgabe`; rote Probe am Überblick (alte Kadenz → fällt mit 2 erwartet, 0 geliefert). Zu `abgenommen` fehlen Reviewer und Rollengang.

## B-5202 – Backend und Vertrag gebaut, `in-arbeit`

`PositionStatus.LevelsRequired/LevelsPassed` additiv. Test `Die_Tagesuebersicht_Nennt_Level_Der_Pflicht`. Oberfläche ausgelagert nach B-5300 (`idee`), weil `SohnHome.tsx` zur Kinder-Web-Spur gehört.

## Tests

Gezielt (`Tower*`, `Today`, `DocsCapture`, `ConventionGuard`, `Contract`, `Tagespflicht`): 201 grün. Volle Suite bewusst nicht gefahren (Parallellast). `dotnet format --verify-no-changes` meldet Whitespace-/Imports-Funde in unberührten Dateien (CRLF-Arbeitsbaum, z. B. `PushController.cs`, `WiedergutmachungTests.cs`); eigene Dateien nach `dotnet format whitespace` angeglichen.

## Fragen an den Nutzer

- B-5216: Soll der Freilauf Strike-Schutz geben und Schreibrunden kennen, oder bleibt er reines Üben?
