---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Skelettmünzen, Turm-Ausbau im Lauf]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Auftrag des Vaters im Gespräch vom 2026-11-28 (Code-Durchsicht des Turmspiels)"
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1042 · Turmspiel: Skelettmünzen als Währung eines Laufs, mit der Türme ausgebaut werden

Der Vater möchte im Turmspiel eine **eigene Währung, die nur innerhalb eines Laufs gilt** – Arbeitsname
**Skelettmünzen**. Sie ist ausdrücklich noch **nicht** zu bauen; die Idee soll hier liegen, bis sie weiter
besprochen ist.

**Was der Vater gesagt hat:**

- Jeder Lauf beginnt mit **100 Skelettmünzen**.
- Neue Skelettmünzen gibt es für das **Abschießen von Skeletten**, mehr für **größere Monster** „und dergleichen“.
- Sie zählen **nur für diesen einen Lauf** – nach dem Lauf sind sie weg, sie haben nichts mit den Münzen und Gems
  des Servers zu tun.
- Ausgegeben werden sie, um **Türme auszubauen, mit verschiedenen Funktionalitäten**.

**Wie sich das zum heutigen Spiel verhält** (am Code gelesen, 2026-11-28, Branch `turmspiel-gdscript`):

- Türme wachsen heute **nur durch Lernen und Treffer**: richtige Wörter geben Kraft, fünf Abschüsse einen
  Kraftpunkt (`game/core/tower_level.gd`); ab Stufe 3/5/8 **und** 2/5/10 richtigen Wörtern wird der Turm Steinturm,
  Katapult, Meister-Katapult (`game/data/rank_*.tres`, `TowerKind.rank_for`). Der Spieler **entscheidet dabei
  nichts** – der Ausbau wäre die erste echte Bau-Entscheidung im Lauf (der Bloons-Anteil).
- Punkte je Gegnerart stehen schon als Daten in `EnemyKind.points` (`game/data/*.tres`); ein zweites Feld für den
  Münzwert wäre dieselbe Stelle.
- Der Abschuss läuft an einer Stelle zusammen: `Level._on_hit` (`game/level/level.gd`) bucht Punkte, Turm-Abschuss
  und Wort-Abwurf. Dort käme die Münze dazu.

**Andockstellen für einen späteren Bau** (Vorschlag, nicht entschieden):

- Eine reine Regelklasse `core/run_purse.gd` (Stand, verdienen, ausgeben) nach dem Muster von `RunScore` –
  ohne Szene testbar wie die übrigen Regeln unter `game/tests/`.
- Ausbauten als **Daten** (`TowerUpgrade`-Ressourcen unter `game/data/`, Eintrag im `Catalog`): Preis, Name,
  Wirkung. Der Turm hält seine gekauften Ausbauten; `Towers.shoot` liest sie.
- Die Anzeige im HUD (`ui/overlay.gd`) neben Welle, Punkten, Burg und Wörtern; der Kauf als Auswahl am Turm, wenn
  der Held daneben steht (dort steht heute schon der Geben-Knopf).
- Ereignisse `coins_earned` und `tower_upgraded` auf `GameEvents`, damit Ton und Effekte wie bisher nur zuhören.

**Denkbare Ausbauten** (Stoff zum Weiterreden, nichts davon ist entschieden):

- **Reichweite** – der Turm sieht weiter.
- **Schnellfeuer** – kürzere Pause zwischen zwei Schüssen.
- **Großer Köcher** – ein richtiges Wort füllt mehr Schüsse auf.
- **Doppelpfeil** – zwei Geschosse je Schuss (das Feld `TowerRank.volley` gibt es schon).
- **Frost** – getroffene Skelette laufen kurz langsamer.
- **Brandpfeile** – Flächenschaden (das Feld `ProjectileKind.splash` gibt es schon).
- **Schildbrecher** – ignoriert die Rüstung der Schildträger.
- **Heiler-Jäger** – der Turm zielt zuerst auf Heiler statt auf den vordersten Gegner.
- **Burg**: eine Reparatur kaufen (ein verlorenes Leben zurück).

**Offen – darüber muss noch gesprochen werden:**

1. **Darf man sich am Lernen vorbeikaufen?** Heute ist ein Turm ohne richtige Wörter nach 16 Schüssen leer; das
   ist der Lernhebel des Spiels. Wenn Skelettmünzen Schüsse oder Stärke kaufen, ohne dass ein Wort richtig war,
   schwächt das den Hebel. Vorschlag zum Bereden: Ausbauten geben **Fähigkeiten**, aber **keine Munition** –
   schießen kann der Turm weiter nur mit Wörtern.
2. **Verhältnis zu den Rängen:** Bleiben Holzturm → Meister-Katapult automatisch (durch Wörter), und die Münzen
   kaufen etwas **Zusätzliches**? Oder ersetzt der Kauf den automatischen Aufstieg?
3. **Geben richtige Wörter auch Skelettmünzen?** Dann lohnt Lernen doppelt, und die Münze hängt nicht nur am
   Schießen.
4. **Zählen nur Abschüsse der Türme oder auch die der Armbrust des Helden?**
5. **Preise und Startwert:** 100 zum Start reichen wofür – einen Ausbau sofort, oder erst sparen?
6. **Wie viele Ausbauten je Turm**, und kann man sich „verbauen“ (zwei Wege je Turm wie bei Bloons) oder kauft man
   irgendwann alles?
7. **Zusätzliche Türme bauen** (freie Bauplätze) – gehört das dazu oder bleibt es bei fünf Türmen je Karte?
8. **Bedienung am Handy:** Kauf beim Turm (hinlaufen) oder über ein Menü von überall? Im Lauf ist wenig Zeit; ein
   Kaufmenü, das das Spiel nicht anhält, darf keine Welle kosten.
9. **Balance:** Die Messungen in `game/tests/test_balance.gd` (wie weit Held, Burg und Türme allein kommen) müssen
   mit Ausbauten neu gefahren werden.

## Ist-Stand am Code (2026-12-14)

- Türme wachsen nur durch Lernen/Treffer: `game/core/tower_level.gd`; Ränge `game/data/tower_rank.gd` (Feld `volley:39` besteht schon), Geschoss-Feld `splash` in `game/data/projectile_kind.gd:37`.
- Punkte je Gegnerart: `EnemyKind.points` (`game/data/enemy_kind.gd:25`); der Abschuss läuft in `Level._on_hit` (`game/level/level.gd:392`) zusammen.
- Es gibt keine Lauf-Währung (`core/` hat `run_score.gd`, keine Börse).

## Die echte Lücke

Der Spieler entscheidet im Lauf nichts außer Laufen und Geben; Skelettmünzen wären die erste Bau-Entscheidung.

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten; die Punkte entsprechen der offenen Liste der Story:

1. **Kein Vorbeikaufen am Lernen:** Ausbauten geben Fähigkeiten, **nie Munition** – ein Turm schießt nur mit Wörtern (Lernhebel). *Kosten:* eine Münze kann einen leeren Turm nicht retten.
2. **Ränge bleiben automatisch durch Wörter;** Münzen kaufen **Zusätzliches** (Reichweite, Schnellfeuer, Doppelpfeil). *Kosten:* zwei Fortschrittswege je Turm erklären.
3. **Richtige Wörter geben auch Münzen** (je richtiges Wort 10, je Abschuss `EnemyKind.points / 10`), damit Lernen doppelt lohnt. *Kosten:* Münzen laufen schneller auf; die Balance muss neu gefahren werden.
4. **Abschüsse zählen von Türmen und Held** gleich. *Kosten:* gering.
5. **Start 100, ein Ausbau kostet 60:** einer sofort, der zweite nach Sparen. *Kosten:* Zahlen sind Schätzungen bis zur Balance-Messung.
6. **Höchstens zwei Ausbauten je Turm, frei wählbar aus drei** (kein „Verbauen“ im Bloons-Sinn); weitere Fähigkeiten (Frost, Brandpfeile, Schildbrecher, Heiler-Jäger, Burg-Reparatur) in einer späteren Runde. *Kosten:* weniger Tiefe zum Start.
7. **Keine zusätzlichen Türme** (bei fünf Plätzen je Karte bleibt es). *Kosten:* weniger Bau-Spielraum.
8. **Kauf beim Turm im Stehen** (Knopf neben „Verbessern“), das Spiel läuft weiter. *Kosten:* Knopf-Platz im Gedränge (siehe B-1625).
9. **Balance neu fahren** (`game/tests/test_balance.gd`) bevor es gebaut gilt.

Teilung beim Bau: erst die Börse (`RunPurse`, verdienen/ausgeben, HUD), dann der Kauf mit den drei Ausbauten.

## Akzeptanzkriterien (final)

1. Jeder Lauf beginnt mit 100 Münzen; Abschuss und richtiges Wort bringen Münzen; nach dem Lauf sind sie weg und berühren Server-Münzen/Gems nicht.
2. Ein Turm hält höchstens zwei Ausbauten; kein Ausbau füllt Munition.
3. Die Messung in `test_balance.gd` mit Ausbauten ist gefahren und in der Story genannt.

## Schätzung

L, `wo: game`, keine Migration (reines Spiel) – im Lauf nicht gebaut, vor dem Bau zu teilen (siehe oben). Bleibt `gegrillt`.

## Verlauf

- **2026-11-28** — Idee aufgenommen (Auftrag des Vaters: festhalten, noch nicht umsetzen).
- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag aus der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A Turmspiel). Am Code verortet, Entscheidungen 1–9; nicht gebaut (L, Teilung vorgeschlagen; Balance-Messung und Knopf-Layout brauchen das Gerät).
- **2026-12-14** (Nachtlauf 2/A, Sprint „Börse") — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag der Eltern-Sitzung, Dialog des Nutzers 2026-12-14); `gegrillt` → `in-arbeit`, Teilung wie in der Schätzung: **Teil 1 Börse gebaut**, Teil 2 (Kauf der drei Ausbauten) folgt im selben Lauf.
  - Vor dem Bau gegen den Code nachgeprüft: Entscheidung 3 (`points / 10`) – kleinster Wert im Spiel ist `minion.points = 10`, ganzzahlig 1 Münze; `runner 15 → 1`, kein Fall mit 0, trotzdem Untergrenze 1 gesetzt (Regeltest mit künstlicher Art 4 Punkte).
  - Gebaut: `core/run_purse.gd` (Start 100, `earn`/`spend`/`can_afford`, `kill_coins`), Konstanten in `Balance` (`PURSE_START 100`, `WORD_COINS 10`, `KILL_COIN_DIVISOR 10`, `UPGRADE_PRICE 60`), Anbindung in `level.gd` (Abschuss von Turm **und** Held, richtiges Wort), Ereignis `coins_earned`, HUD-Feld „Skelettmünzen N" neben dem Lager (`HUD_PURSE`, vom Schilder-Planer gesperrt).
  - AK 1 (Start 100, Abschuss und Wort bringen, nach dem Lauf weg, Server unberührt): Regeltests `test_run_purse.gd` (8 Fälle, 6 rote Proben in `rote_probe.sh`, alle am benannten Fall rot: 6/1/1/1/1/1 rot gesamt); Smoke `_purse_kills` (vier Abschüsse, Held und Turm: erwartet 8 = gemeldet 8 = Beutel 108) und `_play_to_goal`: Start 100 + 3 × 10 + Abschüsse 26 = 156. Rote Proben: Abschuss-Zeile in `_on_hit` → `pass`: **Beutel 100 statt 108, rot**; Wort-Zeile in `_give_to` → `pass`: **126 statt 156, rot**. „Server unberührt" nur als Quelltext-Pin (`run_purse.gd` nennt weder `TowerServer` noch `Api`) – ein Nachweis gegen Zukunft, nicht gegen die Gegenwart.
  - Bildschirmfoto (Fenster, `--shots`): HUD zeigt „Lager 0/4 | Skelettmünzen 100" ohne Überdeckung; erstmals Bildbeleg in diesem Bereich ohne Handy.
- **2026-12-14** (Nachtlauf 2/A, Sprint „Ausbau") — **Teil 2 gebaut**: drei Ausbauten als Daten (`data/tower_upgrade.gd`, `upgrade_range/rapid/double.tres`, `Catalog.UPGRADES`: Reichweite ×1,3, Schnellfeuer Pause ×0,7, Doppelpfeil +1 Geschoss), Regeln in `core/upgrade_shop.gd` (Preis 60, höchstens zwei je Turm, je einer einmal, Burg nie), `Tower.bought/reach()/interval()`, `Towers.shoot` liest sie, Kaufliste links unter dem HUD beim Turm (graue Zeilen bei leichtem Beutel), `Level.buy_upgrade`, Ereignis `tower_bought` (Funken, Zeile, Fanfare), Ring am Boden wächst mit.
  - **Entscheidung 1 mechanisch gehalten:** ein zusätzliches Geschoss kostet seine **eigene** Munition (`UpgradeShop.shot_cost`), nichts macht einen Schuss billiger; Regeltest `test_no_upgrade_makes_a_shot_cheaper…`, Probe `return Balance.shot_cost(wave)` → rot.
  - AK 2 → `test_upgrade_shop.gd` (13 Fälle) + 10 rote Proben in `rote_probe.sh`, **alle am benannten Fall rot** (5/11/1/11/1/2/2/2/11/1 rot gesamt); Smoke `_buy_upgrades` (Kauf, graue Zeilen, zwei Ausbauten, Burg ohne Ausbau, Doppelpfeil schießt 2 Geschosse für 2 Schuss): 5 Mutanten (Ring nicht nachgezogen: Ring 1,00 statt 1,30; Kosten pro Pfeil: 1 statt 2; `extra_volley` ignoriert: 1 Geschoss; Burg kaufbar; Zeile nie grau) – **alle rot am benannten Check**, Basis 0.
  - AK 3 (Balance-Messung): `test_balance.gd` fährt das Modell mit Doppelpfeil. **Worst case** (beide Pfeile jedes Schusses auf dasselbe Skelett, der zweite oft vergeudet): mit Wörtern läuft der Turm in Welle **5** statt 27 trocken, ohne Wörter wie bisher in Welle 2. Echte Salven verteilen sich auf mehrere Skelette (`Towers.shoot`), der wahre Wert liegt dazwischen – **an der Handy-Runde zu messen**; der Test sichert nur „nie länger als ohne". Offen für die Balance: Doppelpfeil ist in Reihen-Aufstellungen mit einzelnen Skeletten ein Munitions-Fresser.
  - Bildschirmfoto (Fenster): Kaufliste „Ausbauen (0 von 2) – Reichweite 60 / Schnellfeuer 60 / Doppelpfeil 60" unter HUD und Lager/Skelettmünzen, ohne Überdeckung.
  - **Nicht gebaut** (Entscheidung 6): Frost, Brandpfeile, Schildbrecher, Heiler-Jäger, Burg-Reparatur – „spätere Runde".
- **2026-12-14** (Nachtlauf 2/A) — Review: frischer Review-Agent (**beschriftet: general-purpose, kein Spezial-Agent für `game/`**, nur gelesen) über `9f6600ad..HEAD`. Drei 🟡, alle behoben und gezählt (Zähler Sprint „Ausbau" = 3): (1) Doppelpfeil an der Munitionsgrenze schickte bei 1 Munition zwei Pfeile (verletzte Entscheidung 1) → `UpgradeShop.paid_extra`, nur bezahlte Zusatzpfeile fliegen; Regeltest `test_the_last_round_of_ammunition_pays_no_extra_arrow` (rote Probe: Klemme entfernt → 1 rot am benannten Fall); (2) Kaufliste wurde bei jedem `_busy`/Beutel-Wechsel neu gebaut (Tipp ins Leere, Flackern) → Zeilen bleiben, nur `disabled` wechselt, `_busy` blendet nicht mehr aus (Kauf bleibt in `buy_upgrade` gesperrt); (3) Münz-Feld 190 px zu schmal ab vier Stellen → 250 px. 🟢 ohne Zählung: Probenname „um ein Drittel" → „um dreißig Prozent". Offen belassen: 🟢 Lambda in `sounds.gd`, stumme Ablehnung im Pausenmenü.
  - **Abnahme (Spur A, 2026-12-14):** Rollengang = Level-Smoke (`_purse_kills`, `_buy_upgrades`, `_first_map`) mit 8 Mutanten rot am benannten Check + Bildschirmfotos im Fenster; **kein Handy**. Offen für die Handy-Runde: Kauf-Knopf-Lage links, Balance des Doppelpfeils (Worst case Welle 5 statt 27), Preise 60/100 Start.
