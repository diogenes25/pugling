---
tags: [typ/story, status/abgenommen, bereich/auswertung, bereich/klassenarbeit, rolle/supervisor]
aliases: [Vater-Morgenübersicht, Tagesmission geschafft, Klausurchance]
status: abgenommen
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
- **2026-12-13** — in Arbeit (Nachtlauf g, Sprint 270, gemeinsam mit B-592); Brief und Bericht in `docs/pm-sitzung-2026-12-13-g.md`.
- **2026-12-13** — Nachweis je Fall (Mutanten in Debug nach dem letzten Edit, alle 30 rot; Tabelle im Protokoll):
  - AK 1, letzter Pflichttag mit Datum (Montag → Samstag) → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:145`, Mutante A1 (Werktag statt Pflichttag) → rot.
  - AK 1, Ausgang Done/Missed → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:145`, `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:185`, Mutanten A2/A4 → rot.
  - AK 1, Notenstufe des Fachs der nächsten Arbeit + erwartete Note + Quelle → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:454`, Mutanten A5/A10/A11 → rot.
  - AK 1 / Entscheidung 6, ohne Arbeit das Fach mit der meisten Pflicht (schwaches Fach hat mehr freie Positionen) → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:484`,
    Mutanten A6/A7 → rot.
  - AK 2, Pause am letzten Pflichttag neutral → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:167`, Mutante A3 → rot; Sonntag zählt nicht als letzter Tag → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:145`
    (LerntageWebAppFactory, SundayFree), Mutante A1 → rot; Tagesgrenze nur über `LearningDay` (Tor `Tage_Entstehen_Nur_Im_Lerntag` grün).
  - AK 3, Karte und Kurs-Ampel aus derselben Quelle (`ChildDaysAsync`) → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:185` vergleicht Zeile und Zeitachse, Mutante A2 → rot.
  - AK 4, drei Antworten oben, Ampel als Wort + Form → `frontend/src/vater/VaterDashboard.test.tsx:156`, Mutanten F5/F9 (Ton), F8 (Wort auf der Stufe), F7 (Wort der Ampel),
    F2/F3 (Datum, Pause neutral) → rot; Ampel je Note `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:538` (Theory), Mutanten A8/A9 → rot.
  - AK 5, ohne Fach oder Stufe „noch keine Einschätzung“ → `backend/Pugling.Api.Tests/VaterMorgenblickTests.cs:518`, `frontend/src/vater/blick.test.ts:72`, Mutante F4 → rot.
  - AK 6, Rollengang als E2E mit zwei Kindern (gestern erfüllt / verpasst) → `frontend/e2e/vater-morgenblick.spec.ts` (Seed
    `MorningGlanceSeed`), Ergebnis im Protokoll.
  - Entscheidung 3, Darstellung: die erwartete Note **ist** die Notenstufe; nach dem Frontend-Review steht sie einmal („Notenstufe
    Englisch: 5 · nächste Arbeit gefährdet“), die Zeile selbst ist die sichtbare Quelle; der Vertrag trägt `expectedGradeSource`.
  - Entscheidung 6, Vorwochen-Pfeil: **entfällt**, weil es keine Stufen-Historie gibt („wenn vorhanden“ trifft nie zu); kein Bau.
- **2026-12-13** — Rollengang Vater an der Kopie der echten DB (`kopie-server.sh`, :5207, Stand nach dem letzten Edit, Sonntag 13.12.):
  drei echte Kinder, alle „✗ Gestern (Sa 12.12.): Tagesmission verpasst“ – Sonntag frei, also Samstag als letzter Pflichttag (AK 2);
  Theodor „Notenstufe Englisch: 5“, Testjunge „Französisch: 6“, Friedrich (nächste Arbeit Mathe, ohne Stufe) „noch
  keine Einschätzung“ (AK 5 an einer importierten Zeile). 375 px: Karte Friedrich 303 px (Blick 184 px), erste Karte bei y=158,
  zweite bei y=471. Fund: „noch keine Einschätzung“ steht bei Friedrich doppelt → [B-1851](B-1851-keine-einschaetzung-doppelt-auf-der-karte.md),
  bewusst draußen. E2E: `vater-morgenblick.spec.ts` grün in der vollen Suite (235 grün, 1 übersprungen, 1 rot = `rueckmeldung.spec.ts`
  unter Volllast, allein grün → [B-1850](B-1850-rueckmeldung-e2e-runde-laedt-unter-volllast.md)). Suite Release 3624/3624, Vitest 848/848, tsc 0.
- **2026-12-13** — abgenommen (Sprint 270): alle AK belegt; Entscheidung 6 ohne Vorwochen-Pfeil (keine Historie), Entscheidung 4 folgt mit B-1752.
- **2026-12-13** — Vater-Fragen 2 und 3 entschieden im Auftrag des Nutzers: keine Stufen-Historie (der Pfeil entfällt, neu bewerten mit
  B-1752); ohne Arbeit bleibt das Fach mit der meisten Pflicht. Begründung im Protokoll, Runde 2.
