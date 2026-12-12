---
tags: [typ/story, status/idee, bereich/frontend, rolle/vater]
aliases: [Frühe Rückgabe: Kasten fällt bei Wiederholung über geladenen Daten]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1745 · Frühe Rückgabe: scheitert ein Nachladen, verschwindet der Kasten beim „Erneut laden“

Fund des Reviews zu B-369 (🟢 3). An Stellen mit früher Rückgabe (`if (!inhaltBereit(x)) return <LadenOderAusfall …/>`) hält der
Kasten nur bei der **ersten** Ladung. Scheitert ein `reload` über schon geladenen Daten, ersetzt der Kasten die ganze Fläche; beim
Klick auf „Erneut laden“ gilt `inhaltBereit` wieder (Daten da, kein Fehler), die Fläche kehrt zurück, der Kasten verschwindet, der
Fokus fällt auf `<body>`.

Spürbar vor allem in `VaterKind.tsx` (`child` lädt nach dem Speichern neu; ein Fehlschlag nimmt die Formulare aus dem DOM). Weitere
Stellen: `VaterPlanDetail.tsx`, `PlanPositions.tsx` (Report), `ExerciseFeedbackPanel.tsx`, `VaterLernstand.tsx` (5).
Kein Rückschritt gegenüber vorher (dort ohne Knopf) – B-369 AK 1 spricht nur von der ersten Ladung.

## Verlauf

- **2026-12-12** — angelegt aus dem `frontend-reviewer` zu [B-369](B-369-lesefehler-in-ternaer-form.md) im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md));
  nicht nachgebaut, nicht in B-369 gezogen (andere Form als die Liste der Story).
