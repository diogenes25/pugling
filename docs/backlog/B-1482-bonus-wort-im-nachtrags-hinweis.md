---
tags: [typ/story, status/idee, bereich/punkte, rolle/supervisor]
aliases: []
status: idee
prio: P3
art: Frage
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-h.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1482 · „Bonus“ im Nachtrags-Hinweis der Zeitleiste meint etwas anderes als „Bonus-Münzen heute“

[B-955](B-955-muenzen-und-zielbonus-gleiche-worte.md) Entscheidung 3 schreibt den Hinweis „Bonus am Nachtragstag gebucht“ über die Vater-Zeitleiste
(`frontend/src/vater/ChildrenTimeline.tsx:69-71`). Im selben Vater-Web heißt seit Entscheidung 1 „Bonus“ das Bonus-Training („Bonus-Münzen heute“
im Kind-Hub). Im Hinweis meint „Bonus“ dagegen den Zielbonus eines nachgetragenen Tests – ein Wort, zwei Dinge, gegen die Regel der Story.
Frage an den Vater: Wortlaut behalten (wie entschieden) oder z. B. „Münzen am Nachtragstag gebucht“? Nebenbefund des Reviewers: die Münzen der
Zeitleiste stehen nur im Tooltip/Vorlesetext der Balken, der Hinweis erklärt also etwas, das ein sehender Vater kaum sieht.

Bewusst nicht in B-955 geändert: der Wortlaut ist dort entschieden; ihn still zu ändern wäre eine Produktentscheidung des Nachtlaufs.

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf h (🟡-Hinweis des `frontend-reviewer` zu B-955, als Frage statt als Änderung).
