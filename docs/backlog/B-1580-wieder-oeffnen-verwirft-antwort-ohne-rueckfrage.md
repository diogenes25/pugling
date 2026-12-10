---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor]
aliases: [Antwort beim Wiederöffnen]
status: idee
prio: P3
art: Frage
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-b.md
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: soll „Wieder öffnen“ an einer beantworteten Meldung vorher nachfragen?"
---

# B-1580 · „Wieder öffnen“ verwirft die Antwort ans Kind ohne Rückfrage

Seit B-586 kann der Vater eine erledigte Meldung mit einer Antwort ans Kind versehen. „Wieder öffnen“ verwirft diese
Antwort (Server: `ExerciseFeedbackService.SetStatus`, `!done` leert `ReplyText`/`RepliedAt`/`RepliedByAdultId`/
`ReplySeenAt`), und das Vater-Web fragt vorher nicht nach. Das entspricht Entscheidung 3 von B-586 (eine Antwort gehört zu
einer erledigten Meldung), ist für den Vater aber sichtbar: ein Klick, und der geschriebene Satz ist weg – auch einer,
den das Kind schon gelesen hat.

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (2026-12-09), bewusst nicht im Sprint geändert: es ist eine
Verhaltensfrage, keine Reparatur (pm-loop Step 5).

**Frage an den Vater:** Soll „Wieder öffnen“ an einer beantworteten Meldung eine Rückfrage zeigen („Deine Antwort an
das Kind wird verworfen“) – oder soll die Antwort beim Wiederöffnen stehen bleiben?

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf Spur b, Review-Fund zu B-586, [pm-sitzung-2026-12-09-b](../pm-sitzung-2026-12-09-b.md)).
