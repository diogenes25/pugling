---
tags: [typ/story, status/idee, bereich/training, rolle/student]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-j.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1510 · Eine gefüllte Lücke zeigt und liest eine gewählte Formel roh

`frontend/src/components/ClozePrompt.tsx` ~66–71 setzt eine gefüllte Lücke als `{answer}` und ihren Namen als
`${label}: ${answer}`. Wählt das Kind (oder der Vater im Testmodus) in der Wortbank einen Knopf `$\frac{1}{2}$`, steht
der Knopf gesetzt da (B-638, B-1461), die Lücke im Text darüber aber als LaTeX, und der Screenreader liest ihn vor.
Vorschlag: `<MathText text={answer} />` in der Lücke, `spokenMath(answer, t("play.formula"))` im Namen. Randfall: eine
Formel als Lückenlösung.

## Verlauf

- **2026-12-04** — angelegt im Nachtlauf j (🟢-Hinweis des `frontend-reviewer` zu B-1461, außerhalb des Diffs:
  Bestandsverhalten seit B-638, auch in `Lektion.tsx:127`).
