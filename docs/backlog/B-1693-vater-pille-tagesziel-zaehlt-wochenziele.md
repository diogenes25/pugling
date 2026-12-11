---
tags: [typ/story, status/idee, bereich/supervisor, rolle/supervisor]
aliases: [Pille Tagesziel gegen Ziele-Zeile]
status: idee
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1636]
wartet_auf: ""
---

# B-1693 · Die Pille „Tagesziel“ auf der Vater-Startseite zählt die Wochenziele mit

Fund aus der Nachschau von Sprint 204 (`pugling-reviewer`, 🟢), am Code bestätigt: `VaterDashboard.tsx:156-159`
entscheidet die Pille über `c.goalsTotal` und `c.dutyDone`, beide samt Wochenzielen. Seit B-1636 steht darunter
„Ziele heute n/m · Woche n/m“.

- Drei Tagesziele erfüllt, ein Wochenziel offen: Zeile „Ziele heute 3/3 · Woche 0/1“, Pille „dran“ bzw. „offen“
  statt „✓ Tagesziel geschafft“.
- Nur Wochenziele: die Pille sagt nie „kein Tagesziel“.

Die Logik der Pille ist älter; B-1636 hat den Widerspruch sichtbar gemacht. Zu entscheiden beim Ausformulieren: Pille
aus `dailyGoalsTotal`/`dailyGoalsMet` ableiten oder die Pille umbenennen. Achtung: `erfolg` (Hervorhebung, B-377
Entscheidung 8) hängt ebenfalls an `dutyDone`.

## Verlauf

- **2026-12-11** — angelegt aus der Nachschau (PM-Sitzung 2026-12-11).
