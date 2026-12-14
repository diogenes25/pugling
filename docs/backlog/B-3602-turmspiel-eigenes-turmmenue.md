---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Turmmenü, Turm betreten]
status: abgenommen
prio: P2
art: Wunsch
groesse: M
wo: game
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-14 (Handy-Runde, Build 9a3696a3)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
unverifiziert: false
---

# B-3602 · Turmspiel: Die Turm-Funktionen wandern in ein eigenes Turmmenü

## Wunsch des Vaters (2026-12-14, nach der Handy-Runde)

Der Hauptbildschirm ist überladen. Steht der Ritter an einem Turm, erscheinen links Reichweite, Schnellfüller,
Doppelpfeil, „Ziel: erster" und weitere Knöpfe (die Turm-Shop-Liste und der Zielmodus-Knopf, `game/ui/controls.gd`
`_shop_panel`, `_mode`). Das sind gute Funktionen, aber sie gehören in ein eigenes Feld: **Geht der Ritter zu einem
Turm, öffnet sich ein Turmmenü** („in den Turm hineingehen"). Dort kann er den Turm verbessern, das Wort ablegen
und die Turm-Einstellungen wählen. Der Hauptbildschirm bleibt frei.

## Offene Punkte (beantwortet, siehe Entscheidungen)

1. Öffnet das Menü von selbst beim Herantreten oder erst per Tipp auf den Turm / einen „Hinein"-Knopf?
2. Läuft das Spiel im Menü weiter (Gefahr) oder steht es wie bei der Schreibmaske (`open_upgrade`)?
3. Was bleibt auf dem Hauptbildschirm: „geben" und die Pflicht-Wörter, weil sie im Fluss des Zielens liegen?
4. Wie schließt man es: Knopf, Tipp daneben, Android-Zurück (`toggle_pause`-Muster)?
5. Zielstick und Laufstick (B-1620/B-1625): das Menü darf keine Daumenzone verdecken.

## Entscheidungen (2026-12-14, Empfehlung vom Vater übernommen: „Ja, so machen“)

1. **Öffnen per Tipp** auf einen Knopf „Turm“ (oben links, wo vorher die Ausbau-Liste stand), nicht von selbst.
   *Grund:* Ein Menü, das beim Vorbeilaufen aufspringt, hielte das Spiel mitten im Lauf an. *Kosten:* ein Tipp mehr.
   Ein Tipp auf den Turm selbst in der Spielwelt entfällt: er kollidiert mit dem Tipp-Schuss des Zielsticks rechts.
2. **Das Spiel steht still**, solange das Menü offen ist (wie die Pause und die Schreibmaske, `_paused`).
   *Kosten:* keine Zeit zum Ausbauen unter Druck – gewollt.
3. **Auf dem Hauptbildschirm bleiben** „geben“ und die Zeilen für mehrere Wörter (Wahl je Wort, B-1623). Ins Menü
   wandern Ausbauten, Zielmodus, „Verbessern“ und „ablegen“. Das einzelne „ablegen“ steht nur am Turm im Menü,
   sonst weiter auf dem Hauptbildschirm.
4. **Schließen:** „Zurück“, Tipp neben das Panel, Android-Zurück-Taste (`toggle_pause` schließt zuerst das Menü).
5. **Daumenzonen:** Das Menü deckt den ganzen Bildschirm ab; solange es offen ist, nimmt keiner der Sticks einen Finger.

## Verlauf

- **2026-12-14** — `idee` → `abgenommen` in einer Sitzung (Wunsch des Vaters, Handy-Runde auf Build `9a3696a3`).
  Bau `52288ede`: `game/ui/controls.gd` (Menü-Panel, „Turm“-Knopf), `game/level/level.gd` (`open_tower_menu`,
  `close_tower_menu`), `game/tests/smoke_level.gd` (Szenario `_tower_menu`, vorhandene Ausbau-/Ziel-/Verbessern-Prüfungen
  auf das Menü umgestellt). Regeltests 207/0, `smoke_level` 0 Abweichungen. **Rollengang:** Der Vater hat Build
  `52288ede` auf dem Xiaomi-Handy gespielt: „Läuft super“.
  **Nicht gemessen:** `smoke_screens`, `smoke_writing` und `tests/smoke_export.sh` sind für diesen Bau nicht gelaufen,
  und für das Szenario gibt es keine rote Probe in `rote_probe.sh` – nachzuholen vor der nächsten APK-Runde.
