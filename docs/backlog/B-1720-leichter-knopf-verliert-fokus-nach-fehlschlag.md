---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: [Leichter-Knopf Fokus nach Fehlschlag]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1600]
wartet_auf: ""
---

# B-1720 · „Mach's mir leichter“ und „Nächster Schritt“ verlieren nach einem Fehlschlag den Fokus

Fund der Nachschau im Nachtlauf Spur c vom 2026-12-11 (🟢, am Code bestätigt): `frontend/src/sohn/SohnPractice.tsx:729-736`
– beide Knöpfe tragen `disabled={action.busy}`. Scheitert `api.easier`/`api.step` (`:395`, etwa `cannot_ease` oder ein
Netzfehler), steht der Fehler nur im Toast (`:403-404`), der Knopf bleibt, der Fokus ist während der Sperre auf `<body>`
gefallen und kommt nicht zurück. B-1600 hat dasselbe nur für den Tipp-Knopf gelöst (`fokusNachFehlschlag`, `:432-440`); sein
Grep deckte nur „Tipp“ ab.

Vorbild für die Reparatur: `fokusNachFehlschlag` je Knopf (oder ein gemeinsamer Ziel-Ref), Fokus nur, wenn er wirklich auf
`<body>` liegt.

## Verlauf

- **2026-12-11** — angelegt aus der Nachschau von B-1600 im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-11-c.md)).
