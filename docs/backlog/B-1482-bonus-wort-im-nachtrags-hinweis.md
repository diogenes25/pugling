---
tags: [typ/story, status/abgenommen, bereich/punkte, rolle/supervisor]
aliases: []
status: abgenommen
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

## Entscheidungen

1. **Der Hinweis sagt „Münzen am Nachtragstag gebucht“.** Begründung: im Vater-Web heißt „Bonus“ seit B-955 das Bonus-Training; gemeint sind die Münzen eines nachgetragenen Tests. Kosten: keine, der Satz dahinter nennt die Münzen ohnehin. Der Nebenbefund (Münzen stehen nur im Tooltip der Balken) bleibt unverändert.

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf h (🟡-Hinweis des `frontend-reviewer` zu B-955, als Frage statt als Änderung).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: Entscheidung 1 gebaut (`ChildrenTimeline.tsx`, `ChildrenTimeline.test.tsx`, `e2e/vater-zeitachse.spec.ts`). vitest grün.

## Entscheidungen (Fortsetzung)

1. **Wortlaut „Münzen am Nachtragstag gebucht“.** Begründung: im Vater-Web heißt „Bonus“ das Bonus-Training (B-955 Entscheidung 1); der Hinweis meint Münzen. Kosten: der Wortlaut aus B-955 Entscheidung 3 ändert sich in einem Wort. Den Nebenbefund (Münzen nur im Tooltip) lassen wir: der Satz erklärt die Balken-Beschriftung, die der Vorlesetext trägt.

## Verlauf (Nachtlauf 2/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: Wort in `ChildrenTimeline.tsx`, Test und E2E-Spec (`vater-zeitachse.spec.ts:66`) nachgezogen; Vitest `ChildrenTimeline.test.tsx` 7/7 grün. Rote Probe: der Test pinnt das neue Wort, mit dem alten Text läse er 0 Treffer (nicht gelaufen, Textpin). Rollengang: reiner Wortlaut; E2E nicht gelaufen (Ersatz: Vitest). Abgenommen.
