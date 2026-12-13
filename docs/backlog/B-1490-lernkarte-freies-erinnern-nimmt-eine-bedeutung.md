---
tags: [typ/story, status/verworfen, bereich/training, rolle/student]
aliases: []
status: verworfen
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
unverifiziert: true
grund: "Entscheidung 2026-12-14: so lassen, die Leiter verlangt später alle Teile"
ersetzt_durch: []
wartet_auf: ""
---

# B-1490 · Freies Erinnern auf der Lernkarte nimmt eine einzelne Bedeutung an

Seit B-625 wertet das erleichterte Erinnern einer Lernkarte je Feld (alle Teile nötig), das freie Erinnern aber mit `fieldParts = null` über `Matches` – dort genügt „quel“ für „quel, quelle, quels, quelles“, und das Wort gilt als eingeprägt (`PositionPracticeController.cs` ~911–915). Der schwerere Weg ist damit nachsichtiger als der leichtere. Zu entscheiden: Soll das freie Erinnern ebenfalls alle Teile verlangen?

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf E).

  ## Entscheidungen

  1. **So lassen: das freie Erinnern auf der Lernkarte nimmt eine Bedeutung.** *Begründung:* die Lernkarte hat im freien Erinnern
     kein Mehrfeld-Formular; „alle Teile“ hieße, das Kind müsste Trennzeichen raten. Die Leiter (Üben, Test) verlangt später
     alle Teile, das Einprägen bleibt eine Erstbegegnung. *Kosten:* ein Wort mit vier Formen gilt nach einer Form als eingeprägt;
     die Fälligkeit im Karteikasten holt den Rest. Bei einer Gegenbeobachtung an Friedrichs Plan neu stellen.
