---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Fokusrahmen Warteschlange]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: 2026-12-10
wartet_auf: ""
---

# B-1411 · Die Zeilen der Warteschlange zeigen keinen sichtbaren Tastaturfokus

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (B-220, 🟡 3), wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`frontend/src/index.css`, Regel `a.queue-eintrag:hover, a.queue-eintrag:focus-visible`: der Fokus hebt nur den Hintergrund
von 4 % auf 9 % Weiß. Es gibt keine globale `:focus-visible`-Regel; `.pfad-knoten` und `.btn` tragen
`outline: 2px solid var(--ink)`. Ohne das verfehlt die Zeile WCAG 2.4.7.

## Was zu tun ist

`a.queue-eintrag:focus-visible { outline: 2px solid var(--ink); outline-offset: 2px; }`. Prüfweg: Rollengang mit der
Tab-Taste auf der Startseite.

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b; Lauf nach Zähler > 5 beendet).
- **2026-12-02** — ausformuliert, gegrillt (Defekt, autonom nach Freigabe 1: der Abschnitt „Was zu tun ist“ trägt die eine Reparatur), geschätzt (XS, frontend, keine Migration) und in-arbeit (Nachtlauf Spur b, Sprint 2).
- **2026-12-02** — abgenommen (Nachtlauf Spur b, Sprint 2): Rollengang an der Kopie: per Tab-Taste auf der Queue-Zeile `:focus-visible` = true, Rahmen `solid 2px rgb(234, 240, 255)` (gemessen per `getComputedStyle`). Kein Komponententest (happy-dom kennt `:focus-visible` nicht) – der Beleg ist die Messung im Browser. Frontend-Re-Review ohne Fund ab 🟡.
- **2026-12-10** — Nachschau (Nachtlauf d, Retro Sprint 1): `index.css:956–957` trägt die Rahmen-Regel für `a.queue-eintrag:focus-visible`; ihr Entfernen macht den neuen Wächter rot (M2) – kein Befund.
