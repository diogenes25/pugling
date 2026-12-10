---
tags: [typ/story, status/idee, bereich/training, rolle/supervisor]
aliases: [Antwort beim Wiederöffnen]
status: idee
prio: P2
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-b.md
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Rückfrage vor „Wieder öffnen“? Und darf ein anderer Betreuer eine gelesene Antwort über das Wiederöffnen ersetzen?"
---

# B-1580 · „Wieder öffnen“ verwirft die Antwort ans Kind ohne Rückfrage

Seit B-586 kann der Vater eine erledigte Meldung mit einer Antwort ans Kind versehen. „Wieder öffnen“ verwirft diese
Antwort (Server: `ExerciseFeedbackService.SetStatus`, `!done` leert `ReplyText`/`RepliedAt`/`RepliedByAdultId`/
`ReplySeenAt`), und das Vater-Web fragt vorher nicht nach. Das entspricht Entscheidung 3 von B-586 (eine Antwort gehört zu
einer erledigten Meldung), ist für den Vater aber sichtbar: ein Klick, und der geschriebene Satz ist weg – auch einer,
den das Kind schon gelesen hat.

Gefunden vom `frontend-reviewer` im Nachtlauf Spur b (2026-12-09), bewusst nicht im Sprint geändert: es ist eine
Verhaltensfrage, keine Reparatur (pm-loop Step 5).

**Nachtrag Merge-Review 2026-12-10 (Server, nicht nur Oberfläche):** Über den Umweg „Wieder öffnen“ kann ein zweiter
Betreuer die Regel aus Entscheidung 3 („die erste Antwort gilt für alle Betreuer“, Ersetzen nur durch den Autor und nur
bis zum Lesen) umgehen: Mama antwortet, das Kind liest; der Vater öffnet wieder (`PATCH {status:"Open"}`) und erledigt mit
eigenem Text – beide Aufrufe gehen durch, Mamas gelesene Antwort ist weg, das Kind bekommt eine zweite. `CheckChange` sperrt
das Wiederöffnen nur bei `Justified`. Zwei Wege, beide sichtbar für Vater und Kind, darum nicht im Merge entschieden:
(a) Wiederöffnen einer beantworteten Meldung ablehnen (`feedback_replied`), wenn die Antwort von einem anderen Betreuer
stammt oder schon gelesen ist; (b) die Antwort beim Wiederöffnen stehen lassen und nur „gesehen“ zurücksetzen.

**Frage an den Vater:** Soll „Wieder öffnen“ an einer beantworteten Meldung eine Rückfrage zeigen („Deine Antwort an
das Kind wird verworfen“) – oder soll die Antwort beim Wiederöffnen stehen bleiben? Und darf ein anderer Betreuer
eine schon gelesene Antwort per Wiederöffnen ersetzen (heute ja, siehe Nachtrag), oder lehnt der Server das ab (a)?

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf Spur b, Review-Fund zu B-586, [pm-sitzung-2026-12-09-b](../pm-sitzung-2026-12-09-b.md)).
- **2026-12-10** — Merge-Review der Nachtläufe 2026-12-09 (`pugling-reviewer`, `frontend-reviewer`): Umgehung von Entscheidung 3 über das Wiederöffnen ergänzt, Prio P2; Ist-Stand dokumentiert, nicht geändert ([pm-sitzung-2026-12-09-merge](../pm-sitzung-2026-12-09-merge.md)).
