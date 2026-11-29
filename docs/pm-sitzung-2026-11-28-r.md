---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf R – Rückmeldungen der Kinder wirken und stimmen

**Datum:** 2026-11-28  ·  **Moderation:** PM (unbeaufsichtigter Nachtlauf nach [nachtlauf.md](nachtlauf.md))
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Den offenen Backlog außerhalb der Tagesplaner-, Pflicht- und Malus-Strecke abarbeiten. Diese Strecke gehört dem parallelen Lauf Q.
**Arbeitsort:** Worktree `.claude/worktrees/nachtlauf-2026-11-28-r-ee8f8e`, Branch `claude/nachtlauf-2026-11-28-r-ee8f8e` von `main`
(`703c33b9`). Sprints heißen hier **R1, R2, …**, damit die Nummern nicht mit Lauf Q kollidieren. Neue Story-Ids nur aus B-1150..B-1199.

## Runde 1 — Findung

Ausgeschlossen: B-1037..B-1041 und die Planer-Etappen (B-737, B-738, B-739), die Stundenplan- und Fächer-Pflicht (B-618, B-619, B-621,
B-622), Erinnerung und Malus (B-592, B-594) sowie alles zum Turmspiel (`game/`).

Nach Priorität bleiben drei P1-Stories auf `geschaetzt`:

- **B-630** (KI-Creator liest Rückmeldungen) ist baubar: Die Entscheidungen E2 und E3 aus B-623 tragen sie, die API aus B-628 steht.
- **B-703** (Vorstufen per KI) bleibt angehalten wie am 2026-11-22: Die Auswahlregel von `build --existing` und das Verhalten beim
  zweiten Lauf tragen ihre `## Entscheidungen` nicht (Freigabe 8).
- **B-580** (Plan aus Unit, L) setzt die Wochen- und Tagespflicht eines neuen Plans. Seit dem Tagesplaner (B-734, B-1036) entscheidet
  der Planer über die Pflicht des Tages. Die Story ist vor dem Leitbild Privatlehrer geschätzt und reicht damit in die Pflicht-Strecke
  von Lauf Q. Sie wird in diesem Lauf nicht gebaut.

Danach folgen die Defekte ohne Ausformulierung. B-1029 und B-971 liegen im selben Dienst wie B-630 (Rückmeldungen) und bilden Sprint R2.

## Sprint R1 — Ziel & Umfang

**Sprint-Ziel (Creatorsicht):** Erzeuge ich mit dem KI-Creator eine Übung für eine Unit, zu der die Kinder etwas gemeldet haben, stehen
die passenden Rückmeldungen als Regeln im Briefing. Gründe am Kind gelten nur für dieses Kind, Gründe an der Übung für jeden Lauf.
Widerlegt, wenn eine Meldung von Kind A im Briefing für Kind B oder in einem `--general`-Lauf auftaucht oder eine übungsbezogene Meldung
in einem Lauf ohne Kind fehlt.
**Umfang:** B-630.
**Entwickler-Brief:** *Quelle der Wahrheit* sind die zwei Sichten aus B-628: die gezählte Creator-Sicht (alle Familien, ohne Kind und
Text) und die Supervisor-Liste (eigene Kinder). Die Reichweite kommt aus `FeedbackReasons.ReachOf`. *Senke* ist das `CreatorBriefing`:
`create`, `plan`, `exam` und `briefing` lesen es. *Guards:* keine Supervisor-Sicht ohne Kind, keine Kindertexte im Prompt, Obergrenze
15 Karten, eine Regel je Grund. Keine Migration. *Testweg:* `FeedbackBriefingTests` gegen die echte API im Prozess.

## Iteration R1 — umgesetzt

- **Agent:** `Briefing/FeedbackFacts.cs` (Notizen, eine Regel je Grund, Kappe 15 Karten, summiert je Karte),
  `BriefingBuilder.LoadFeedbackAsync` (Creator-Zählung + Vorschau-Prüfung für die Karte, Supervisor-Liste für die eigenen Gründe des
  Kindes und als Rückfall ohne Schreibrecht), `CreatorBriefing` druckt den Abschnitt. Skill `ki-creator` beschreibt ihn.
- **Verifikation:** `FeedbackBriefingTests` 13/13 grün, Mutanten-Probe 12/12 rot nach der letzten Änderung. Volle Suite (Release):
  2776 grün, 1 rot außerhalb des Diffs (Turmspiel-Missionstest fällt seit dem Datumswechsel auf Sonntag → B-1150).
- **Review** (`pugling-reviewer`): 0 🔴, 2 🟡 behoben (Kappe zählte Zeilen statt Karten; `--general` mit Kind verlor den Rückfall),
  🟢 teils behoben, B-1151 neu. **Fünfer-Zähler Sprint R1: 2.**

## Runde 2 — Abnahme Sprint R1

- **Creator — abgenommen.** An der Kopie der echten DB (:5231) zeigt `briefing --child 1` für Access Unit 1 Theodors echte
  Meldungen als drei Regeln mit den Karten; `--general` dieselben, weil sie an der Übung liegen. Für Unit 24 sieht nur der
  Testjunge sein „Gut angekommen“. Offen und als Mensch-Check benannt: ob das Sprachmodell die Regeln in `create` befolgt
  (kein Ollama in der Nacht).
- **Vater — Regressionszeuge.** Kein Pfad des Vater-Webs im Diff, Supervisor-Endpunkte unverändert, ihre Suite grün.
- **Sohn — Regressionszeuge.** Kein Pfad der Sohn-App im Diff, Melden unverändert (`ExerciseFeedbackTests` grün).

## Retrospektive Sprint R1

**Nachschau:** B-1025 und B-1026 (zuletzt abgenommen außerhalb der Tagesplaner-Strecke, beide ohne Befund, Prüfpunkte in den
Stories); B-1036 aus Sprint 198 gehört zur Strecke von Lauf Q und bleibt dort. Index: 598 von 646.

- **Was die eigenen Tore durchließen:** Beide 🟡 fand erst der Reviewer. Der Kappen-Test fütterte nur verschiedene Karten, obwohl
  die Quelle (Supervisor-Liste) eine Karte als mehrere Zeilen liefert. Der Rückfall-Test lief nur ohne `--general`, obwohl der
  Rückfall an einer zweiten Größe hing (`dressedChild` statt `child`).
- **Vorschlag (CR-1, nicht gelandet):** pm-loop Step 5 um einen Satz ergänzen: *Eine Obergrenze oder Zusammenfassung über eine Quelle
  mit Zusammenlege-Schlüssel bekommt einen Fall mit Dubletten dieser Quelle.* Ein Tor dafür sehe ich nicht: Ob eine Quelle Dubletten
  liefert, steht nicht im Typ.
- **Bewusst ungedeckt:** die Wirkung der Regeln auf das Sprachmodell.

## Sprint R2 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Eine Meldung meines Kindes zeigt genau die Antwort, die es gemeint hat, und genau das Urteil, das
gebucht ist, auch wenn es dieselbe Karte zweimal meldet oder die Mutter im selben Augenblick anders urteilt. Widerlegt, wenn zwei
Übungsantworten zu einem Eintrag verschmelzen oder eine gebuchte Korrektur unter „abgewiesen“ steht.
**Umfang:** B-1029, B-971 (beide `Defekt`, im Lauf autonom gegrillt und geschätzt, Refinement oben in den Stories).
**Entwickler-Brief:** *Quelle der Wahrheit* `ExerciseFeedbackService.ReportAsync` (Schlüssel) und `FeedbackCorrectionService.JudgeAsync`
(Urteil). *Guards:* Melden und „gesehen“ dürfen an einem gleichzeitigen Urteil nicht scheitern (darum kein Concurrency-Token auf der
Spalte); die Rücknahme des Tagesaufgaben-Malus (B-1037, Lauf Q) bleibt unberührt. *Migration:* `FeedbackPracticeAnswer` (eine nullable
Spalte). *Testweg:* Dienst-Tests mit veraltetem Stand, API-Tests mit echten Übungsantworten, E2E der Rückmeldung.

## Iteration R2 — umgesetzt

- **B-971:** `ClaimAsync` schreibt Status und Urteil per `ExecuteUpdate` nur gegen den gelesenen Stand, in der Transaktion beider Wege.
- **B-1029:** `ItemReviewEventId` eingefroren (ohne Turmzüge), im Schlüssel und in der Anzeige.
- **Verifikation:** Mutanten-Probe 12/12 rot nach der letzten Änderung; Suite (Release) 2783 grün, 1 rot (B-1150, außerhalb des
  Diffs); Migrationsprobe an der Kopie (13/13 Meldungen); E2E 4 passed.
- **Fünfer-Zähler Sprint R2: 4** – Probe fand M1 grün (Testfall umgestellt), Review 🟡 Turmzug/Kommentar, Review 🟡 AK 3 ohne Test und
  Anzeige, roter Bestandstest `MeldungBuchtNachMigrationTests`. Nicht gezählt: zwei Anpassungen an den eigenen neuen Tests vor der
  ersten Messung (Zeitstempel, zusätzlicher Fall für die Item-Bedingung) – Testbau, kein Fund im Increment.

## Runde 3 — Abnahme Sprint R2

- **Vater — abgenommen.** E2E `meldung-berechtigt` und `rueckmeldung` fahren „Sohn meldet → Vater urteilt → Korrektur gebucht“ grün;
  der Wettlauf selbst ist nur im Dienst-Test herstellbar (vier Fälle, je Bedingung ein roter Mutant).
- **Sohn — Regressionszeuge.** Melden unverändert erreichbar (`ein-meldungsplatz.spec.ts` grün), keine neue Sperre beim Melden.
- **Creator — Regressionszeuge.** Gezählte Sicht unverändert (`rueckmeldung.spec.ts` prüft die Zählung).

## Retrospektive Sprint R2

**Nachschau:** B-630 (Sprint R1), ohne Befund, Prüfpunkt in der Story (Lesefenster der Unit gegen die größte echte Unit). Index:
599 von 648.

- **Was die eigenen Tore durchließen:** Die Behauptung „nur das Kind schreibt die Historie“ stand ungeprüft im Kommentar; erst der
  Reviewer fand die Schreiber (Nachtrag des Vaters, Turmspiel). Das ist dieselbe Regel wie in pm-loop Step 4 („grep every writer“) –
  ich habe die Schreiber von `ItemReviewEvent` nur für Löschen gesucht, nicht für das Schreiben. Und ein älterer Migrationstest fiel erst
  in der vollen Suite, wie `backend/Pugling.Api/CLAUDE.md` es für neue Spalten vorhersagt.
- **Vorschlag (CR-2, nicht gelandet):** ein Wächter, der für jede neue nullable Spalte einer Tabelle die `*MigrationTests` sucht, die
  diese Entität **laden** (statt projizieren), und sie meldet. Gemessen müsste vorher werden, wie viele Migrationstests heute Entitäten
  laden; ohne Messung kein Tor (Konvention „erst messen“).
- **Bewusst ungedeckt:** dass die Prüfung in derselben Transaktion wie die Buchung liegt (im Prozess nicht messbar).

## Sprint R3 — Ziel & Umfang

**Sprint-Ziel (Vatersicht):** Im Report steht „falsch geschrieben“ nur, wo mein Kind sich verschrieben hat, nicht wo es den falschen
Platzhalter einer Wendung gewählt hat. Widerlegt, wenn „turn to smth“ für „turn to sb.“ als Schreibfehler erscheint oder ein Tippfehler
neben dem richtigen Platzhalter keiner mehr ist.
**Umfang:** B-994 (`Defekt`, im Lauf autonom gegrillt). B-860 (Aufbau-Weg) liegt in einem anderen Themengebiet und bleibt für einen
eigenen Sprint.
**Entwickler-Brief:** *Senke* `AnswerGrader.IsMisspelled`, von der Vorschau, dem Üben, dem Test und der gespeicherten Fehlerart gelesen.
Ein Maskenvergleich der Platzhalter direkt dort, keine Regel je Aufrufer. Keine Migration.

## Iteration R3 — umgesetzt

- `AnswerVariants.MaskSlots` und eine Zeile in `IsMisspelled`. Tests in `AnswerGraderTests` (2 Fälle), Mutanten-Probe 3/3 rot nach der
  letzten Änderung.
- Review (`pugling-reviewer`): 🟡 eine Testzeile lag außerhalb der Toleranz und konnte nie fallen → ersetzt; 🟡 AK 2 so nicht
  erreichbar → umformuliert (Doku, ohne Zählung). 🟢 B-1152 neu. **Fünfer-Zähler Sprint R3: 1.**

## Runde 4 — Abnahme Sprint R3

- **Vater — abgenommen.** An der Kopie der echten DB (:5231) prüft die Vorschau von Übung 15 (Access Unit 1, Karte „sich jm.
  zuwenden“): „turn to smth“ falsch, nicht falsch geschrieben; „trun to sb“ falsch geschrieben; „turn to sb“ richtig. Genau die
  Karte, an der B-990 den Fund hatte.
- **Sohn — Regressionszeuge.** Die Wertung bleibt binär (nur die Anzeige ändert sich); `AnswerGraderTests`, `FehlerartTests`,
  `KuerzelPfadTests`, `SchulVokabeltestTests` grün.
- **Creator — Regressionszeuge.** Kein Pfad des Katalogs im Diff.

## Retrospektive Sprint R3

**Nachschau:** B-1029 und B-971 (Sprint R2), beide ohne Befund, Prüfpunkte in den Stories (je ein Aufrufer, Herkunft von Karte bzw. Eintrag).

- **Was die eigenen Tore durchließen:** Wieder eine Testzeile ohne Biss (die Regel im Root-`CLAUDE.md`, „eine Zusicherung, die den
  Ausgangszustand prüft …“). Die rote Probe je Datei fing sie nicht, weil die andere Zeile fiel – genau der dort beschriebene Fall.
- **Vorschlag (CR-3, nicht gelandet):** `mutant-probe.py` um eine Spalte je Theory-Zeile erweitern: Mit `fails` auf den **Zeilennamen**
  (xUnit druckt die InlineData-Werte im Testnamen) ließe sich je Zeile verlangen, dass sie fällt. Das wäre ein Tor für genau diese
  Lücke; zuerst messen, wie oft Theorien mit mehreren Zeilen in den Proben dieses Monats vorkamen.

## Sprint R4 — Ziel & Umfang

**Sprint-Ziel (Sohnsicht):** Auf einer Karte „Gleichung lösen“ steht kein Hinweis zu einer Eingabe, die ich gar nicht mache, und ein
echter Tipp würde nicht mehr verschluckt. Widerlegt, wenn der Server den „;“-Hinweis an eine Mengen-Karte schickt oder ein Client einen
anderen Hinweis auf ihr ausblendet.
**Umfang:** B-1000 Teil 2 (`Aufräumen`). B-860 (Aufbau-Weg) bleibt liegen: Der Wettlauf ist im Prozess nicht herstellbar, eine
Absicherung per Trigger überlebte den nächsten Tabellen-Neubau von EF nicht, und `verworfen` entscheidet der Mensch.
**Entwickler-Brief:** *Senke* `IExerciseType.CardForStage`, durch die alle sieben Kartenwege laufen. Vier Client-Bedingungen fallen weg.

## Iteration R4 — umgesetzt

- `CardForStage` nimmt den Trenner-Hinweis auf jeder Stufe weg; Arcade und Testmodus blenden Hinweise auf Mengen-Karten nicht mehr aus.
- Verifikation: `QuadraticEquation*` 78 grün, Vitest-Fall neu, Mutanten-Probe 3/3 rot, E2E `gleichung-loesen` 1 passed.
- Review: `frontend-reviewer` und `pugling-reviewer` ohne Fund mit Zählung (ein 🟡 betraf nur eine Summary). **Fünfer-Zähler Sprint R4:
  1** – der eigene rote Test (falscher JSON-Pfad zum `setAnswer` in meiner neuen Zusicherung) zählt nach Freigabe 11 mit.

## Runde 5 — Abnahme Sprint R4

- **Sohn — abgenommen (Maschinengang).** `gleichung-loesen.spec.ts`: Vater legt per Koeffizienten an, Sohn tippt die Lösungsmengen in
  Felder. Kein sichtbarer Unterschied heute (der Hinweis war schon ausgeblendet); die Wirkung ist, dass ein künftiger echter Tipp ankommt.
- **Vater — abgenommen.** Der Testmodus zeigt auf Mengen-Karten Hinweise wie die Arcade (Vitest-Fall).
- **Creator — Regressionszeuge.** Der Selbsttest des KI-Agenten liest keinen Hinweis (Review geprüft).

## Retrospektive Sprint R4

**Nachschau:** B-994 (Sprint R3), ohne Befund, Prüfpunkt in der Story (Ergebnisbogen und gespeicherte Fehlerart lesen dieselbe Methode).

- **Was die eigenen Tore durchließen:** nichts Neues; der eine eigene Fund war ein falscher JSON-Pfad in einer frischen Zusicherung,
  sofort rot.
- **Vorschlag:** keiner. Kein Mechanismus hätte etwas gefangen, was nicht schon gefangen wurde.

## Offene Roadmap (priorisiert)

Der Bestand steht in [docs/backlog/](backlog/INDEX.md). Im Revier dieses Laufs blieb liegen, mit Grund:

- **B-703** (P1): angehalten nach Freigabe 8, die Auswahlregel von `build --existing` und der zweite Lauf zur selben Ziel-Übung
  fehlen in den `## Entscheidungen` (unverändert seit 2026-11-22).
- **B-580** (P1, L) und **B-681** (AK 4/5): reichen in die Pflicht- und Planer-Strecke von Lauf Q.
- **B-860** (P3, Defekt): Der Wettlauf ist im Prozess nicht herstellbar; ein Trigger überlebte den nächsten Tabellen-Neubau von EF nicht.
  Zu entscheiden: Transaktion um Prüfung und Schreiben ohne messbaren Test, oder `verworfen` (unwahrscheinlich in einer Familie).
- Neu: **B-1150** (Turm-Missionstest fällt seit dem 2026-11-29, Turmspiel-Revier), **B-1151** (Fehlübersetzung aus der C#-Scheibe
  filtern, Wunsch), **B-1152** (Platzhalter-Art im Französischen/Deutschen, Frage).
- Retro-Vorschläge **CR-1** (Dubletten-Fall bei Obergrenzen), **CR-2** (Wächter für ladende Migrationstests), **CR-3** (Mutanten-Probe je
  Theory-Zeile) – nicht gelandet, zur Entscheidung.

## Konkreter Änderungsstand (für Review)

Branch `claude/nachtlauf-2026-11-28-r-ee8f8e` von `main` (`703c33b9`):

| Commit | Sprint | Stories |
| --- | --- | --- |
| `00501357` | R1 | B-630 |
| `f3afd03b` | R2 | B-1029, B-971 (Migration `20261128232515_FeedbackPracticeAnswer`) |
| `531c0710` | R3 | B-994 |
| `ed81c1ea`, `527b4d54` | R4 | B-1000 Teil 2 |

Beim Merge mit Lauf Q: Die Migration `FeedbackPracticeAnswer` und `PuglingDbContextModelSnapshot.cs` kollidieren mit jeder Migration von
Q; die spätere wird auf die frühere neu erzeugt (pm-loop Step 4). `SchemaGuardTests` bekommt eine Zeile
(`ExerciseFeedback.ItemReviewEventId`), `FeedbackCorrectionService.JudgeAsync` ändert nur seinen Anfang (die Rücknahme des
Tagesaufgaben-Malus darunter ist unberührt). Markdown-Lint lief lokal nicht (kein `markdownlint-cli2` im Checkout).
