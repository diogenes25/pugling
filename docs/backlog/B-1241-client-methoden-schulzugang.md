---
tags: [typ/story, status/idee, bereich/hausaufgaben, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: "pugling-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1241 · Pugling.Client: Methoden für Schulzugang und Schul-Hausaufgaben

[B-654](B-654-webuntis-connector-backend.md) hat vier Endpunkte unter `supervisor/children/{childId}/school-account` (GET/PUT/DELETE)
und `…/school-homework` angelegt, aber keine Methoden in `backend/Pugling.Client/SupervisorApi.cs`. `backend/CLAUDE.md`
verlangt je neuem Endpunkt eine einzeilige Client-Methode. [B-656](B-656-ki-creator-uebung-aus-hausaufgabe.md) (KI-Creator:
Übung aus Hausaufgabe) wird mindestens den Hausaufgaben-Abruf brauchen – spätestens dort nachziehen, oder bewusst
festhalten, dass Agenten den Zugang nicht pflegen.

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
