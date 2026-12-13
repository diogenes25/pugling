---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/auswertung, rolle/supervisor]
aliases: [Probe-Prognose beim Vater]
status: abgenommen
prio: P2
art: Wunsch
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: B-249
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1752 · Der Vater sieht die Prognose der Probeklausuren neben der echten Note

Teil 3 von [B-249](B-249-probeklausur-mit-notenprognose.md). Die Vater-Liste der Klassenarbeiten
(`frontend/src/vater/VaterClassTests.tsx:193`, `PrognoseZelle`) zeigt heute die Prognose-Stufe vom Klausurtag (B-744/B-746).
Daneben sollen die Probeklausuren des Kindes stehen (B-1750), damit der Vater nach der echten Arbeit Prognose und Note
vergleicht.

## User Story

Als *Vater* möchte ich nach der echten Arbeit Prognose und Note nebeneinander sehen, damit ich der Prognose trauen oder sie
ignorieren kann.

## Ist-Stand am Code (2026-12-12, nach B-1750)

- `GET …/class-tests/{id}/probes` liefert dem Vater je Probetag die erste gewertete Runde (Prozent, Prognose-Note,
  `runId`); die Vater-Liste (`VaterClassTests.tsx`, `PrognoseZelle`) liest das noch nicht.
- Die echte Note steht an der Klassenarbeit (`Grade`), die Stufen-Prognose aus B-746 daneben.

## Offene Punkte

1. **Welche Zahl ist „die Prognose“?** B-1750 liefert je Tag die erste Runde. Zur Wahl: die jüngste Tageszeile (nah am
   Termin), das Mittel aller Tage (B-249 Punkt 3, Alternative) oder alle Tage als Verlauf. Produktentscheidung – der
   Nachtlauf hat sie nicht getroffen.
2. Steht die Probe-Prognose neben der Stufen-Prognose (B-746) oder ersetzt sie diese in der Zelle, wenn beide da sind?
3. **Zählt eine nicht abgegebene erste Runde?** Gebaut ist (B-1750, Review 2026-12-12): wer die erste Probe des Tages
   nicht abgibt, hat heute keine Prognose, die offene Runde verfällt am nächsten Tag. Die Alternative wäre, sie beim
   Verfallen zu werten (offene Fragen als falsch) – dann ließe sich eine schlechte Runde nicht durch Liegenlassen tilgen.

## Entscheidungen (2026-12-13, nach Empfehlung, Vater delegiert)

1. **Die Prognose ist die jüngste Tageszeile** (erste gewertete Runde des letzten Probetags vor der Arbeit), dazu klein
   die Zahl der Probetage („aus 3 Proben“). Begründung: sie liegt am nächsten am Stand am Klausurtag; ein Mittel zöge
   frühe, schwache Tage mit, die das Kind längst aufgeholt hat – genau das Lernen, das die Probe zeigen soll.
2. **Die Probe-Note ersetzt in der Zelle die Stufen-Prognose (B-746), wenn es eine gewertete Probe gibt;** ohne Probe
   bleibt die Stufe. Begründung: der Vater will eine Vorhersage mit der Note vergleichen – zwei Vorhersagen in einer
   Zelle machen den Vergleich unscharf, und die Probe ist die gemessene, die Stufe die geschätzte.
3. **Eine nicht abgegebene erste Runde zählt nicht** (bleibt wie gebaut). Begründung: die Probe ist freiwillig und ohne
   Münzen/Malus; würde ein Abbruch als schlecht gewertet, ließe das Kind die Probe eher ganz liegen. Das Tilgen durch
   Liegenlassen trifft nur die Vorhersage für den Vater, nicht Münzen oder Pflicht.

## Akzeptanzkriterien

1. Arbeit mit gewerteten Proben an mehreren Tagen: die Zelle zeigt die Prognose-Note des jüngsten Probetags und „aus N
   Proben“ neben der echten Note.
2. Arbeit ohne gewertete Probe: die Zelle zeigt wie bisher die Stufen-Prognose; keine Sechs, kein Strich als Note.
3. Eine nur begonnene, nicht abgegebene Runde ändert die Zelle nicht.

## Schätzung

**Größe: S** — eine Leseabfrage, zwei Antwortfelder, eine Zelle.

**Risiken**

- *Quelle der Wahrheit:* die Tageszeilen baut heute `ProbeService` für `GET …/probes` (`ProbeDayForecast`,
  `backend/Pugling.Contracts/Student/ProbeDtos.cs:44`). Die Vater-Liste darf dieselbe Regel („erste gewertete Runde des
  Tages“, „nicht abgegeben zählt nicht“) **nicht nachbauen** – eine geteilte Abfrage in `ProbeService`, die beide nutzen.
- *Liste ohne N+1:* `KlassenarbeitenController.MapAllAsync` (`Controllers/Supervisor/KlassenarbeitenController.cs:44`)
  holt die Zusatzwerte schon gebündelt; die Probe-Prognose muss als **eine** Abfrage für alle Zeilen der Seite kommen
  (Zähltest wie `ProbeBereitschaftMessungTests`).
- *Notenschlüssel:* kommt B-1753 danach, liest die Prognose den Schlüssel der Arbeit – darum die Note über dieselbe
  private Stelle (`ProbeService.GradeOf`) rechnen, nicht in der Liste.
- *Neue Pflichtfelder* an `KlassenarbeitResponse` brechen TS-Fixtures dieses Typs (Retro Sprint 220): vorher greppen und
  im Brief als vorhergesagte Zeilen nennen. Wo `KlassenarbeitResponse` sonst steht (`RepeatResponse.Sources`,
  `KlassenarbeitDetail`), füllt derselbe Mapper.

**Angriffsplan**

1. Backend: `ProbeService.LatestForecastsAsync(classTestIds)` → je Arbeit (Note des jüngsten Probetags, Zahl der
   Probetage); `KlassenarbeitResponse` + `int? ProbeForecastGrade`, `int ProbeDays` (ohne Default), gefüllt in
   `MapAllAsync`/`MapAsync`.
2. Integrationstests in `ProbeKlausurTests` (oder eigener Datei): drei Probetage → jüngster; nur offene Runde → null/0;
   zweite Runde desselben Tages zählt nicht; Zähltest 1 vs. 10 Arbeiten.
3. Frontend: `PrognoseZelle` (`frontend/src/vater/VaterClassTests.tsx:194`) zeigt mit Probe „Probe: Note N · aus K
   Proben“ statt der Stufe, Abstand zur echten Note wie bisher; ohne Probe unverändert.

**Testweg:** Integrationstests wie oben; Vitest für `PrognoseZelle` (AK 1–3); Rollengang am Kopie-Server: echte
Klassenarbeiten der Söhne mit Proben ansehen (es gibt seit B-1750 echte Runden).

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 (Nachtlauf Spur c). Nicht geschätzt: Punkt 1 ist eine Entscheidung, die
  B-249 nicht hergibt (Freigabe 9 → anhalten). `wartet_auf: Vater`.
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
- **2026-12-13** — geschätzt (Nachfrage nach Nachtlauf b, „Ja, schätzen“), gegen den Code gelesen.
- **2026-12-13** — gebaut in Sprint 222 (Branch `sprint/222-probe-prognose`, [Protokoll](../pm-sitzung-2026-12-13-b.md)): `ProbeService.LatestForecastsAsync` (eine Abfrage für alle Zeilen) über die geteilte Tagesregel `ForecastRuns`; `KlassenarbeitResponse` + `probeForecastGrade`, `probeDays`; `PrognoseZelle` zeigt „Probe: Note N · aus K Proben“.
- AK 1, drei Tage → jüngster, Liste und Detail → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:80`, B1 (erster Tag) rot, B2 (Zahl der Tage) rot, B14 (Liste ohne Wert) rot, B15 (Detail ohne Wert) rot.
- Entscheidung 1, Tagesregel erste Runde → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:100`, B4 (`First`→`Last`) rot; leere Runde macht Platz (auch in der Übersicht) → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:134`, B3 rot.
- AK 2 + AK 3 / Entscheidung 3, ohne bzw. nur offene Runde → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:116`, B5 rot.
- Liste ohne N+1 → `backend/Pugling.Api.Tests/ProbePrognoseMessungTests.cs:67` (zählt nur `ProbeRuns`-Abfragen: 1 bei 1 und bei 8 Arbeiten), B16 (je Zeile abfragen) rot. Gemessen dabei: die Liste liest das Bündel je Zeile (7 vs. 21 Befehle) → älter, abgelegt als [B-1792](B-1792-klassenarbeits-liste-liest-buendel-je-zeile.md).
- Entscheidung 2, Zelle: Probe ersetzt Stufe, Abstand gegen die Probe → `frontend/src/vater/VaterClassTests.test.tsx:262`, F1/F2/F3 rot; ohne Probe bleibt die Stufe → `:270`.
- Mutanten nach dem letzten Edit (Debug, `mutant-probe.py`, 2026-12-13 16:00 bzw. 15:38): B1–B16 alle rot, F1–F22 alle rot, Grundlinie danach grün. Reviews: `pugling-reviewer` 1 🔴 (`PatchSemanticsTests` ohne Fall für den neuen Clear-Schalter, behoben), `frontend-reviewer` ohne 🔴.
- **2026-12-13** — **abgenommen**: volle Suite 3620/3620 (Release), Vitest 2139/2139, E2E Probe/Mischrunde/Klassenarbeiten 8/8 auf :5212/:5182; Rollengang an der Kopie der echten DB (:5202): Friedrich schreibt eine Mathe-Probe (12/20, Note 4), die Vater-Liste zeigt Note 4 aus 1 Probetag, die anderen Arbeiten keine Probe. Nicht im Browser geklickt: die Zelle in der Vater-Oberfläche (Vitest trägt sie).
