---
tags: [typ/story, status/abgenommen, bereich/training, bereich/frontend, bereich/backend, rolle/student]
aliases: [Abschreiben mit Auslassungszeichen, Lernkarte OK gesperrt bei „…“]
status: abgenommen
prio: P1
art: Defekt
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-06"
---

# B-1544 · Ein Wort mit „…“ lässt sich auf der Lernkarte nicht abschreiben und gilt ohne „…“ als falsch

**Beobachtet** von Theodor am 2026-11-28, 20:03, als Rückmeldung zur Karte „nicht nur …, sondern auch“ → „non solum …,
sed etiam“ (Plan 14, Position 195): „Richtig abgeschrieben. trotzdem kann ich nicht OK drücken.“

## User Story

Als **Sohn** möchte ich ein Wort, das ein Auslassungszeichen trägt, so abschreiben und aus dem Kopf eintippen, wie ich
es am Handy natürlich schreibe – mit `...` direkt am Wort oder ganz ohne die Punkte –, **damit** ich nicht an einer
Karte festhänge, deren Wort ich richtig kann.

## Ist-Stand am Code (gemessen 2026-12-04)

- **Client, Abschreiben:** `abgeschrieben(eingabe, wort)` (`frontend/src/sohn/Lernkarte.tsx:36-41`) gibt „OK“ nur frei,
  wenn `normalizeAnswer` (`frontend/src/lib/answerNormalize.ts:6-12`) der Eingabe gleich dem einer Klammerform des Worts
  ist. Der Abschreib-Schritt hat **keinen Ausweg** (`Lernkarte.tsx:133-150`): kein „Weiß nicht“, kein Überspringen.
- **Server, Bewerten:** `StageMechanics.Normalize` (`StageMechanics.cs:42-44`) faltet `...` zu `…` (`:57-58`), lässt den
  Leerraum darum aber stehen. `AnswerVariants.Of` (`AnswerVariants.cs:58-74`) baut die Form ohne Auslassungszeichen,
  ersetzt es dafür aber durch ein Leerzeichen und behält das Leerzeichen vor dem folgenden Komma: aus
  „non solum …, sed etiam“ wird `non solum , sed etiam`. `CopyForm` (`:84-90`) räumt `" ,"` auf, `Of` (`:67`) und
  `WholeForms` (`:102`) nicht.
- **Gemessen am Server** (Wegwerf-Test gegen `AnswerGrader.Matches`, danach gelöscht), Eintrag „non solum …, sed etiam“:

  | Eingabe | Server | Client-Abschreiben |
  |---|---|---|
  | `non solum …, sed etiam` | richtig | OK |
  | `non solum ..., sed etiam` | richtig | OK |
  | `non solum..., sed etiam` | **falsch** | **gesperrt** |
  | `non solum, sed etiam` | **falsch** | **gesperrt** |
  | `non solum … sed etiam` | falsch | gesperrt |
  | `non solum sed etiam` | falsch | gesperrt |

  `CopyForm` liefert `non solum, sed etiam` – die Form, die der Server selbst zum Abschreiben vorgibt, wertet er falsch.
  Der Test `Abschreib_Form_Ist_Der_Kern` hält diese Invariante nur für Einträge ohne Komma nach dem `…`.
- **Betroffen in der echten DB:** 32 von 1670 Vokabeln tragen `…` oder `...` im Wort (Englisch, Französisch, Latein),
  z. B. „Dear Sir or Madam, …“, „aussi … que“, „It was a pity that ...“.

## Die echte Lücke

Zwei Regeln fehlen, beide an der **Senke** Server (Client und Lehrwerk-Lader spiegeln sie über die Fallliste
`docs/fallliste-antwortvergleich.json`, B-493):

1. **Leerraum am Auslassungszeichen zählt nicht** – `solum...,` ist `solum …,`.
2. **Die Form ohne Auslassungszeichen ist sauber** – `non solum, sed etiam`, nicht `non solum , sed etiam`.

## Offene Punkte

1. ~~Wohin gehört Regel 1?~~ → Entscheidung 1.
2. ~~Zählt das weggelassene Komma?~~ → Entscheidung 2.
3. ~~Ausweg im Abschreib-Schritt?~~ → Entscheidung 3.
4. ~~Wie gleicht der Client an?~~ → Entscheidung 4.
5. ~~Theodors falsch gewertete Antworten nachbuchen?~~ → zurückgestellt (Entscheidung 5).

## Entscheidungen

Gegrillt mit dem Vater im Chat, 2026-12-04.

1. **Die Regel sitzt in `StageMechanics.Normalize`** und gilt für jeden Antwortvergleich (Üben, Test, Lückentext,
   Übersetzung). Begründung: Leerraum um ein Auslassungszeichen trägt nie Bedeutung, und die Fallliste hält Client und
   Lehrwerk-Lader an derselben Stelle. Kosten: drei Leser (C#, TS, Python) ändern sich gemeinsam; die Fehlerart-Erkennung
   (`AnswerErrorClassifier`) sieht `…` als eigenes Wort.
2. **Auch das Komma am Auslassungszeichen ist frei** (Vater, gegen den Vorschlag): ein Komma direkt vor oder nach dem
   `…` zählt nicht. Ein Komma an anderer Stelle bleibt, wie es ist – „Es war schade, dass ...“ bleibt mit „es war schade“
   falsch (B-462). Kosten: `Normalize` faltet `\s*,?\s*(…|\.{3,})\s*,?\s*` zu ` … `; ohne `…` braucht `AnswerVariants`
   zwei Formen (Komma behalten, Komma weg).
3. **Der Abschreib-Schritt bekommt einen Ausweg, und das Kind muss einen Grund nennen** (Vater). Ein Knopf öffnet ein
   Pflicht-Textfeld; „Senden und weiter“ schickt den Grund als Rückmeldung zur Karte (`POST …/feedback`, nur `text`, der
   bestehende Weg der Karten-Meldung, kein neuer Vertrag) und geht weiter zum Erinnern – gewertet wird dort wie immer.
   In der Ansicht als Kind wird nichts gesendet (wie `KartenMeldung`), der Grund ist trotzdem Pflicht. Kosten:
   frontend, ein i18n-Block in drei Sprachen.
4. **Der Client spiegelt** (`normalizeAnswer` + `abgeschrieben`), gehalten von der Fallliste und je einem Test.
   Kein Vertragsfeld.
5. **Kein Nachbuchen** – zurückgestellt: der Vater hat dafür schon „berechtigt“ an der Rückmeldung (B-627).

## Akzeptanzkriterien

1. Server: für „non solum …, sed etiam“ sind richtig `non solum..., sed etiam`, `non solum, sed etiam`,
   `non solum … sed etiam`, `non solum sed etiam`; falsch bleiben `non solum` und `sed etiam`.
2. Server: `CopyForm` jedes Eintrags ist richtig – neu auch mit Komma nach dem `…`.
3. Server: „Es war schade, dass ...“ bleibt mit `es war schade` und `dass` falsch; „nicht nur ..., sondern auch ...“
   mit `sondern auch` falsch.
4. Fallliste: neue Fälle (Leerraum, Komma davor/danach) stehen in `docs/fallliste-antwortvergleich.json`; xUnit,
   Vitest und Python-unittest lesen sie.
5. Client: „OK“ beim Abschreiben ist frei bei denselben Formen wie AK 1, nicht bei `non solum` allein.
6. Client: im Abschreib-Schritt öffnet „Klappt nicht?“ ein Grund-Feld; „Senden und weiter“ ist ohne Grund gesperrt,
   schickt `{ reasons: [], text, itemIndex }` und zeigt danach das Erinnern; ein Fehler beim Senden bleibt im
   Abschreib-Schritt mit Meldung. In der Ansicht als Kind geht es ohne Senden weiter.

## Schätzung

- **Größe S**, `wo: beides`, keine Migration, kein Vertragsbruch.
- **Risiken:** `Normalize` hat 29 Aufrufer – Wortkasten-Dubletten (`BuiltInExerciseTypes.cs:331, 703`) und
  Fehlerart-Erkennung sehen die neue Form; ein Vokabelspeicher-Duplikat-Check (`ExerciseControllers.cs:638`) könnte
  zwei bisher verschiedene Einträge gleich sehen. Je Aufrufer prüfen (Brief).
- **Angriffsplan:** (1) Fallliste + `Normalize` + `AnswerVariants` (Server, Senke), (2) `answerNormalize.ts` +
  `abgeschrieben`, (3) `graded()` im Lader, (4) Ausweg in `Lernkarte.tsx`, eingehängt in `SohnPractice.tsx`.
- **Testweg:** `AnswerVariantsTests` (AK 1–3), `FalllisteAntwortvergleichTests` + `answerNormalize.test.ts` +
  `test_laden.py` (AK 4), `Lernkarte.test.tsx` (AK 5–6), volle Suite + E2E, Rollengang Sohn an der Kopie.

## Verlauf

- **2026-12-04** — angelegt im PM-Loop aus Theodors Rückmeldung (echte DB, Kopie) und am Code nachgerechnet.
- **2026-12-04** — ausformuliert: Server gemessen (Wegwerf-Test), Defekt sitzt auch am Server; `wo` von frontend auf
  beides.
- **2026-12-04** — gegrillt im Chat (Entscheidungen 1–5) und geschätzt (S, beides).
- **2026-12-04** — in-arbeit: Sprint 1 der PM-Sitzung 2026-12-04, Brief im Protokoll.
- **2026-12-04** — gebaut (Sprint 1): Regel an der Senke `StageMechanics.Normalize` (`FoldEllipsis`: Leerraum und
  ein Komma am `…` zählen nicht), `AnswerVariants` bietet zusätzlich die Form ohne `…` samt anliegendem Komma an
  (`DropEllipsis`); Client (`answerNormalize.ts`, `abgeschrieben`) und Lader (`laden.py graded()`) spiegeln; Ausweg
  „Klappt nicht?“ mit Pflicht-Grund in `Lernkarte.tsx`, gemeldet über `reportFeedback` aus `SohnPractice.tsx`.
  Die 29 `Normalize`-Aufrufer gelesen: alle vergleichen nur, keiner speichert die Form.
  Belege je Fall (Mutanten-Tabelle unten, gemessen nach der letzten Änderung):
  - AK 1, `non solum..., sed etiam` → `AnswerVariantsTests.cs:193`, M1 (`FoldEllipsis` → `s`) und M2 (Faltung ohne
    Komma) → rot.
  - AK 1, `non solum … sed etiam` → `:194`, M2 → rot.
  - AK 1, `non solum, sed etiam` → `:195`, M4 (`Bare` ohne `" ,"`→`","`) → rot.
  - AK 1, `non solum sed etiam` → `:196`, M5 (zweite Form ohne `DropEllipsis`) → rot.
  - AK 1, falsch bleiben `non solum` / `sed etiam` → `:202–203`; AK 3 `es war schade dass` → `:204`, M6 (Komma überall
    weg) → rot. `es war schade` / `dass` / `sondern auch` (`:73–75`) standen schon und blieben grün unter dem Bau.
  - AK 2, `CopyForm` mit Komma nach `…` → `:186`, M5 → rot (der Kern nimmt die erste Form ohne `…`).
  - AK 4, Fallliste (6 neue Fälle, `docs/fallliste-antwortvergleich.json:161–197`) → xUnit `FalllisteAntwortvergleich`
    (M1/M2), Vitest `answerNormalize.test.ts` (M7 alte Faltung, M8 ohne Komma) und `test_laden.py:31` (M20 alte
    Faltung) → je rot.
  - AK 5, Client-OK bei denselben Formen, nicht bei `non solum` und nicht bei `Dear Sir,` → `Lernkarte.test.tsx:207`,
    M10 (Wächter nie wahr), M11/M12 (je eine der beiden Formen weg) → rot.
  - AK 6, Ausweg nur mit Empfänger → `:289`, M13 → rot; Senden ohne Grund gesperrt → `:228`, M15 → rot; der getrimmte
    Grund kommt an → M17 → rot; erst nach Erfolg weiter → M16 → rot; nach Fehler Fokus zurück ins Feld → M18 → rot
    (der Test wartet den Öffnungs-Fokus per `requestAnimationFrame` ab, sonst trug er nichts – erste Probe grün);
    Abbrechen mit `aria-expanded` → `:266`, M14/M19 → rot. Ansicht als Kind sendet nichts (`SohnPractice.tsx`,
    `ansicht ? Promise.resolve()`) – ohne eigene Mutante, nur am Code gelesen.
  - Review (Zeit), Leerzeichenfolge: Client `Lernkarte.test.tsx:282` (3000 Leerzeichen, M9 rohes Muster → rot, Node
    gemessen 3,9 s), Lader `test_laden.py:38` (M21 → rot, Python gemessen 1000 Leerzeichen 3,5 s). Am Server
    **ohne Beleg**: .NETs Engine backtrackt das rohe Muster nicht (gemessen 1 ms für 2000 Leerzeichen, auch mit `…`
    dahinter), M3 bleibt grün; `Lange_Leerzeichenfolge_Kostet_Keine_Rechenzeit` ist als Absichtserklärung beschriftet.
  - E2E `frontend/e2e/lernkarte-auslassung.spec.ts` fährt AK 1, 5 und 6 aus dem Sohn-Sitz bis zur Rückmeldung beim
    Vater.

  | Mutante | Stelle | gemessen |
  |---|---|---|
  | M1 | StageMechanics.cs:61 `FoldEllipsis` → `s` | rot |
  | M2 | StageMechanics.cs:61 Faltung ohne Komma | rot |
  | M3 | StageMechanics.cs:61 rohes kubisches Muster | grün (erwartet: .NET backtrackt nicht, s. o.) |
  | M4 | AnswerVariants.cs:255 `Bare` ohne `" ,"` | rot |
  | M5 | AnswerVariants.cs:257 `Bare(form)` | rot |
  | M6 | AnswerVariants.cs:257 Komma überall weg | rot |
  | M7 | answerNormalize.ts:9 alte Faltung | rot |
  | M8 | answerNormalize.ts:9 ohne Komma | rot |
  | M9 | answerNormalize.ts:9 rohes Muster | rot |
  | M10 | Lernkarte.tsx:55 Wächter nie wahr | rot |
  | M11 | Lernkarte.tsx:57 ohne Leerraum-Form | rot |
  | M12 | Lernkarte.tsx:57 ohne Komma-Form | rot |
  | M13 | Lernkarte.tsx:179 ohne `&& onAusweg` | rot |
  | M14 | Lernkarte.tsx:185 ohne `aria-expanded` | rot |
  | M15 | Lernkarte.tsx:196 ohne `!grund.trim()` | rot |
  | M16 | Lernkarte.tsx:200 weiter auch nach Fehler | rot |
  | M17 | Lernkarte.tsx:200 ungetrimmt | rot |
  | M18 | Lernkarte.tsx:201 kein Fokus zurück | rot |
  | M19 | Lernkarte.tsx:206 Abbrechen schließt nicht | rot |
  | M20 | laden.py:145 alte Faltung | rot |
  | M21 | laden.py:145 rohes Muster | rot |

  Gemessen 2026-12-04 23:37 (M1–M20), Nachmessung 23:42 und 23:45 (M4, M9, M16, M18, M21) an `af137910` +
  Arbeitsbaum, Grundlinie nach dem Zurückspielen je grün. M4 fiel in der ersten Messung an einem anderen als dem
  erwarteten Test (die Erwartung war falsch gesetzt), M16 kompilierte zuerst nicht (hängendes `else`).
- **2026-12-04** — Review: `pugling-reviewer` 🟡 kubisches Backtracking (vom Reviewer gemessen: 1000 Leerzeichen 10 s; nachgemessen trifft es Python und den Browser, nicht .NET) →
  Leerraum wird in allen drei Umsetzungen zuerst zusammengefasst, Muster mit `\s?`; `frontend-reviewer` 🟡 CSS des
  Grund-Felds → `.lernkarte-ausweg textarea` an die Regel der Karten-Meldung, `:focus-visible`; 🟢 Abbrechen,
  `aria-expanded`, Fokus nach Fehler, OK gesperrt während des Sendens – übernommen.
- **2026-12-04** — verifiziert nach den Fixes: `dotnet test Pugling.sln -c Release` 3376/3376, `dotnet format
  --verify-no-changes` sauber, Vitest 1850/1850, `npm run build` grün, Python 26/26.
- **2026-12-04** — E2E voll 225 grün + 1 übersprungen (Tageszeit-Wächter), neue Spec grün. Rollengang Sohn an der Kopie
  (Server nach der letzten Änderung, Theodor, Position 195): Ausweg gesperrt ohne Grund, Fokus im Feld, Grund beim Vater
  mit Wort der Karte; sein Eintrag ist genau die getestete Form. **abgenommen.**
- **2026-12-06** — Nachschau (Nachtlauf a, Retro zu B-1551): Commit 6413d1d7 gelesen, Schwerpunkt `StageMechanics.FoldEllipsis`/
  `DropEllipsis`, `AnswerVariants.WithoutEllipsis` und ihr Spiegel `answerNormalize.ts`. Beide Seiten fassen Leerraum
  vor der Auslassungs-Regex zusammen und tragen dieselbe Regex; die gemeinsame Fallliste hält sie zusammen. Kein
  entgangener Defekt.
