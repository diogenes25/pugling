---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [Vorbereitungs-Auswahl zeigt die gebundene Arbeit]
status: abgenommen
prio: P2
art: Defekt
groesse: S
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
- **2026-12-13** — gebaut auf Anweisung des Nutzers („Ja, B-1860 bauen“, nach B-1694 Entscheidung 7). Damit sind die
  Stufen ausformuliert bis geschätzt übersprungen: Die Funde lagen mit dem Reparaturvorschlag schon vor, Größe S, nur
  Frontend, keine Migration. `PlanPositions.tsx` lädt die Arbeiten jetzt ohne Statusfilter und reicht nur die des
  Plan-Kindes weiter. Eine gebundene Arbeit, die nicht mehr geplant ist, nennt ihren Zustand in der Option, etwa
  „(geschrieben)“ (🟢 aus dem Re-Review).
  Belege je Fall in `PlanPositionsVorbereitung.test.tsx`:
  - Fund 1, kein Statusfilter → `:132`, G1 rot.
  - Fund 1, gebundene geschriebene Arbeit ist gewählt → `:153`, G3 rot.
  - Zustand in der Option → `:153`, G4 rot.
  - Fund 2, keine Arbeit eines anderen Kindes → `:166`, G2 rot.
  - Mutanten gemessen an `a0489378 + Arbeitsbaum geändert`: G1–G3 um 14:17, G4 direkt danach (vor der E2E um 14:19), alle rot, Grundlinie grün.
  - Vitest gesamt 180 Dateien / 2132 Tests grün (vor G4), `tsc -b` sauber.
  - Re-Review `frontend-reviewer`: freigegeben, keine 🔴/🟡. Zwei 🟢 behoben (Zustand an der Option, Kommentar). Offen bleibt
    ein 🟢 ohne Zählung: Werden es über 500 Arbeiten, fallen künftige aus der aufsteigend sortierten Seite. Das ist Jahre
    entfernt und nicht gebaut.
- **2026-12-13** — E2E 1 bestanden, Kopie-Gang siehe B-1694. **abgenommen.**
