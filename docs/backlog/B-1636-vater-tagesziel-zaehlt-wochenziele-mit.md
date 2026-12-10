---
tags: [typ/story, status/idee, bereich/supervisor, rolle/supervisor]
aliases: []
status: idee
prio: P2
art: Defekt
groesse: ""
wo: beides
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1636 · Vater-Startseite: „Tagesziel 0 von 15“ zählt die Wochenziele mit

**Beobachtet** am 2026-12-10 an der DB-Kopie: Für Friedrich steht auf der Vater-Startseite „Tagesziel 0 von 15“, in
seiner Sohn-App zur selben Zeit „Ziele heute 0 / 11“ und „Ziele diese Woche 0 / 4“. Theodor: Vater „0 von 15“.

Ursache: `VaterDashboard.tsx:187` beschriftet `goalsTotal` aus `supervisor/children/daily-overview` als „Tagesziel“.
`goalsTotal` zählt aber alle Ziele des Tages, auch die Wochenziele (`student/children/3/today`: `goalsTotal` 15,
`rewardGoalsTotal` 11, `rewardCadence` Daily). Vater und Sohn sehen damit für denselben Tag verschiedene Zahlen, und
der Vater hält die Tageslast für größer, als sie ist. Dieselbe Klasse Fehler hat B-612 für die Sohn-Startseite behoben
(der Server liefert die Zahl, der Client rechnet nicht).

Offen für die Verfeinerung: zeigt der Vater wie der Sohn „heute n/m · Woche n/m“, oder nur die Tagesziele? Und gilt
`c.goalsTotal === 0 → „kein Tagesziel“` (`:156`) dann noch für ein Kind mit nur Wochenzielen?

## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10, Rollengang Vater/Sohn an der DB-Kopie).
