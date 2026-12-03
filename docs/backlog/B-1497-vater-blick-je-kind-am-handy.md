---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/backend, rolle/supervisor]
aliases: [Ein Blick je Kind, Vater-Startseite Kurs Hausaufgaben Klassenarbeit]
status: abgenommen
prio: P1
art: Wunsch
groesse: M
wo: backend+frontend
migration: nein
vertragsbruch: nein
quelle: Vater, Sitzung 2026-12-03 („am Handy zu unübersichtlich")
grund: ""
ersetzt_durch: []
nachgeschaut: "2026-12-03"
---

# B-1497 · Ein Blick je Kind: auf Kurs, Hausaufgaben, nächste Klassenarbeit

Der Vater hat die Startseite am Handy angesehen und fand sie zu unübersichtlich. Er will **primär** sehen: Sind die
Kinder on track? Machen sie ihre Hausaufgaben? Wann ist die nächste Klausur?

## User Story

Als *Vater* möchte ich am Handy je Kind auf einen Blick sehen, ob es mit seiner Pflicht auf Kurs ist, wie seine
Hausaufgaben stehen und wann die nächste Klassenarbeit ist, damit ich nicht erst durch vier Seiten tippen muss.

## Ist-Stand vorher (390 px, Kopie der echten DB, `main` 2331ee92)

- Die Navigation brach in vier Zeilen um und füllte den halben ersten Bildschirm.
- Die Kind-Karte zeigte nur heute (Antworten, „Tagesziel 1 von 8", Münzen); keine Woche, keine Hausaufgaben, keine
  Klassenarbeit. „Einlösen" stand auch leer da, die Zeitleiste lud immer mit.
- Die nächste Klassenarbeit stand nur auf `/vater/class-tests`, je Kind, unter dem Anlegeformular.

## Entscheidungen

1. **Ein Endpunkt** `GET supervisor/children/at-a-glance` (API-First) statt Fan-out im Frontend: je Kind Pflicht,
   Hausaufgaben, nächste Klassenarbeit, fehlende Noten. Er rechnet nichts selbst – Tage aus
   `ChildrenDashboardService.ChildDaysAsync` (dieselbe Regel wie die Zeitleiste), Wortstand aus dem neuen
   `ClassTestReadinessService` (vorher im Student-Controller).
2. **Kurs** wird nur an den sieben **abgeschlossenen** Tagen vor heute gemessen; ein Blick am Morgen ist kein
   verpasster Tag. 0 verpasste Pflichttage = grün, 1 = gelb, ab 2 = rot, keine Pflicht = neutral.
3. Die Pflicht ist alles oder nichts; dahinter steht darum der **Anteil geschaffter Ziele** der Woche
   („6 von 6 Tagen verpasst · 39 % der Ziele").
4. **Hausaufgaben** aus Puglings eigener Tabelle (auch die aus WebUntis übernommenen), nicht live aus WebUntis:
   versäumt, offen, heute erledigt, zum Abnehmen. „Versäumt" folgt **derselben Regel wie der Münz-Malus**
   (`HomeworkService.IsMissed`, aus `SettleAsync` herausgezogen): bis Ende des Fälligkeitstags nichts abgegeben, vorher
   gestellt, nicht in einer Pause – nicht der Status. Rechtzeitig abgegeben und später zurückgegeben ist nicht versäumt.
   Eine abgegebene Aufgabe zählt nur unter „zum Abnehmen", nicht zugleich als „heute erledigt" (Review-Fund).
5. „Welche Klassenarbeit kommt als Nächstes" ist eine Regel (`ClassTestReadinessService.Upcoming`) für den Countdown
   des Kindes und den Blick des Vaters.
6. Die Navigation bleibt vollständig, steht am Handy aber in **einer** wischbaren Zeile; die Seite scrollt nie seitlich.
7. „Einlösen" erscheint nur, wenn etwas ansteht; der Verlauf ist eingeklappt und lädt erst beim Aufklappen.

## Akzeptanzkriterien

- [x] AK 1: Je Kind drei Zeilen mit Weg dahinter: Kurs → Auswertung, Hausaufgaben → Kind-Hub „Hausaufgaben",
  Klassenarbeit → `class-tests?childId=`. (`VaterDashboard.test.tsx`)
- [x] AK 2: Ein Plan von heute ist auf Kurs, ein Kind ohne Plan ohne Pflicht, eine liegengelassene Woche rot.
  (`ChildrenGlanceTests.Pflicht_Wird_An_Abgeschlossenen_Tagen_Gemessen`, rote Probe: Fenster mit heute → fällt dort)
- [x] AK 3: Jede Hausaufgabe landet in höchstens einem Topf; „versäumt" folgt der Malus-Regel. (`ChildrenGlanceTests`,
  rote Probe: Status-Regel statt `IsMissed` → 4 statt 2 versäumt)
- [x] AK 4: Nächste Arbeit = früheste geplante ab heute; Abgesagtes und Vergangenes nicht; fehlende Noten gezählt.
- [x] AK 5: Fällt der Blick aus, bleibt der Tagesstand stehen und der Fehler ist zu sehen.
- [x] AK 6: Nur der Vater liest den Blick; ein Kind bekommt 403.
- [x] AK 7: Am Handy (390 px) stehen Kopfzeile und Navigation in je einer Zeile; geprüft an einer Kopie der echten DB.

## Beobachtung aus der Probe (offen, eigene Frage)

An der DB-Kopie vom 2026-12-03 haben **alle drei** Kinder an jedem der sechs Pflichttage der Vorwoche die Pflicht
verpasst (die bestehende Zeitleiste sagt dasselbe), bei 16–39 % geschafften Zielen und 5–9 Tageszielen. Entweder hängen
die Kinder wirklich hinterher, oder die Tagespflicht ist zu groß geschnitten – das entscheidet der Vater, nicht die Ampel.
