---
tags: [bereich/turmspiel, typ/plan]
---

# Vokabel-Türme, Etappe 5: Rückmeldung des Vaters nach der Handy-Runde

Stand 2026-11-28, **alle sechs Schritte gebaut und headless geprüft** (je Schritt ein Vermerk); Handy-Runde steht aus (siehe „Am Gerät prüfen“ am Ende). Grundlage ist die Rückmeldung des Vaters nach der Runde mit der
Etappe-4-APK („schon ziemlich gut, einige Änderungen“). Umgesetzt wird in einer eigenen Sitzung auf dem Branch
`turmspiel-gdscript` (Stand `ea91c200`). Vorgänger: [turm-spiel-ausbau-plan.md](turm-spiel-ausbau-plan.md),
Technik: [turm-spiel-plan.md](turm-spiel-plan.md).

Sechs Wünsche, nach Aufwand und Abhängigkeit in Schritte geordnet. Schritt 1 und 2 sind unabhängig voneinander und
vom Rest; 3 und 4 berühren beide `words/`, also nacheinander; 5 und 6 berühren beide `level.gd`/`towers.gd`.

| # | Wunsch des Vaters | Kern der Umsetzung | Server? |
|---|---|---|---|
| 1 | Startbildschirm: „Ende“ mit „Willst du aufhören? Ja/Nein“ | Knopf + Rückfrage, auch für die Zurück-Taste | nein |
| 2 | Ritter schlägt mit dem Schwert statt zu schießen | Nahkampf: kurze Reichweite, mehr Schaden, Schlag-Clip | nein |
| 3 | Zu viele unbrauchbare Wörter auf dem Feld | Abwurf an die gefragten Türme koppeln, Deckel fürs Feld | klein (Gruppengröße im Vertrag) |
| 4 | Lager für Wörter, gestaffelte Haltbarkeit | drei Haltbarkeiten: liegen gelassen < abgelegt < eingelagert | nein |
| 5 | Türme sehen mit jeder Stufe besser aus: Pfeil → Stein → Feuerball | Turm-Stufen statt „stark/normal“, Modell und Geschoss je Stufe | nein |
| 6 | Burg ist auch ein Turm, verliert nie ihre Pfeile, steigt langsamer | Burg-Turm mit unbegrenzter Munition und halber Steigung | nein (prüfen) |

---

## Schritt 1 – „Ende“ am Startbildschirm

> **Gebaut und geprüft (2026-11-28):** `ui/confirm_dialog.gd` (Frage, rotes Ja, grünes Nein, `confirmed`/`cancelled`),
> Tür-Symbol `Icon.Kind.EXIT` („Ende“) neben dem Zahnrad, `HomeScreen.back()` öffnet bzw. schließt die Rückfrage,
> `main.gd` beendet nur noch über `quit_confirmed`. Beenden läuft über `main.quit_app`, das der Smoke-Lauf durch einen
> Zähler ersetzt – sonst sähe eine sofort schließende Startseite mit Exit-Code 0 grün aus. `smoke_screens` grün; rote
> Probe (Zurück beendet sofort / Knopf ohne Rückfrage / zweites Zurück fragt erneut / Nein beendet) je am Ende-Schritt rot.

**Ist:** `screens/home.gd` hat keinen Ende-Knopf. Die Android-Zurück-Taste beendet auf dem Startbildschirm sofort
(`screens/main.gd:86`, `_back = _quit`). Im Level gibt es `ui/pause_menu.gd` mit „Weiter/Aufhören“.

**Soll:**

- Oben rechts neben dem Zahnrad (`home.gd` `_build_top`) ein Knopf „Ende“ (Icon: Tür oder X; ggf. neues
  `Icon.Kind.EXIT` in `ui/icon.gd`).
- Er öffnet eine Rückfrage im Stil des Pause-Menüs: dunkler Schleier, „Willst du aufhören?“, Knöpfe **Ja** (rot)
  und **Nein** (grün). Ja → `get_tree().quit()`, Nein → schließt.
- Die Rückfrage als wiederverwendbares `ui/confirm_dialog.gd` (Titel, Ja-Text, Nein-Text, Signale `confirmed`/
  `cancelled`) – das Pause-Menü bleibt, wie es ist.
- Die Zurück-Taste auf dem Startbildschirm öffnet dieselbe Rückfrage statt sofort zu beenden; ein zweites
  „Zurück“ bei offener Rückfrage schließt sie (wie „Nein“).

**Tests:** `tests/smoke_screens.gd`: Ende-Knopf da → Rückfrage erscheint → „Nein“ lässt den Startbildschirm
stehen; Zurück-Taste öffnet die Rückfrage. `quit()` selbst nicht im Test auslösen (Signal prüfen).

---

## Schritt 2 – Ritter im Nahkampf

> **Gebaut und geprüft (2026-11-28):** Der Ritter schlägt mit dem Schwert (`Level._strike_hero`, Clips
> `1H_Melee_Attack_Chop`/`…_Slice_Diagonal` im Wechsel, Schwertklang `sword.wav` aus `tools/sfx.py`, Funken am Ziel).
> Projektil und Schwert teilen die Treffer-Auswertung `Level._on_hit`; `Catalog.HERO_BOLT`/`hero_bolt.tres` entfallen,
> `RunTally.hero_strikes`, Endzeile „Heldenschläge“.
>
> **Abweichung von den Vorschlagswerten:** Schaden **2** alle **1,6 s** (Reichweite 1,6, Treffer nach 0,25 s, trifft noch
> bis 2,2), nicht 3 alle 0,7 s. Gemessen mit einem Modell zugunsten des Ritters (er läuft jedem Skelett kostenlos nach
> und schlägt immer das, das zuerst die Burg erreicht): Mit 3/0,7 s hält er **acht Wellen allein** ohne einen Durchbruch –
> stärker als alle drei Türme zusammen, die Leitlinie wäre gebrochen. Schon der alte Bolzen-Held (1 Schaden/s) hielt in
> diesem Modell vier Wellen; mit 2/1,6 s fällt der erste Durchbruch wie früher in Welle 5, die Burg in Welle 7. Ein
> Krieger fällt weiter in zwei Schlägen, ein Riese nicht. „Ab Welle 3“ ist mit einem mitlaufenden Ritter für keinen
> Schwert-Wert erreichbar; im echten Lauf muss er zusätzlich laufen und Wörter tragen. Regeltest
> `test_a_hero_alone_cannot_hold_the_waves_even_walking_along_every_skeleton` (rote Probe: Takt 0,7 bzw. Schaden 3).
> Helden-Stufe: 5 % schneller je Stufe bis 0,8 s, +1 Schaden alle vier Stufen (Stufe 5: 1,28 s, 3 Schaden).

**Ist:** `level.gd` `_shoot_hero` feuert alle `HeroLevel.shot_interval` einen blauen Bolzen (`Catalog.HERO_BOLT`)
auf den nächsten Gegner in `Balance.HERO_RANGE` = 5,5. `knight_look.gd` hat keinen Clip für `SHOOT`.

**Soll:** Der Ritter schlägt mit dem Schwert zu – der Spieler steuert damit gezielt, welches Monster fällt
(erwartet: er geht auf die Wortträger).

- Neue Konstanten in `data/balance.gd` statt `HERO_RANGE`/`HERO_SHOT_INTERVAL`: `HERO_MELEE_RANGE` ≈ 1,6,
  `HERO_SWING_INTERVAL` ≈ 0,7 s, `HERO_MELEE_DAMAGE` ≈ 3 (ein Krieger fällt in 1–2 Schlägen, ein Riese nicht).
- Schaden ohne Geschoss: Schlag beginnt (Clip `1H_Melee_Attack_Slice_Diagonal`, abwechselnd `…_Chop`), der Treffer
  wird nach ~0,25 s angerechnet, sofern das Ziel noch lebt und in Reichweite ist. Der Treffer läuft über
  denselben Weg wie ein Projektil-Treffer (Rüstung `EnemyRules.damage_taken`, `Enemies.defeat`, Wortabwurf,
  `score.kill`, `tally.hero_kill`) – dazu die Treffer-Auswertung aus `_move_projectiles` in eine Funktion
  `_on_hit(enemy, damage, shooter, at)` ziehen, die Projektil und Schwert teilen.
- Zielwahl: nächster Gegner in Reichweite; der Ritter dreht sich beim Schlag zum Ziel.
- `HeroLook.Action.SHOOT` → `STRIKE`; `knight_look.gd` spielt den Schlag-Clip. Klang: `punch.wav` oder neuer
  Schwertklang aus `tools/sfx.py`. Funken am Ziel wie beim Projektil-Treffer.
- `HeroLevel`: `shot_interval` → `swing_interval`, `damage_bonus` bleibt (gilt für den Schlag).
- `Catalog.HERO_BOLT` und `data/hero_bolt.tres` entfallen; `RunTally.hero_shots` → `hero_strikes`.

**Leitlinie beachten:** Der Ritter bleibt Plan B und ersetzt die Türme nicht – mehr Schaden, aber nur ein Ziel in
Armlänge, und er muss dafür laufen statt Wörter zu tragen. Gegenprobe in `tests/test_balance.gd`: Ritter allein
hält eine Welle ab Welle 3 nicht.

**Tests:** `tests/test_hero_level.gd` (Intervall/Bonus umbenannt), `tests/smoke_level.gd` (Ritter neben einem
Gegner → Schlag-Ereignis, Gegner verliert Leben; Gegner außerhalb 1,6 → kein Schlag).

---

## Schritt 3 – Mehr brauchbare Wörter auf dem Feld

> **Gebaut und geprüft (2026-11-28):** Der Server schickt `tokenGroup` (6) in `TowerRunResponse`
> (`TowerGameService.TokenGroup` öffentlich; Integrationstest
> `Run_NenntDieGruppengroesse_UndJedeTokenGruppeTraegtGenauDieWoerterIhrerTurmGruppe` mit 13 Wörtern, rote Probe: über
> den ganzen Lauf gemischt). Der Client gibt jeder Bedeutung ihre Gruppe (`TowerTarget.group`), `TokenPool.draw(asked)`
> zieht aus den ersten acht wartenden Wörtern der gefragten Gruppen und erst ohne solche von der Spitze; ein älterer
> Server ohne Feld → Verhalten wie bisher. Deckel: ab `MAX_LOOSE_WORDS` = 6 Wörtern auf dem Feld lässt ein Träger
> goldene Funken und 20 Punkte fallen (eigene Zeile „Goldfunken“ im Ergebnis, nur wenn es welche gab).
>
> **Messung** (Regeltest, fünf Seeds à 400 Abwürfe, 5 Türme, 40 Wörter, jedes passende Wort geht sofort an seinen
> Turm): aus den Gruppen **0,51**, von der Spitze **0,45**. Die Erwartung „≥ 1 von 2“ ist damit knapp erreicht, der
> Gewinn aus den Gruppen ist aber nur ~6 Punkte: eine Sechsergruppe trägt die Wörter von ein, zwei fragenden Türmen
> und vier, fünf, die gerade keiner braucht. Lässt der Spieler jedes zweite passende Wort liegen (die Reihenfolgen
> laufen auseinander), sind es 0,44 gegen 0,38 (Python-Nachbau). Mehr ginge nur mit kleineren Gruppen am Server –
> das verrät mehr von der Zuordnung und ist eine Anti-Cheat-Entscheidung, nicht Teil dieses Schritts. Den „Berg“
> verhindert vor allem der Deckel.

**Ist und Ursache:** Der Client weiß nicht, welches Wort zu welchem Turm passt (Anti-Cheat). Der Server schickt
die Wörter in Turm-Reihenfolge, nur innerhalb von Sechsergruppen gemischt (`TowerGameService.TokenGroup = 6`), und
der Client lässt zufällig aus den vordersten acht des Pools fallen (`Balance.DROP_WINDOW`). Mit der Zeit laufen die
beiden Reihenfolgen auseinander: richtig zugeordnete Wörter wandern ans Ende des Pools (`TokenPool.consume`),
während die Türme ihre Bedeutungen in der Ziel-Reihenfolge weiterdrehen (`RunSession.next_target`). Dazu fällt
jedes Wort eines Trägers, auch wenn schon zehn unbrauchbare herumliegen – so entstand der „Berg“.

**Soll:**

1. **Abwurf aus den Gruppen der gefragten Türme.** Gruppe eines Wortes = seine Stelle in der Server-Liste / 6,
   Gruppe einer Bedeutung = ihre Stelle in der Ziel-Liste / 6 – beide Listen kommen in derselben Gruppierung vom
   Server, das verrät nichts über die Sechsergruppe hinaus. `TokenPool.draw` bekommt die Menge der Gruppen, die
   die Türme gerade fragen, und zieht bevorzugt daraus; nur wenn dort nichts mehr liegt, aus der Spitze wie heute.
   Erwartung: ≥ 1 von 2 gefallenen Wörtern passt zu einem Turm (heute geschätzt deutlich weniger).
2. **Gruppengröße in den Vertrag.** Der Server schickt `tokenGroup` (heute 6) in `TowerRunResponse`, damit der
   Client die Zahl nicht fest verdrahtet. Additiv, ältere Server ohne das Feld → Client fällt auf heutiges
   Verhalten zurück. Server-Test: Wörter einer Gruppe sind genau die Bedeutungen derselben Gruppe.
3. **Deckel für herumliegende Wörter.** Liegen schon `Balance.MAX_LOOSE_WORDS` (Vorschlag 6) nicht eingelagerte
   Wörter auf dem Feld, lässt ein Träger kein Wort fallen, sondern goldene Funken + ein paar Punkte. So bleibt das
   Feld überschaubar, und der Spieler wird nicht mit Wörtern zugeschüttet, die er nicht verwenden kann.
4. Messung vorher/nachher als Regeltest in `tests/test_token_pool.gd`: simulierter Lauf (5 Türme, 40 Wörter,
   fester Seed), Anteil gefallener Wörter, die zu einem gerade fragenden Turm passen.

**Rote Probe:** Ein Test, der mit dem heutigen `draw` (Spitze statt Gruppe) unter der Schwelle bleibt – sonst trägt
er nichts (siehe CLAUDE.md, „Eine Zusicherung, die den Ausgangszustand prüft …“).

---

## Schritt 4 – Lager und gestaffelte Haltbarkeit

> **Gebaut und geprüft (2026-11-28):** `WordBook.Keep` (LOOSE 30 s / LAID 90 s / STORED 300 s, Blinken in den letzten 5 s
> für alle), Lager je Karte (`LevelDef.store_spot`: Lichtung 23/16,5, Flussfurt 12,5/22, Burgberg 8,5/24, Schlucht
> 16,5/25 – 7,5 von der Burg, mindestens 4,5 vom Weg) mit Bodenring, Zelt, Kisten, Sack und Fass, acht Plätze in zwei
> Spalten (1,2 links/rechts, 1,0 übereinander, damit die Schilder nicht überlappen; eingelagerte Wörter mit kleinerem,
> hellerem Schild). Ablegen im Radius 2,5 → eingelagert („einlagern“ am Knopf), sonst oder bei vollem Lager →
> abgelegt; ein herausgenommenes Wort gibt seinen Platz frei. Eingelagerte zählen nicht zum Deckel. Anzeige „Lager n/8“
> unter dem HUD. Regeltest `test_word_book.gd`, Smoke `_store` und je Karte `_check_store`; rote Proben je Regel.
> Nebenwirkung: Die Freifläche ums Lager verschiebt die zufällig gestreuten Bäume und Steine auf allen Karten (der
> Zufall läuft danach anders weiter) – die Karten sehen weiter jedes Mal gleich aus, aber anders als vorher.

**Ist:** Fallen gelassene Wörter verfallen nach 30 s (`Balance.TOKEN_LIFETIME`) und gehen zurück in den Pool;
vom Ritter abgelegte bleiben **für immer** (`WordBook.placed`).

**Soll (Wunsch des Vaters):** drei Klassen, jede hält länger als die vorige.

| Klasse | Wann | Haltbarkeit (Vorschlag) | Kennzeichen |
|---|---|---|---|
| liegen gelassen | ein Träger hat es fallen lassen, niemand hat es angefasst | 30 s (wie heute) | goldener Ring |
| abgelegt | der Ritter hat es aufgehoben und irgendwo abgelegt | 90 s | weißer Ring |
| eingelagert | der Ritter hat es im Lager abgelegt | 5 min (oder bis Laufende, s. Fragen) | steht im Lager, kein Ring |

- **Lager** je Karte: neues Feld `store_spot: Vector2` in `data/level_def.gd` (vier Karten-`.tres` nachtragen), nahe
  der Burg, nicht auf der Straße. `world/map_builder.gd` stellt dort Zelt, Kisten und Säcke aus dem Paket
  (`tent`, `crate_A_big`, `sack`, `barrel`) und einen Bodenring als Grenze. Radius `Balance.STORE_RADIUS` ≈ 2,5.
- Plätze im Lager: feste Raster-Plätze (Vorschlag 8), damit die Schilder sich nicht überdecken; ist das Lager voll,
  wird nur „abgelegt“.
- Ablegen im Lager-Radius → eingelagert, sonst abgelegt. Der Ablegen-Knopf heißt im Lager „Einlagern“
  (`ui/controls.gd`).
- `WordBook` bekommt statt `placed: bool` eine Klasse (`enum Keep { LOOSE, LAID, STORED }`) und die Lebenszeit je
  Klasse aus `Balance`. Blinken in den letzten 5 s gilt für alle Klassen. Verfall → `pool.give_back` wie heute.
- Ein abgelegtes Wort, das wieder aufgehoben wird, startet beim nächsten Ablegen mit voller Zeit seiner neuen Klasse.
- Wörter im Lager zählen **nicht** zum Deckel aus Schritt 3 – das Lager ist gerade der Ort, an dem man sammeln darf.
- Kleine Lager-Anzeige am Rand (Kiste mit Zahl „3/8“), damit der Spieler sieht, was er gesammelt hat.

**Tests:** Regeltest der Lebenszeiten je Klasse (verfällt nach 30/90/300 s, nicht vorher); `smoke_level.gd`:
Ablegen im Lager → eingelagert, außerhalb → abgelegt, volles Lager → abgelegt.

---

## Schritt 5 – Sichtbare Turm-Stufen: Pfeil → Stein → Feuerball

> **Gebaut und geprüft (2026-11-28):** Eine Turmart `data/tower.tres` mit vier Rängen (`TowerRank`, je eigene `.tres`):
> Holzturm (ab Stufe 1, Pfeile 1 Schaden alle 0,8 s) → Steinturm (Stufe 3 + 2 Wörter, Steine 2 Schaden im Bogen,
> 1,1 s) → Katapult (Stufe 5 + 5 Wörter, Feuerbälle 3 Schaden, 1,5 s, Mündungsfeuer) → Meister-Katapult (Stufe 8 +
> 10 Wörter, Feuerbälle mit 1 Punkt Flächenschaden im Radius 2, Glühring am Boden). Abschüsse zählen mit (5 = 1 Kraft,
> `Projectile.tower` trägt den Schützen), öffnen aber keinen Rang ohne Wörter. „Stark“ ist ganz entfallen. Rangwechsel:
> Modell getauscht, Staub und Gold, Banner mit dem Rangnamen, `level_up`-Klang; Turmschild in der Farbe des Rangs.
> Regeltests in `test_tower_level.gd` (Abschüsse, Mindestwörter, Rang aus Stufe, Geschosse je Rang), die
> Balance-Gegenprobe rechnet Abschüsse mit (ohne Wörter weiter trocken in Welle 2); Smoke `_tower_ranks` führt einen
> Turm durch alle vier Ränge, `_waves` prüft, dass jeder Abschuss dem schießenden Turm zählt; rote Proben je Regel.
> `fire_arrow.tres` bleibt für die Burg (Schritt 6).

**Ist:** Zwei Turmarten wechseln sich ab (`Catalog.TOWER_MIX`: Bolzenturm, Katapult). Ein Turm hat eine Stufe aus der
Kraft seiner Wörter (`core/tower_level.gd`, +1 Schaden je Stufe) und unabhängig davon „stark“ ab 30 Schuss oder fünf
Füllungen (`TowerAmmo.is_strong` → `strong_shot`). Das Modell ändert sich nie.

**Soll:** Ein Turm sieht man an, wie gut er ist, und er schießt mit jeder Rangstufe etwas Besseres.

- **Ränge** (sichtbar) über den bestehenden Stufen (Zahl):

  | Rang | ab Stufe (Vorschlag) | Modell | Geschoss |
  |---|---|---|---|
  | 1 Holzturm | 1 | `building_tower_A_blue` | Pfeile (`bolt.tres`) |
  | 2 Steinturm | 3 | `building_tower_B_blue` | Steine im Bogen (`boulder.tres`) |
  | 3 Katapult | 5 | `building_tower_catapult_blue` | Feuerbälle (`fire_boulder.tres`, ggf. größer/heller) |
  | 4 (optional) Meister | 8 | Katapult + Flagge/Glühring | Feuerbälle mit Flächenschaden |

  Das Katapult bleibt also, wie es der Vater gut fand – als Ziel, auf das ein Turm hinwächst. Alle Türme starten
  gleich (`TOWER_MIX` wird ein einzelner Turm mit Rang-Liste); `TowerKind` bekommt `ranks: Array[TowerRank]`
  (neue Ressource: ab Stufe, Modell, Maßstab, Geschoss, Mündungshöhe, Name für die Rückmeldung, Schussabstand).
- **Was die Stufe treibt – Wörter und Abschüsse.** Der Vater: „wie viel er abschießt und wie viele Vokabeln er
  gekriegt hat“. `TowerLevel` zählt neu auch Abschüsse: Kraft = Wortwert + `kills / Balance.KILLS_PER_POWER`
  (Vorschlag 5 Abschüsse = 1 Kraft). Damit die Leitlinie „Lernen ist der einzige Weg zu Fortschritt“ hält: Abschüsse
  allein tragen höchstens bis Rang 1→2 nicht weiter – jeder Rang verlangt zusätzlich eine Mindestzahl richtiger
  Wörter (Vorschlag Rang 2: 2 Wörter, Rang 3: 5, Rang 4: 10). Entscheidung für den Vater, s. Fragen.
- „Stark“ entfällt (`STRONG_AMMO`, `MASTER_REFILLS`, `strong_shot`, `strong_shot_name`, `became_strong`); der
  Rangaufstieg übernimmt seine Rolle in Rückmeldung (`level/feedback.gd`: „Der Turm wirft jetzt Steine!“) und
  Overlay (`ui/overlay.gd`: Stern → Rang-Symbol).
- **Rangwechsel als Moment:** Modell austauschen (`Towers` tauscht `tower.model`, gleiche Position), Staubwolke +
  Goldfunken (`world/fx.gd`), Klang `level_up.wav`, Banner „Steinturm!“. Die Zwischenstufen innerhalb eines Rangs
  bleiben die kleine Belohnung (+1 Schaden, Ring am Schild).
- Abschüsse zählen dem Turm, dessen Geschoss den letzten Treffer setzt (`Projectile` bekommt `tower: Tower`).

**Tests:** `tests/test_tower_level.gd` (Rang aus Stufe, Mindestwörter sperren den Rang, Abschüsse zählen, ohne
Wörter kein Rang 2), `tests/test_balance.gd` neu gerechnet (Rang 3 schießt langsamer, trifft härter),
`smoke_level.gd` (Rangwechsel tauscht das Modell, Geschoss-Art wechselt). Export-Fallstrick: neue
`@export`-Arrays mit Konstruktor vorbelegen, nicht mit Literal (siehe `tests/test_export_pitfalls.gd`).

---

## Schritt 6 – Die Burg als Turm

> **Gebaut und geprüft (2026-11-28):** Die Burg ist der letzte Eintrag in `Towers.all` (`Towers.castle`,
> `data/castle_tower.tres`): sie fragt wie jeder Turm nach einer Bedeutung, schießt ohne Munition (`TowerAmmo.unlimited`,
> nie „leer“, nie „knapp“, Schild zeigt ∞) und steigt mit doppelter Kraft je Stufe auf (`TowerLevel.factor`,
> `CASTLE_LEVEL_FACTOR` = 2). Ein falsches Wort zieht ihr den Wortwert vom Weg zur nächsten Stufe ab, nie unter die
> erreichte Stufe (`TowerLevel.lose`), Rückmeldung „−n Kraft“. Ränge ohne Modell (die Burg bleibt die Burg): Burg
> (Pfeile) → Feuerburg (Stufe 3 + 2 Wörter, Feuerpfeile) → Doppelte Feuerburg (Stufe 5 + 5 Wörter, zwei Feuerpfeile
> je Schuss, `TowerRank.volley`).
>
> **Server:** keine Änderung. `AssignAsync` bewertet über das versiegelte Item der Bedeutung und die Lauf-Zeile,
> `TowerSlots` ist nur Auskunft in der Antwort und wird vom Spiel nicht gelesen; ein sechster fragender Turm geht.
>
> **Abweichung vom Startwert:** 1 Schaden alle **2,0 s** (Reichweite 6), nicht 1,2 s. Gemessen (Regeltest
> `test_the_castle_alone_falls_early_and_does_not_carry_the_hero_further`, Modell zugunsten der Spieler): die Burg allein
> fällt in Welle 3, mit dem Ritter in Welle 7 – so spät wie der Ritter allein. Mit 1,2 s hielten beide eine Welle
> länger. „Burg + Ritter verlieren spätestens in Welle 3“ ist mit dem Ritter aus Schritt 2 nicht erreichbar, weil
> schon der Ritter allein (wie früher der Bolzen-Held) bis Welle 7 hält; die Burg macht einen Lauf ohne Wörter
> nicht länger. Smoke `_castle_tower`, `_castle_falls` (Burg schießt, fällt trotzdem spätestens in Welle 3, wenn der
> Ritter fern steht); rote Proben je Regel.
>
> **Nebenbei behoben:** Pfeile, die nach dem Laufende noch flogen, zählten weiter – das Ergebnis zeigte dann mehr Punkte
> als der gespeicherte Rekord (mit der dauerfeuernden Burg wurde das wahrscheinlich und fiel im Smoke-Lauf auf). Nach
> dem Ende verpuffen Treffer jetzt (`Level._on_hit`), Smoke-Fall in `_time_up`.

**Ist:** Die Burg ist nur Ziel (`Balance.CASTLE_LIVES`), sie schießt nicht.

**Soll:** Die Burg ist ein Turm, der nie ohne Pfeile dasteht, aber langsamer aufsteigt.

- Ein zusätzlicher `Tower` an `def.castle()` mit eigener Art `data/castle_tower.tres`: Pfeile, Reichweite ≈ 6,
  gemächlicher Takt. `TowerAmmo` bekommt `unlimited: bool` – die Burg verbraucht nichts, eine falsche Zuordnung
  kostet sie nichts an Munition (sie könnte stattdessen Wortwert verlieren – s. Fragen).
- Die Burg fragt wie jeder Turm nach einer Bedeutung, und ein richtiges Wort lässt sie aufsteigen – mit halbem
  Tempo (`TowerLevel` mit Faktor: `needed(level) × Balance.CASTLE_LEVEL_FACTOR`, Vorschlag 2). Sie bekommt eigene
  Ränge (Pfeile → Feuerpfeile → doppelte Feuerpfeile), ihr Modell bleibt die Burg.
- **Server prüfen:** der Server kennt `TowerSlots = 5`. Die Zuordnung läuft über das versiegelte Item der
  Bedeutung, nicht über einen Platz – ein sechster fragender Turm sollte ohne Server-Änderung gehen. Vor dem Bau
  am Code nachweisen (`TowerGameService.AssignAsync`), sonst Slots auf 6.
- **Balance-Gefahr:** unbegrenzte Munition darf die Leitlinie nicht aushebeln – ohne Wörter muss ein Lauf weiterhin
  kippen. Gegenprobe in `tests/test_balance.gd`: Burg + Ritter ohne Wörter verlieren spätestens in Welle 3;
  Burg-Schaden 1, Takt ≈ 1,2 s als Startwert.

**Tests:** Burg schießt ohne Munitionsabzug, falsche Zuordnung leert sie nicht, Aufstieg braucht doppelte Kraft,
Balance-Gegenprobe wie oben.

---

## Abschluss jeder Umsetzung

- `tests/run_tests.gd` (Regeltests) und die Smoke-Läufe headless grün; je neuer Regel eine rote Probe am richtigen
  Ort (`tests/rote_probe.sh`).
- Server-Teil (nur Schritt 3, ggf. 6): Integrationstest in `Pugling.Api.Tests`, volle Suite im Hintergrund
  (~15 min, kein zweiter `dotnet test` daneben).
- Vor der Handy-Runde `tests/smoke_export.sh` (spielt das exportierte Paket), `.godot/exported` vorher löschen.
- Handy-Runde gegen die Wegwerf-API; Befund und Zahlen hier nachtragen.
- [turm-spiel-ausbau-plan.md](turm-spiel-ausbau-plan.md) auf Etappe 5 verweisen lassen.

## Entscheidungen des Vaters (2026-11-28)

1. **Abschüsse und Stufe:** Abschüsse zählen mit, aber jeder Rang verlangt zusätzlich Mindest-Wörter
   (Rang 2: 2, Rang 3: 5, Rang 4: 10). Ohne Lernen kein Katapult.
2. **Lager:** eingelagert 5 min, abgelegt 90 s, liegen gelassen 30 s; das Lager hat 8 Plätze.
3. **Burg und falsche Wörter:** Ein falsches Wort an der Burg zieht ein Stück Fortschritt zur nächsten Stufe ab
   (nie unter die erreichte Stufe). Vorschlag für die Größe: der Wortwert der Bedeutung.
4. **Deckel fürs Feld:** Ab 6 losen Wörtern lässt ein Träger goldene Funken und ein paar Punkte fallen, kein Wort.
5. **Ritter:** nicht eigens gefragt – es gilt der Vorschlag: er schlägt den nächsten Gegner in Reichweite, der
   Spieler steuert durch Hinlaufen.

## Am Gerät prüfen (Handy-Runde nach Etappe 5)

Headless geprüft ist alles oben; nicht ohne Bildschirm und Daumen zu sehen ist:

1. **Ende-Knopf:** Tür-Symbol oben rechts neben dem Zahnrad erkennbar? Rückfrage gut lesbar, „Ja“ beendet die App
   wirklich (auf Android `get_tree().quit()`), die Zurück-Taste öffnet/schließt die Rückfrage.
2. **Schwert:** Wirken die Schläge (Clip, Funken, Schwertklang) und dreht sich der Ritter zum Gegner? Fühlt sich
   1,6 s zwischen zwei Schlägen zu träge an? (Bewusst langsam, siehe Schritt 2 – sonst hält der Ritter allein.)
3. **Wörter:** Passen gefühlt mehr gefallene Wörter zu den Türmen? Bleibt das Feld mit dem Deckel (6 Wörter, dann
   Goldfunken) übersichtlich, und versteht das Kind die Funken?
4. **Lager:** Zelt, Kisten und Ring an jeder Karte gut sichtbar und nicht im Weg? Lassen sich die acht Schilder im
   Lager lesen, ohne dass sie sich überdecken? Knopf „einlagern“, Anzeige „Lager n/8“, Blinken vor dem Verfall.
5. **Turm-Ränge:** Modellwechsel Holz → Stein → Katapult → Meister mit Staub, Gold, Banner und Klang; Steine im Bogen,
   Feuerbälle, Glühring; Schildfarbe je Rang.
6. **Burg als Turm:** Schild über der Burg (Bedeutung, ∞) gut platziert? Geben-Knopf an der Burg erreichbar, Feuerpfeile
   und Doppelschuss sichtbar, Rückmeldung „−n Kraft“ bei falschem Wort.
7. **Balance im echten Lauf:** Kippt ein Lauf ohne Wörter weiterhin früh (Ritter + Burg)? Wie schnell kommen die Ränge
   mit Wörtern (Steinturm braucht Stufe 3 und 2 Wörter)?
8. **Karten:** Die Freifläche ums Lager hat die Bäume und Steine aller Karten neu gestreut – sehen die Karten noch gut
   aus, ist nichts Wichtiges zugestellt?

## Handy-Runde 2026-11-28 und was daraus wurde

Zwei Läufe auf der Lichtung gegen den Heimnetz-Server (Welle 11 und 8, Burg gefallen). Befund des Vaters und Umbau
(Branch `turmspiel-gdscript`, alle Regeltests, Level-/Screens-Smoke und Export-Smoke grün):

1. **„Nur vier Türme und die Burg, es sollten fünf sein.“** Lichtung hatte 3, Schlucht 4 Turmplätze, der Server legt
   aber 5 Türme an (`TowerGameService.TowerSlots`). Beide Karten haben jetzt 5 Plätze plus Burg; der Level-Smoke
   verlangt je Karte mindestens fünf. Burgberg (6) und Flussfurt (5) unverändert.
2. **„Ein Berg Wörter, die ich nirgends einsetzen konnte.“** Der Heimnetz-Server (main) schickt `tokenGroup` noch nicht;
   das Spiel ließ dann Wörter von vorn aus der Schlange fallen statt aus den Gruppen, nach denen die Türme fragen.
   Da der Server schon immer in Sechsergruppen mischt, nimmt das Spiel ohne Angabe jetzt 6 an
   (`Balance.DEFAULT_TOKEN_GROUP`). Sind alle Wörter des Laufs draußen, lässt ein Träger Goldfunken statt nichts.
3. **„Der Ritter schlägt nur alle paar Sekunden, ewig hinter dem Monster her.“** Das Schwert ist ersetzt durch eine
   Armbrust (CC0, KayKit-Rogue – ein Bogen ist in den Paketen nicht drin) wie in Brawl Stars: der rechte Daumen setzt
   frei auf, zieht in die Richtung (Ziellinie am Boden), Loslassen schießt; kurzes Tippen zielt auf das nächste
   Skelett, Leertaste am PC ebenso. **Drei Schüsse** (Balken unter dem Ritter), je einer lädt in 1,6 s nach, Abstand
   mindestens 0,22 s. Bolzen fliegen gerade 9 Felder weit, 2 Schaden. 1,5 s Nachladen ließ den perfekt zielenden
   Ritter im Balance-Modell eine Welle länger halten als das Schwert, 1,6 s hält die Regel „allein fällt die Burg bis
   Welle 7“.

Am Gerät noch zu sehen: Liegt der Zielstick gut unter dem rechten Daumen neben „geben“/„ablegen“? Trifft man laufende
Skelette, oder braucht das Tippen-Zielen einen Vorhalt? Sieht die Armbrust in der Hand richtig aus (Griff aus dem
Rogue-Modell übernommen, nur headless geprüft)?

## Zweite Handy-Runde 2026-11-28 (abends)

Befund des Vaters und Umbau (Regeltests 93/93, Level-, Screens- und Export-Smoke grün; das Handy-Log der Runde war
nicht lesbar, weil adb die Freigabe verlor):

1. **Wieder viele unbrauchbare Wörter.** Bei 12 Wörtern im Lauf gibt es nur zwei Sechsergruppen, und sechs fragende
   Türme fragen aus beiden – die Gruppenregel filtert dann nichts. Der Wortvorrat merkt sich jetzt jedes im Lauf
   richtig zugeordnete Paar: so ein Wort fällt bevorzugt, wenn sein Turm fragt, und gar nicht, solange noch andere
   Wörter fallen können und keiner danach fragt (`TokenPool.draw`, zwei Regeltests mit roter Probe).
2. **Zielstick ganz nach rechts.** Die rechte untere Ecke (330 px) gehört dem Zielstick; „geben“/„ablegen“ stehen links
   daneben.
3. **Lange Vokabeltexte.** Auf dem Feld steht die Kurzform (ohne Klammern, nur die erste Bedeutung, höchstens 16 Zeichen);
   die volle Bedeutung zeigt nur der Turm, an dem der Held steht (`Overlay.short_label`).
4. **Bäume und Steine im Feld** sind weg; nur Türme, Burg, Berge und das Lager blocken (Smoke-Prüfung je Karte). Der Wald
   jenseits des Randes bleibt.
5. **Schuss sichtbarer:** Der Ritter hebt die Armbrust, solange der Daumen zielt (Clip `1H_Ranged_Aiming`), und schaut in
   Zielrichtung; Bolzen und Turmpfeile sind das Pfeil-Modell aus dem Paket und fliegen mit der Spitze voran. Über jedem
   Treffer des Helden steht die Schadenszahl, golden bei einem Fernschuss.
6. **Skelette sacken zusammen** (Clip `Death_C_Skeletons`) und versinken danach im Boden.
7. **Sound:** `tools/sfx.py` neu – gezupfte Saiten, Glocken, Hörner, Trommel, Raumhall statt Rechteck-Piepen; neu sind
   `crossbow` (Schuss des Helden, lauter als die Türme) und `hit` (Treffer des Helden). Nicht selbst angehört – am Handy prüfen.
8. **Gezielt mehr Schaden, Fernschuss am meisten** (`HeroShot`): Tippen 1, gezielt 2, +1 je 3 Felder Flug (bis 5).
   Das Balance-Modell schießt aus mittlerer Entfernung (3 Schaden) und hielt damit bei 1,6 s Nachladen bis Welle 9;
   mit **2,0 s** fällt die Burg ohne Wörter in Welle 8 – eine Welle später als mit dem Schwert, bewusst als Preis fürs
   gute Zielen. Wenn sich 2,0 s zu träge anfühlt, ist das der Regler.

## Wort per Zielen übergeben (Idee des Vaters, 2026-11-28 abends)

Mit einem Wort in der Hand führt die Ziellinie zu einem fragenden Turm (Burg eingeschlossen), wenn sie höchstens
1,6 Felder an ihm vorbeiläuft und er höchstens 9 Felder weit steht: Linie, Stick und Turmschild werden golden, im
Stick-Knopf steht das Wort, Loslassen wirft das Buch an den Turm und der Server bewertet wie beim Geben-Knopf. Steht
ein Skelett auf der Linie vor dem Turm, ist es ein Schuss – so wird kein Wort aus Versehen verschenkt (`AimLine`).
Neu für beide Fälle: zurück in die Mitte ziehen und loslassen bricht ab (vorher war das ein Auto-Schuss). Der
Geben-Knopf bleibt als Rückfall. Geprüft: Regeltests 100/100 (Linie, Abbrechen), Smoke-Szenario `_throw_word` mit
echten Gesten, rote Proben für Wurf und Abbrechen; am Gerät offen: trifft man die Türme bequem, ist 1,6 zu eng/zu weit?
