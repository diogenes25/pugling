# Sitzung 2026-12-16 – Spur D (Vater-Web)

Branch `nachtlauf/2026-12-16-vaterweb`, keine Migration, nichts gepusht.

## B-5207 „Schon durchgenommen“ aus Hausaufgaben-Stoff

- Am Code geprüft: `Homework.StoffSeriesUnitId` ist die bestätigte Zuordnung (B-3100), `PositionResponse` trug den Lehrwerk-Bezug (B-590).
- Gebaut: `PositionResponse.InSchoolStuff` (additiv, Default `false`), berechnet im `PlanPositionsController` mit **einer** Abfrage je Lesen eines Plans: Unit der Übung = Unit einer bestätigten Hausaufgabe des Kindes, fällig in den letzten 28 Tagen. Nur Anzeige: Marke „im Schulstoff“ in der Positionszeile des Vater-Plans.
- Tests: `SchoolStuffMarkTests` 3/3, `PositionLehrwerkBezugTests` 1/1, Vertrags-/Routentests 5/5; Vitest `PlanPositionsLehrwerk` 4/4; `tsc -b` grün.
- Rote Probe: Zeitfenster entfernt → `Alte_Hausaufgabe_markiert_nichts` fällt. Probe „Bestätigungsfilter entfernen“ blieb grün (äquivalent: eine unbestätigte Hausaufgabe hat keine Unit-Id); die Absicherung „Vorschlag zählt nicht“ trägt der Test `Ein_Vorschlag_ohne_Bestaetigung_markiert_nichts` nur gegen das Lesen des Vorschlags.
- Reviewer (Frontend): kein Blocker; `title`-Erklärung entfernt (Konvention fieldHelp), Query-Straffung nicht nötig.
- Stufe: `abgenommen` nur mit Rollengang-Ersatz (Integrationstest + Render-Test), kein Browser-Gang.
