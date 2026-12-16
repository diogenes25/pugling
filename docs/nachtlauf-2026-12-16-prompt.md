# Prompts: Nachtlauf 1, vier parallele Spuren (2026-12-16)

Je Spur den Abschnitt „Gemeinsamer Teil“ **plus** den Spur-Abschnitt als erste Nachricht in eine **neue Sitzung im
Haupt-Checkout** (`pugling`) geben. Jede Sitzung arbeitet in einem eigenen Worktree auf einem eigenen Branch und pusht nichts.
Der Merge folgt danach über den Skill `nachtlauf-parallel`.

Vor dem Start: `main` muss sauber sein. Stand beim Schreiben: B-5216 Backend ist als `22f391dc` committet, im Arbeitsbaum
liegen nur regenerierte Doku-Beispiele und der Fix in `scripts/nachtlauf-agent.ps1`. Beides vorher committen oder verwerfen.

---

## Gemeinsamer Teil

Du fährst eine Spur eines autonomen Nachtlaufs. Lies zuerst `docs/nachtlauf.md`, `docs/backlog/README.md` (Abschnitte
„Autonomer Modus“ und „Der Backlog-Lauf“), den Skill `pm-loop` und die Memory-Einträge `nachtlauf-werkzeug-lehren`,
`parallele-sitzungen-stoeren`, `hooks-messen-projektdir`, `testphase-echte-kinder`, `heimnetz-echte-db-lebt`,
`sandbox-schreibt-nicht-auf-echte-platte`, `e2e-nie-am-exit-code-messen`, `lokale-node-binaries-statt-npx`,
`rote-probe-am-richtigen-ort` und `probe-sicherungen-eindeutig-benennen`.

### Freigabe und Grenzen

Der Nutzer autorisiert einen autonomen Lauf auf den Stories deiner Spur, **nur** auf diesen. Es gilt:

- **Keine neue Entscheidung treffen.** Was in den Stories unter „Entscheidungen“ oder im Verlauf steht (Vater, 2026-12-16 und
  früher), gilt. Fehlt etwas, hältst du genau diese Story an, schreibst die Frage ins Sitzungslog und nimmst die nächste.
- **Grillen nur im Dialog.** Eine Story der Art `Wunsch` wird nicht von dir gegrillt. Steht sie auf `idee` und ihre Entscheidungen
  decken den Bau nicht ab, bleibt sie stehen.
- **Stufen:** Setze die Stufe nur, wenn die Eintrittsbedingung aus dem README belegt ist. `abgenommen` braucht echte Testzahlen,
  genannte Commits, Rollengang und Reviewer.
- **Die echte `pugling.db` (Heimnetz, Port 5200) wird nicht angefasst.** Migrationen werden nur an die Kette angehängt, nie neu
  gefaltet, und an einer Kopie geprobt: `bash .claude/scripts/kopie-server.sh <eigener-ordner> <eigener-port>`
  (Ports 5201 bis 5204, deiner steht in der Spur). Nie 5200.
- **Pro Nacht gibt es genau eine Migration, und sie gehört Spur C (B-5212).** Alle anderen Spuren bauen ohne Migration. Braucht
  deine Story doch eine, hältst du sie an.
- **Godot ist im Nachtlauf nicht lauffähig.** Änderungen unter `game/` sind ungeprüft und nicht Teil dieser Nacht.
- **Nicht pushen, nicht nach `main` mergen.** Commits setzt du selbst, je Story, auf deinem Branch.

### Arbeitsbereich

- Worktree von `main` anlegen, Branch `nachtlauf/2026-12-16-<spur>` (Spurname steht unten).
- Die Hooks bauen und testen den Haupt-Checkout, nicht deinen Worktree. Baue und teste selbst aus deinem Worktree
  (`dotnet build`, `dotnet test -c Release`, Mutanten in `Debug`). Fremde rote Hook-Meldungen sind nicht deine.
- Die volle Suite aus **bash** starten (`dotnet test Pugling.sln -c Release`, rund 20 Minuten). Aus PowerShell wirkt sie hängend.
- E2E nie am Exit-Code messen. Playwright, tsc und vitest aus `./node_modules/.bin/`, nicht per `npx`. E2E nur mit eigenen Ports.
- Vor jedem Commit `dotnet format Pugling.sln --verify-no-changes` und `dotnet build Pugling.sln`; im Frontend Lint, `tsc` und vitest.
- Regressionstests: Je Fall benennen, **welche Änderung ihn rot macht**, und die rote Probe am richtigen Ort fahren.
- Code-Doku und Kommentare auf Englisch, Markdown auf Deutsch. API-Fehlermeldungen englisch.
- Story-Ids für Review-Funde: je Spur ein eigener Block von zehn (steht unten). Keine Dubletten nach dem Merge.
- Sitzungslog: `docs/pm-sitzung-2026-12-16-<spur>.md` (genau ein `#`).

### Halt-Regeln

Halte die aktuelle Story an, wenn eine Entscheidung fehlt, ein Test rot ist, dessen Ursache nicht in deiner Änderung liegt, die
Format- oder Build-Prüfung rot bleibt oder eine Retrospektive ein neues Tor verlangt. Ein Halt beendet nicht die Spur: Die nächste
Story kommt dran, wenn sie nicht von der angehaltenen abhängt.

### Abschluss

Schreibe im Sitzungslog je Story: Stufe erreicht oder angehalten, Branch, letzter Commit, Testzahlen, Migration, offene Fragen an
den Nutzer. Am Ende eine Zusammenfassung. Nichts wird gepusht oder gemergt.

---

## Spur A: Turm (`turm`, Ports 5201, Story-Ids 5300–5309)

Stories in dieser Reihenfolge, weil alle `TowerGameService` und `TowerLevelCredit` berühren:

1. **B-5216** Rest. Das Backend steht (Commit `22f391dc`, Migration `TowerFreeRun`, `TowerFreeRunTests`). Prüfe zuerst den Ist-Stand
   gegen die Story und liste, was noch fehlt: Tageskappe, Zeitgrenzen, das Godot-Spiel. Baue nur den Backend-Teil. Den
   Godot-Teil schreibst du als eigene Folgestory auf und markierst ihn „ungeprüft, braucht Handy“.
2. **B-5208** Tower-Level je Periode im Tagesplaner. Backlog-Stufe `idee`: erst gegen den Code prüfen, ausformulieren, schätzen,
   dann bauen, wenn die Eintrittsbedingungen belegt sind.
3. **B-5202** Tagesmission/Pflicht-Level. Dasselbe Vorgehen. Nur Backend und Vertrag; die Oberfläche nur, wenn sie ohne Godot geht.

Nicht anfassen: B-5210 (Offline-Pakete) in allen Teilen, B-5203, B-1622, B-1626, B-1811, B-1813 (alle brauchen das Handy).
Beim Vertrag `TowerGameDtos.cs` additiv bleiben; die Lösungsfeld-Regel und das Tor
`Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated` bleiben unverändert.

## Spur B: Hilfe-Leiter (`hilfe`, Port 5202, Story-Ids 5310–5319)

1. **B-1561** Etappen 2 bis 4. Die vier Vorschläge vom 2026-12-07 sind vom Vater bestätigt. Keine Migration. Ein Code-Befund der
   Vorprüfung, den du selbst gegen den Stand verifizierst, bevor du ihn glaubst:
   - Eine leichter geschaltete Karte zahlt heute nichts. Sie soll **halbe Münzen ohne Speed-Bonus** zahlen.
   - Die Auflösung braucht serverseitig die Reihenfolge Hilfe 1 und 2 oder einen Fehlversuch, sonst `409`.
   - Die angehängte Karte (`RepeatsAtEnd`) zählt erst beim richtigen Wiederkommen.
   Berührt `PositionPracticeController.cs` (Konfliktdatei Nummer 1 der Nacht, die anderen Spuren fassen sie nicht an),
   `PositionPlayService`, `SohnPractice.tsx`. Vertrag additiv. Test je Regel, der ohne die Regel rot wird.

Nicht anfassen: **B-600** (läuft erst nach B-1561), B-1158 (andere Sitzung), alles am `ReviewOutcome`-Vertrag außerhalb von B-1561.
Reicht die Spur nicht für alle drei Etappen, ist jede Etappe für sich ein abnehmbarer Schnitt; Etappe 4 kann in die nächste Nacht.

## Spur C: Mindestlernzeit (`lernzeit`, Port 5203, Story-Ids 5320–5329) mit der einzigen Migration der Nacht

1. **B-5212** Mindestlernzeit als Pflicht. Stufe `geschaetzt`. Es gibt noch keinen Code. Bauplan aus der Vorprüfung:
   `Child.DailyStudyMinutes`, `StudyTimePenaltyCoins`, Tabelle `StudyTimePenalty`, ein `StudyTimeService`, die Abrechnung läuft
   über `PositionProgressService.SettleClosedPeriodsAsync`. Die Migration ist neu und wird an einer **Kopie der echten DB**
   geprobt (Ergebnis im Log). Das Frontend nur so weit, wie die Story es verlangt. Entscheidungen stehen in der Story; die offenen
   Punkte (z. B. Zusammenspiel mit B-5215) hältst du an, statt zu raten.
   Beachte die Wallet-Invariante: Jeder Pfad, der Münzen abbucht, bumpt `child.ConcurrencyStamp`. Zeit nur über `LearningDay`.

Nicht anfassen: B-5215 (kommt in Nachtlauf 2 auf dieser Queue-Form), B-5213, B-5210e. Die Migration heißt eindeutig und trägt
den Zeitstempel des Bautages.

## Spur D: Vater-Web (`vaterweb`, Port 5204, Story-Ids 5330–5339)

1. **B-5207** „Schon durchgenommen“ aus Hausaufgaben-Stoff. Stufe `idee`, Größe S, additiv: erst gegen den Code prüfen und
   die Stufen belegen, dann bauen. Beide Seiten (Backend und Vater-Web).
2. **B-1800 Teil 2.** 40 stumme Abfragen in `src/vater/*.tsx`, der Wächter `STUMME_ABFRAGEN_STAND = 40` darf nur sinken. Arbeite in
   **Paketen von 10 bis 15 Stellen**, je Paket ein Commit, der Wächter wird je Paket gesenkt. Jede Stelle bekommt eine sichtbare
   Fehleranzeige über das Schreib-/Lese-Primitiv des Projekts (siehe `frontend/CLAUDE.md`, `useAction`/`StatusBanner`), keine
   neue Hilfsfunktion daneben. Ein Test je Muster, der ohne die Anzeige rot wird. Nur so viele Pakete, wie du sauber belegt schaffst.

Nicht anfassen: Dateien, die Spur A oder B ändern (`SohnPractice.tsx`, `SohnApp.tsx`), B-4300 und B-1157b (Nachtlauf 2).
Frontend-Review durch den Agenten `frontend-reviewer` vor jedem Commit-Paket.
