---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmmenü, Turm betreten]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: game
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-14 (Handy-Runde, Build 9a3696a3)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
unverifiziert: true
---

# B-3602 · Turmspiel: Die Turm-Funktionen wandern in ein eigenes Turmmenü

## Wunsch des Vaters (2026-12-14, nach der Handy-Runde)

Der Hauptbildschirm ist überladen. Steht der Ritter an einem Turm, erscheinen links Reichweite, Schnellfüller,
Doppelpfeil, „Ziel: erster" und weitere Knöpfe (die Turm-Shop-Liste und der Zielmodus-Knopf, `game/ui/controls.gd`
`_shop_panel`, `_mode`). Das sind gute Funktionen, aber sie gehören in ein eigenes Feld: **Geht der Ritter zu einem
Turm, öffnet sich ein Turmmenü** („in den Turm hineingehen"). Dort kann er den Turm verbessern, das Wort ablegen
und die Turm-Einstellungen wählen. Der Hauptbildschirm bleibt frei.

## Offene Punkte (für das Grillen)

1. Öffnet das Menü von selbst beim Herantreten oder erst per Tipp auf den Turm / einen „Hinein"-Knopf?
2. Läuft das Spiel im Menü weiter (Gefahr) oder steht es wie bei der Schreibmaske (`open_upgrade`)?
3. Was bleibt auf dem Hauptbildschirm: „geben" und die Pflicht-Wörter, weil sie im Fluss des Zielens liegen?
4. Wie schließt man es: Knopf, Tipp daneben, Android-Zurück (`toggle_pause`-Muster)?
5. Zielstick und Laufstick (B-1620/B-1625): das Menü darf keine Daumenzone verdecken.
