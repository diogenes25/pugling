---
tags: [typ/story, status/verworfen, bereich/plan, rolle/supervisor]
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
grund: "Entscheidung 2026-12-14: B-596 erlaubt das Kürzen ungespielter Übungen ausdrücklich"
ersetzt_durch: []
wartet_auf: ""
---

# B-1492 · Eine zugewiesene, noch nicht gespielte Vokabelübung lässt sich unter fünf Wörter kürzen

B-596 prüft die Untergrenze nur beim Zuweisen. Über die Item-Routen lässt sich eine zugewiesene, noch ungespielte Übung danach auf zwei Wörter kürzen; die Verschiebe-Sperre greift erst nach dem ersten Spielen. B-596 erlaubt das Kürzen ungespielter Übungen ausdrücklich – darum eine Frage, kein Defekt: Soll das Kürzen unter fünf Wörter bei einer zugewiesenen Übung nachfragen wie das Zuweisen?

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf E).

  ## Entscheidungen

  1. **Kürzen einer zugewiesenen, ungespielten Übung unter fünf Wörter fragt nicht nach.** *Begründung:* B-596 erlaubt das Kürzen
     ungespielter Übungen ausdrücklich, und es gäbe keinen Weg zurück zu einer Rückfrage ohne neues Flag an allen Item-Routen
     und im Editor (Creator-Spur, M). Wer zuweist, wird gefragt; wer danach kürzt, handelt bewusst. *Kosten:* eine Zwei-Wörter-Liste
     kann zugewiesen bleiben; sie fällt in der Vorbereitungs-Sicht des Vaters auf.
