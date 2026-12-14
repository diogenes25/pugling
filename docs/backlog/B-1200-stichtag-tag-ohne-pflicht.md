---
tags: [typ/story, status/verworfen, bereich/lehrplan, rolle/supervisor, rolle/student]
aliases: [Stichtag-Tag ohne Pflicht, leerer Tagesplan am Stichtag]
status: verworfen
prio: P2
art: Frage
wo: backend
quelle: pm-sitzung-2026-11-29-a
unverifiziert: false
grund: "entschieden 2026-12-14: der Stichtag-Tag bleibt pflichtfrei"
ersetzt_durch: []
---

# B-1200 · Soll der Stichtag-Tag selbst schon eine Pflicht tragen?

Gefunden beim Bau von [B-737](B-737-reset-zum-stichtag.md) (Nachtlauf A, 2026-11-29). Das Verhalten ist für Vater und Sohn sichtbar. Darum
steht hier eine Frage und keine Reparatur.

## Ist-Stand (gebaut mit B-737)

- Der Stichtag löscht alle Lehrpläne des Kindes und schaltet den Planer scharf. Nach B-1039 (Entscheidung 1: „sofort, Plan neu“) wird
  der heutige Plan sofort gemacht (`DailyPlanner.SwitchedToEnforcedAsync`).
- Ohne Positionen ist dieser Plan leer („Kein aktiver Lehrplan mit Positionen – der Plan bleibt leer.“) und eingefroren. Nach B-1036 AK 3
  schuldet ein scharfer Plan ohne Aufgaben nichts: keine Pflicht, kein Malus, die Serie bleibt stehen.
- Legt der Vater am Stichtag gleich neue Pläne an, gilt deren Pflicht erst ab dem nächsten Lerntag. Die Vater-Maske sagt das vor dem
  Stichtag („Heute gilt danach keine Pflicht mehr …“).

## Frage an den Vater

Soll der Stichtag-Tag pflichtfrei bleiben (heutiges Verhalten, einfach: der Tag des Umbaus ist frei)? Oder soll ein leerer scharfer Plan
neu gemacht werden, sobald am selben Tag die erste Position entsteht? Das zweite hieße, das Einfrieren für genau diesen Fall aufzuheben.

## Entscheidungen

1. **Der Tag des Stichtags bleibt pflichtfrei** (heutiges Verhalten). Begründung: Der Vater baut am Stichtag um; ein Tag, der
   mittendrin Pflichten bekäme, würde das Kind für etwas abrechnen, das es nicht kennt. Ein leerer scharfer Plan bleibt eingefroren
   (B-1036 AK 3). Kosten: wer am Stichtag neue Pläne anlegt, lässt das Kind einen Tag ohne Druck – bewusst, die Vater-Maske sagt es.

## Verlauf

- **2026-11-29** — angelegt (Nachtlauf A) beim Bau von B-737; das Verhalten ist im Sitzungslog und in der Maske benannt.
- **2026-12-14** — Entscheidung: Stichtag-Tag bleibt pflichtfrei, nichts zu bauen → `verworfen` (Ziel, kein Scheitern). Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
