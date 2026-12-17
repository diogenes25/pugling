---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P1
art: Wunsch
groesse: "M"
wo: "backend"
migration: "nein"
vertragsbruch: "nein"
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
unverifiziert: false
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-12-11
---

# B-1563 · Tagespflicht je Tag deckeln; vor einer Klassenarbeit die Generalprobe nach oben

Heute sind 7 Französisch-Pflichten offen und 164 fällige Karten liegen in vier Positionen (Pos. 166: 58, Pos. 202: 40, Englisch Pos. 133: 46, Pos. 165: 20). Der Contrôle ist am selben Tag, die Generalprobe steht nicht vorn.

## User Story

Als Vater möchte ich, dass Friedrich pro Tag eine machbare Menge bekommt und vor einer Klassenarbeit zuerst die Generalprobe übt.

## Ist-Stand am Code

- Neue Wörter sind pro Position gedeckelt: `backend/Pugling.Api/Services/Shared/PositionPlayService.cs:306` (`pos.NewItemsPerDay`).
- Fällige Karten sind **nicht** gedeckelt: die Menge kommt aus `DueItemIndicesAsync`, `PositionPlayService.cs:610`.
- Die Tagesliste zeigt `DueCount` je Position ungekürzt (`Services/Shared/ChildDayRollup.cs:28–29`).
- Eine Vorlaufregel vor Klassenarbeiten gibt es nicht. Die Termine stehen in der Tabelle `Klassenarbeiten`, werden aber für die Planung nicht gelesen.

## Die echte Lücke

Es gibt keine Tageskappe für fällige Karten, und Klassenarbeiten steuern den Plan nicht. Der Rückstand wächst, bis er die Tagesliste erschlägt.

## Offene Punkte

1. **Entscheidung nötig:** Wie viele fällige Karten zeigt die Tagesliste höchstens? Vorschlag: 20, der Rest rutscht auf den Folgetag.
2. **Entscheidung nötig:** Wie viele Tage vor einer Klassenarbeit wird die Generalprobe Pflicht? Vorschlag: 3.
3. Bleiben Karten, die auf den Folgetag rutschen, fällig? Empfehlung: ja, nichts geht verloren.
4. Woher kommt der Termin? Vorerst die bestehende Klassenarbeit-Zuordnung; WebUntis-Import ist nicht Teil dieser Story.

## Entscheidungen

1. **Kappe: 20 fällige Karten je Position und Tag.** Begründung: 20 ist für Friedrich an einem Tag machbar und trägt den Rückstand über Tage. Kosten: die Zahl `DueCount` in der Tagesliste wird kleiner als die echte Fälligkeit; der Rest steht am Folgetag.
2. **Vorlauf: 3 Tage vor einer Klassenarbeit wird die Generalprobe Pflicht.** Kosten: die Generalprobe läuft drei Tage länger als Pflicht.
3. **Nicht gespielte Karten bleiben fällig.** Begründung: nichts geht verloren, der Leitner-Stand bleibt richtig. Kosten: der Rückstand wächst, wenn man nie aufholt; das zeigt die Tagesliste offen.
4. **Termin: bestehende Klassenarbeit-Zuordnung, kein WebUntis-Import.** Begründung: die Zuordnung existiert bereits; ein Import ist eine eigene Story. Kosten: ein Termin muss manuell gepflegt werden.

## Akzeptanzkriterien (Entwurf)

1. Die Tagesliste zeigt je Position höchstens die vereinbarte Kartenzahl; der Rest ist am Folgetag fällig, nicht verloren.
2. Drei Tage vor einer hinterlegten Klassenarbeit ist die zugehörige Generalprobe als Pflicht gelistet und steht oben.
3. Ohne Klassenarbeit ändert sich die Liste nicht.

## Schätzung

Größe: M. Wo: backend (Kappe in der Tagesberechnung und in der Lernrunde über `DueItemIndicesAsync`, `PositionPlayService.cs:610`; Vorlauf über `Klassenarbeiten`). Keine Migration. Vertragsbruch: nein; die Tageszahlen ändern sich im bestehenden Feld `DueCount`.

Angriffsplan: Kappe als eine Stelle, die Tagesliste und Lernrunde gleich berechnen (sonst zeigt die Liste 20 und die Runde spielt 40); danach Vorlauf. Risiko: Tagesliste und Runde laufen auseinander. Testweg: Integrationstest mit 45 fälligen Karten (Liste 20, Runde 20, Rest am Folgetag fällig), Klassenarbeit in 3 Tagen (Generalprobe oben), ohne Klassenarbeit unverändert.

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-08** — ausformuliert: Ist-Stand mit Datei:Zeile belegt. Offen: Kartenzahl und Vorlauf (Entscheidungen).
- **2026-12-08** — Entscheidung (Nutzer): Kartenkappe 20 je Position, Vorlauf der Generalprobe 3 Tage. Die Empfehlungen zu verbleibenden Karten und Terminquelle sind noch nicht bestätigt.
- **2026-12-08** — Entscheidungen 1–4 vom Nutzer bestätigt (Empfehlungen übernommen). Gegrillt, geschätzt.
- **2026-12-08** — Teil 1 (Kappe) gebaut: eine Stelle für Tagesliste, Lernrunde und Überfällig-Zählung – `PositionPlayService.WithinDailyCardCap` in `DueItemIndicesAsync` (nach Umfang und Tagesdosis, nur `dueOnly` und Leitner). Aufrufer einzeln gelesen: Rundenstart (`PositionPracticeController.cs:149`, Lern- und Klausurmodus gedeckelt, freies Üben „Info“ bewusst nicht – es zählt für nichts), `DueCount` (`PositionProgressService.ComputeDayAsync`), `OverdueCardsAsync` (zählt laut eigener Regel nur Karten, die die Runde spielt – folgt damit der Kappe). Je Tag, nicht je Runde: heute schon gespielte Karten zählen gegen die 20, eine heute falsch beantwortete und wieder fällige kommt trotzdem. Reihenfolge des Schnitts: gelernte Karten, die am längsten fällige zuerst, dann neue in Buchreihenfolge – unabhängig von der Sortierung der Runde, damit alle Aufrufer dieselben Karten schneiden. **Bewusst nicht gedeckelt:** der Positions-Test (`DailyTestPortion` fragt weiter alles Fällige ab) – nicht Teil der AKs, wird als eigene Frage notiert, falls der Test lang wird.
- **2026-12-08** — **Befund gegen die Story (Teil 2, Vorlauf der Generalprobe): Prämisse falsch, nicht gebaut.** Die Story sagt „Eine Vorlaufregel vor Klassenarbeiten gibt es nicht“. Am Code: es gibt sie seit B-752 – `ClassTestPrepService` macht im Fenster vor einer geplanten Klassenarbeit jede Übung ihres Bündels (`KlassenarbeitExercises`) zur Tagespflicht im aktiven Plan des Fachs, Fenster `PrepWindowDays` je Klassenarbeit, Vorgabe `ClassTestPrep:DefaultWindowDays = 7`. Auf der Kopie: Friedrichs Contrôle (Klassenarbeit 5, 8.12.) hat sechs Bündel-Übungen, die Vorbereitung lief seit 2.12. Eine Übung oder Position namens „Generalprobe“ gibt es in Friedrichs Daten nicht. Entscheidung 2 („3 Tage“) und AK 2 („die zugehörige Generalprobe … steht oben“) lassen sich ohne Rückfrage nicht abbilden, ohne einen zweiten Vorlauf neben B-752 zu bauen (Parallel-Stack). Offen beim Nutzer: (a) „Generalprobe“ = die B-752-Vorbereitungspositionen; dann nur Sortierung „oben“ bauen, Fenster bleibt 7 oder wird für Friedrich auf 3 gestellt (Daten, kein Code); (b) eine eigene Generalprobe-Position je Klassenarbeit (neue Regel, eigene Story); (c) Teil 2 abtrennen. Status bleibt `in-arbeit`.
- **2026-12-08** — Review-Fund „Kappe hält neue Wörter auf“ zuerst so eingearbeitet, dass die Kappe nur gelernte Karten zählt. **Zurückgenommen** nach dem Rundgang auf der Kopie: Friedrichs Position 202 zeigte dann 36 Karten (20 gelernte + 16 neue aus der Tagesdosis) – das bricht AK 1 („höchstens die vereinbarte Kartenzahl je Position“). Gilt jetzt wörtlich: höchstens 20 Karten je Position und Tag, neue eingeschlossen; gelernte zuerst (am längsten fällig), neue füllen den Rest in Buchreihenfolge. Der Tag einer Wiederholung ist der deutsche Lerntag (B-730).
- **2026-12-08** — Abnahme-Belege je Fall (Teil 1):
  - AK 1 (Tagesliste und Runde zeigen höchstens 20, dieselben) → `backend/Pugling.Api.Tests/TageskappeTests.cs:130` – Mutanten K1, K2, K4.
  - AK 1 (neue Wörter zählen mit) → `TageskappeTests.cs:192` (K5, K9) und `:205` (Rest füllen); heutige Wiederholungen zählen mit → `:224` (K8).
  - AK 1 (Rest am Folgetag fällig, nicht verloren) → `TageskappeTests.cs:174`.
  - Je Tag, nicht je Runde; heute falsch beantwortete Karte kommt wieder → `TageskappeTests.cs:157` – K6.
  - Tagesgrenze in deutscher Zeit → `TageskappeTests.cs:248` – K7.
  - Freies Üben ungedeckelt → `TageskappeTests.cs:144` – K3.
  - AK 2 und AK 3 (Generalprobe) → nicht gebaut, siehe Befund oben; offen beim Nutzer.
- **2026-12-08** — Zusatzentscheidungen beim Bau (vom Nutzer zu bestätigen): (1) Schnittreihenfolge: gelernte zuerst, am längsten fällig zuerst, dann neue. Folge: solange der Rückstau ≥ 20 ist, kommen keine neuen Wörter (Friedrich: Position 202 hat 24 fällige gelernte – zwei Tage ohne neue Wörter). (2) Freies Üben (Info) ungedeckelt. (3) Der Positions-Test bleibt ungedeckelt. (4) `dueCount` nennt nur die heutigen Karten; den Rückstau über 20 sieht der Vater nicht mehr als Zahl – falls gewünscht, eigene Story (z. B. Feld `dueTotal`).
- **2026-12-08** — Mutanten-Probe (Debug, `.claude/scripts/mutant-probe.py`, gemessen an `d0908fc0 + Arbeitsbaum geändert`, 13:07; Grundlinie danach grün):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| K1 | backend/Pugling.Api/Services/Shared/PositionPlayService.cs:25 (Kappe 20→45) | red | red |  |
| K2 | PositionPlayService.cs:653 (Kappe aus) | red | red |  |
| K3 | PositionPlayService.cs:653 (auch freies Üben gedeckelt) | red | red |  |
| K4 | PositionPlayService.cs:765 (Schnitt nach Index statt Fälligkeit) | red | red |  |
| K5 | PositionPlayService.cs:764 (neue vor gelernten) | red | red |  |
| K6 | PositionPlayService.cs:767 (heute wiederholte nicht durchlassen) | red | red |  |
| K7 | PositionPlayService.cs:775 (Tag nach UTC) | red | red |  |
| K8 | PositionPlayService.cs:654 (heutige Wiederholungen zählen nicht) | red | red |  |
| K9 | PositionPlayService.cs:768 (neue Wörter an der Kappe vorbei) | red | red |  |

- **2026-12-08** — Rundgang als Friedrich (Kopie, Stand nach allen Edits): Startseite zeigt je Wortliste höchstens „20 Karten fällig“; Position 202 (24 fällige gelernte + Dosis 16 neue) startet mit „noch 20 Karten“, Sitzung `Order` 20. Nach der Zurücknahme gemessen; vorher zeigte dieselbe Position 36.
- **2026-12-08** — **Entscheidung (Nutzer): „Wiederholung zuerst“.** Höchstens 20 Karten je Position und Tag, gelernte zuerst, neue füllen den Rest; die Tagesdosis gilt nur, soweit Platz ist. Damit ist Zusatzentscheidung (1) bestätigt. Folgen: `VierWochenTests.cs:147` bewusst angepasst (neue Wörter fallen nur an Tagen mit voller Runde unter die Dosis); der Tagestest fragt neue Wörter nur im Platz der Kappe ab (`PositionPlayService.DailyTestPortion`), sonst hätte er die zurückgehaltenen Wörter eingeführt (zweites Backend-Review) → `TageskappeTests.cs:264`, Mutante K10 rot. Weiter offen: die *bekannten* fälligen Karten fragt der Tagestest ungekappt ab (Zusatzentscheidung 3).
- **2026-12-08** — **Entscheidung (Nutzer): Vorrang-Regel für Klausurstoff.** Im Vorbereitungsfenster einer geplanten Klassenarbeit (B-752: `PrepWindowDays` oder Vorgabe 7 Tage, der Klausurtag selbst zählt nicht) spielt eine Position, deren Übung im Klausur-Bündel liegt (direkt oder über Tags, `ClassTestBundle`), ihre **neuen Wörter zuerst**; Wiederholungen füllen den Rest. Die Kappe von 20 bleibt. Der Tagestest folgt derselben Regel und fragt im Fenster die Dosis neuer Wörter neben dem Rückstau ab. Gebaut in `PositionPlayService.NewContentFirstAsync` (Fensterregel als statische Überladung `ClassTestPrepService.InWindow`, keine neue Abhängigkeit, keine Migration); die Klausur-Abfrage läuft nur, wo die Kappe überhaupt schneidet. Belege:
  - Im Fenster neue zuerst, Kappe bleibt → `backend/Pugling.Api.Tests/TageskappeTests.cs:304` – V1, V2, V3.
  - Übung nicht im Bündel / außerhalb des Fensters / Klausurtag / eigenes Fenster 2 Tage → `TageskappeTests.cs:323` – V4, V6, V7.
  - Tagestest-Anteil im Fenster → `TageskappeTests.cs:336` – V5; Endpunkt reicht den Schalter durch → `:359` – V8.
  - Auf der Kopie nicht vorführbar: Friedrichs Contrôle ist heute (8.12.), der Tag selbst liegt nicht im Fenster.

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| V1 | backend/Pugling.Api/Services/Shared/PositionPlayService.cs:771 (Reihenfolge ohne Schalter) | red | red |  |
| V2 | PositionPlayService.cs:659 (Schalter nie gesetzt) | red | red |  |
| V3 | PositionPlayService.cs:658 („Kappe schneidet“ nie wahr) | red | red |  |
| V4 | PositionPlayService.cs:799 (jede Klausur im Fach zählt) | red | red |  |
| V5 | PositionPlayService.cs:847 (Tagestest ohne Schalter) | red | red |  |
| V6 | backend/Pugling.Api/Services/Shared/ClassTestPrepService.cs:75 (Vorgabefenster +30) | red | red |  |
| V7 | ClassTestPrepService.cs:77 (eigenes Fenster ignoriert) | red | red |  |
| V8 | backend/Pugling.Api/Controllers/Student/PositionTestsController.cs:200 (Endpunkt reicht Schalter nicht durch) | red | red | erst nach dem API-Test rot |

Gemessen in Debug an `e6526b9a + Arbeitsbaum geändert`, 2026-12-08 16:04 (V8 nachgemessen); Grundlinie danach grün.

- **2026-12-08** — Code-Review nachgearbeitet: der Schnitt der Kappe hielt eine vom Vater im Nachtrag wiederholte Karte für ein neues Wort (`IntroducedAt` bleibt dort leer, B-433) und stellte sie hinter alle gelernten, obwohl sie überfällig war. Neu gilt als „neu“ nur eine nie wiederholte Karte (`PositionPlayService.NewForCap`: ohne Zeile oder ohne Einführung und ohne Wiederholung). Beleg → `backend/Pugling.Api.Tests/TageskappeTests.cs:382`, rote Probe (Sortierung wieder nach `IntroducedAt`) rot. Die Tagesdosis zählt solche Karten weiter als neu – unverändert, nicht Teil dieser Story.

- **2026-12-09** — Teil 2 nach Entscheidung des Nutzers („Generalprobe“ = die B-752-Vorbereitungspositionen, nur sortieren): `PositionProgressService.PreparationFirstAsync` stellt in `ComputeChildDayAsync` Positionen mit `SourceKlassenarbeitId` einer noch geplanten, künftigen Klassenarbeit nach vorn (stabil, sonst Serverreihenfolge). Fenster und Vorbereitung bleiben B-752 (7 Tage, je Arbeit einstellbar) – die „3 Tage“ aus Entscheidung 2 sind damit nicht gebaut; bei Bedarf `PrepWindowDays` der Klassenarbeit auf 3 setzen (Daten). Das Frontend gruppiert nach Fach und behält die Serverreihenfolge, `naechstePositionId` zeigt damit auf die Vorbereitung.
  - AK 2 (Generalprobe steht oben) → `backend/Pugling.Api.Tests/VorbereitungObenTests.cs` `A_position_preparing_a_planned_test_stands_on_top` – Mutante M1 (Sortierschlüssel konstant) → red.
  - AK 3 (ohne Klassenarbeit unverändert) → `Without_a_class_test_the_day_keeps_the_plan_order`.
  - Geschriebene Arbeit hebt nicht mehr an → `A_test_that_was_written_no_longer_lifts_its_position` – Mutante M2 (Statusfilter weg) → red.
  - Offen: Review (`pugling-reviewer`), Rollengang gegen die Kopie, Test-Tor über die ganze Suite.
- **2026-12-09** — Review (`pugling-reviewer`): kein Blocker. Eingearbeitet: Doku nennt jetzt ehrlich „geplant und noch voraus“ (das Fenster prüft B-752 beim Anlegen der Positionen, nicht die Sortierung); zwei Grenzfälle ergänzt – Termin heute → `A_test_dated_today_is_no_longer_ahead_and_does_not_lift` (Mutante `>=` → red), abgesagte Arbeit → `A_cancelled_test_does_not_lift_its_position` (Mutante ohne Statusfilter → red, zusammen mit „Written“). Alle Leser von `ChildDayRollup.Positions` gelesen: ordnungsunabhängig (HashSets/Zählung); `ChildQueueService.Ordered` sortiert stabil, Vorbereitung rückt nur bei gleichem Preis und Fach nach vorn. Bewusst nicht gebaut: Fensterprüfung in der Sortierung, Test über Queue/Bonus-Pfade.
- **2026-12-09** — Rollengang: nicht an der Kopie gelaufen. Friedrichs Contrôle war am 8.12.; heute hat die Kopie keine geplante Klassenarbeit mit Vorbereitung, die Liste bliebe ohnehin unverändert. Maschinell belegt nur durch die fünf Integrationstests; ein Mensch müsste vor der nächsten Klassenarbeit prüfen, dass die Vorbereitung oben steht.
- **2026-12-09** — Rollengang an der Kopie: Friedrichs Mathe-Klassenarbeit (Nr. 6, 16.12., Bündel 142–145) startete
  am 9.12., aber alle vier Übungen standen schon im Plan 19 – B-752 legte darum keine Vorbereitungs-Position an, und
  `PreparationFirstAsync` hob nichts (Französisch führte den Tag). Gegenprobe mit einer Arbeit, deren Übung nicht im
  Plan stand (Vater legt „Rollengang: Petit contrôle Unité 6“ für den 12.12. mit Fenster 3 an): Position 270 entsteht
  (Tagespflicht bis 11.12., `SourceKlassenarbeitId` 8), steht in `today.positions` an erster Stelle und im Pfad als
  „Abschnitt 1 … START“, Link „als Nächstes dran“.
- **2026-12-09** — `pugling-reviewer` bestätigt den Befund als Lücke von AK 2 (zwei Lesarten von „Klausurstoff“: die
  Kappe liest die Bündel-Mitgliedschaft samt Fenster, die Sortierung nur `SourceKlassenarbeitId`; B-752 selbst zählt
  Bündel-Übungen im Plan zur Vorbereitung, `ClassTestPrepService.SummaryAsync`). Gezählter Review-Fund 1 dieses Sprints,
  sofort behoben (`a1f3c5c0`): angehoben wird zusätzlich eine Position mit heutiger Tagespflicht, deren Übung (oder
  Ziel-Übung eines Aufbaupfads) im Bündel einer geplanten Arbeit ihres Fachs mit offenem Fenster liegt; die Regel lebt
  an einer Stelle (`PositionPlayService.ClassTestBundlesInWindowAsync`, auch von `NewContentFirstAsync` gelesen). Freie
  und wöchentliche Positionen bleiben unten. Belege → `backend/Pugling.Api.Tests/VorbereitungObenTests.cs`
  `A_daily_position_whose_exercise_is_in_an_open_bundle_stands_on_top` (M1), `A_bundle_position_without_a_daily_duty_is_not_lifted`
  (M3), `A_bundle_test_of_another_subject_does_not_lift` (M4), `A_bundle_test_outside_its_window_does_not_lift` (M5) – alle
  rot; Doku `ChildDayRollup.Positions` nachgezogen. Nach dem Fix an der Kopie (Neustart, Stand 10.12.): Mathe Pos. 211
  steht in `today.positions` vorn, im Browser „Kapitel III · Scheitelpunktform …, als Nächstes dran“.
- **2026-12-09** — Abnahme. Teil 2 wie vom Vater entschieden (Variante a, Fenster aus B-752: 7 Tage oder je Arbeit
  einstellbar; die „3 Tage“ aus Entscheidung 2 sind Daten, nicht Code). Suite `dotnet test Pugling.sln -c Release` 3446 grün (exit 0, an `5e6c952d`), Vitest 1885 grün (166 Dateien), `tsc -b` sauber, E2E `lernkarte-leichter`, `truhe`, `zwei-faecher` 3 passed. Mutanten K1, M1, M3, M4, M5 rot.
  Commits `f002c9c9`, `f7c5b5b9`, `cefb46a4`, `a1f3c5c0`. Offen bleibt nur Zusatzentscheidung 3 (Tagestest fragt
  bekannte fällige Karten ungekappt) – bewusst, kein Teil der AKs. **Abgenommen.** Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
- **2026-12-11** — nachgeschaut (Nachtlauf a, Retro Sprint 1): geprüft `PositionProgressService.PreparationFirstAsync` (`:608-637`) gegen `ClassTestPrepService.AlignSpansAsync` und `PositionPlayService.ClassTestBundlesInWindowAsync` (`:809-822`, Fensterregel = `ClassTestPrepService.InWindow` mit dem konfigurierten Standard – stimmt). **Zwei Entgleitungen:** die Test-Fixture schrieb in die Standard-DB (bereits [B-1581](B-1581-vorbereitung-oben-tests-schreiben-in-die-standard-db.md), Fixture in `a1f3c5c0` behoben, Tor jetzt in Sprint 1); und die `made`-Hälfte hebt jede Position mit Quelle einer geplanten, noch kommenden Arbeit an – ohne Fenster, ohne Fach und auch geschlossene → [B-1650](B-1650-vorbereitung-oben-nach-fachwechsel-ohne-fachpruefung.md) (nur Reihenfolge).
