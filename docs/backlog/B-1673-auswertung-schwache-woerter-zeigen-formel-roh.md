---
tags: [typ/story, status/idee, bereich/frontend, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1673 · Die schwachen Wörter der Auswertung zeigen eine Formel roh

`frontend/src/vater/VaterAuswertung.tsx:444-445` setzt `w.front`/`w.back` als Zeichenkette; eine Mathe-Karte stünde dort
als LaTeX. Dieselbe Reparatur wie im Lernstand (B-1480-Review, Nachtlauf c 2026-12-10) und im Positionsbericht (B-1670):
`MathText`. Nicht im Sprint mitgenommen: die Seite braucht einen eigenen Komponententest mit mehreren gefälschten Abrufen,
und das Sprint-Ziel (Lernstand, Rückmeldungen, Positionsbericht) hält ohne sie.

## Verlauf

- **2026-12-10** — angelegt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)), 🟡-Nebenfund des
  `frontend-reviewer` zu Sprint 1, außerhalb des Diffs (ohne Zählung).
