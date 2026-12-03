---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1495 · „Meine Wörter“ zeigt und liest Formeln als LaTeX

`frontend/src/sohn/WortZeile.tsx` ~27–30 gibt `word.translation` roh aus, und der neue Vorlesename aus B-1244 ebenso. Ein Eintrag mit `$…$` erscheint dort als LaTeX und wird so vorgelesen – anders als auf der Karte (B-638). Lösung: `<MathText>` für den sichtbaren Text, `spokenMath(…, t("play.formula"))` für den Namen. Randfall.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
