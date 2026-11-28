---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Bildschirme gestalten]
status: idee
prio: P2
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28; Anspruch des Vaters im selben Gespräch: professionelles Handling und hochwertiges Design"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1045 · Turmspiel: Anmeldung, Wörterliste und Ergebnis sehen aus wie Godot-Standard

Die Startseite ist gestaltet (Burg, Ritter, Symbole, farbige Knöpfe). Die drei anderen Bildschirme sind es nicht:
grauer Hintergrund, dunkelgraue Standard-Knöpfe über die ganze Breite, reiner Text. Am meisten fällt das beim
**Ergebnis** auf – dem Moment, in dem das Kind seine Belohnung sieht: Punkte, Trophäen und „Neuer Rekord!“ stehen
als Textzeilen untereinander, ohne Symbol, ohne Animation, ohne Zählen der Punkte.

**Am Code:** Alle drei bauen auf `Page` (`game/screens/page.gd`, ein `ScrollContainer` mit `add_text`/`add_action`);
die Bausteine der Startseite (`ui/ui_kit.gd`, `ui/chip.gd`, `ui/icon.gd`, `screens/home_stage.gd`) nutzen sie nicht.

**Wunsch:** Ergebnis zuerst (Sterne/Trophäen einzeln einblenden, Punkte hochzählen, Fortschritt zur nächsten
Trophäen-Stufe und zur Spiel-Truhe als Balken), dann Wörterliste (siehe auch B-1048), zuletzt die Anmeldung.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
