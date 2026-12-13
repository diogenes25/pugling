---
tags: [typ/story, status/idee, bereich/frontend, rolle/vater]
aliases: [Vorbereitungs-Auswahl zeigt die gebundene Arbeit]
status: idee
prio: P2
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-h.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1860 · Die Auswahl „Vorbereitung auf …“ zeigt eine gebundene, nicht mehr geplante Arbeit als „keine“

Gefunden im `frontend-reviewer` von Sprint 280 (B-1694, Spur h, [Protokoll](../pm-sitzung-2026-12-13-h.md)).
Der Lauf endete an diesen beiden Funden: der Fünfer-Zähler stand bereits auf 5, sie wurden **nicht** behoben.
B-1694 bleibt `in-arbeit`, bis diese Story gebaut ist.

**Fund 1 (🟡, am Code bestätigt):** `PlanPositions.tsx` lädt die Arbeiten des Kindes mit
`api.classTests(childId, { status: "Planned", take: 500 })`. Die Regel in `vorbereitungsAuswahl`, die gebundene
Arbeit zu behalten, greift deshalb nur, solange sie `Planned` ist. Ist sie benotet (`Written`) oder abgesagt, fehlt
ihre Option. Das `<select value={id}>` zeigt dann die erste Option „keine – Pflicht ohne Ende“, während die Zeile
„Pflicht bis …“ trägt. Das betrifft auch die Positionen, die `ClassTestPrepService` beim Start selbst bindet. Wählt
der Vater „keine“, um zu lösen, feuert kein `onChange`, weil die Option schon angezeigt wird.
Vorschlag: ohne Statusfilter laden (die Statusregel steht schon im Client), oder eine eigene Option für eine gebundene
Id ohne Treffer. Dazu ein Komponententest: der Mock liefert die gebundene Arbeit nicht, und es gilt
`select.value === "<id>"`.

**Fund 2 (🟡):** Die Arbeiten tragen ihr Kind nicht an der Zeile (Regel B-170, `frontend/CLAUDE.md`). `useAsync`
behält `data` beim Wechsel von Plan A (Kind 1) zu Plan B (Kind 2). Im Ladefenster bietet das Formular deshalb Arbeiten
von Kind 1 an, und der Server antwortet mit `400 validation_error`. Vorschlag: nur
`arbeiten.data.filter(k => k.childId === plan.childId)` weitergeben, dazu ein Test für den Kindwechsel.

**🟢 (ohne Zählung):** Die Liste lädt nur beim Wechsel des Kindes neu. Eine Arbeit, die in einem anderen Tab angelegt
wird, erscheint erst nach dem Neuladen der Seite.

## Verlauf

- **2026-12-13** — angelegt aus dem `frontend-reviewer` von Sprint 280 (Spur h). Fund 1 ist am Code gelesen und
  bestätigt (`PlanPositions.tsx:101-104` gegen `:247-249`), nicht im Browser nachgestellt.
