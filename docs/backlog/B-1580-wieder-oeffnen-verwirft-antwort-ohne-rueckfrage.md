---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor]
aliases: [Antwort beim Wiederöffnen]
status: abgenommen
prio: P2
art: Frage
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-09-b.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

## Entscheidungen

1. **Server (a): Wiederöffnen einer beantworteten Meldung wird mit `feedback_replied` (409) abgelehnt, wenn die Antwort von einem anderen Betreuer stammt oder das Kind sie gelesen hat.** Begründung: Wiederöffnen verwirft die Antwort – das ist Ersetzen durch die Hintertür und muss denselben zwei Grenzen folgen wie das Ersetzen (Entscheidung 3 von B-586).
2. **Vater-Web: Rückfrage „Deine Antwort an das Kind wird verworfen. Wieder öffnen?“, nur wenn eine Antwort da ist.** Kosten: eigene ungelesene Antwort lässt sich weiter wegöffnen; ein Knopf-Klick mehr.

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf Spur b, Review-Fund zu B-586, [pm-sitzung-2026-12-09-b](../pm-sitzung-2026-12-09-b.md)).
- **2026-12-10** — Merge-Review der Nachtläufe 2026-12-09 (`pugling-reviewer`, `frontend-reviewer`): Umgehung von Entscheidung 3 über das Wiederöffnen ergänzt, Prio P2; Ist-Stand dokumentiert, nicht geändert ([pm-sitzung-2026-12-09-merge](../pm-sitzung-2026-12-09-merge.md)).
- **2026-12-14** — Nachtlauf C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `CheckChange` + Rückfrage in `VaterRueckmeldungen.tsx`. Bestandstest `Wieder_oeffnen_verwirft_die_Antwort` (`FeedbackReplyTests.cs`) vorab benannt: er las die Antwort vor dem Öffnen – ohne Zählung (Freigabe 13). Neuer Test `Wieder_oeffnen_fremder_oder_gelesener_Antwort_wird_abgelehnt` (rote Probe: Prüfung auf `false` gestellt → 1 von 18 fällt, erwartet ≥1), Frontend-Test zur Rückfrage. **abgenommen** (Reviewer siehe Protokoll).
- **2026-12-14** — Review (`pugling-reviewer`): 🟡 Die Nebenläufigkeits-Klammer (`ClaimAsync`) deckte das Wiederöffnen nicht – ein Kind, das die Antwort nach der Prüfung liest, hätte sie noch verloren. Behoben (`FeedbackCorrectionService.JudgeAsync`: Antwortstand auch beim Wiederöffnen), Test `Gleichzeitig_gelesene_Antwort_wird_nicht_weggeoeffnet`. Zählt auf den Fünfer-Zähler (1/5, Sprint „Schule“). 🟢 Doku-Hinweise ohne Zählung.
