---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Vorlesename Warteschlange]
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
- **2026-12-02** — ausformuliert, gegrillt (Defekt, autonom nach Freigabe 1: der Abschnitt „Was zu tun ist“ trägt die eine Reparatur), geschätzt (XS, frontend, keine Migration) und in-arbeit (Nachtlauf Spur b, Sprint 2).
- **2026-12-02** — abgenommen (Nachtlauf Spur b, Sprint 2): `Warteschlange.test.tsx` „gibt dem Link einen Vorlesenamen mit Trennern“ (exakter Name); Mutante `.join(", ")` → `.join(" ")` (Warteschlange.tsx:82) → rot. Im Rollengang an der Kopie: „Unit 1 · Wörter Part B – London attractions, Englisch · + 16 Karten fällig · …“. Frontend-Re-Review ohne Fund ab 🟡.
- **2026-12-10** — Nachschau (Nachtlauf d, Retro Sprint 1): `Warteschlange.tsx:161–163` setzt `aria-label` mit „, “; `Warteschlange.test.tsx:126` prüft den genauen Namen, M1 zeigt den Wächter dazu – kein Befund.
