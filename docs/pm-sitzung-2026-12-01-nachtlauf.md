---
tags: [typ/protokoll, bereich/pm]
---

# PM-Sitzung: Nachtlauf 2026-12-01 (Tagesplaner, dann Vokabeln)

**Datum:** 2026-12-01  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** Den scharfen Tagesplaner für Vater und Sohn abrunden (B-1203 abnehmen, B-1206 bauen), danach offene Vokabel-Stories.

**Auftrag:** Auftragstext aus [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–11 wörtlich. Worktree
`.claude/worktrees/nachtlauf-2026-12-01-ffa129`, Branch `claude/nachtlauf-2026-12-01-ffa129`, Basis `main` `e3e35762`
(Fast-Forward vor dem Start, der Branch trug noch den Stand `7f15f72a`). Nichts gepusht, nichts nach `main`.

## Runde 1 — Auswahl

Keine neue Anmerkung unter `docs/anmerkungen/` seit dem letzten Lauf. Die Rollen-Sicht stammt aus den Stories selbst (B-738-Teilung im
Nachtlauf A 2026-11-29); ein frischer Rollengang vor dem Bau entfiel zugunsten des Rollengangs je Sprint.

| Story | Stufe/Art | Entscheidung dieses Laufs |
| --- | --- | --- |
| B-1203 Streichen | `in-arbeit`, Wunsch | fertigstellen: Dosis-Filter-Test, Mutanten, Rollengang |
| B-1206 Begründung + Kurve | `geschaetzt`, Wunsch | bauen (Entscheidung 13 vom Vater, Freigabe 8) |
| B-1205 Bonusaufgabe | `geschaetzt`, Wunsch | **angehalten** – siehe offene Fragen |
| B-647/B-648 | `in-arbeit` | Sprint 2, falls Platz |
| B-580 | – | danach |

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Vater kann eine Aufgabe des heutigen scharfen Plans streichen und sieht den Vermerk; der Sohn liest an jeder
Aufgabe, warum sie heute dran ist, und sieht seine eigene Kurve – ohne Zahlen des Bruders.
**Umfang:** B-1203, B-1206.

## Verlauf

- 2026-12-01 — Start, Fast-Forward auf `main` `e3e35762`. Höchste Story-Id 1260 → neue Ids ab B-1300.
- B-1205 angehalten (Freigabe 8): die Vorschlagsregel der Bonusaufgabe ist keine Entscheidung, nur ein Vorschlag in B-644 –
  Fragen an den Vater in der Story, `wartet_auf` gesetzt.

## Iteration 1 — umgesetzt

- **B-1203:** Test für den bisher ungedeckten Dosis-Filter; Mutanten-Probe 18 Zeilen (Tabelle in der Story).
- **B-1206 Backend:** `DailyPlanner.TaskReasonsAsync` (Senke „geltende Aufgabe“: scharf, heute, ungestrichen), `PositionStatus.TaskReason`
  additiv, gesetzt nur in `student/children/{id}/today`; `GET student/children/{id}/progress-curve` (`DailyEvaluationService.CurveAsync`,
  nur Tag + gefestigte Wörter); Client-Methode, Vertrag neu erzeugt. Keine Migration.
- **B-1206 Frontend:** Begründung unter dem Knoten des Lernpfads und im Vorlesenamen („Warum heute: …“); Karte „Meine gefestigten
  Wörter“ auf der Erfolge-Seite.
- **E2E:** `frontend/e2e/tagesplan-eingriff.spec.ts` (Sohn liest Begründung, Vater streicht) – überspringt vor 6 Uhr wie
  `tagesplan-schatten.spec.ts`; in dieser Nacht (Lauf ab 01:20 deutscher Zeit) darum nicht gelaufen.
- **Verifikation:** .NET (Release) **3004/3004**, Vitest **1609/1609**, `tsc -b` sauber.

## Runde 2 — Rollengang Sprint 1 (Kopie der echten DB, :5201, Browser-Pane)

Weil der Planer erst ab 6 Uhr komponiert, bekam der Testjunge (Kind 4) auf der **Kopie** per SQL einen scharfen Tagesplan mit zwei
Aufgaben (`seed_plan.py` im Lauf-Scratchpad; Modus `Enforced`, Leitplanken 1–4/2–6). Alles andere lief über die echte Oberfläche.

- **Sohn (Kind 4, Handy-Größe 375×812):** Startseite zeigt unter beiden Aufgaben-Knoten die Begründung, die übrigen 47 Positionen
  keine; der Vorlesename endet auf „Warum heute: …“. Erfolge-Seite: Karte „Meine gefestigten Wörter · 13 in 4 Wochen“ mit Balken an
  den Tagen mit gefestigten Wörtern. API: fremdes Kind (`children/1/progress-curve`) → `404`.
- **Vater (Konto 1):** Kind-Hub → Lerntage: beide Aufgaben mit Knopf „„…“ streichen“; Rückfrage erschien mit Übung und Kind; nach dem
  Bestätigen Banner „… gestrichen.“, die Zeile trägt den Vermerk statt des Knopfs. Zweites Streichen per API → `409`. Auswertung:
  „2 Aufgaben, 1 von dir gestrichen“. Sohn danach: Position 140 ohne Begründung, Ziele heute 0/1 statt 0/2.
- **Creator:** Regressionszeuge – kein Creator-Pfad im Diff, Suite grün.

### Reviews und Fund-Zähler Sprint 1

| # | Quelle | Einstufung | Fund | Behebung | Zähler |
|---|---|---|---|---|---|
| 1 | `pugling-reviewer` | 🟡 | Begründung trug Fehlerzahlen zum Kind (gegen Vater-Entscheidung 13) | `DailyPlanRules.ChildReason` + 2 Tests | 1 |
| 2 | `pugling-reviewer` | 🟡 | Theorie-Zeile „ohne Plan“ prüfte nur den Ausgangszustand | ersetzt durch Schattenplan des Planers | 2 |
| 3 | `frontend-reviewer` | 🟡 | Leerzustand der Kurve unerreichbar (Server schickt 28 Nullen) | Summe 0 → Hinweis, Test | 3 |
| 4 | `frontend-reviewer` | 🟡 | Einbindung der Karte und Kind-Id ungetestet | Seitentest + Balkenhöhe | 4 |
| 5 | eigener Fund | (🟡) | E2E-Spec für den scharfen Plan nicht herstellbar (Stichtag friert leeren Plan ein) | Spec entfernt, B-1301 | 5 |

🟢 ohne Zählung: Vater liest die Kurve (Test), Hilfsmethode entfernt, Plural `curveLabel`, kein Abschneiden der Begründung. 🟢 als Story:
B-1300 (Kindersprache/Übersetzung). Zähler **5**, Grenze „mehr als 5“ nicht überschritten → der Lauf geht weiter.

**Mutanten:** B-1203 18 Zeilen (16 rot, M3 grün mit Begründung, M14b als Schnellweg grün erwartet), B-1206 20/20 rot. **Suite am
Ende:** .NET (Release) 3006/3006, Vitest 1611/1611, `tsc -b` und `dotnet format --verify-no-changes` sauber.

**Abgenommen:** B-1203 (`93e4f544`), B-1206 (`6a8fdf8e`). **Angehalten:** B-1205 (Frage an den Vater). **Neu:** B-1300, B-1301 (`idee`).

## Retrospektive Sprint 1

**Nachschau:** B-737 (Stichtag, zuletzt abgenommenes Planer-Increment, Nachtlauf A) an drei benannten Punkten geprüft – Spec
`stichtag.spec.ts` heute grün, Rennen um den zweiten Stichtag über den bedingten Moduswechsel als ersten Schreibschritt
(`PlannerCutoffService.cs:58–63`), leerer Plan am Stichtag ist B-1039-Entscheidung (`:80–84`). Kein Fund, `nachgeschaut: 2026-12-01`.
Index: Nachgeschaut 609 von 669 (vor dieser Nachschau gezählt).

**Was die eigenen Tore durchgelassen haben:**

1. Die Fehlerzahlen in der Begründung: das AK sagte „Fehlerarten“, die User Story „ohne die Fehlerstatistik“. Gebaut und getestet wurde
   gegen das AK. Die Regel steht schon im README („Entscheidung gegen die User Story rechnen, nicht nur gegen die AKs“, B-257/B-327) –
   sie greift beim Ausformulieren, nicht bei einer Story, die schon `geschaetzt` ankommt. Gefunden hat es der Reviewer, weil sein
   Brief die Entscheidung 13 wörtlich nannte.
2. Umsetzungsannahme 3 („nicht ausgewertete Tage fehlen“) stand ohne `Datei:Zeile`; ein Blick in `EvaluateMissingDaysAsync` hätte
   gezeigt, dass alle 28 Tage ausgewertet werden.
3. Die E2E-Spec wurde geschrieben, bevor geprüft war, ob ein scharfer Plan mit Aufgaben am selben Tag herstellbar ist.

**Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 3):** In `pm-loop` Step 5 bekommt jeder Reviewer-Brief die **Ausschlüsse der
User Story** („ohne …“, „nie …“) und die Vater-Entscheidungen als eigene Prüfzeilen mitgegeben, nicht nur die AKs. Begründung: Fund 1
wurde genau deshalb gefunden, weil der Brief die Entscheidung nannte; das war Zufall des Briefs, keine Regel. Kosten: ein Absatz in
`pm-loop`. Kein Tor möglich – der Abgleich Story↔Ausgabe ist eine Lese-, keine Maschinenfrage. Alternativ (stärker, teurer):
Umsetzungsannahmen beim Bauen wie ein Ist-Stand mit `Datei:Zeile` belegen (hätte Fund 3 verhindert).

**Bewusst ungedeckt:** ein wiederholbarer Weg durch den scharfen Plan im Browser (B-1301).

## Sprint 2 — Ziel & Umfang

**Sprint-Ziel:** Der Creator sieht im echten Vokabelbestand, welche Einträge unvollständig sind, legt Genitiv und Grundform an und liest
sie zurück, ohne dass ein Kind etwas davon beim Spielen verliert.
**Umfang:** B-647 (Code-Teil), B-648 (Code-Teil). Beide sind seit Nachtlauf C gebaut und reviewt; offen waren Mutanten-Probe und
Rollengang. Kein neuer Code geplant.
**Entwickler-Brief:** nur Belege nachholen – die vorbereitete Lauf-C-Probe gegen den heutigen Stand neu erzeugen (Zeilen per Text,
M23 an die geteilte Präfix-Schleife angepasst), dazu eine Mutante für den Merge-Fix `b06d9f69` (nur ein **neu** entstehender
Artikel-Widerspruch wird abgewiesen).

## Runde 3 — Rollengang Sprint 2 (Kopie der echten DB, :5201, Browser-Pane)

- **Creator (Konto 1):** `creator/vocabulary?incomplete=true` antwortet am echten Bestand mit en 861, fr 558, la 168 Treffern – das
  Nachfüllen ist der Datenteil B-1220 und wartet auf die Stichprobe des Vaters. Übung „Unit 1 · Birkenbihl: Australien Wort für Wort“
  (Id 108) im Bearbeiten-Dialog: Abschnitt „Wort für Wort“ mit Marke „unvollständig“ an jedem Wort ohne Glosse, Knopfnamen
  „Übernehmen: <Wort> (Satz n)“; für „spiders“ der Vorschlag „Form von „spider“ (Spinne)?“. Bestätigt → Banner „Form angelegt und
  verknüpft.“, die Marke an „spiders“ ist weg; am Server neuer Eintrag `spiders` mit `BaseFormId` → `spider`, `isBaseForm: false`.
  Nebenbefund ohne Zählung: „spider“ steht im Bestand als Wortart „unbestimmt“, darum trägt die Pluralform Verb-Angaben – Datenfrage
  für B-1220. Genitiv anlegen und zurücklesen fährt die E2E `vokabel-genitiv.spec.ts` (in der Probe als F5).
- **Vater, Sohn:** Regressionszeugen – kein Pfad ihrer Ebene im Diff dieses Sprints (keine Code-Änderung); Suite grün.

### Ergebnis Sprint 2

- **Mutanten:** 38 Zeilen (33 Backend, 4 Vitest, 1 Playwright), alle rot; M1, M18, M27 kompilierten als `if (false)` nicht (CS0162)
  und wurden in kompilierbarer Form rot nachgemessen. Neu gegenüber Lauf C: M33 für den Merge-Fix `b06d9f69`. Grundlinie danach grün.
- **Fund-Zähler Sprint 2: 0** – kein Code geändert. Ohne Zählung: Pluralform bekommt Verb-Angaben, wenn die Grundform im Bestand
  „unbestimmt“ ist (Datenfrage für B-1220).
- **B-647 abgenommen.** **B-648 bleibt `in-arbeit`**: nur AK 6 offen (Datenlauf Übung #3), wartet auf die Freigabe des Vaters.
- **Zwischendurch:** Auf Bitte der Orchestrierungs-Sitzung `c93d035b` (B-1260-Vermerk) übernommen → `22e90323`.

## Retrospektive Sprint 2

**Nachschau:** B-1203 und B-1206 (Sprint 1) an drei Punkten – einziger Aufrufer von `TaskReasonsAsync` ist `ChildTodayController.cs:39`,
kein anderer Student-Pfad gibt `DailyTask.Reason` heraus, `ProgressCurvePoint` trägt nur Tag und Zahl. Kein Fund, beide
`nachgeschaut: 2026-12-01`. Index vor dieser Nachschau: Nachgeschaut 610 von 671.

**Was die eigenen Tore durchgelassen haben:** nichts im Increment. Aufgefallen ist das Werkzeug: die Lauf-C-Probe enthielt drei
`if (false)`-Mutanten, die `mutant-probe.py` als „kompiliert nicht“ ausweist – derselbe Fehler wie in Sprint 1 (M6, M7, M14). Das
Skript nennt den Ausweg in seiner Meldung schon; das Muster entsteht beim Schreiben der Mutanten.

**Vorgeschlagener Mechanismus (nur Vorschlag):** `mutant-probe.py` weist eine Mutante, deren `new` auf `if (false)` endet, vor dem Bauen
ab (wie bei falschem `old`), statt einen Build zu verbrauchen. Kosten: wenige Zeilen im Skript; ein Build je solcher Mutante gespart
(heute 6 Builds, je etwa 1 Minute).

## Abschlussbericht

- **Branch:** `claude/nachtlauf-2026-12-01-ffa129` (Worktree `.claude/worktrees/nachtlauf-2026-12-01-ffa129`), Basis `main`
  `e3e35762`; nichts gepusht, nichts nach `main` gemergt. Letzter Commit: siehe `git log` (Abschluss-Commit dieses Laufs).
- **Abgenommen:** B-1203, B-1206 (Sprint 1), B-647 (Sprint 2).
- **Angehalten / wartet:** B-1205 (Vorschlagsregel der Bonusaufgabe), B-580 (gegen Leitbild Privatlehrer?), B-648 (AK 6 Datenlauf).
- **Neu angelegt:** B-1300 (Begründung in Kindersprache, `idee`), B-1301 (E2E-Naht scharfer Plan, `idee`).
- **Testzahlen am Ende:** .NET (Release) 3006/3006, Vitest 1611/1611, `tsc -b` und `dotnet format --verify-no-changes` sauber;
  E2E `stichtag.spec.ts` + `tagesplan-schatten.spec.ts` grün (2 passed), `vokabel-genitiv.spec.ts` als Grundlinie der Probe grün.
- **Migrationen:** keine.
- **Retro-Vorschläge (nicht gelandet):** Reviewer-Briefe tragen die Ausschlüsse der User Story mit (Sprint 1); `mutant-probe.py`
  weist `if (false)`-Mutanten vor dem Bauen ab (Sprint 2).
- **Offene Fragen an den Vater:**
  1. B-1205: Woraus wählt der Planer die Bonusaufgabe, wie viele am Tag, und was gilt an einem Tag ohne Überhang?
  2. B-580: verwerfen oder als Stoff-Lieferant für den Tagesplaner neu zuschneiden?
  3. B-1206: Wortwahl der Kindfassung „am letzten Lerntag mehr falsch als richtig“ in Ordnung?
  4. B-1300: eigene Kindersprache und Übersetzung der Begründung?
  5. B-648: Datenlauf für Übung #3 freigeben; B-647: Tipp-Änderung bei 7 Seed-Einträgen (keiner in einem aktiven Plan) zur Kenntnis.
- **Nicht angefasst, weiter baubar** (geschätzte Wünsche außerhalb der Sperrliste): B-596, B-604, B-625, B-631, B-638, B-650, B-681,
  B-739, B-223.
