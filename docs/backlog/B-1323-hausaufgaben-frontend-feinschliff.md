---
tags: [typ/story, status/idee, bereich/training, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Hausaufgaben-Frontend Feinschliff]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1323 · Hausaufgaben-Frontend: die 🟢 aus den beiden Reviews

Die 🟢-Hinweise des `frontend-reviewer` zu [B-1322](B-1322-hausaufgaben-frontend-review-funde.md), ohne Zählung zurückgestellt
(Freigabe 10). Pfade relativ zu `frontend/src/`.

## Ist-Stand am Code

1. `sohn/HausaufgabenKarte.tsx`: Wer das letzte Foto mit ✕ entfernt, verliert den Tastaturfokus an `<body>`.
2. `vater/VaterHausaufgaben.tsx`: Nach „Löschen“ verschwindet die Zeile samt ihrer Meldung, und es gibt keine Meldung auf
   Listenebene.
3. `vater/VaterHausaufgaben.tsx`: Jeder Wechsel weg vom Reiter und zurück holt alle Fotos neu (der Preis von B-1322 Fund 2).
4. Aus dem ersten Review: `AbgabeFoto` setzt beim Wechsel der Deps nicht zurück. „10 MB“ ist hart kodiert und nicht aus dem
   Vertrag. Die Payloads sind untypisiert (B-24). Ein Ladefehler eines Fotos bietet keinen Retry.

## Akzeptanzkriterien

1. Je Punkt ein Fix mit Test oder eine begründete Streichung. *Rot, wenn* der Satz oben weiter zutrifft.

## Verlauf

- **2026-12-02** — angelegt aus dem Re-Review von B-1322 (Nachtlauf, eigener Sprint).
