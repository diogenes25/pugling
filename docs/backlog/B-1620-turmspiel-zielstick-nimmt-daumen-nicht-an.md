---
tags: [typ/story, status/geschaetzt, bereich/turmspiel, rolle/student]
aliases: [Zielstick bleibt unten rechts]
status: geschaetzt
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
