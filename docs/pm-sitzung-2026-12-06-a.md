---
tags: [typ/protokoll, bereich/pm, bereich/lernen, bereich/frontend]
---

# PM-Sitzung: Nachtlauf a – Rechenaufgaben mit Rechenweg (B-1551)

**Datum:** 2026-12-06 (Lauf „2026-12-06-a“)  ·  **Moderation:** PM
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Friedrich bekommt bei einer Rechenaufgabe, die er noch nicht kann, den Rechenweg gezeigt – beim ersten Kontakt
und nach einer falschen Antwort –, und der Creator kann ihn je Aufgabe hinterlegen.

Auftrag: Spur a von drei parallelen Nachtläufen (a: B-1551, b: B-703, c: B-1205) in eigenem Worktree ab `main` 5928de71,
Branch `claude/nachtlauf-2026-12-06-a-e8322d`. Kein Push, kein Merge nach `main`. Neue Ids nur B-1560 bis B-1569. Nicht
berührt: Planer/Tagesplan (`DailyPlanner`, Bonus – Spur c), `Pugling.Agent.Creator` (Spur b). Der Datenlauf gegen die
echte DB (Kapitel III) findet **nicht** statt; er liegt als Skript bereit und wartet auf den Vater.

B-1551 ist `art: Wunsch`, aber schon `geschaetzt`: gegrillt hat der Vater am 2026-12-06 in B-1548 (Entscheidungen 1–8
dort und in der Story). Dieser Lauf trifft keine neue Produktentscheidung; die Story wurde aus dem Haupt-Checkout
(unversioniert) samt B-1548/B-1552 in den Worktree übernommen.

## Runde 1 — Prüfung am Code (Refinement)

Gegen den Code nachgesehen (Stand `main` 5928de71 bzw. HEAD d1a29a15 des Worktrees):

- `ArithmeticProblem(Prompt, Answer, Tolerance)` (`Pugling.Contracts/Exercise/ExerciseConfigs.cs:224`) – kein Feld für einen
  Rechenweg. `ArithmeticExerciseType` (`Exercises/BuiltInExerciseTypes.cs:470-504`) hat keine Stufenauswahl
  (`StageOptions` leer), `DefaultStage` 2, jede Stufe getippt.
- Einführung: `IsIntroduction` (`Services/Shared/PositionPlayService.cs:474-476`) liest nur die **typweite**
  `IntroductionStage`. Fünf Leser dieser Typ-Eigenschaft: `IsIntroduction`/`UncappedCardStage`, `TaskDoseApplies` (`:314-316`),
  `NeedsImprint` (`:511-512`), `noVerdict` (`PositionPracticeController.cs:771-773`), der Planer
  (`DailyPlanner.cs:245`, Spur c) und `TestApi.MarkIntroduced`.
- Kopie der echten DB (nur lesend, 2026-12-06): fünf Rechen-Positionen (13, 210–213), **keine** mit gespeicherter `Stage`
  oder `StageSchedule`; Übungen 4, 142–145 ohne `DefaultStage`. Kapitel III = 142–145, je 12–13 Aufgaben.

Ausgang: bleibt `geschaetzt` (M), Bau startet.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Friedrich sieht in seiner Mathe-Lern-Runde bei einer neuen Rechenaufgabe zuerst, wie sie geht (Aufgabe,
Rechenweg, Ergebnis), und nach einer falschen Antwort neben dem Ergebnis den Rechenweg – ohne Münzabzug; im Abschlusstest
sieht er ihn nie.

**Umfang:** B-1551.

**Entwickler-Brief:**

- **Ziel / Quelle der Wahrheit:** `ArithmeticProblem.Steps` (optional, im `ConfigJson`, keine Migration). Der Server
  entscheidet, wo es ausgegeben wird; das Frontend rendert nur, was kommt.
- **Senke 1 – der Inhaltsatom:** `ArithmeticExerciseType.ItemsOf` reicht `Steps` als neues `ContentItem.Steps` weiter, leer/
  Leerzeichen → `null` (Entscheidung 5 an der Senke, nicht im Editor). Jeder Leser der Aufgaben läuft über `ItemsOf`.
- **Einführung je Aufgabe (Risiko 1):** neues `IExerciseType.IntroductionStageFor(ContentItem)`, Vorgabe = `IntroductionStage`;
  der Rechentyp gibt seine neue Anzeigestufe `ArithmeticStage.Steps` (= 1) **nur** für eine Aufgabe mit Rechenweg. Die
  typweite `IntroductionStage` bleibt für den Rechentyp `null`. Je Leser entschieden:
  - `IsIntroduction` (+ `UncappedCardStage`, `IntroductionsFirstAsync`, `BuildCardWithHint`): **je Aufgabe** (neuer
    Parameter `item`) – das ist die Einführungskarte.
  - `noVerdict` (B-433, `PositionPracticeController.cs:771-773`): **je Aufgabe** – derselbe Begriff „die bediente Karte war eine
    Einführung“.
  - `TaskDoseApplies` und Planer `DailyPlanner.cs:245`: **bleiben typweit** → für den Rechentyp unverändert („keine neuen
    Wörter“, Dosis aus `NewItemsPerDay`). Der Planer wird nicht angefasst (Spur c). Je ein Test hält das fest.
  - `NeedsImprint`: bleibt typweit → Rechentyp braucht kein Einprägen, die nächste Karte ist getippt (Risiko 4).
  - `StageAt`/Lernkarten-Wächter (`:228`, `:713`): nur für Lernkarten, unverändert.
- **Neue Anzeigestufe nicht setzbar:** `StageValidation.ProblemText` lässt bei leerer Stufenliste heute alles durch („der Wert
  wirkt nicht“). Mit `ArithmeticStage.Steps` wirkte Stufe 1 auf einer Rechen-Position: jede Karte Anzeige, nie geprüft.
  Darum lehnt die Validierung bei leerer Liste eine Anzeigestufe ab (beide Schreibwege: Position und `DefaultStage`).
- **Senke 2 – die Karte:** `PracticeCard.Steps` nur, wenn die Karte auf einer Anzeigestufe steht (`IsDisplayOnlyStage`).
- **Senke 3 – die Bewertung:** `ReviewOutcome.Steps` nur bei falscher, geprüfter (getippter) Antwort in der Lern-Runde. Der
  Test baut eigene DTOs ohne das Feld (AK 6 strukturell, dazu ein Test auf das JSON).
- **Drei Nachbarn je neuer Senke:** *weitere Schreiber* von `Steps`: nur der Creator-Endpunkt `…/arithmetic` (Seed schreibt
  ohne, KI-Creator schreibt keine Rechenaufgaben – B-1552); *was am selben Ausgang schon zurückhält*: `Hint` (B-223, nur auf
  Anfrage, halbe Münzen) und `Explanation` (B-529, nur mit der Bewertung) – `Steps` ist keins von beiden und kostet nichts;
  `Reveal` auf Anzeigestufen (gibt die Lösung ohnehin heraus); *lazy Vorbedingung*: `IntroducedAt` wird beim ersten Review
  gesetzt – Reihenfolge Einführungskarte → Review → nächste Runde getippt; zweiter Tab (Einführung schon anderswo) → `noVerdict`.
- **Wächter-Checkliste:** kein neuer Fehlercode (`validation_error` besteht), keine neue Route (Ratsche unverändert), kein
  neuer Routenparameter-Typ, kein Datum in einer Meldung, keine neue Beziehung, **keine Migration**. Lösungsfeld-Regel: das
  Feld heißt `Steps`, nicht in der Liste.
- **Vorhergesagte Bestandsänderungen:** `DocsCaptureTests` schreibt `docs/api-examples/catalog.md` mit `"steps": null` in den
  Rechenaufgaben neu; `docs/openapi/v1.json` bekommt drei Felder. Kein Bestandstest soll fallen.
- **Testweg:** `RechenwegTests` (Integration, AK 2–7, Dosis), Vitest (Editor-Rundweg, Blatt/Karte), E2E-Spec
  `rechenweg.spec.ts`, volle Suite in `Release`, Mutanten in `Debug`.

## Sprint 1 — Iteration

0. **Basis:** der Worktree stand auf d1a29a15, fünf Commits hinter `main`; per `git merge --ff-only main` auf 5928de71
   vorgespult (Auftrag: „ab main 5928de71“), vor der ersten Änderung.
1. **Vertrag:** `ArithmeticProblem.Steps`, `PracticeCard.Steps`, `ReviewOutcome.Steps` (je optional, `null` als Vorgabe).
2. **Typ:** `ArithmeticStage.Steps` (= 1) als Anzeigestufe, `IsTypedStage` = nicht Anzeige; `IntroductionStageFor(item)` gibt sie
   nur für eine Aufgabe mit Rechenweg; `ItemsOf` trimmt, Leerzeichen → `null`.
3. **Einführung je Karte:** `IExerciseType.IntroductionStageFor` (Vorgabe `IntroductionStage`), `PositionPlayService.IsIntroduction`
   nimmt die Karte; die vier Aufrufer (`IntroductionsFirstAsync`, `BuildCardWithHint`, `UncappedCardStage`, `noVerdict`)
   reichen sie durch. `TaskDoseApplies`, `NeedsImprint` und der Planer lesen unverändert die typweite Stufe.
4. **Karte/Bewertung:** `PracticeCard.Steps` nur auf einer Anzeigestufe; `ReviewOutcome.Steps` nur bei getippter, falscher,
   gutgeschriebener Antwort.
5. **Validierung:** `StageValidation` lehnt bei leerer Stufenliste eine Anzeigestufe ab (Position und `DefaultStage`).
6. **Testhilfe:** `TestApi.MarkIntroduced` fragt je Karte (sonst bliebe eine Aufgabe mit Rechenweg uneingeführt, obwohl ein
   Test `introduced: true` verlangt).
7. **Frontend:** Editor-Spalte „Rechenweg“ (mehrzeilig, Feldhilfe `arithmeticSteps`), `Rechenweg`-Baustein in `Lektion.tsx`
   (Schritt je Zeile, `MathText`), Einführungskarte zeigt ihn über dem Ergebnis, das Blatt nach falscher Antwort darunter.
8. **Datenlauf:** `scripts/rechenweg-kapitel3-2026-12-06.ps1` – Vorprüfung (Typ, Unit, Anzahl, Wortlaut je Aufgabe) vor
   jedem Schreiben, Sicherung am Heimnetz, PUT als Vollersatz aus dem GET, Nachprüfung. 50 Rechenwege, von Hand
   nachgerechnet.
9. **Port:** `:5201` war von einer anderen Spur belegt; die Kopie lief für diese Spur auf **`:5221`**, das Vite-Frontend
   auf `:5191`. Beides ist nur für diesen Lauf und abseits von `:5200`.
10. **Datenlauf an der Kopie:** `scripts/rechenweg-kapitel3-2026-12-06.ps1` gegen `:5221`. Der erste Lauf schrieb 12/13/13/12
    Rechenwege (Übungen 142–145), der zweite war idempotent. Ein Abgleich gegen eine schreibgeschützte Kopie der DB zeigt:
    keine andere Spalte geändert, Aufgaben und Lösungen gleich, Rechenweg an 50 von 50 Aufgaben.
11. **Review:** Der `pugling-reviewer` fand keinen Fehler und keinen Konventionsverstoß. Er hat alle Leser einzeln
    nachgesehen: Abschlusstest, Vorschau, Zusatztraining, Mischrunde, Planer/Dosis und `StageValidation`.
    - *Notiz, eingearbeitet:* `ReviewOutcome.Steps` kommt auch im freien Info-Modus. Das ist kein Leck, denn
      `Expected` kommt dort ohnehin. Der Vertragskommentar nennt jetzt beide Übungsmodi und schließt den Test aus.
    - *Produktfrage, nicht entschieden:* Am Tag der Einführungskarte zahlt das Abtippen in einer zweiten Runde schon
      Münzen. Als [B-1560](backlog/B-1560-rechenweg-muenzen-am-einfuehrungstag.md) (`art: Frage`) an den Vater
      abgelegt; der Ist-Stand ist dort beschrieben. Das Sprint-Ziel hängt nicht daran.
12. **Frontend-Review:** Der `frontend-reviewer` fand keinen Blocker. Eingearbeitet:
    - 🟡 Die Editor-Vorschau setzte den Rechenweg als einen Absatz, das Kind sieht aber eine Liste. `FormelVorschau` hat
      jetzt `zeilenweise` und setzt jede Zeile einzeln als nummerierten Schritt. Dazu ein Vitest-Fall in
      `FormelEditor.test.tsx` und in der Feldhilfe der Satz „eine Formel endet in ihrer Zeile“.
    - 🟢 Das E2E prüfte „18“ im ganzen Blatt, das trifft auch die Rechenweg-Zeilen. Jetzt prüft es `.rev` und
      „Lösung:“.
    - 🟢 Das mehrzeilige Feld nimmt die volle Breite. Die Liste trägt ihren Titel als `aria-labelledby`.

    Im Browser an der Kopie nachgesehen: volle Breite, nummerierte Vorschau, Formel gesetzt. Nicht übernommen, weil
    E2E und Mutant E1 den Fall schon tragen: ein Vitest-Render der Einführungskarte und ein E2E-Schritt „richtig weiter“.

## Runde 2 — Rollengang an der Kopie

Die Kopie lief auf `:5221` mit dem Stand nach der letzten Code-Änderung, Kapitel III war per Skript nachgerüstet.

- **Sohn (Friedrich, Kind 3, 375 px):** Pfad → Mathe → „Kapitel III · Scheitelpunktform ablesen und verschieben“
  (Position 211). Die erste Karte ist eine Einführung:
  - Überschrift „Neu – präg es dir ein“, darunter die Aufgabe.
  - „So geht's:“ mit drei nummerierten Schritten (Scheitelpunktform, d und e ablesen, x-Koordinate), darunter „→ 3“.
  - Kein Eingabefeld.

  Den Weg danach – getippt, falsch, Rechenweg im Blatt – fährt die E2E-Spec `rechenweg.spec.ts` an der echten UI.
  *Abgenommen:* „Jetzt sehe ich, wie das geht, bevor ich es rechnen muss.“
- **Creator (Vater-Konto 1, Desktop):** Übungen → Suche „Scheitelpunkt“ → Kapitel III → „✏️ Bearbeiten“. Alle 13 Zeilen
  tragen das Feld „Rechenweg (optional)“ mit dem nachgerüsteten Text, und die Feldhilfe ⓘ ist da. Ohne Speichern
  geschlossen. Das Speichern (Vollersatz) prüfen Vitest (`exerciseConfig.test.ts`) und `RechenwegTests` (PUT).
  *Abgenommen.*
- **Vater (Supervisor):** Regressionszeuge. Kein Supervisor-Pfad steht im Diff. Was er nach dem Deploy noch tun muss:
  den Datenlauf an der echten DB starten.

## Retrospektive

**Nachschau:** Der vorige Sprint war B-1544 (Commit 6413d1d7). Gelesen habe ich die Auslassungs-Regex an Server und
Client, `AnswerVariants.WithoutEllipsis` und die Fallliste: kein entgangener Defekt, `nachgeschaut: 2026-12-06` gesetzt.
Index: Nachgeschaut 634 von 729 abgenommenen (vor dem Setzen gezählt).

**Was die eigenen Tore durchgelassen haben:**

- Die Editor-Vorschau („so sieht es das Kind“) setzte den Rechenweg anders als die Karte des Kindes. Gefunden hat das
  der `frontend-reviewer`, kein Test. Ursache: Ein neues Anzeigeformat (Liste je Zeile) bekam beim Kind einen eigenen
  Baustein, die Vorschau im Editor blieb beim alten.
- Eine E2E-Zusicherung („18“ im ganzen Blatt) war auch durch den Rechenweg selbst erfüllt. Auch das fand der Reviewer.
- Der volle E2E-Lauf hatte ein Rot, das kein Defekt war: Ein Login lief in den Timeout, weil ich `dotnet test`
  daneben gestartet hatte. Allein wiederholt: grün.

**Der eine Mechanismus:** In `pm-loop` Step 5 steht die Regel „kein Build neben einem Reviewer-Build“ jetzt auch für
den vollen E2E-Lauf. Den Satz habe ich zusammengezogen statt einen neuen anzuhängen, die Datei liegt ohnehin über dem
Budget. Das ist Prosa, kein Tor, darum läuft der Lauf weiter.

**Bewusst ungedeckt:** Die Abweichung zwischen Vorschau und Kind-Darstellung hält jetzt ein Vitest-Fall fest, aber nur
für den Rechenweg. Ein allgemeines Tor „jede Vorschau nutzt den Baustein des Kindes“ ist kaum mechanisch zu formulieren,
weil Editor und Arcade verschiedene Bausteine haben dürfen.

## Abschluss

- **Abgenommen:** B-1551. Sie trägt `wartet_auf` für den Datenlauf an der echten DB:
  `scripts/rechenweg-kapitel3-2026-12-06.ps1` nach dem Heimnetz-Neustart. Ein Deploy mit diesem Stand muss vorher laufen,
  sonst lehnt die alte API das Feld `steps` als `unknown_field` ab.
- **Angehalten:** keine.
- **Neu:** B-1560 (`art: Frage`, an den Vater: Münzen am Einführungstag).
- **Qualität:**
  - `dotnet test Pugling.sln -c Release`: 3384/3384.
  - Vitest 1859/1859, tsc 0.
  - E2E voll: 225 grün, 1 übersprungen, 1 Last-Timeout; allein wiederholt grün.
  - Mutanten 17/17 rot.
- **Migration:** keine.

## Offene Roadmap (priorisiert)  ·  Konkreter Änderungsstand (für Review)

Die offene Liste ist [docs/backlog/](backlog/INDEX.md). Für diesen Faden zuerst:

1. Den Datenlauf B-1551 (AK 8) an der echten DB.
2. B-1560 an den Vater.
3. B-1552: der KI-Creator erzeugt Rechenaufgaben mit Rechenweg.

Änderungsstand:

- **Vertrag:** `ArithmeticProblem.Steps`, `PracticeCard.Steps`, `ReviewOutcome.Steps`.
- **Server:** `IExerciseType.IntroductionStageFor`; `ArithmeticStage.Steps` als Anzeigestufe; `StageValidation` sperrt
  die Anzeigestufe; der Kartenbau und `ReviewOutcome` geben `steps` aus.
- **Frontend:** Editor-Feld „Rechenweg“ mit zeilenweiser Vorschau; `Rechenweg`-Baustein auf der Einführungskarte und
  im Blatt nach falscher Antwort.
- **Tests:** `RechenwegTests` (8), Vitest (+7), `e2e/rechenweg.spec.ts`.
- **Skript:** `scripts/rechenweg-kapitel3-2026-12-06.ps1`.
