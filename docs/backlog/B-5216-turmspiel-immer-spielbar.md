---
tags: [typ/story, status/in-arbeit, bereich/turmspiel]
aliases: [Turm ohne Positionen, Turm-Fallback]
status: in-arbeit
prio: P1
art: Defekt
groesse: M
wo: "beides"
migration: ja
vertragsbruch: nein
quelle: "Sitzung 2026-12-16 (Vater, Handy-Test als Testjunge)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-5216 · Das Turmspiel muss immer spielbar sein: Wörter aus dem Vokabelwissen, wenn keine Position reicht

## User Story

Als Kind möchte ich das Turmspiel immer starten können, damit ich lieber Vokabeln spiele als gar nichts zu tun, und als Vater möchte ich,
dass dabei Münzen und Vokabelwissen wachsen, ohne dass die Spielzeit die Pugling-Lernzeit ersetzt.

## Ist-Stand am Code

- `TowerGameService.OverviewAsync` listet nur Positionen aktiver Pläne im Zeitraum mit mindestens `MinWords` (= 5) Wörtern
  (`TowerGameService.cs:41`, `:100`). Ein Start ohne genug Wörter endet in `NoPosition` (`:299`).
- Das Spiel hängt damit an Plan-Positionen, nicht am Wissen des Kindes. Der plan-übergreifende Lernstand (`ItemProgress`, je Kind und
  `ItemId`) bleibt ungenutzt.
- **Ursache belegt (Kopie der Sicherung vom 2026-12-16, Kind 4):** die beiden aktiven Pläne des Testjungen (17 Englisch, 18
  Französisch) endeten am 2026-12-14 und 2026-12-15; `OverviewAsync` verlangt `today <= EndDate` und listete darum nichts. Kein
  Wortzahl-Fehler. Dasselbe trifft die echten Kinder, sobald ihre Pläne enden (Pläne 13–16 laufen bis 2026-12-20).
- **Die „3 freiwilligen Sachen" waren die drei täglichen Turm-Missionen** (Mission 8, 12, 16: `TowerWordsCorrect`, `TowerBestWave`,
  `TowerNewWordsCorrect`); Missionen haben keine Pflicht und zeigen darum „freiwillig". Sie waren unerfüllbar, solange das Spiel leer war.

## Die echte Lücke

Ein Kind ohne passende Position kann das Turmspiel nicht spielen, obwohl es Wörter gelernt hat. Der Vater will das Gegenteil: lieber
lernen statt nichts.

## Entscheidungen (Vater, 2026-12-16)

1. **Das Spiel läuft immer.** Findet es keine Position mit genug Wörtern, baut es den Lauf aus dem Rückfall (Entscheidung 2).
   *Begründung:* „lieber lernen statt gar nichts". *Kosten:* ein Lauf ohne Plan-Position braucht eine eigene Buchungsstelle
   für den Lernstand (kein `PlanPositionId`).
2. **Wortquelle des Rückfalls:** Wörter aus dem Lernstand des Kindes, die schwächsten zuerst (`ItemProgress`); fehlen sie, die
   aktuelle Lehrbuch-Unit. *Begründung:* hebt das Wissen dort, wo es fehlt, und speist das spätere Karten-Sammeln.
   *Kosten:* die Auswahl muss deterministisch sein (wie `MediaSelector`), und `TowerGameOverview` bekommt einen Eintrag
   ohne Position.
3. **Spielzeit zählt nicht für Pugling.** Das Turmspiel ersetzt die Mindestlernzeit ([B-5212](B-5212-mindestlernzeit-als-pflicht.md))
   nicht, im Rückfall wie sonst. *Kosten:* keine, das bleibt beim heutigen Stand.
4. **Münzen im Rückfall: halbe Münzen** innerhalb der bestehenden Tageskappe (`DailyCoinCap`). *Begründung:* das Spiel soll sich
   lohnen, aber die Pflicht in Pugling lohnender bleiben. *Kosten:* ein zweiter Münzsatz im Service, und der Rückfall-Lauf muss
   in der Tageskappe mitgezählt werden.
5. **Lernstand wächst** wie bei Positions-Läufen (Box/Beherrschung); Trophäen und Gems unberührt.

## Zurückgestellt

- Kind ganz ohne Lernstand und ohne Unit-Wörter: der Lauf meldet weiter `no_position` mit klarer Meldung (Verhalten bei leerem Kind).
- Anzahl der Rückfall-Wörter je Lauf und Passung zur Pflicht „Türme wachsen nur durch Schreiben" (B-1159): beim Bau am Code klären.
- Rückfall im Offline-Paket: [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md).

## Akzeptanzkriterien

1. Hat ein Kind keine Position mit mindestens 5 Wörtern, liefert die Turm-Übersicht trotzdem einen startbaren Eintrag, solange es mindestens 5 Wörter im Lernstand oder in der Unit gibt.
2. Der Rückfall wählt die schwächsten Wörter zuerst und ist bei gleichem Datenstand deterministisch.
3. Ein Rückfall-Lauf bucht den Lernstand je Wort (Box/Beherrschung, Historie) ohne Plan-Position.
4. Münzen im Rückfall sind die Hälfte des Positions-Satzes und zählen in die Tageskappe.
5. Die Turm-Spielzeit zählt nicht in die Mindestlernzeit aus B-5212.
6. Tests je Fall; rote Probe: ohne den Rückfall fällt der Fall „keine Position".

## Schätzung

**Größe M** (3–4 Arbeitstage): Backend plus die kleine Anpassung im Godot-Spiel (`game/`).

**Fund beim Schätzen:** `TowerGameRun.PlanPositionId` ist **nicht nullable** (`GamificationEntities.cs:181`), und `StartAsync`/`EndAsync`/
`WordsAsync` hängen an der Position. Dagegen ist `ItemReviewEvent.PlanPositionId` schon nullable (`ItemProgressEntities.cs:95`):
der Lernstand lässt sich also ohne Position buchen, der Lauf braucht die Änderung.

- **Migration ja:** `TowerGameRun.PlanPositionId` nullable plus Quelle des Rückfalls (Lernstand/Unit) als Feld. Bestandsläufe
  behalten ihre Position; Tor G3 und die Cascade-Regel neu bewerten.
- **Vertragsbruch nein:** additiv, wenn der Rückfall ein **eigener Start-Endpunkt** ist und die Übersicht einen zusätzlichen
  Eintrag „freies Spiel" liefert, statt `PlanPositionId` im bestehenden DTO nullable zu machen.
- **wo beides:** das Godot-Spiel zeigt den neuen Eintrag und startet über den neuen Endpunkt.

**Angriffsplan (Backend zuerst):**

1. ~~Ursache beim Testjungen belegen~~ erledigt (siehe Ist-Stand: abgelaufene Pläne).
2. Migration; `WordsAsync` für den Rückfall: schwächste Wörter aus `ItemProgress` (ohne Position), sonst Unit-Wörter aus
   `Textbook.CurrentUnit`; Auswahl deterministisch (kein `Random.Shared` für die Wortwahl, Reihenfolge der Türme darf zufällig bleiben).
3. `EndAsync`: Münzen halb (`CoinsPerWin / 2`) in der Tageskappe, Lernstand buchen, Trophäen/Gems unberührt, Spielzeit **nicht** in
   die Mindestlernzeit (B-5212).
4. Übersicht: Eintrag „freies Spiel"; Godot-Spiel und `TowerServer`-Umsetzungen kennen den Eintrag.

**Risiken:**

- Anti-Cheat: Auswahl und Münzen ohne Position umgehen die Auftragsregel von B-5209 (Auftragspositionen punktfrei). Der Rückfall
  darf nicht der Weg sein, auf Auftragswörtern Münzen zu holen: Wörter von Auftragspositionen im Rückfall ausschließen oder punktfrei zählen.
- Pflicht „Türme wachsen nur durch Schreiben" (B-1159) und Schreib-Upgrades hängen an Positions-Stufen; im Rückfall ohne Position
  fehlt die Stufe. Vorschlag: feste Mindeststufe, beim Bau klären.
- Ein Kind ohne Lernstand und ohne Unit-Wörter bleibt bei `no_position`.

**Testweg:** Integrationstests in `Pugling.Api.Tests` (`TowerGame`-Tests): keine Position → Rückfall startet, schwächste zuerst,
halbe Münzen, Tageskappe, Auftragswörter ausgeschlossen; rote Probe ohne Rückfall. Danach `/smoke-test` und einmal das Spiel auf dem Handy.

## Verlauf

- **2026-12-16** — angelegt (Quelle: Handy-Test, Vater).
- **2026-12-16** — gegrillt (Entscheidungen 1–5).
- **2026-12-16** — geschätzt (M).
- **2026-12-16** — gebaut (Backend): `TowerGameRun.PlanPositionId` nullable (Migration `TowerFreeRun`, an einer Kopie der heutigen Sicherung
  geprobt: 57 Läufe, 1732 Lauf-Wörter, 56 Runden bleiben, FK-Prüfung leer). Freies Spiel startet mit Position **-1** (nicht 0: das Spiel liest 0
  als „nichts gewählt" und würde das freie Spiel vor der ersten echten Position wählen); die Übersicht führt es als Eintrag `Free: true`, das
  Godot-Spiel bleibt unverändert. Wörter: Lernstand schwächste zuerst (deterministisch nach Box, Item-Id), sonst aktuelle Unit; Auftragswörter
  ausgeschlossen; halbe Münzen in der Tageskappe; kein Level-Credit, kein Strike-Schutz. `TowerFreeRunTests` 5/5, rote Proben (Ausschluss, Reihenfolge,
  Münzen, Unit-Füllung) je ein Fall fällt. Die Plan-Pflicht „Türme wachsen nur durch Schreiben" (B-1159) und Schreib-Upgrades im freien Spiel sind
  nicht eigens belegt. Offen bis `abgenommen`: Reviewer, Handy-Runde mit Testjunge (-1-Eintrag in der Wortwahl), Rollengang.
- **2026-12-16** — Review (`pugling-reviewer`): kein Blocker, kein Anti-Cheat-Bruch. Nachgezogen: Test „Unit-Füllung schließt Auftragswörter aus" und Test
  „zahlt nur den Rest der Tageskappe" (je rote Probe: Ausschluss im Fill entfernt → fällt; Deckel ignoriert → fällt), `TowerFreeRunTests` 7/7.
  Bewusst offen (kein Test, Fund 1 des Reviews): Strike-Schutz durch einen Freilauf (`DailyTaskStrikeService`), Level-Credit neben einem Positionslauf
  (`TowerLevelCredit`, der Filter ist durch EF ohnehin redundant) und Schreibrunde im Freilauf; Trophäen und Pfad-Gems werden nicht halbiert
  (Kommentar im Code), `CoinsPerWin / 2` rundet ab.
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: Migration `TowerFreeRun` steht, `TowerFreeRunTests`+`TowerLevelDutyTests` 18/18 grün (Release, Wegwerf-DB). Offener Review-Punkt „Strike-Schutz durch einen Freilauf“ am Code geschlossen: `DailyTaskStrikeService.cs:100–104` filtert auf `PlanPositionId != null`, ein Freilauf (Position null) kann keine Tagesaufgabe berühren – kein Test, weil die Zusicherung strukturell nie fallen kann. Bleibt `in-arbeit`: Abnahme verlangt die Handy-Runde mit dem Testjungen (-1-Eintrag in der Wortwahl), die dieser Lauf nicht fährt; Godot ist auf dieser Maschine nicht vorhanden. Schreib-Upgrades/Pflicht „Türme wachsen nur durch Schreiben“ im Freilauf weiter nicht eigens belegt (Handy).
