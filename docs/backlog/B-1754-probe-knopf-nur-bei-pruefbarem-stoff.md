---
tags: [typ/story, status/idee, bereich/klassenarbeit, rolle/student]
aliases: [Probe-Knopf nur bei prüfbarem Stoff]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-12-c.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1754 · Der Probe-Knopf erscheint nur, wenn der Server etwas abfragen kann

Die Klassenarbeits-Karte zeigt „Probeklausur schreiben“, sobald das Bündel Übungen hat (`stand.exerciseCount > 0`,
`frontend/src/sohn/KlassenarbeitKarte.tsx`). Ob darunter eine **prüfbare** Karte ist, entscheidet aber erst der Start
(`ProbeService.CandidatesAsync`: getippte Stufe, keine Mengen-Wertung). Eine Arbeit nur mit Aufsätzen oder
Selbsteinschätzungs-Übungen zeigt den Knopf also, und der Klick endet im Satz „In dieser Klassenarbeit gibt es nichts, was
sich als Probe abfragen lässt.“ – kein Absturz, aber eine Tür ins Leere.

Gefunden im Frontend-Review von B-1751 (2026-12-12, Fund 1). Bewusst aus Sprint 1 der Spur c herausgelassen: das Sprint-Ziel
(das Kind kann an der Karte eine Probe schreiben) gilt ohne ihn, und die saubere Lösung ist API-First – der Server sagt die
Zahl prüfbarer Karten mit (etwa als Feld an `ClassTestReadinessResponse` oder in der `…/probes`-Übersicht), der Knopf hängt
daran. Das kostet je Kartenaufruf die Kandidatensuche über das Bündel; vor dem Bau messen (Muster B-1610).

## Verlauf

- **2026-12-12** — angelegt aus dem Frontend-Review von B-1751 (Nachtlauf Spur c); bis dahin fängt die Probe-Seite den
  Code `no_checkable_content` mit einem eigenen Satz ab.
