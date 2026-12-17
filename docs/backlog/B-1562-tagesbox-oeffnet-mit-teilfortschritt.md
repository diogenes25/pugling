---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P1
art: Wunsch
groesse: "M"
wo: "beides"
migration: "nein"
vertragsbruch: "nein"
quelle: "Friedrich-Testdurchlauf 2026-12-08 (Kopie der DB, API-Seite)"
unverifiziert: false
grund: ""
ersetzt_durch: []
nachgeschaut: ""
---

# B-1562 · Tagesbox öffnet sich schon nach Teilfortschritt, nicht erst bei 7 von 7 Zielen

Friedrich hat heute 0 von 7 Tageszielen erledigt und sieht keine Belohnung. Die Box bleibt bis zum letzten Ziel zu.

## User Story

Als Sohn möchte ich schon nach ein paar erledigten Pflichten eine Belohnung öffnen, damit sich das Lernen auch an einem schwierigen Tag lohnt.

## Ist-Stand am Code

- Die Box öffnet nur, wenn alle Belohnungsziele erledigt sind: `backend/Pugling.Api/Services/Shared/PositionProgressService.cs:582` (`rewardGoals.Count > 0 && rewardOutstanding.Count == 0`).
- Belohnungsziele sind alle Tagesziele aller aktiven Pläne: `PositionProgressService.cs:511–520` (`RewardObligations`, Filter `IsDailyDuty`).
- Vergabe nur bei `RewardsUnlocked`: `Services/Shared/DailyBoxService.cs:38` und `:48`.
- Heute (Kopie): `rewardsUnlocked=false`, `rewardGoalsMet=0/7`.

## Die echte Lücke

Das Problem ist die Regel „alles oder nichts“ bei sieben Pflichten, nicht der Zähler. Teilfortschritt ändert die bestehende Entscheidung B-611 („Belohnung = alle Tagesziele“) bewusst. Offen ist, ob die Teilbelohnung auch Münzen auszahlt oder nur die Box sichtbar macht.

## Offene Punkte

1. **Entscheidung nötig:** Nach wie vielen erledigten Tageszielen öffnet sich die Box? Vorschlag: 3.
2. Gilt Teilfortschritt auch für Wochenziele? Empfehlung: nein, nur Tagesziele.
3. B-611 wird damit bewusst ersetzt. Das muss in der Story stehen, nicht nur im Code.

## Entscheidungen

1. **Schwelle: 3 erledigte Tagesziele öffnen die Box.** Begründung: heute 0 von 7 hängen, 3 ist für ein hängendes Kind erreichbar und bleibt eine Leistung. Kosten: B-611 wird ersetzt; die Regel „alle Tagesziele“ verschwindet aus `RewardObligations`.
2. **Nur Tagesziele zählen für die Schwelle.** Wochenziele bleiben wie heute. Begründung: Wochenziele sind ein Wochenergebnis und würden die Tagesbox an einem Tag nicht beeinflussen. Kosten: keine.
3. **Keine Münzen je Teilziel.** Die Box bleibt die einzige Auszahlung; die Schwelle öffnet nur sie. Begründung: Anti-Farming, eine Münzgutschrift je Teilziel würde Pflichten einzeln bezahlen. Kosten: ein Kind mit weniger als drei Zielen bekommt nichts, das ist gewollt.

## Akzeptanzkriterien (Entwurf)

1. Bei drei erledigten Tagesarbeiten ist `rewardsUnlocked` wahr und die Box öffenbar.
2. Unter der Schwelle bleibt die Box zu; die Anzeige nennt die noch fehlenden Ziele.
3. Die Auszahlung ist je Kind und Tag einmalig (Anti-Farming bleibt).

## Verlauf

- **2026-12-08** — angelegt (Quelle: Friedrich-Testdurchlauf auf einer Kopie der DB, Französisch, siehe Sitzung vom 2026-12-08).
- **2026-12-08** — ausformuliert: Ist-Stand mit Datei:Zeile belegt, Lücke und offene Punkte formuliert. Offen: Schwelle (Entscheidung).
- **2026-12-08** — Entscheidung (Nutzer): Schwelle 3 erledigte Tagesziele. Ersetzt B-611 bewusst. Offen bleiben die Empfehlungen zu Wochenzielen und zur Auszahlung von Münzen; sie sind noch nicht bestätigt.
- **2026-12-08** — Entscheidungen 1–3 vom Nutzer bestätigt (Empfehlungen übernommen). Gegrillt, geschätzt.
- **2026-12-08** — gebaut. Schwelle als eine Regel in `PositionProgressService.RewardsUnlockedBy` (Konstante `RewardDailyGoalsThreshold = 3`), gelesen von Truhe, Bonus-Training und Mischrunde über `ComputeChildDayAsync`. Vertrag additiv: `TodayResponse.rewardGoalsNeeded`, `ExtraTrainingOverview.goalsMissing`. Arcade: Truhe „Noch N Tagesziele, dann öffnet sich die Truhe.“, Bonus-Sperre und Bonus-Einstieg nennen die fehlende Zahl, „Noch einmal“ sagt „Noch N Tagesziele schaffen“, Vater-Hub „sobald genug Tagesziele erfüllt sind“.
- **2026-12-08** — Abnahme-Belege je Fall:
  - AK 1 (drei erledigt → `rewardsUnlocked`, Box gebucht) → `backend/Pugling.Api.Tests/TagesboxSchwelleTests.cs:95` – Mutanten S1, S2.
  - AK 2 (unter der Schwelle zu, fehlende Ziele genannt) → `TagesboxSchwelleTests.cs:95` (2 von 7: zu, 5 offene genannt, `goalsMissing` 1) – S5; Anzeige `frontend/src/sohn/SohnHome.test.tsx:214` (T3), `SohnBonus.test.tsx:69` (T1), `SohnHome.test.tsx:372` (T2).
  - AK 3 (einmal je Kind und Tag) → `TagesboxSchwelleTests.cs:131` (7 von 7: eine Truhe) – S8.
  - Auftrag: Wochenziele ohne Einfluss → `TagesboxSchwelleTests.cs:150`; Plan nur mit Wochenzielen braucht weiter alle → `TagesboxSchwelleTests.cs:189` – S4.
  - Weniger Tagesziele als die Schwelle → `TagesboxSchwelleTests.cs:170` – S3.
  - Bonus-Pool ohne Übungen offener Tagesziele → `TagesboxSchwelleTests.cs:95` und `:131` – S6, S7.
- **2026-12-08** — Zusatzentscheidungen beim Bau (vom Nutzer zu bestätigen):
  1. **Weniger als drei Tagesziele: alle genügen** (`min(3, Anzahl)`). Entscheidung 3 („ein Kind mit weniger als drei Zielen bekommt nichts“) lese ich als „weniger als drei *erledigte* Ziele“; sonst bekäme ein Tag mit zwei Pflichten nie eine Truhe – vor B-1562 bekam er sie bei 2 von 2.
  2. **Die Schwelle gilt nur für Tagesziele.** Ein Plan nur mit Wochenzielen braucht wie bisher alle (B-612) – die Story spricht nur von Tageszielen.
  3. **Bonus-Pool ohne die Übungen offener Tagesziele.** Ab 3 von 7 öffnet das Bonus-Training, während vier Pflichten offen sind; ihre Übung im Bonus zu spielen, brächte Bonus-Münzen für die Pflicht-Arbeit, ohne die Pflicht zu erfüllen. Gleiche Regel wie die Mischrunde. Mit erfüllter Pflicht kommt die Übung zurück.
  4. **`outstanding` ist leer, sobald die Schwelle erreicht ist** – die offenen Pflichten stehen weiter am Pfad und in `outstanding` des Tages; die Sperre hat nichts mehr zu nennen.
  5. **Neue Felder statt Rechnen im Client:** `rewardGoalsNeeded` und `goalsMissing` – die Schwelle lebt nur im Server.
- **2026-12-08** — Mutanten-Probe (Debug, `.claude/scripts/mutant-probe.py`, gemessen an `d0908fc0 + Arbeitsbaum geändert`, 12:51; Grundlinie danach grün):

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| S1 | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:523 (Schwelle 3→4) | red | red |  |
| S2 | PositionProgressService.cs:523 (3→2) | red | red |  |
| S3 | PositionProgressService.cs:532 (ohne `min`) | red | red |  |
| S4 | PositionProgressService.cs:531 (Schwelle auch für Wochenziele) | red | red |  |
| S5 | backend/Pugling.Api/Services/Student/ExtraTrainingService.cs:295 (`goalsMissing` = offene Ziele) | red | red |  |
| S6 | ExtraTrainingService.cs:377 (Pool-Filter aus) | red | red |  |
| S7 | ExtraTrainingService.cs:289 (Filter auf erfüllte Ziele) | red | red |  |
| S8 | backend/Pugling.Api/Services/Shared/DailyBoxService.cs:53 (Vorprüfung „schon geholt“ aus) | red | green (abweichend) | erklärt: der eindeutige Index `(ChildId, Day)` hält die Truhe einmalig (`DbUpdateException` abgefangen, Zeile 84); die Vorprüfung ist nur eine Abkürzung – vorbestehend, nicht Teil dieses Sprints |
| Z/T | frontend/src/sohn/SohnBonus.tsx:131 (T1), SohnBonus.tsx:90 (T2), SohnHome.tsx:549 (T3) | red | red |  |

- **2026-12-08** — Rundgang als Friedrich (Kopie der DB, API :5202, Vite :5198, Kind 3, Stand nach allen Edits): 0 von 7 Tageszielen, `rewardGoalsNeeded` 3; Startseite „Noch 3 Tagesziele, dann öffnet sich die Truhe.“ und „🔒 Noch 3 Tagesziele – dann öffnet das Bonus-Training.“; `extra-training`: gesperrt, `goalsMissing` 3. **Nicht gelaufen:** drei Ziele auf der Kopie erfüllen und die Truhe öffnen (die Tests prüfen das im Integrationstest, nicht am echten Datenstand) – darum bleibt der Status `in-arbeit`.
- **2026-12-08** — Zweites Backend-Review eingearbeitet: (a) der Pool-Filter nimmt dieselben Ziele wie die Schwelle (`RewardObligations`), also auch offene Nacharbeit „bis erledigt“; (b) er greift nur bei offenem Bonus – die gesperrte Übersicht ist eine Vorschau, und „Noch einmal“ verspricht die Übung, sobald ihr eigenes Ziel erfüllt ist (E2E `nochmal-nach-pflicht.spec.ts` fiel sonst); (c) `Submit` zahlt keinen alten Lauf auf eine heute offene Pflicht-Übung (409 `extra_training_locked`) → `TagesboxSchwelleTests.cs:215`, Mutante S9 rot (Probe 2026-12-08, Grundlinie grün); S7 nach dem Umbau erneut rot. **Ohne Test:** die offene Nacharbeit im Pool-Filter (a). E2E-Texte auf die Schwelle umgestellt (`truhe`, `zwei-faecher`, `bonus`, `belohnung-trotz-wochenziel`, `belohnung-ueber-faecher`, `nochmal-nach-pflicht`).
- **2026-12-08** — **Entscheidung (Nutzer) nach Code-Review: mindestens ein Ziel je Fach.** Der Review-Fund: die Schwelle zählte über alle Pläne zusammen und hob damit die B-611-Regel auf („sonst belohnt die Truhe das leichteste Fach“) – drei Englisch-Ziele öffneten die Truhe, während Französisch unberührt blieb. Jetzt: drei erfüllte Tagesziele **und** in jedem Plan mit Tageszielen mindestens eins (`PositionProgressService.RewardGoalsMissing`; Wochenziele allein unverändert „alle“). `rewardGoalsNeeded` liest den heutigen Stand: die Schwelle, oder mehr, solange ein Plan ohne erfülltes Ziel ist (3 in Englisch, Französisch offen → 4); `goalsMissing` und „Noch N Tagesziele“ folgen ohne Frontend-Änderung. Beleg → `backend/Pugling.Api.Tests/BelohnungUeberPlaeneTests.cs:303`; rote Probe von Hand (Release, Grundlinie grün): Je-Plan-Anteil weg (`PositionProgressService.cs:542`) → rot an `rewardsUnlocked`; `rewardGoalsNeeded` als nackte Schwelle (`:553`) → rot an 4 ≠ 3. Folge: bei vier Plänen mit je einem Tagesziel braucht die Truhe vier.
- **2026-12-08** — Code-Review nachgearbeitet: „Noch einmal“ versprach bei Sperre die Übung nach N beliebigen Zielen, doch ab der Schwelle hält der Server die Übung eines noch offenen Ziels aus dem Pool. Ist das Ziel der Position selbst offen, steht jetzt ein zweiter Satz darunter: „Diese Übung kommt ins Bonus-Training, sobald ihr eigenes Ziel geschafft ist.“ Welche Ziele zählen, folgt `RewardObligations` (Tagesziele samt „bis erledigt“, ohne Tagesziele jedes). Beleg → `frontend/src/sohn/NochEinmal.test.tsx` („sagt bei offenem eigenem Ziel …“, vier Fälle); drei Mutanten (Hinweis aus, `goalMet` ignoriert, Wochenziel zählt immer) je rot. Der erste Satz bleibt wörtlich, die E2E `nochmal-nach-pflicht.spec.ts` liest ihn weiter.
- **2026-12-09** — Rollengang an der Kopie der echten DB (API `:5221`, Vite `:5191`, Friedrich, Kind 3), nachgeholt:
  0 von 11 Belohnungszielen über drei Pläne (Französisch 15, Englisch 16, Mathe 19), `rewardGoalsNeeded` 3. Zwei
  Englisch-Ziele per Test bestanden → `rewardGoalsMet` 2, `rewardGoalsNeeded` **4** (Französisch und Mathe unberührt –
  die Je-Fach-Regel greift an echten Daten). Französisch Pos. 202 dazu → 3 erfüllt, weiter **zu** (`rewardsUnlocked`
  false, Mathe fehlt). Mathe Pos. 211 → `rewardsUnlocked` true, Truhe gebucht (`waiting` 1). Im Browser als Friedrich:
  „Deine Truhe wartet!“, Klick „Truhe öffnen“ → „+10 Münzen, +1 Gems – HEUTE GEÖFFNET“; Wallet 1068 → 1078 🪙,
  276 → 277 💎. Zweites `POST …/daily-box/open` → 409 `daily_box_none`, Wallet unverändert (AK 3). Mathe zeigt
  „✓ Pflicht geschafft“, Bonus-Training offen.
- **2026-12-09** — Reviews über das Sprint-Inkrement (`d0908fc0..HEAD`): `pugling-reviewer` ohne Fund für B-1562;
  `frontend-reviewer` ohne Defekt (Hinweise 🟢 gesammelt in [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md)).
  Mutanten am HEAD wiederholt: S1 (Schwelle 3→4) rot, S2 (Je-Plan-Anteil weg) rot – Tabelle im Protokoll.
  Suite `dotnet test Pugling.sln -c Release` 3446 grün (exit 0, an `5e6c952d`), Vitest 1885 grün (166 Dateien), `tsc -b` sauber, E2E `lernkarte-leichter`, `truhe`, `zwei-faecher` 3 passed. Commits `e6526b9a`, `59724238`, `f7c5b5b9`. **Abgenommen.** Protokoll [pm-sitzung-2026-12-09-a.md](../pm-sitzung-2026-12-09-a.md).
