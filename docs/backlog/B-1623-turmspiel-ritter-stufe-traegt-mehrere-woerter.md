---
tags: [typ/story, status/geschaetzt, bereich/turmspiel, rolle/student]
aliases: [Ritter trägt mehrere Wörter]
status: geschaetzt
prio: P2
art: Wunsch
groesse: L
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1623 · Turmspiel: Der Ritter steigt durch Abschüsse auf und trägt mehrere Wörter

## User Story

Als Kind möchte ich, dass mein Ritter durch eigene Abschüsse im Lauf aufsteigt und dann mehrere Wörter zugleich
tragen kann, damit sich Zielen lohnt und ich weniger hin- und herlaufen muss. Trage ich mehrere, gehe ich zum Turm und
wähle dort aus, welches Wort er bekommt.

## Ist-Stand am Code

- Der Ritter trägt genau **ein** Wort (`game/heroes/hero.gd:10`, `carry` `:61`); Aufheben eines zweiten legt das
  erste ab (`game/level/level.gd:447-458`, B-822).
- Mit Wort in der Hand wirft der Zielstick es auf einen Turm, wenn die Ziellinie ihn trifft (`level.gd:310-334`);
  der Knopf „geben“ erscheint neben einem fragenden Turm (`level.gd:435-444`).
- Ablegen/Einlagern: `_lay_down` (`level.gd:463-476`) legt *das* getragene Wort ab.
- Eine Ritter-Stufe gibt es schon, aber **dauerhaft aus Trophäen** (`game/core/hero_level.gd`): sie verkürzt das
  Nachladen und erhöht den Schaden.
- Eigene Abschüsse zählt `tally.hero_kill()` (`level.gd:390-391`); Punkte je Gegner stehen in der `.tres`
  (Skelett 10, Läufer 15, Krieger 30, Schild 45, Heiler 60, Boss 300).
- Der Server bewertet ein Wort je Aufruf (`_session.assign`, `level.gd:495`); `_busy` sperrt währenddessen.

## Entscheidungen des Vaters (2026-12-10)

1. Die neue Stufe gilt **je Lauf**: jeder Lauf beginnt bei 1 (ein Wort). Die Trophäen-Stufe bleibt daneben für
   Nachladen/Schaden. *Kosten:* zwei Stufen am Ritter – die neue heißt im Spiel „Tragkraft“ bzw. zeigt Bücher, damit
   sie nicht mit der Trophäen-Stufe verwechselt wird.
2. Punkte bringen **nur die eigenen Abschüsse** des Ritters (Punktwert des Gegners). *Kosten:* keine.
3. Stufe = Zahl der tragbaren Wörter, **höchstens 4**. *Kosten:* keine.
4. Volle Hand und ein weiteres Wort aufheben: das **älteste** wird an der Stelle abgelegt (wie heute). *Kosten:* keine.
5. Trägt er **mehr als ein Wort**, wirft der Zielstick keine Wörter mehr – er muss zum Turm gehen; dort erscheint die
   Auswahl der getragenen Wörter. Mit einem Wort bleibt alles wie heute. *Kosten:* neue Auswahl-UI.
6. **Schwellen:** Stufe 2 ab **50**, Stufe 3 ab **200**, Stufe 4 ab **500** Abschuss-Punkten im Lauf.
   *Grund:* Vorschlag übernommen; Stufe 2 kommt etwa in Welle 1–2, Stufe 4 erst nach einigen Wellen.
   *Kosten:* Werte in `Balance`, beim Handy-Test nachjustieren.
7. **Ablegen mit mehreren Wörtern:** dieselbe Auswahl wie am Turm – ein Tipp legt genau dieses Wort ab bzw. lagert es
   ein. *Grund:* eine Bedienregel für alles, was ein Wort aus der Hand gibt. *Kosten:* Auswahl einmal bauen, zweimal nutzen.
8. Die Stufe bleibt **rein im Spiel**; Server-Lauf, Abrechnung und Rekord kennen sie nicht. *Kosten:* keine;
   kein Vertrag, keine Migration.

## Akzeptanzkriterien

1. Stufe 2/3/4 ab 50/200/500 eigenen Abschuss-Punkten; Turm- und Burgabschüsse zählen nicht.
2. Stufe und Weg zur nächsten sind am Ritter sichtbar (Bücher-Leiste o. ä.); ein Aufstieg wird angezeigt (Banner/Klang).
3. Über dem Kopf schwebt je getragenem Wort ein Buch.
4. Volle Hand + Aufheben legt das älteste Wort an der Stelle ab.
5. Mit mehr als einem Wort wirft der Zielstick nichts; am fragenden Turm erscheint die Auswahl; ein Tipp gibt genau
   dieses Wort ab, die übrigen bleiben in der Hand. Falsch zugewiesen verhält sich wie heute.
6. Ablegen und Einlagern nutzen dieselbe Auswahl.
7. Mit genau einem Wort ist alles wie heute (Werfen, „geben“, „ablegen“) – Regression im Smoke.
8. Regeltests für Schwellen und Tragkraft (reine Klasse, nicht `LevelFeedback` laden); Level-Smoke: zwei Wörter tragen,
   am Turm eines auswählen, eines ablegen.

## Schätzung

- **Größe L**, nur Spiel: `hero.gd` (Liste statt eines Worts), neue reine Klasse für die Lauf-Stufe in `core/`, `level.gd`
  (Aufheben, Geben, Ablegen, Werfen), `controls.gd` (Auswahl), `overlay.gd` (Bücher, Stufe). Keine Migration, kein Vertrag.
- **Risiken:** (a) `hero.carried` wird an vielen Stellen gelesen (Overlay, Zielstick-Knauf, `aimed_tower`) – alle Leser
  finden (`grep carried`); (b) `_busy` und das Buchen des Worts nach der Server-Antwort müssen das *gewählte* Wort
  treffen, nicht das erste; (c) beim Laufende getragene Wörter zurück in den Pool (heute eines); (d) die Auswahl
  überdeckt den Zielstick – Knopf-Zonen aus B-1620 beachten.
- **Angriffsplan:** nach B-1620 und B-1621. 1. Lauf-Stufe als reine Klasse + Regeltests. 2. Ritter trägt eine Liste,
  Verhalten mit einem Wort unverändert (Smoke grün halten). 3. Aufheben mit voller Hand. 4. Auswahl am Turm und beim
  Ablegen. 5. Anzeige. 6. Export-Smoke, APK.
- **Testweg:** Regeltests, `smoke_level` (neue Szenarien), `smoke_export.sh`; Rollengang = Handy-/Emulator-Runde, in der
  Stufe 2 erreicht und zwei Wörter am Turm ausgewählt werden.

## Verlauf

- **2026-12-10** — angelegt; Entscheidungen 1–5 vom Vater im Chat.
- **2026-12-10** — `ausformuliert` → `gegrillt` → `geschaetzt`: Der Vater hat die Vorschläge zu den offenen Punkten
  übernommen (Entscheidungen 6–8); Sprint 203.
