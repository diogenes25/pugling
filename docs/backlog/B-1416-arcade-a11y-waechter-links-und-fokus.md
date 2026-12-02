---
tags: [typ/story, status/idee, bereich/frontend, bereich/qualitaet, rolle/student]
aliases: [A11y-Wächter Arcade-Links, Fokusrahmen-Wächter]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md#retrospektive
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1416 · Ein Vitest-Wächter für Arcade-Links ohne Vorlesenamen und Fokus ohne Rahmen

Retro-Vorschlag aus Sprint 1 des Nachtlaufs Spur b (B-220): zwei der vier Frontend-Funde (B-1411 Fokusrahmen, B-1412
Vorlesename) standen am Nachbarn derselben Seite schon richtig (`Knoten` in `sohn/SohnHome.tsx`, `.pfad-knoten` in
`index.css`). Ein Wächter könnte das mechanisch halten.

## Idee

Ein Vitest-Wächter (Muster `src/lib/datum.test.ts`, das Quelltexte liest), der in `src/sohn/**/*.tsx` jedes `<Link` ohne
`aria-label` und in `src/index.css` jede Regel `…:focus-visible` ohne `outline` meldet, mit begründeter Ausnahmeliste.

## Offene Punkte

1. **Erst messen:** wie viele Stellen träfe das heute? Ein Link mit sprechendem Textinhalt braucht kein `aria-label`; der
   Wächter darf nicht zur Pflicht für jeden Link werden. Entschieden ist nur, ihn **nicht** scharf zu stellen, bevor das
   gemessen ist.

## Verlauf

- **2026-12-02** — angelegt stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) als `idee` (Retro-Vorschlag Sprint 1, Spur b; die Checkliste dazu landet die
  Orchestrierung nach dem Merge in `frontend/CLAUDE.md`).
