---
tags: [typ/story, status/ausformuliert, bereich/turmspiel, rolle/student]
aliases: [Ritter trägt mehrere Wörter]
status: ausformuliert
prio: P2
art: Wunsch
groesse: ""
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
- Eine Ritter-Stufe gibt es schon, aber **dauerhaft aus Trophäen** (`game/core/hero_level.gd`): sie verkürzt das
  Nachladen und erhöht den Schaden.
- Eigene Abschüsse zählt `tally.hero_kill()` (`level.gd:390-391`); Punkte je Gegner stehen in der `.tres`
  (Skelett 10, Läufer 15, Krieger 30, Schild 45, Heiler 60, Boss 300).

## Entscheidungen des Vaters (2026-12-10)

1. Die neue Stufe gilt **je Lauf**: jeder Lauf beginnt bei 1 (ein Wort). Die Trophäen-Stufe bleibt daneben für
   Nachladen/Schaden.
2. Punkte bringen **nur die eigenen Abschüsse** des Ritters.
3. Stufe = Zahl der tragbaren Wörter, **höchstens 4**.
4. Volle Hand und ein weiteres Wort aufheben: das **älteste** wird an der Stelle abgelegt (wie heute).
5. Trägt er **mehr als ein Wort**, wirft der Zielstick keine Wörter mehr – er muss zum Turm gehen; dort erscheint die
   Auswahl der getragenen Wörter. Mit einem Wort bleibt alles wie heute.

## Akzeptanzkriterien (Entwurf)

1. Stufe 2 ab 50 Abschuss-Punkten (Wert des Vaters); die Schwellen für 3 und 4 steigen.
2. Die Stufe und der Weg zur nächsten sind im HUD am Ritter sichtbar; ein Aufstieg wird angezeigt (Klang/Banner).
3. Über dem Kopf schwebt je getragenem Wort ein Buch.
4. Am fragenden Turm erscheint eine Auswahl der getragenen Wörter; ein Tipp gibt genau dieses Wort ab, die übrigen
   bleiben in der Hand. Falsch zugewiesen verhält sich wie heute.
5. Ablegen und Einlagern bieten dieselbe Auswahl (oder legen ein gewähltes Wort ab).
6. Regeltests für Stufen-Schwellen und Tragkraft; Level-Smoke: zwei Wörter tragen, am Turm eines auswählen.

## Offene Punkte

- Schwellen für Stufe 3 und 4 – Vorschlag 200 und 500 Punkte. (Zum Maß: Welle 1 hat 5 Skelette und 4 Träger.)
- Ablegen mit mehreren Wörtern: Auswahl wie am Turm, oder „alle ablegen“?
- Zählt der Server-Lauf (Abrechnung, Rekord) die Ritter-Stufe mit, oder bleibt sie rein im Spiel? Vorschlag: rein im
  Spiel.

## Verlauf

- **2026-12-10** — angelegt; Entscheidungen 1–5 vom Vater im Chat.
