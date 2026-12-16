# Sitzung 2026-12-16 – Spur D (Vater-Web)

Branch `nachtlauf/2026-12-16-vaterweb`, keine Migration, nichts gepusht.

## B-5207 „Schon durchgenommen“ aus Hausaufgaben-Stoff

- Am Code geprüft: `Homework.StoffSeriesUnitId` ist die bestätigte Zuordnung (B-3100), `PositionResponse` trug den Lehrwerk-Bezug (B-590).
- Gebaut: `PositionResponse.InSchoolStuff` (additiv, Default `false`), berechnet im `PlanPositionsController` mit **einer** Abfrage je Lesen eines Plans: Unit der Übung = Unit einer bestätigten Hausaufgabe des Kindes, fällig in den letzten 28 Tagen. Nur Anzeige: Marke „im Schulstoff“ in der Positionszeile des Vater-Plans.
- Tests: `SchoolStuffMarkTests` 3/3, `PositionLehrwerkBezugTests` 1/1, Vertrags-/Routentests 5/5; Vitest `PlanPositionsLehrwerk` 4/4; `tsc -b` grün.
- Rote Probe: Zeitfenster entfernt → `Alte_Hausaufgabe_markiert_nichts` fällt. Probe „Bestätigungsfilter entfernen“ blieb grün (äquivalent: eine unbestätigte Hausaufgabe hat keine Unit-Id); die Absicherung „Vorschlag zählt nicht“ trägt der Test `Ein_Vorschlag_ohne_Bestaetigung_markiert_nichts` nur gegen das Lesen des Vorschlags.
- Reviewer (Frontend): kein Blocker; `title`-Erklärung entfernt (Konvention fieldHelp), Query-Straffung nicht nötig.
- Stufe: `abgenommen` nur mit Rollengang-Ersatz (Integrationstest + Render-Test), kein Browser-Gang.

## B-1800 Teil 2 – Paket 1 (Auswahlfelder des Katalogs)

- 13 stumme Abfragen versorgt mit `ListenAusfall`: `ExerciseFilterBar` (4, ein Kasten für Reihen/Units/Arten/Themen), `VaterExercises` (2), `VaterExerciseCreate` (3), `PlanPositions` (Fächer), `VaterClassTests` (Fächer), `VaterInhalte` (2). Wächter `STUMME_ABFRAGEN_STAND` 40 → 27.
- Tests: neu `ExerciseFilterBar` (Kasten + Retry), `VaterInhalte` (Kasten); Vitest gesamt 201 Dateien / 2292 Tests grün, `tsc -b` grün. Rote Probe: `ExerciseFilterBar.tsx` auf HEAD → Kastentest und Wächter fallen (2 von 2).
- Reviewer: Layout-Fund in `VaterClassTests` (Grid statt Flex) behoben; Retry-Test für `VaterExerciseCreate`/`VaterExercises` nicht ergänzt (Wächter hält die Anzeige, Retry-Muster ist in `ExerciseFilterBar` belegt).

## B-1800 Teil 2 – Paket 2 (Kinder-/Plan-/Ziele-Seiten)

- 14 stumme Abfragen versorgt (`ListenAusfall`, je Seite ein geteilter Kasten): `VaterZiele` (5, davon 3 im `ScopePicker`), `VaterVocab` (3), `VaterPlaene` (2), `VaterPlanCreate`, `VaterKinder`, `VaterKindRahmen`, `VaterKindUebersicht`. Wächter 27 → 13.
- Tests: neu `VaterPlaene.test.tsx` (Kasten + Retry, nur die gescheiterte Liste wird neu geladen); Vitest gesamt 2293 grün vor dem Gating-Test, `tsc -b` grün. Rote Probe: `VaterPlaene.tsx` auf HEAD → Kastentest und Wächter fallen (2 von 2).
- Reviewer: Grid-Platzierung im `ScopePicker` behoben (`gridColumn`), Gating-Test ergänzt. **Offen:** der `ScopePicker` steht je Lernziel einmal im DOM; fallen die drei Abfragen aus, erscheint der Kasten mehrfach (kein falscher Inhalt, aber wiederholte Meldung) – Abfragen nach oben in `Objectives` ziehen wäre der saubere Weg.
- Rest: 13 stumme Abfragen (ChildrenTimeline, ExerciseFilterBar-frei, VaterAuswertung 1, VaterClassTests 2, VaterHausaufgabenUebersicht, VaterKind 2, VaterPlanDetail 2, VaterProfil 2, VaterShop, VaterWizard).
