# Prompt: Sprint 203 Turmspiel – Zielen, Lagern, Tragen (2026-12-10)

Diesen Text als erste Nachricht in eine **neue Sitzung im Haupt-Checkout** (`pugling`) geben. Die Sitzung arbeitet in
einem eigenen Worktree auf einem eigenen Branch und pusht nichts.

---

Du fährst Sprint 203 zum Turmspiel. Lies zuerst `docs/pm-sitzung-2026-12-10-turmspiel.md` (Sprint-Ziel, Umfang,
Entwickler-Brief), die vier Stories B-1620, B-1621, B-1622 und B-1623 unter `docs/backlog/`, dazu `docs/backlog/README.md`
(Kette und Eintrittsbedingung für `abgenommen`), den Skill `pm-loop` (Sprint, Rollengang, Retrospektive),
`docs/turm-spiel-plan.md` (Technik und „Wie ergänze ich …“) und die Memory-Einträge `turmspiel-gdscript`,
`xiaomi-handy-installieren`, `rote-probe-am-richtigen-ort`, `hooks-messen-projektdir`, `parallele-sitzungen-stoeren`,
`heimnetz-echte-db-lebt`, `testphase-echte-kinder` und `sandbox-schreibt-nicht-auf-echte-platte`.

## Freigabe und Grenzen

Ich (der Nutzer) autorisiere den Bau der vier Stories B-1620, B-1621, B-1622 und B-1623.

- **Entscheidungen:** Alle vier stehen auf `geschaetzt`; die Entscheidungen in den Stories sind vom Vater bestätigt.
  Du triffst **keine neue Entscheidung**. Taucht ein Punkt auf, der nicht aus den Entscheidungen folgt (z. B. die
  Kartenmitte liegt auf einem Weg und es gibt zwei gleich gute Ausweichplätze), wähle nur, wenn die Story eine Regel dafür
  nennt; sonst halte genau diese Story an und schreibe die Frage ins Sitzungslog.
- **Spielwerte** (Schwellen, Lebensdauern, Plätze) baust du wie entschieden. Zeigt eine Messung (`test_balance.gd`,
  Smoke), dass ein Wert das Spiel kippt, änderst du ihn nicht still, sondern meldest den Befund.
- **Kein Datenverlust:** Die echte `pugling.db` (Heimnetz, Port 5200) wird **nicht** angefasst, der Heimnetz-Server
  nicht neu gestartet. Dieser Sprint hat **keine Migration**; entsteht doch eine, halte an.
- **Wegwerf-API** für Spiel-Smokes und Emulator: eigener Port (5281 bis 5284, nie 5200), DB aus der jüngsten
  `pugling.db.bak-auto-*` kopiert, wie in `turmspiel-gdscript` → „Wiedereinstieg“ beschrieben.
- **Nicht pushen, nicht nach `main` mergen.** Commits setzt du selbst, je Story, auf deinem Branch.
- **Handy:** Nur mit mir. Ohne Handy-Runde fährst du den Rollengang im Emulator `pl-test` per adb gegen die Wegwerf-API;
  geht auch das nicht, bleibt die Story `in-arbeit` mit `wartet_auf: Handy-Runde`.

## Arbeitsbereich

- Worktree von `main` anlegen, Branch `sprint/203-turmspiel`.
- Die Hooks bauen und testen den Haupt-Checkout (`$CLAUDE_PROJECT_DIR`), nicht deinen Worktree. Baue und teste selbst aus
  deinem Worktree; fremde rote Hook-Meldungen liest du nicht als deine.
- **Godot:** `%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`
  (nicht im PATH). Neue `class_name` erst nach `--headless --path . --import` bekannt. Jeder Lauf mit `timeout`.
  Regeltests ~8 s, Level-Smoke ~2 min, `smoke_level.tscn -- --only=<szenario>` fährt eines allein. Kein `taskkill` auf
  alle Godot-Prozesse.
- **Server (nur B-1622):** volle Suite aus **bash** im Hintergrund in eine Logdatei (`dotnet test Pugling.sln -c Release`,
  ~15–20 min), nie zwei `dotnet test` nebeneinander. Danach `dotnet build Pugling.sln` und
  `dotnet format Pugling.sln --verify-no-changes`, dann `pugling-reviewer`.
- Neue Story-Ids für Funde: ab **B-1625** bis B-1634.
- Sitzungslog: `docs/pm-sitzung-2026-12-10-turmspiel.md` (Abschnitte „Iteration 203“, „Runde 203“, „Retrospektive“ füllen).

## Reihenfolge

1. **B-1620** Zielstick (P1, S). Erst das Log für abgewiesene Finger, dann je Weg einen Regeltest in
   `game/tests/test_aim_stick.gd` rot schreiben, dann beheben: gemeinsame Grenze bei 50 %, neuer Finger übernimmt,
   Knopf-Zonen ohne 8-px-Rand und „geben/ablegen/verbessern“ eine Knopfbreite weiter links. Rote Probe je Fall.
2. **B-1622** Turm-Aufstieg 3/4/5 (S, Backend zuerst). Integrationstest in `TowerUpgradeTests.cs` rot, dann die Regel
   „Stufe + 2“ in `TowerGameService.Upgrade.cs`, dann `fake_api.gd` und die Vorgabe in `tower_level.gd`. Volle Suite im
   Hintergrund starten und währenddessen mit 3. weitermachen.
3. **B-1621** Lagerhaus in der Mitte (M). Lebensdauern (abgelegt 60 s, eingelagert nie), Platzzahl als Wert (4),
   Plätze im Kreis, `store_spot` je Karte mittig abseits der Wege, Anzeige „belegt/Plätze“. Export-Smoke wegen der `.tres`.
4. **B-1623** Ritter-Stufe und mehrere Wörter (L). Lauf-Stufe als reine Klasse (50/200/500, höchstens 4) mit Regeltests,
   dann Ritter trägt eine Liste (mit einem Wort alles wie heute, Smoke grün halten), Aufheben mit voller Hand legt das
   älteste ab, Auswahl am Turm und beim Ablegen, Anzeige. Prüfe jeden Leser von `hero.carried`.

## Abnahme je Story

Für `abgenommen` gilt die volle Regel aus dem README: echte Testzahlen (Godot-Regeltests, Smokes, bei B-1622 die Suite),
genannte Commits, Reviewer (`pugling-reviewer` für B-1622; für reine Spieländerungen gibt es keinen Agenten – dann ein
frischer Review-Agent über den Diff, als solcher beschriftet) und der Rollengang am Gerät oder im Emulator. Vor jeder
Geräte-Runde `game/tests/smoke_export.sh` und den Export-Cache `.godot/exported` löschen.

## Halt-Regeln

Halte an, wenn:

- eine Story eine Entscheidung braucht, die nicht in ihren Entscheidungen steht;
- ein Test rot ist, dessen Ursache du nicht in deiner Änderung findest;
- die Suite, `dotnet build Pugling.sln` oder `dotnet format … --verify-no-changes` rot ist;
- ein Spielwert laut Messung das Gleichgewicht kippt;
- eine Retrospektive ein neues Tor erzeugt hat oder das Inkrement einen Defekt trägt.

Ein Halt beendet nicht den ganzen Sprint: Die nächste Story kommt dran, wenn sie nicht von der angehaltenen abhängt
(B-1623 hängt an B-1620 und B-1621).

## Abschluss

Schreibe ins Sitzungslog je Story: Stufe erreicht oder angehalten, letzter Commit, Testzahlen, Rollengang ja/nein, offene
Fragen an mich. Dazu die Retrospektive nach `pm-loop`. Baue am Ende eine APK (`game/build/pugling-tower.apk`) für die
Handy-Runde, installiere sie aber nicht ohne mich. Pushe nichts und merge nichts nach `main`; den Merge mache ich in einer
eigenen Sitzung. Lege zum Schluss einen Memory-Eintrag `sprint-203-turmspiel` mit Branch, Stand und Wiedereinstieg an.
