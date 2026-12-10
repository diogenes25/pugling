---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Tipp-Knopf Kosten und Fokus]
status: idee
prio: P3
art: Aufräumen
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: B-1543
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: "Merge der Spur a vom 2026-12-09 (SohnPractice.tsx)"
---

# B-1600 · Tipp-Knopf: Kosten vorher nennen, Fokus nach einem Fehlschlag zurück

Abgetrennt aus [B-1543](B-1543-tipp-und-formel-feinschliff-frontend.md) (Punkte 1 und 2), weil `SohnPractice.tsx` im
Nachtlauf vom 2026-12-09 im Revier der Spur a lag.

1. Der Tipp-Knopf nennt die Kosten erst nach dem Abruf (`SohnPractice.tsx`, `practice.hintCost`). AK 8 von B-223 verlangt
   genau das; ein `aria-describedby` mit `practice.hintCost` würde sie vorher nennen.
2. Scheitert der Abruf, fällt der Fokus auf `<body>` (der Knopf war `disabled`). Im `catch` den Fokus zurücksetzen.

## Verlauf

- **2026-12-09** — abgetrennt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)); nach dem Merge der
  Spur a am Code prüfen.
