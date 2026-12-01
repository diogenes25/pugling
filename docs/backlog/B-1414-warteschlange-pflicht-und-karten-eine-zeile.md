---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Pflicht und Karten einer Position in einer Zeile]
status: idee
prio: P2
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1414 · Pflicht und fällige Karten derselben Position: eine Zeile oder zwei?

Risiko 1 aus der Schätzung von [B-220](B-220-learning-queue-im-sohn-dashboard.md), im Nachtlauf Spur b gebaut **wie
Entscheidung 3 es sagt** (zwei Einträge) und vom `frontend-reviewer` als 🟡 2 gemeldet. Laut B-220 ist die Darstellung
„mit dem Nutzer bei der Bestätigung zu klären“ – darum eine Frage, keine Reparatur.

## Ist-Stand am Code

`backend/Pugling.Api/Services/Student/ChildQueueService.cs` legt je Position mit offener Pflicht einen `duty`-Eintrag
(mit Preis) und, wenn Karten fällig sind, einen `cards`-Eintrag (Preis 0, `duty = true`) an. In „Heute“ steht die Pflicht
oben (Preis), die Karten derselben Position unten (ohne Preis); beide tragen denselben Titel und führen in denselben Weg.
Die Kartenzeile zeigt weder Preis noch „freiwillig“ und liest sich wie eine zweite, unbeschriftete Aufgabe.

## Offene Punkte

1. Soll der Server Pflicht und Karten einer Position zu **einem** Eintrag zusammenführen (Pflicht mit Kartenzahl), oder
   bleiben es zwei Einträge? *Empfehlung:* zusammenführen auf dem Server – der Client bleibt reiner Darsteller, und die
   Reihenfolge nach dem Preis trägt je Position genau eine Zeile. Überfällige Karten einer Pflicht-Position bräuchten dann
   eine Regel (Zeile unter „überfällig“ mit Preis, oder Pflicht unter „heute“ mit dem Hinweis „Karten überfällig“).

## Verlauf

- **2026-12-03** — angelegt (Review-Fund zu B-220, Nachtlauf Spur b): Entscheidung des Nutzers nötig.
