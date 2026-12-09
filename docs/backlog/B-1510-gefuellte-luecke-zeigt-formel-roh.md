---
tags: [typ/story, status/geschaetzt, bereich/training, rolle/student]
aliases: []
status: geschaetzt
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-j.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1510 · Eine gefüllte Lücke zeigt und liest eine gewählte Formel roh

## User Story

Als **Vater im Testmodus** (und Kind, wo eine gelöste Lücke im Text steht) möchte ich eine Formel, die in einer Lücke
steht, gesetzt sehen und als „Formel“ vorgelesen bekommen, damit die Lücke aussieht wie der Knopf, den ich gewählt habe.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

`frontend/src/components/ClozePrompt.tsx:66-79`: die gefüllte Lücke rendert `{answer ?? …}` und benennt sich
`${label}: ${answer}` – beides roh. Gefüllt wird über `filled` nur aus `sohn/Lektion.tsx:127`
(`geloesteLuecken(karte.solvedGaps)`), also im Testmodus des Vaters und in der Lektion des Kindes. Der Wortbank-Knopf
darüber ist seit B-638/B-1461 gesetzt (`Lektion.tsx:200`), der Textteil daneben ebenso (`ClozePrompt.tsx:60`); die Ansage
`TaskAnnouncer` liest Formeln schon als „Formel“ (`ClozePrompt.tsx:105-112`).

## Entscheidungen

1. **Die Lücke setzt ihre Antwort mit `MathText`, ihr Name liest sie über `spokenMath(answer, t("play.formula"))`** – dieselben
   Bausteine wie Textteil und Ansage. Begründung: eine Stelle der Wahrheit für „wie sieht/klingt eine Formel“. Kosten:
   keine; ohne `$…$` ändert sich nichts (`MathText` gibt Text unverändert aus).
2. Die Änderung liegt im geteilten Baustein, nicht in `Lektion.tsx` – Revier der Nachbarspur a bleibt unberührt.

## Akzeptanzkriterien

1. Eine gefüllte Lücke mit `$\frac{1}{2}$` zeigt KaTeX statt `$`. *Rot, wenn:* `{answer}` roh bleibt.
2. Ihr zugänglicher Name nennt „Formel“, nicht LaTeX. *Rot, wenn:* der Name `answer` roh trägt.
3. Beide Formen der Lücke (`button` mit `onGap`, `span` ohne) halten 1 und 2. *Rot, wenn:* nur eine umgestellt ist.
4. Eine Lücke ohne Formel bleibt Text wie bisher (bestehende Tests `ClozePrompt.test.tsx:83/102`).

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `ClozePrompt.test.tsx`, je Form ein Fall; Mutanten je Form und Name.

## Verlauf

- **2026-12-04** — angelegt im Nachtlauf j (🟢-Hinweis des `frontend-reviewer` zu B-1461, außerhalb des Diffs:
  Bestandsverhalten seit B-638, auch in `Lektion.tsx:127`).
- **2026-12-09** — Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)): am Code bestätigt, allein gegrillt (Defekt), geschätzt.
