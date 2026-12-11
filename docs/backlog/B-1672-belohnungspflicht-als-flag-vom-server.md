---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: [Eigenes Ziel offen vom Server]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
grund: ""
ersetzt_durch: []
nachgeschaut: ""
wartet_auf: ""
---

# B-1672 · Ob eine Position zur Truhe zählt, sagt der Server

Abgetrennt aus [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md) (Punkt 4), weil der Server-Teil im
Nachtlauf vom 2026-12-10 im Revier der Spur b lag.

`frontend/src/sohn/NochEinmal.tsx` (`zaehltZurSperre`) bildet `PositionProgressService.RewardObligations` nach. Ein Flag je
Position vom Server (etwa `PositionStatus.countsForReward`) hielte die Regel an einer Stelle; das Frontend läse dann nur
noch das Flag.

## User Story

Als **Sohn** möchte ich unter „Noch einmal“ den Satz „Diese Übung kommt ins Bonus-Training, sobald ihr eigenes Ziel geschafft
ist“ genau dann lesen, wenn der Server die Übung deswegen zurückhält, damit mir die App nichts verspricht, was nicht kommt.

## Ist-Stand am Code

- `frontend/src/sohn/NochEinmal.tsx:25-28` `zaehltZurSperre(cadence, rewardCadence)` und `:59` `eigenesZielOffen` rechnen
  `RewardObligations` (`PositionProgressService.cs:513`) im Client nach – aus der Position der **Plan**-Übersicht und dem
  `rewardCadence` des ganzen Kind-Tags.
- Der Server hält die Regel an einer Stelle: `ExtraTrainingService.GateOf` (`:295`) sammelt die Übungen der offenen
  Belohnungsziele über den Tag des Kindes (`OpenGoalExercises`, B-611); `PoolAsync` (`:386`) lässt sie bei offener Sperre
  weg, `SubmitAsync` (`:184`) weist einen alten Lauf darauf ab. Der Sperr-Überblick zeigt sie im Pool, ohne zu sagen, warum.
- `PositionStatus` der Plan-Übersicht entsteht je Plan (`ComputeDayAsync`), die Sperre über alle Pläne.

## Die echte Lücke

Die Regel lebt zweimal. Ein Flag an `PositionStatus` (Vorschlag oben) entstünde in der Plan-Übersicht je Plan und gäbe bei
zwei Plänen (einer nur mit Wochenzielen) eine andere Antwort als die Sperre.

## Offene Punkte

1. ~~Wo sitzt das Flag?~~ → Entscheidung 1.
2. ~~Je Position oder je Übung?~~ → Entscheidung 2.

## Entscheidungen

Allein gegrillt (Aufräumen, Freigabe 1).

1. **Das Flag sitzt am Pool-Eintrag: `ExtraExercise.OwnGoalOpen`**, gesetzt aus `Gate.OpenGoalExercises`. *Begründung:* dort
   lebt die eine Regel, über alle Pläne des Kindes; der Satz erklärt genau dieses Zurückhalten. *Kosten:* ein additives
   Vertragsfeld, `contract.ts` neu, ggf. ein Doku-Capture-Diff.
2. **Je Übung, nicht je Position.** Der Server hält Übungen zurück, nicht Positionen; der Satz sagt, was der Server tut.
   *Kosten:* eine Position, deren Übung anderswo ein offenes Ziel ist, hört den Satz – und er stimmt.
3. **`NochEinmal` liest nur noch das Flag**; `zaehltZurSperre` entfällt. Die Plan-Übersicht bleibt für Position → Übung.

## Akzeptanzkriterien

Server (Sperr-Überblick `extra-training`, Sperre zu):

1. Offenes Tagesziel auf Übung A → `A.ownGoalOpen = true`. *Rot, wenn:* das Flag nicht gesetzt wird.
2. Tagesziel auf A erfüllt, auf B offen → A `false`, B `true`. *Rot, wenn:* erfüllte Ziele mitzählen.
3. Wochenziel auf B neben einem Tagesziel auf A → B `false`. *Rot, wenn:* nicht `RewardObligations` gefiltert wird.
4. Nur ein Wochenziel auf A, offen → A `true`. *Rot, wenn:* nur Tagesziele zählen.

Client:

5. Der Satz steht genau bei `ownGoalOpen: true` – auch wenn die Position der Plan-Übersicht anders aussieht. *Rot, wenn:*
   `NochEinmal` wieder aus Takt und `goalMet` rechnet.

## Schätzung

- **Größe S**, `wo: beides`, keine Migration, kein Vertragsbruch (additiv).
- **Risiken:** Positionsparameter am Ende des Records ohne Vorgabe (der Compiler zwingt jeden Aufrufer) – kein weiterer Konstruktor-Aufrufer (`grep new ExtraExercise(`: einer).
- **Angriffsplan:** Vertrag → `PoolAsync` → Integrationstest → OpenAPI/Contract → `NochEinmal`.
- **Testweg:** `EigenesZielOffenTests.cs` (AK 1–4), Vitest `NochEinmal.test.tsx` (AK 5; das `it.each` `:178-195` wird
  vorhergesagt umgeschrieben), Mutanten je AK.

## Verlauf

- **2026-12-10** — abgetrennt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
- **2026-12-11** — ausformuliert, allein gegrillt (Aufräumen, Freigabe 1), geschätzt S im Nachtlauf Spur c
  ([Protokoll](../pm-sitzung-2026-12-11-c.md)); Flag am Pool-Eintrag statt an `PositionStatus`.
- **2026-12-11** — gebaut im Nachtlauf Spur c, Sprint 1. Rote Proben: `EigenesZielOffenTests` erwartet 3 rot, gemessen 3 rot
  (`KeyNotFoundException` auf `ownGoalOpen`); `NochEinmal.test.tsx` erwartet 2 rot (Fall 1, 2) + 2 grün, gemessen 2 rot.
  - AK 1/2 → `Erfuelltes_Tagesziel_Frei_Offenes_Gehalten`, Mutanten B1 (Flag `false`, `ExtraTrainingService.cs:403`) und B2
    (`!s.GoalMet`-Filter weg, `:296`) rot.
  - AK 3 → `Wochenziel_Neben_Tagesziel_Haelt_Nicht`, Mutante B3 (alle Ziele mit Takt statt `RewardObligations`, `:295`) rot.
  - AK 4 → `Nur_Wochenziel_Haelt`, Mutante B4 (nur Tagesziele, `:295`) rot.
  - Entscheidung 1, zwei Pläne (Review-🟡, Fund 2) → `Wochenplan_Neben_Tagesplan_Haelt_Nicht`, Mutante B5 (je Plan gerechnet,
    `:295`) rot.
  - AK 5 → `NochEinmal.test.tsx` „sagt den Hinweis genau, wenn der Server …“, Mutante F1 (alte Regel aus `goalMet`,
    `NochEinmal.tsx:51`) rot.
  - Fund 1: `SohnBonus.test.tsx:37` Fixture ohne das neue Pflichtfeld (`tsc -b`) → behoben.
  - Reviews: `pugling-reviewer` 🟡 Zwei-Pläne-Fall (behoben), 🟢 Brief/Test-Doc (behoben); `frontend-reviewer` keine 🔴/🟡.
- **2026-12-11** — **abgenommen**. Rollengang maschinell: Live-Probe in E2E `vater-tagesziel-woche` gegen die laufende API
  (Sperre zu: `ownGoalOpen` true für das Tagesziel, false für das Wochenziel) passed; Zeugen `bonus`, `truhe`,
  `belohnung-trotz-wochenziel`, `belohnung-ueber-faecher` passed. Der Satz unter „Noch einmal“ ist per Vitest belegt, nicht per
  Klick. Nach dem Merge `npm run gen:contract` (Pflichtfeld `ownGoalOpen`).
