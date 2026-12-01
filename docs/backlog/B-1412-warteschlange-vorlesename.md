---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Vorlesename Warteschlange]
status: idee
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
wartet_auf: ""
---

# B-1412 · Der Vorlesename einer Warteschlangen-Zeile klebt Wörter zusammen

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (B-220, 🟡 4), wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`frontend/src/sohn/Warteschlange.tsx`, Komponente `Eintrag`: der zugängliche Name des `Link` entsteht aus dem Text der
Kinder ohne Trenner, etwa „Wörter 1Englisch · heute sonst −20 Münzen“. Der Pfad-Knoten (`SohnHome.tsx`, `Knoten`) baut
dafür ein `aria-label`, mit „, “ verbunden.

## Was zu tun ist

Ein `aria-label` am `Link` aus Titel, Details und Preis bzw. „freiwillig“, mit „, “ verbunden (sichtbare Beschriftung vorn,
WCAG *Label in Name*). Rot-Probe: `getByRole("link", { name: "Wörter 1, Englisch · heute, sonst −20 Münzen" })`.

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b; Lauf nach Zähler > 5 beendet).
