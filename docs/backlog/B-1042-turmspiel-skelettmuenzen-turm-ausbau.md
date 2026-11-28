---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Skelettmünzen, Turm-Ausbau im Lauf]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Auftrag des Vaters im Gespräch vom 2026-11-28 (Code-Durchsicht des Turmspiels)"
unverifiziert: true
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

## Verlauf

- **2026-11-28** — Idee aufgenommen (Auftrag des Vaters: festhalten, noch nicht umsetzen).
