---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student, lerntechnik/vokabeln]
aliases: [Turm-Upgrade leichter, Upgrade-Versuch]
status: abgenommen
prio: P2
art: Wunsch
groesse: "M"
wo: "beides"
migration: "nein"
vertragsbruch: "nein"
quelle: "Nutzer-Wunsch im Gespräch, 2026-11-30 (Nachbesserung zu B-1159)"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-11-30"
wartet_auf: "Handy-Runde: Auswertungstext und Sperre am Gerät ansehen"
---

# B-1245 · Turmspiel: Upgrade ab 4 Wörtern, ohne vorzeitigen Abbruch, mit Sperre bis zum neuen Wort

Baut auf [B-1159](B-1159-turmspiel-turm-verbessern-durch-schreiben.md) auf (Etappen 1–3 gebaut) und **ersetzt dessen
Entscheidungen 2, 3 (Schwelle), 5 (Teil „verwirft") und 6**. Das Schreiben selbst und die Tastatur bleiben.

## User Story

Als **Sohn** möchte ich, dass der Turm schon mit 4 Wörtern verbessert werden kann und ich jeden Versuch bis zum letzten
Wort durchüben darf, damit ein schwacher Versuch nicht frustriert abbricht, sondern die Wörter trotzdem übt. Als **Vater**
möchte ich, dass ein neuer Versuch erst nach einem neuen Wort möglich ist, damit man nicht endlos wiederholt, ohne dazugelernt
zu haben.

## Ist-Stand am Code

- Schwelle heute **5 Wörter / 25 Punkte** (`TowerGameService.Upgrade.cs:14,16`), Punkte je Hilfe 5 / 3 / 1 (`:22-26`).
- Der Versuch **bricht vorzeitig ab**, sobald 25 nicht mehr erreichbar sind (`UpgradeOutOfReach`, `:34-35`, `:146`); bei
  Erreichen von 25 endet er sofort mit Erfolg (`:137`).
- Der Start prüft nur die Wortzahl (`:66-68`); eine Sperre „erst nach einem neuen Wort" gibt es nicht.
- Beim Erfolg werden die Wörter **alle** verbraucht (B-1159 Entscheidung 2); Wörter mit Hilfe bleiben nicht stehen.
- Die Hilfen vor der ersten Eingabe: `EaseUpgradeAsync` (`:94-110`), Stufen `LetterBoxes` und `LetterScramble`.
- Client: Schreibmaske `game/ui/writing_mask.gd`, Anzeige „Verbesserung möglich" an `game/combat/towers.gd`.

## Die echte Lücke

Der Versuch ist heute ein Alles-oder-nichts mit frühem Abbruch und ohne Wiederholungsbremse; verbraucht werden alle Wörter,
auch die, bei denen der Spieler eine Hilfe brauchte.

## Entscheidungen

1. **Ab 4 Wörtern im Speicher** des Turms ist ein Versuch möglich; **20 Punkte** (4 volle Wörter) verbessern den Turm.
   *Kosten:* die Rangschwellen und das Gleichgewicht im Spiel verschieben sich; Konstanten statt fester Zahlen.
2. **Der Versuch läuft immer über alle Wörter im Speicher** und bricht nicht ab, auch wenn das Ziel verfehlt ist
   (`UpgradeOutOfReach` entfällt als Abbruchgrund). Ein Wort bringt höchstens 5 Punkte. Mit mehr als 4 Wörtern zählt die
   **Summe aller Wörter ≥ 20**.
   *Kosten:* ein bereits geschaffter Versuch läuft weiter bis zum Ende (gewollt: mehr Übung); die Auswertung
   („12 von 20 Punkten, nicht verbessert, kein Wort verbraucht") kommt erst am Schluss.
3. **Hilfen je Wort** (nur vor der ersten Eingabe zum Wort wählbar): ohne Hilfe **5**, **Buchstabenanzahl sichtbar** (Kästchen)
   **3** (Wert aus B-1159 übernommen), **nur noch die Buchstaben des Lösungsworts auf der Tastatur** **1**. Pro Versuch beginnt
   jedes Wort wieder ohne Hilfe.
   *Kosten:* der Zwischenwert 3 ist nicht neu entschieden; beim Schätzen gegenlesen.
4. **Nicht geschafft:** alle Wörter bleiben im Speicher. Ein **neuer Versuch** ist erst möglich, wenn ein **neues Wort**
   dazugekommen ist. **Abbrechen mittendrin zählt wie nicht geschafft** und verbraucht den Versuch.
   *Kosten:* der Server braucht je Turm einen Merker „Wörter beim letzten Versuch" (voraussichtlich eine **Migration**); wer
   abbricht, sperrt sich selbst bis zum nächsten Wort.
5. **Geschafft:** der Turm wird verbessert; verbraucht werden **nur die Wörter mit vollen 5 Punkten**. Wörter, bei denen eine
   Hilfe nötig war (und falsche), **bleiben im Speicher**.
   *Kosten:* nach einem Erfolg kann ein Turm bereits wieder über der Wortzahl für den nächsten Versuch liegen; die Sperre aus
   Entscheidung 4 greift hier über den Merker, nicht über die reine Wortzahl.

## Akzeptanzkriterien

- Ein Turm mit 4 Wörtern zeigt „Verbesserung möglich"; mit 3 nicht.
- Ein Versuch fragt jedes Wort des Speichers genau einmal und endet erst nach dem letzten Wort, auch wenn 20 Punkte
  unerreichbar geworden sind.
- Die Auswertung nennt erreichte und nötige Punkte („12 von 20") und ob Wörter verbraucht wurden.
- Hilfe 1 zeigt die Buchstabenanzahl, Hilfe 2 reduziert die Tastatur auf die Buchstaben der Lösung (1 Punkt); die Lösung
  erreicht den Client weiterhin erst im Ergebnis.
- Nach einem Fehlschlag oder Abbruch lehnt der Server einen neuen Start ab, bis die Wortzahl des Turms über dem Stand des
  letzten Versuchs liegt; ein neues Wort hebt die Sperre auf.
- Nach einem Erfolg sind nur die Wörter mit 5 Punkten aus dem Speicher; die mit Hilfe bleiben.
- Tests: Server-Integrationstest je Regel (Schwelle, kein Abbruch, Sperre, selektives Verbrauchen) und die Spiel-Smokes
  (`smoke_writing.gd`, `smoke_level.gd`).

## Schätzung

**M**, `wo: beides` (Server zuerst, dann Spiel `game/`). **Keine Migration:** der Merker aus Entscheidung 4 lässt sich
aus der letzten beendeten Runde des Turms ableiten – ihre `TowerUpgradeWord`s sind genau die Wörter, die der Turm beim
Start hatte (`StartUpgradeAsync` nimmt alle unverbrauchten). „Neues Wort" heißt darum: ein unverbrauchtes Wort des Platzes,
das **nicht** in der letzten Runde stand. Das deckt Fehlschlag, Abbruch und Erfolg (Entscheidung 5, Kosten) mit einer
Regel. **Kein Vertragsbruch:** `TowerSlotState` bekommt additiv `WaitsForNewWord`, `TowerUpgradeState` additiv
`WordsUsed`; neuer 409-Code `tower_upgrade_needs_new_word` (der alte Text „braucht mehr Wörter" würde die Sperre falsch
benennen).

### Risiken

- **Hilfe 2:** heute legt das Kind die Buchstaben der Lösung als Kacheln (die Tastatur verschwindet, `writing_mask.gd:206`).
  Das *ist* „nur noch die Buchstaben des Lösungsworts"; gebaut wird es nicht neu. Weicht das vom Gemeinten ab (z. B. eine
  Tastatur mit jedem Buchstaben einmal, ohne Anzahl), wird es eine eigene Story.
- Bestehende Tests starten nach Abbruch sofort neu (`TowerUpgradeTests` Verlassen/Stempel/Tippantwort) – sie brauchen
  jetzt ein neues Wort dazwischen.
- Ein paralleler Start auf einem **anderen** Turm verlässt die offene Runde (`LeaveOpenRoundsAsync`) und sperrt damit
  deren Turm – gewollt nach Entscheidung 4 („Abbrechen zählt").

### Angriffsplan

1. Server `TowerGameService.Upgrade.cs`: Konstanten 4/20; `UpgradeOutOfReach` und frühes Ende raus, die Runde endet nach
   dem letzten Wort, Erfolg = Summe ≥ 20; beim Erfolg nur Wörter mit 5 Punkten verbrauchen; Sperre im Start und in
   `SlotStateAsync` (eine Abfrage, beide lesen sie); `WordsUsed` im Zustand. Fehlercode + Controller-Doku + Ausnahme in
   `ProblemTextGuardTests`.
2. `TowerUpgradeTests` je Regel umstellen/ergänzen.
3. Spiel: `api.gd` (deutscher Text der Sperre), `fake_api.gd` (gleiche Regeln), `tower_level.gd` (Anzeige „neues Wort
   nötig"), `writing_mask.gd` (Auswertung „12 von 20 …", Verbrauch), Smokes `smoke_writing.gd`/`smoke_level.gd`.

### Testweg

`dotnet test` (`TowerUpgradeTests`, `ProblemTextGuardTests`), Mutantenprobe je Regel, Godot-Smokes `smoke_writing.gd` und
`smoke_level.gd` headless gegen `FakeApi`; Rollengang Sohn per API gegen die DB-Kopie (`kopie-server.sh`, `:5201`).

## Verlauf

- 2026-11-30 · geschaetzt → in-arbeit → abgenommen ([Protokoll](../pm-sitzung-2026-11-30.md)), Commit siehe `git log --grep B-1245`.
- Gebaut: Schwelle 4 Wörter / 20 Punkte; Runde läuft immer bis zum letzten Wort (`UpgradeOutOfReach` entfällt); Erfolg
  verbraucht nur frei und richtig geschriebene Wörter; Sperre `WaitsForNewWordAsync` aus der **neuesten** Runde des Turms
  abgeleitet (keine Migration), gelesen von Start (409 `tower_upgrade_needs_new_word`) und Turmzustand
  (`UpgradeReady`, `WaitsForNewWord`); `TowerUpgradeState.WordsUsed`. Spiel: deutscher Sperrtext (`api.gd`), Anzeige
  „Neues Wort für den nächsten Versuch" (`tower_level.gd`), Auswertung „17 von 20 Punkten – kein Wort verbraucht / Ein
  neues Wort schaltet den nächsten Versuch frei" bzw. „23 von 20 Punkten – 4 Wörter verbraucht, 1 bleibt"
  (`writing_mask.gd`), `FakeApi` mit denselben Regeln.
- **Hilfe 2** bleibt die Kachel-Hilfe aus B-1159 (Tastatur weg, nur die Buchstaben der Lösung als Kacheln) – sie erfüllt
  das AK; nicht neu gebaut (siehe Risiken).
- **Bewusste Verschärfung:** auch eine noch **offene** Runde zählt als Versuch (App geschlossen = Abbrechen, sonst wäre
  Neustart ein Gratis-Versuch). Ob ein Absturz wirklich wie Abbrechen zählen soll, ist als Frage
  [B-1246](B-1246-turmspiel-offene-schreibrunde-fortsetzen.md) abgelegt.
- AK 1, 3 Wörter nicht bereit / 4 bereit → `TowerUpgradeTests` `Turm_MitDreiWoertern_LaesstSichNichtVerbessern_MitVierSchon`, M1 → rot.
- AK 2, kein Abbruch bei verfehltem Ziel → `NeunzehnPunkte_ReichenNicht_UndDieRundeLaeuftTrotzdemBisZumEnde`,
  `EinFehler_KostetNichtDenTurm_WennDieUebrigenZwanzigBringen`, M4 → rot; kein Abbruch bei erreichtem Ziel →
  `Erfolg_LaeuftBisZumLetztenWort_UndVerbrauchtNurDieFreiGeschriebenen`, M3 → rot; Ziel 20 → M2 → rot.
- AK 3, Auswertung (Punkte von Ziel, Verbrauch) → `WordsUsed` M12 → rot; Text im Spiel: `smoke_writing.gd` „nicht geschafft"/„geschafft".
- AK 4, Hilfen 5/3/1, Lösung erst im Ergebnis → `Punkte_JeHilfsstufe`, `Buchstaben_GebenDieBuchstabenDesWortes…`
  (unverändert aus B-1159), jedes Wort beginnt ohne Hilfe → derselbe Test (`Ease == Free` nach der Antwort).
- AK 5, Sperre nach Fehlschlag → `NachFehlschlag_WartetDerTurm_BisEinNeuesWortKommt`, M5/M6 → rot; nach Abbruch →
  `Verlassen_VerwirftDenRutsch_UndZaehltAlsVersuch`, M5 → rot; offene Runde → `OffenerRutsch_IstEinVersuch…`, M7 → rot;
  neueste Runde zählt → M8 → rot; nur ein Wort **dieses** Turms hebt → M9 → rot; nur ein **neues** Wort hebt → M10 → rot;
  nach Erfolg trotz genug Restwörtern → `NachErfolg_WartetDerTurm_AuchWennGenugWoerterBlieben`, M10 → rot.
- AK 6, nur 5-Punkte-Wörter verbraucht → `Erfolg_LaeuftBisZumLetztenWort…` (M11a → rot), `EinFehler_KostetNichtDenTurm…` (M11b → rot).
- Mutantenprobe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit für M11a/b; M1–M12 vor den
  Review-Aufräumarbeiten an Doku und `UsedUp`, deren Zeile dann neu gemessen wurde):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| M1 Schwelle 4 Wörter | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:14 | red | red |  |
| M2 Ziel 20 Punkte | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:16 | red | red |  |
| M3 Erfolg endet nicht früh | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:134 | red | red |  |
| M4 Fehlschlag endet nicht früh | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:134 | red | red |  |
| M5 Start prüft die Sperre | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:62 | red | red |  |
| M6 Turmzustand liest die Sperre | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:227 | red | red |  |
| M7 offene Runde zählt als Versuch | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:240 | red | red |  |
| M8 neueste Runde | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:241 | red | red |  |
| M9 nur Wörter dieses Turms heben | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:243 | red | red |  |
| M10 nur ein neues Wort hebt | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:244 | red | red |  |
| M12 WordsUsed zählt Verbrauchte | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:259 | red | red |  |
| M11a UsedUp ohne Hilfe-Bedingung | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:253 | red | red |  |
| M11b UsedUp ohne Richtig-Bedingung | backend/Pugling.Api/Services/Student/TowerGameService.Upgrade.cs:253 | red | red |  |

- Verifikation: Release-Suite **2959/2959** grün; `dotnet format Pugling.sln --verify-no-changes` sauber; Godot-Regeltests
  119/119; `smoke_writing.tscn` 0 Abweichungen; `smoke_level.tscn` 0 Abweichungen (ein erster Lauf parallel zur
  Mutantenprobe meldete 4 Abweichungen bei Armbrust/Steinturm – Last, ohne Last grün).
- Review `pugling-reviewer`: keine Korrektheitsfunde; übernommen: Doku `TowerUpgradeNotReady`, `UsedUp` liest Hilfe und
  Richtigkeit statt des Punktwerts; Fund „offene Runde sperrt ohne Fortsetzen" → B-1246. Nicht übernommen (Aufräumen,
  vorbestehend): vier Abfragen je Turm in `SlotStateAsync`, kein 404-Test für einen fremden Lauf, Summary von
  `CancelUpgradeAsync` („no points are kept").
- Rollengang Sohn per API an der **DB-Kopie** (`kopie-server.sh`, :5201, Testjunge, Position 139, nach dem letzten Edit
  gestartet): 3 Wörter nicht bereit, 4 bereit; Fehler beim ersten Wort → Runde läuft weiter; 15/20 nicht geschafft, kein
  Wort verbraucht, Turm wartet; Neustart 409 `tower_upgrade_needs_new_word`; 5. Wort hebt die Sperre; Kästchen-Hilfe ohne
  Lösung; 23/20 → Stufe 2, 4 verbraucht, 1 bleibt; danach 409 `tower_upgrade_not_ready`. Alle 11 Prüfungen ok.
- **Offen für den Menschen (Handy-Runde):** die Auswertung zweizeilig in der Maske am Gerät lesen, „Neues Wort für den
  nächsten Versuch" in der Rückmeldung sehen, und ob der volle Durchlauf nach verfehltem Ziel sich gut anfühlt.
- 2026-11-30 · Nachschau (PM-Sitzung Runde 3): die Folge-Commits 78d7667c, 7f15f72a, 7ff1c457, 4431ae17 gelesen. Ihre Fixes
  (Turmplätze gegen `MaxTowerPlaces`, verlorene Antwort per `GET …/upgrade`, `TrySaveAsync` nur bei Unique-Verletzung,
  Abschreib-Kern) liegen in Code aus B-1159 (`in-arbeit`), nicht in dem, was B-1245 geändert hat. Kein Entkommener gefunden.
