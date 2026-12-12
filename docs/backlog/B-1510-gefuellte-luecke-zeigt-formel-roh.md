---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-j.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-638]
wartet_auf: ""
nachgeschaut: "2026-12-13"
---

# B-1510 · Eine gefüllte Lücke zeigt und liest eine gewählte Formel roh

## User Story

Als **Vater im Testmodus** (und Sohn in einer Nacharbeitsrunde) möchte ich eine Formel, die in einer gelösten Lücke steht,
gesetzt sehen und als „Formel“ vorgelesen bekommen, damit die Lücke aussieht wie der Knopf, den ich gewählt habe.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

`frontend/src/components/ClozePrompt.tsx:66-79`: die gefüllte Lücke rendert `{answer ?? …}` und benennt sich
`${label}: ${answer}` – beides roh. Gefüllt wird an zwei Stellen: im Testmodus des Vaters
(`vater/ExercisePreviewModal.tsx:183`, `filled={filledGaps} onGap={goToGap}`, die Knopf-Form) und in der Lektion des Kindes
(`sohn/Lektion.tsx:128`, `geloesteLuecken(karte.solvedGaps)`, die `span`-Form; der Server füllt `solvedGaps` nur in einer
Nacharbeitsrunde, `PositionPracticeController.cs:394-405`). Der Wortbank-Knopf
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
- **2026-12-10** — gebaut (Spur d). AK 1 (span) → `ClozePrompt.test.tsx` „setzt eine gewählte Formel in ihrer Lücke …“,
  Mutante `ClozePrompt.tsx:86` → rot. AK 2 → derselbe Fall, Mutante Name roh (`:69`) → rot. AK 3 (Knopf) → „… auch im
  antippbaren Knopf“, Mutante `:76` → rot. AK 4 → bestehende Fälle grün. Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `7e28f7d6` + Arbeitsbaum, 2026-12-10 00:21; Zurückspielen grün). Suite `dotnet test Pugling.sln -c Release` 3446/3446 grün (`exit=0`; danach nur Kommentare geändert, Debug-Build der Probe grün), Vitest 1893/1893, E2E 8/8 (`formel`, `lueckentext-am-handy`, `nacharbeit`, `nacharbeit-bis-erledigt`, `uebungstypen`, Ports 5234/5184). `frontend-reviewer`: 🔴 nur im
  neuen E2E-Schritt (Name der gefragten Lücke) – behoben, bevor er lief; 🟡 MathML im `role="img"`/`button` bewusst verborgen,
  am Code begründet. Rollengang Vater = `formel.spec` Schritt 3: im Testmodus ½ gewählt → die Lücke zeigt KaTeX und heißt
  „gesuchte Lücke: Formel“. Die `span`-Form beim Sohn (Nacharbeitsrunde mit Formel-Lücke) ist nur per Vitest belegt.
- **2026-12-13** — nachgeschaut (Nachtlauf f, Retro Sprint 260, `frontend-reviewer` lesend): sauber. AK 1 `ClozePrompt.tsx:83` setzt `MathText`, Test prüft `.katex` und kein `$`; AK 2 Name über `spokenMath` mit derselben Zerlegung `mathText.ts:29/58`; AK 3 Knopf- und `role="img"`-Form je eigener Fall; AK 4 Rückfall `answer || null`; `play.formula` de/en vorhanden.
