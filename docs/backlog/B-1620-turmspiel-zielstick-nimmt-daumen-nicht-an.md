---
tags: [typ/story, status/ausformuliert, bereich/turmspiel, rolle/student]
aliases: [Zielstick bleibt unten rechts]
status: ausformuliert
prio: P1
art: Defekt
groesse: ""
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

## Akzeptanzkriterien (Entwurf)

1. Ein Daumen, der rechts der Bildschirmmitte aufsetzt und auf keinem **sichtbaren** Knopf liegt, startet immer den
   Zielstick; der Ring erscheint unter ihm.
2. Kein Streifen zwischen Lauf- und Zielstick gehört niemandem.
3. Ein verlorenes Loslassen sperrt den Stick nicht: Ein neuer Finger übernimmt, wenn der alte keine Ereignisse mehr
   schickt (oder jedes Aufsetzen setzt neu an).
4. Das Spiel-Log nennt jeden abgewiesenen Finger mit Grund (Knopf / Zone / belegt).
5. Regeltests am `AimStick` für alle drei Wege (je eine rote Probe, die genau den Weg zurücknimmt).

## Offene Punkte

- Sollen die Knöpfe „geben/ablegen“ weiter von der Zielecke weg, oder reicht es, die 8-px-Vergrößerung zu streichen?
- Schräge Schüsse: Die Bildschirmrichtung geht 1:1 auf den Boden (`level.gd:264`), ohne Kameraneigung. Vom Vater nicht
  bemängelt – mitnehmen oder eigene Story?

## Verlauf

- **2026-12-10** — angelegt nach Code-Sichtung; Symptom vom Vater bestätigt („Ring bleibt unten rechts“).
