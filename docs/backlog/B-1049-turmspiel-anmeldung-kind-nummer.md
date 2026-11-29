---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Turmspiel-Anmeldung]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Emulator-Runde 2026-11-28, Wechsel von Friedrich zu Theodor in den Einstellungen"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1049 · Turmspiel: beim Kindwechsel wird die Nummer angehängt, und das Kind tippt eine „Kind-Nr.“

Beim Wechsel des Kindes in den Einstellungen tippt man das Feld „Kind-Nr.“ an und dann eine Ziffer. Die Ziffer wird
an die alte gehängt: aus 3 und der getippten 1 wurde 31. Die Anmeldung scheiterte mit „PIN falsch oder Anmeldung
abgelaufen.“ – die PIN war richtig, das Kind 31 gibt es nicht. Erst „C“ leert das Feld.

Darüber hinaus muss ein Kind seine **Nummer** kennen (Friedrich 3, Theodor 1); einen Namen sieht es erst nach der
Anmeldung.

**Am Code:** `LoginScreen` (`game/screens/login.gd`) mit eigener Zifferntastatur; die Fehlermeldung kommt aus
`Api._problem` (401).

**Richtung:** Antippen eines gefüllten Felds ersetzt den Inhalt; nach einer Anmeldung die Kinder dieses Geräts als
Namens-Knöpfe merken; die Meldung so fassen, dass sie auch eine falsche Kind-Nummer abdeckt.

## Verlauf

- **2026-11-28** — Idee aufgenommen aus der Emulator-Runde.
