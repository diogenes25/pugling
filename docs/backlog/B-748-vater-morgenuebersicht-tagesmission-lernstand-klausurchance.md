---
tags: [typ/story, status/geschaetzt, bereich/auswertung, bereich/klassenarbeit, rolle/supervisor]
aliases: [Vater-Morgenübersicht, Tagesmission geschafft, Klausurchance]
status: geschaetzt
prio: P1
art: Wunsch
groesse: M
wo: beides
migration: nein
vertragsbruch: nein
quelle: Nutzer, Sitzung 2026-11-20
grund: ""
ersetzt_durch: []
---

# B-748 · Vater-Übersicht: Tagesmission geschafft? Lernstand? Chance auf die nächste Klausur?

Dem Vater liegt vor allem daran, dass ein Kind **mindestens die Tagesmission** geschafft hat — davon hängt ab, ob er die
Münzen überhaupt einlösen will. Er braucht deshalb in der Übersicht **sehr schnell** und je Kind drei Antworten: Hat das Kind
den **Vortag** richtig gearbeitet (Tagesmission erfüllt ja/nein)? Wie ist der **Lernstand**? Und wie hoch ist die
**Wahrscheinlichkeit, das nächste Ziel (die nächste Klausur) mit dem aktuellen Lernstand zu schaffen**?

## User Story

Als *Vater* möchte ich beim Öffnen der Übersicht je Kind sofort sehen, ob es gestern die Tagesmission geschafft hat, wie sein
Lernstand ist und wie wahrscheinlich es die nächste Klausur besteht, damit ich entscheiden kann, ob ich Münzen einlöse, und
gezielt auf das Kind eingehen kann.

## Hinweise für das Ausformulieren (ungeprüft, nicht der Ist-Stand)

- Berührt vermutlich [B-39](B-39-supervisor-dashboard.md) (Supervisor-Dashboard, abgenommen) — zuerst prüfen, was dort schon
  zeigt, ob die Tagesmission des Vortags dort erkennbar ist; die Idee ist womöglich eine Schärfung der Übersicht, kein
  Neubau.
- Die Klausurchance braucht eine Prognose: Nähe zu [B-249](B-249-probeklausur-mit-notenprognose.md),
  [B-682](B-682-notenstufe-je-fach-statt-liga.md) (Notenstufe je Fach) und
  [B-744](B-744-klausur-prognose-schnappschuss.md) (Prognose-Schnappschuss). Offen, ob „Wahrscheinlichkeit" eine echte Zahl
  oder eine Ampel/Notenspanne sein soll — ehrliche Unsicherheit statt Scheingenauigkeit.
- „Tagesmission geschafft" und der Tagesbegriff in deutscher Zeit: [B-730](B-730-tagesbegriff-in-deutscher-zeit.md).
- Einlösung ausstellergebunden und Wallet gemeinsam (Multi-Supervisor): relevant dafür, welcher Vater welches Kind sieht.

## Ist-Stand am Code

(Recherchiert am 2026-12-12, main `d9839bae`, Kernbeleg nachgeprüft.)

- Startseite des Vaters: `frontend/src/vater/VaterDashboard.tsx:29`, Karte je Kind `HeuteKind` (`:155`) aus `GET supervisor/children/daily`
  und `GET supervisor/children/at-a-glance` (`Controllers/Supervisor/ChildrenGlanceController.cs:13`, `:25`). Sie zeigt Tagesziel
  **heute**, Kurs-Ampel über 7 Tage, Hausaufgaben, nächste Klassenarbeit mit „x von y Wörtern sicher“, Zahlen von heute.
- **Gestern wird berechnet und verworfen:** `ChildrenGlanceService.DutyAsync` holt die Tage `today−7 … today−1` mit `DutyDone`
  (`null` = Sonntag/Pause) und gibt nur Summen weiter (`backend/Pugling.Api/Services/Supervisor/ChildrenGlanceService.cs:35-42`).
  `GET children/daily?date=` könnte gestern liefern, das Frontend ruft es nie mit Datum.
- **Lernstand:** Notenstufe je Fach (`GET supervisor/children/{id}/subject-levels`, `Level` 1–6, `WordsToNextLevel`) nur im Kind-Hub
  (`frontend/src/vater/NotenstufenSection.tsx:18`); Kenntnisstand je Fach ebenfalls dort (`VaterKindUebersicht.tsx:107-130`).
- **Klausurchance:** `KlassenarbeitResponse.PredictedLevel` wird erst **am Klausurtag** festgeschrieben
  (`Services/Shared/SubjectLevelService.cs:256-260`); vorher „keine Prognose“ (`VaterClassTests.tsx:195`). Die Probeklausur liefert je
  kommender Arbeit `ForecastGrade` (B-1750), das Vater-Web liest sie nicht (B-1752, offen). Eine Wahrscheinlichkeit gibt es nirgends.
- Die Kurs-Ampel misst die Pflicht über Ziele (`TimelineDutyDone`), die Tagesauswertung kann nach Planer-Aufgaben werten
  (`Services/Supervisor/DailyEvaluationService.cs:374`) – zwei mögliche Wahrheiten, siehe [B-1840](B-1840-zwei-pflicht-wahrheiten.md).

## Die echte Lücke

Keine Neubau-Frage: der Glance-Vertrag muss drei Antworten tragen, die der Server großteils schon kennt – gestern (statt nur Summen),
die Notenstufe des Fachs der nächsten Arbeit und daraus eine erwartete Note mit Ampel –, und `HeuteKind` muss sie zeigen.

## Entscheidungen (im Auftrag des Nutzers, 2026-12-12)

Delegation des Nutzers im Dialog am 2026-12-12 (wörtlich in [B-1564](B-1564-luecketext-gesamttext-nur-einmal.md) und im Protokoll
`docs/pm-sitzung-2026-12-12-grillen.md`): Entscheidungen nach der vorgelegten Empfehlung, zur Nachprüfung durch den Vater gesammelt.

1. **„Gestern“ ist der letzte Pflichttag vor heute**, mit Datum (Montag zeigt Samstag). Pause oder fehlender Plan erscheinen neutral
   („Pause“), nie als „nein“. Begründung: der Vater fragt nach dem letzten Tag, der zählte. Kosten: ein Feld mit Grund im Vertrag.
2. **Dieselbe Pflicht-Regel wie die Kurs-Ampel** (`ChildDaysAsync`), damit Karte und Ampel nie widersprechen. Die Abweichung zur
   Tagesauswertung wird eine eigene Frage ([B-1840](B-1840-zwei-pflicht-wahrheiten.md)). Kosten: keine zusätzliche Rechnung.
3. **Die Chance ist eine erwartete Note mit Ampel, keine Prozentzahl:** laufende Notenstufe des Fachs der nächsten Arbeit
   (1–3 grün, 4 gelb, 5–6 rot), beschriftet mit ihrer Quelle („aus der Notenstufe“). Begründung: kein Modell ist geeicht (B-745/B-683),
   eine Prozentzahl wäre Scheingenauigkeit. Kosten: S, nur lesen; ohne Fach oder ohne gemessene Stufe steht „noch keine Einschätzung“.
4. **Die Probe-Note kommt mit B-1752, nicht hier.** Ist B-1752 gebaut, gewinnt eine Probe-Note jünger als 7 Tage vor der Notenstufe.
   Begründung: keine Abhängigkeit auf eine offene Story. Kosten: zweiter kleiner Schritt später.
5. **Alle Betreuer sehen dasselbe**; die Ausstellerbindung gilt erst beim Einlösen. Kosten: keine.
6. **Lernstand auf der Karte = dieselbe Notenstufe** (Fach der nächsten Arbeit), plus Pfeil gegenüber der Vorwoche, wenn vorhanden;
   ohne nächste Arbeit die Notenstufe des Fachs mit der meisten Pflicht. Begründung: eine Zahl, die der Vater schon aus dem Kind-Hub
   kennt. Kosten: Auswahlregel im Glance-Service.

## Akzeptanzkriterien

1. `GET supervisor/children/at-a-glance` liefert je Kind zusätzlich (additiv, nachgestellt): letzter Pflichttag mit Datum und
   `done`/`missed`/`pause`, die Notenstufe des maßgeblichen Fachs und an der nächsten Klassenarbeit die erwartete Note samt Quelle.
2. Sonntag, Pause, kein Plan am letzten Tag: neutrale Anzeige, Test je Fall; Tagesgrenze nur über `LearningDay`.
3. Karte und Kurs-Ampel widersprechen sich für denselben Tag nie (Test über dieselbe Quelle).
4. `HeuteKind` zeigt die drei Antworten oben auf der Karte; Ampel nicht nur über Farbe (Text + Form, A11y).
5. Ohne Fach/Stufe: „noch keine Einschätzung“, kein Platzhalter-Wert.
6. Rollengang Vater-Startseite mit zwei Kindern (eines gestern erfüllt, eines verpasst) als E2E.

## Schätzung

- **Größe M** (Anker B-03); **wo** `beides`, Backend zuerst; **migration** nein; **vertragsbruch** nein (additive Felder).
- **Risiken:** die Auswahl des maßgeblichen Fachs ohne nächste Arbeit; Anzeige am Handy (drei Werte mehr auf einer Karte); B-1840
  könnte später die Pflicht-Regel ändern.
- **Angriffsplan:** Glance-DTO erweitern → `ChildrenGlanceService` (gestern, Notenstufe, erwartete Note) → Client → `HeuteKind` →
  Rollengang.
- **Testweg:** neue Fälle in den Glance-Tests (`ChildrenGlance…Tests` in `Pugling.Api.Tests`), Vitest `VaterDashboard`, E2E Startseite.
  Reviewer `pugling-reviewer`, `frontend-reviewer`.

## Verlauf

- **2026-11-20** — angelegt (Quelle: Nutzer-Idee in der Sitzung; Prio P1 vorgeschlagen, weil der Nutzer die Tagesmission als
  Voraussetzung der Münz-Einlösung nennt — Triage offen).
- **2026-12-12** — ausformuliert gegen den Code (Recherche-Agent, Kernbeleg `ChildrenGlanceService.cs:35-42` nachgeprüft); `unverifiziert` entfernt.
- **2026-12-12** — gegrillt **im Auftrag des Nutzers** (Delegation vom 2026-12-12): Entscheidungen 1–6 nach Empfehlung, AK final.
- **2026-12-12** — geschätzt: M, beides, keine Migration, kein Vertragsbruch.
