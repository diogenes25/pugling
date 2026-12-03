---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "frontend-reviewer, Merge-Review merge-1129 (2026-11-29)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1243 · Birkenbihl-Editor: Satz- und Config-Typen aus dem Vertrag statt von Hand

`frontend/src/vater/BirkenbihlWordEditor.tsx` deklariert eigene `Sentence`/`Config`-Interfaces statt
`S["BirkenbihlSentence"]`/`S["BirkenbihlConfig"]` aus `types.ts` (dort noch nicht exportiert). Heute nur lesend, also
ohne Bruch – aber eine Umbenennung im Vertrag fiele dem Build nicht auf (frontend/CLAUDE.md: Vertragstypen kommen aus dem
Dokument).

Dazu aus demselben Review: Beim Öffnen des Dialogs geht je gespeichertem Satz ein `decode`-POST raus, nur um
Grundform-Vorschläge zu sammeln (N Anfragen je Öffnen, nebenwirkungsfrei). Ein Sammel-Endpunkt oder Vorschläge im
GET der Übung würden das sparen.

## User Story

Als **Entwickler** möchte ich, dass der Birkenbihl-Editor die Typen aus dem Vertrag liest und beim Öffnen nur einmal
dekodiert. **Damit** fällt eine Umbenennung im Vertrag dem Build auf, und eine lange Übung schickt nicht eine Anfrage je
Satz.

## Ist-Stand am Code

Gemessen am 2026-12-01 (Stand `main` 46ae88ad):

- `frontend/src/vater/BirkenbihlWordEditor.tsx:9-10` deklarierte `Sentence`/`Config` von Hand. `src/lib/types.ts` führte nur
  `WordPair`, `DecodedWord`, `DecodedSentence`, `VocabCandidate` (`:583-592`). Im Dokument stehen `BirkenbihlConfig` und
  `BirkenbihlSentence` als Schemas (`src/lib/contract.ts`).
- Ebd. `:37` stand `Promise.all(sentences.map((s) => api.decodeBirkenbihl(…, s.learningSentence)))`, also N POSTs auf
  `creator/birkenbihl/decode` je Öffnen.
- Die Dekodierung arbeitet Wort für Wort: `BirkenbihlDecodingService.Tokenize` zerlegt per Regex in Wörter, und jede
  Suche hängt nur am Wort (`backend/Pugling.Api/Services/Creator/BirkenbihlDecodingService.cs`). Ein Satzende trägt nichts,
  was die Vorschläge bräuchten.

## Offene Punkte

1. ~~Sammel-Endpunkt, Vorschläge im GET oder etwas Drittes?~~ → Entscheidung 2.

## Entscheidungen

*Autonom gegrillt im Nachtlauf c (2026-12-01), `art: Aufräumen`, Freigabe 1.*

1. **Die Typen kommen als Aliase `BirkenbihlConfig`/`BirkenbihlSentence` in den Barrel `types.ts`.** Der Editor liest damit
   nur noch eine Ableitung: `sentences` optional, weil eine Alt-Übung ohne Sätze das Feld gar nicht trägt.
2. **Eine Anfrage über alle Sätze zusammen (mit Leerzeichen verbunden), kein neuer Endpunkt.** Begründung: Die Dekodierung
   ist zustandslos und arbeitet je Wort, die Vorschläge werden ohnehin nach Wort geschlüsselt. Ein Sammel-Endpunkt wäre eine
   neue Route für denselben Zweck. Kosten: eine sehr lange Übung schickt einen langen Satz; die Wort-Ids der Antwort
   (0) werden nicht gebraucht. Verworfen: Vorschläge im GET der Übung (das GET würde zum Rechner, für jeden Leser).

## Akzeptanzkriterien

1. `tsc -b` ist grün, und der Editor benutzt keine eigenen `Sentence`/`Config`-Interfaces mehr. Das ist eine
   *Absichtserklärung*: Den Bruch einer Umbenennung fängt der Compiler, kein Test.
2. Beim Öffnen mit drei Sätzen geht genau eine Dekodier-Anfrage hinaus, mit allen Sätzen. Der Vorschlag zu einem Wort des
   letzten Satzes kommt an (`BirkenbihlWordEditor.test.tsx`). Rot: je Satz eine Anfrage (drei Aufrufe).

## Schätzung

**Größe: S**, `wo: frontend`, `migration: nein`, `vertragsbruch: nein`. Testweg: Vitest `BirkenbihlWordEditor.test.tsx`,
`tsc -b`, die E2E `birkenbihl-unvollstaendig.spec.ts` als Regression (Vorschlag „Als Form von …“).

## Verlauf

- **2026-11-29** — angelegt aus dem Merge-Review `merge-1129` (Nachtläufe a–d + B-1158).
- **2026-12-01** — ausformuliert, gegrillt (autonom, `Aufräumen`, Freigabe 1), geschätzt und gebaut im Nachtlauf c
  (Sprint 1): Aliase im Barrel, eine Anfrage über alle Sätze. Vitest `BirkenbihlWordEditor.test.tsx` 6/6 grün.
- **2026-12-01** — `frontend-reviewer` (zusammen mit B-650): zu B-1243 kein Fund; das Verbinden mit Leerzeichen ändert die gefundenen Vorschläge nicht (je Wort, ohne Kontext). Rollengang: E2E `birkenbihl-unvollstaendig.spec.ts` grün (Vorschlag „Als Form von …“ kommt an). Bleibt `in-arbeit`, weil der Lauf vor der Abnahme endete (Freigabe 3, Zähler 8).
  Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Arbeitsbaum ungecommittet auf 46ae88ad; M6 und A2 nach Schärfung des Tests bzw. kompilierbarer Mutante neu gemessen; Grundlinie nach dem Zurückspielen grün):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
| --- | --- | --- | --- | --- |
| F4 | frontend/src/vater/BirkenbihlWordEditor.tsx:39 | red | red | |

- **2026-12-02** — **abgenommen** (Nachtlauf c, Sprint 1b). Belege: volle Suite `dotnet test Pugling.sln -c Release` 3078/3078 (Stand 62073a81; danach nur Frontend geändert), Vitest 1642/1642 und E2E 2/2 auf 25c2188e, `test_laden.py` 18/18; Mutante F4 rot. Reviewer: `frontend-reviewer` zweimal,
  zu B-1243 ohne Fund. Rollengang: E2E `birkenbihl-unvollstaendig.spec.ts` (der Vorschlag „Als Form von …“ kommt über die eine
  Anfrage an). Commit: 0fb218be.
