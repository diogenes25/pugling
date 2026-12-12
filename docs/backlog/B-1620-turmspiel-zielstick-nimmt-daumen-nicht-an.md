---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Zielstick bleibt unten rechts]
status: abgenommen
prio: P1
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: Chat mit dem Vater, 2026-12-10 (Turmspiel-Wünsche)
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1620 · Turmspiel: Der Zielstick nimmt den rechten Daumen manchmal nicht an

## User Story

Als Kind möchte ich den rechten Daumen **irgendwo** auf die rechte Seite setzen und von dort ziehen, damit der
Ritter genau dorthin schießt, wohin ich ziehe – egal, wo der Daumen gelandet ist.

## Beobachtung des Vaters

Manchmal stimmt der Schuss nicht. Was er dann sieht (Antwort 2026-12-10): **der Ring bleibt unten rechts stehen**,
statt unter dem Daumen zu erscheinen.

## Ist-Stand am Code

Der Mittelpunkt ist schon heute der Aufsetzpunkt (`game/ui/aim_stick.gd:45-47`, `center = touch.position`). Der Ring
bleibt am festen Hinweis-Platz (`game/ui/overlay.gd` `aim_hint`, `screen.x - AIM_CORNER/2`), wenn der Stick den
Finger **gar nicht annimmt**. Drei Wege, auf denen das passiert:

1. **Knopf-Zonen:** `game/ui/controls.gd:196-200` sperrt jeden Punkt in „geben“, „verbessern“, „ablegen“, Pause und
   der Aufheb-Liste, jeweils um 8 px vergrößert. „geben“/„ablegen“ stehen direkt links neben der Ecke des Zielsticks
   (`controls.gd:208-210`) und erscheinen, sobald der Ritter ein Wort trägt – genau dann landet der Daumen leicht auf ihnen.
2. **Niemandsland:** Der Laufstick nimmt Finger bis 45 % der Breite (`game/ui/touch_stick.gd:9`), der Zielstick erst ab
   50 % (`aim_stick.gd:12`). Ein Daumen dazwischen gehört keinem.
3. **Hängender Finger:** Der Stick nimmt einen neuen Finger nur bei `_finger < 0` (`aim_stick.gd:45`). Geht ein
   Loslassen verloren (`level.gd:224-226` wirft Ereignisse während Pause/Ende weg; Android bricht Berührungen bei
   Systemgesten ab), bleibt `_finger` belegt und jeder weitere Daumen wird ignoriert, bis zur nächsten Pause.

Welcher Weg beim Vater zuschlägt, ist **nicht gemessen** – nichts protokolliert einen abgewiesenen Finger.

## Die echte Lücke

Ein abgewiesener Daumen ist für das Kind unsichtbar: kein Ring, kein Schuss, kein Hinweis.

## Entscheidungen (2026-12-10, Vorschläge vom Vater übernommen)

1. **Alle drei Wege werden geschlossen**, nicht nur der wahrscheinlichste. *Grund:* Welcher zuschlägt, ist ungemessen;
   jeder einzelne erzeugt dasselbe Symptom. *Kosten:* drei kleine Änderungen statt einer, je ein Regeltest.
2. **Knopf-Zonen:** Die 8-px-Vergrößerung in `covers` entfällt; „geben/ablegen/verbessern“ rücken um eine Knopfbreite
   weiter nach links, weg von der Zielecke. *Grund:* Die Knöpfe erscheinen genau, wenn der Daumen am meisten zielt.
   *Kosten:* Layout-Änderung, Smoke `smoke_screens`/`smoke_level` prüfen, ob die Knöpfe noch erreichbar sind.
3. **Grenze:** Beide Sticks teilen sich eine Grenze bei 50 % (Laufstick `LEFT_SHARE` 0,5). *Kosten:* keine.
4. **Hängender Finger:** Setzt rechts ein neuer Finger auf, während der Stick einen alten hält, übernimmt der neue
   (der alte wird ohne Schuss verworfen). *Grund:* Ein Kind hat rechts nur einen Daumen; ein zweites Aufsetzen heißt,
   der erste ist weg. *Kosten:* Ein echter Zweifinger-Griff rechts verliert den ersten Zielvorgang – im Spiel kein Fall.
5. **Log:** Jeder abgewiesene Finger landet mit Grund im Spiel-Log (`Log.line`). *Kosten:* keine.
6. **Schräge Schüsse** (Kameraneigung, `level.gd:264`) sind **nicht Teil dieser Story** – vom Vater nicht bemängelt.
   Zeigt die Handy-Runde Abweichungen, wird daraus eine eigene Story.

## Akzeptanzkriterien

1. Ein Daumen, der ab der Bildschirmmitte aufsetzt und auf keinem **sichtbaren** Knopf liegt, startet immer den
   Zielstick; der Ring erscheint unter ihm.
2. Zwischen Lauf- und Zielstick gibt es keinen Streifen, der keinem gehört.
3. Ein verlorenes Loslassen sperrt den Stick nicht: Ein neuer Finger rechts übernimmt.
4. Das Spiel-Log nennt jeden abgewiesenen Finger mit Grund (Knopf / Zone / belegt).
5. Regeltests in `game/tests/test_aim_stick.gd` für alle drei Wege; je Fall eine rote Probe, die genau diesen Weg
   zurücknimmt und den Fall (nicht einen anderen) rot macht.

## Schätzung

- **Größe S**, nur Spiel (`game/ui/aim_stick.gd`, `touch_stick.gd`, `controls.gd`), keine Migration, kein Vertrag.
- **Risiken:** (a) verschobene Knöpfe überdecken den Laufstick-Bereich nicht, aber das Banner/HUD – im Smoke prüfen;
  (b) „neuer Finger übernimmt“ darf den linken Stick nicht stehlen – Test mit gleichzeitigem linkem Finger.
- **Angriffsplan:** 1. Log für abgewiesene Finger. 2. Regeltests rot schreiben (drei Wege). 3. Grenze, Übernahme,
  Knopf-Zonen beheben. 4. Layout im Smoke prüfen. 5. APK bauen.
- **Testweg:** Regeltests (`run_tests.gd`, ~8 s), `smoke_level` und `smoke_screens`, `tests/smoke_export.sh`;
  Rollengang = Handy-Runde (Vater) oder Emulator `pl-test` per adb-Wischgesten auf den drei Wegen.

## Verlauf

- **2026-12-10** — angelegt nach Code-Sichtung; Symptom vom Vater bestätigt („Ring bleibt unten rechts“).
- **2026-12-10** — `ausformuliert` → `gegrillt` → `geschaetzt`: Der Vater hat alle Vorschläge als Antwort übernommen
  (Entscheidungen 1–6); Sprint 203.
- **2026-12-10** — `in-arbeit` → `abgenommen` (Sprint 203). Commits `88280147` (Bau), `4d460be3` (Review-Fixes:
  abgebrochener Finger feuert nicht, Laufstick nimmt keinen Finger auf einem Knopf).
  AK 1 → `test_a_thumb_just_beside_a_button_aims`, `test_a_touch_on_a_button_never_aims`; Probe `grow(8)` → rot.
  AK 2 → `test_every_point_across_the_screen_belongs_to_exactly_one_stick`; Probe `LEFT_SHARE` verschoben → rot.
  AK 3 → `test_a_new_finger_on_the_right_takes_over_a_hanging_one`, `…_leaves_the_walking_thumb_alone`,
  `test_a_canceled_touch_fires_nothing_and_frees_the_stick`; Proben Übernahme raus / `canceled` raus → rot.
  AK 4 → `test_a_turned_away_finger_names_its_reason`; Probe „Knopf“→„Taste“ → rot. Knopfzone links:
  `test_a_tap_on_a_button_in_the_left_half_does_not_walk`, Probe → rot; Knopf-Lage
  `test_the_bottom_buttons_leave_one_button_width_free_beside_the_aim_corner`, Probe → rot. Alle 7 Proben in
  `game/tests/rote_probe.sh`.
  Regeltests 148/0 (`run_tests.gd`), `smoke_level` 0 Abweichungen und 0 Engine-Fehler, `smoke_screens` 0,
  `smoke_writing` 0, `tests/smoke_export.sh` grün (alle drei exit 0) auf `8e1bb81f`. Reviewer: **frischer
  Review-Agent über den Diff** (reine Spieländerung, kein `pugling-reviewer`); seine Funde sind in `4d460be3` behoben,
  Rest als B-1625–B-1628 bzw. in B-1624 notiert.
  **Rollengang** im Emulator `pl-test` (1080×2400) gegen eine Wegwerf-API (:5281, Kopie von
  `pugling.db.bak-auto-20261210-121849`): Wischer knapp rechts der Mitte (x 1240/2400), oben rechts und in der
  Zielecke zeigen Ring und Ziellinie unter dem Finger; Tipp auf Pause und Aufheben-Liste loggt
  `zielstick … Knopf`. Nicht am Gerät: die Übernahme durch einen zweiten Finger (`adb input` kann kein Multitouch) –
  nur Regeltest; bleibt für die nächste Handy-Runde mit dem Vater. Befund: Knöpfe ragen bei 1600 Breite in die linke
  Hälfte → [B-1625](B-1625-turmspiel-knoepfe-ragen-in-die-linke-haelfte.md) (Frage).
- **2026-12-12** (Nachtlauf d, Nachschau Retro Sprint 240) — Behauptung Regeltests 148/0 gegen 515597ff nachgerechnet (150/0 = 148 + 2 aus B-1622); die 7 Proben stehen in rote_probe.sh:97-103; Behauptung smoke_screens 0 war ohne Engine-Zählung – 1 verdeckter Fehler, aber aus den Skins (Etappe 4), nicht aus B-1620 → kein Entgangen.
