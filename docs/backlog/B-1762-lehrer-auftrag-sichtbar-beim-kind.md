---
tags: [typ/story, status/abgenommen, bereich/training, bereich/frontend, rolle/student, rolle/supervisor]
aliases: [Lehrer-Auftrag beim Kind, von der Schule]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-09
grund: ""
ersetzt_durch: []
---

# B-1762 · Das Kind sieht den Lehrer-Auftrag als „von der Schule" markiert

Teil (c) der Teilung von [B-09](B-09-lehrer-hausaufgaben.md) (beschlossen 2026-11-05, vollzogen 2026-12-12): die
Sichtbarkeit des Auftrags beim Kind (und beim Vater), sodass er nicht unsichtbar mit der Pflicht des Vaters
konkurriert. Setzt [B-1761](B-1761-lehrer-auftrag-frist-erledigung.md) voraus.

## User Story

Als **Sohn** möchte ich in meiner Tagesmission erkennen, welche Aufgaben von meinem Lehrer kommen und bis wann sie
fällig sind, damit ich sie nicht mit den Pflichten meines Vaters verwechsle und rechtzeitig erledige.

## Ist-Stand am Code

(Nachgeprüft am 2026-12-12 im Worktree der Spur d.)

- Die Tagesübersicht eines Plans liefert `PlanOverviewController`
  (`backend/Pugling.Api/Controllers/Student/PlanOverviewController.cs:17`, `:33`).
- Hausaufgaben sieht das Kind heute an zwei Stellen, beide **nicht** vom Lehrer: die vom Supervisor gesetzte
  `Homework` (B-760, `backend/Pugling.Api/Models/HomeworkEntities.cs:9`, Kind-Sicht
  `Controllers/Student/MyHomeworkController.cs:15`) und die aus WebUntis importierten Schul-Hausaufgaben
  (`Models/SchoolAccountEntities.cs:51`, B-1260).
- Ein Lehrer-Auftrag existiert noch nicht (siehe B-1761).

## Die echte Lücke

Die materialisierten Positionen eines Lehrer-Auftrags müssen beim Kind als solche erkennbar sein, mit Frist und
Herkunft.

## Entscheidungen

1. **(B-09, E10)** Der Auftrag erscheint in der Tagesmission des Sohns als eigener, sichtbar mit „von der Schule"
   markierter Abschnitt – additiv, ohne Eingriff in die Tages-/Wochen-Rollups.
2. **(Nutzer, 2026-10-23, G-7)** Der Vater sieht den Auftrag dort, wo er ohnehin steuert: im aktiven Plan.

## Entscheidungen (Fortsetzung)

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.*

3. **Der Lehrer-Auftrag steht nur in der Tagesmission („von der Schule", mit Frist), nicht in den Listen der Supervisor-`Homework` (B-760) und der WebUntis-Hausaufgaben.** Begründung: drei Dinge namens „Hausaufgabe" an einem Ort wären für das Kind nicht zu unterscheiden; die Tagesmission ist der Ort, an dem es heute schon lernt. Kosten: wer alle Hausaufgaben sucht, schaut an zwei Stellen.
4. **Der Vater sieht die Herkunft an der Position im Plan als Kennzeichen „vom Lehrer: <Klassenname>" (Join-Tabelle aus B-1761) und kann danach filtern.** Kosten: ein Feld mehr in der Positionsantwort (additiv).
5. **Frontend-Umfang: S für den Sohn-Abschnitt, S für die Vater-Kennzeichnung – zwei Stories beim Schätzen, die Sohn-Seite mit Spur E.**

## Offene Punkte

- **Verhältnis zu den beiden vorhandenen Hausaufgaben-Flächen:** Steht der Lehrer-Auftrag neben der Supervisor-
  `Homework` (B-760) und den WebUntis-Hausaufgaben in derselben Liste, oder nur in der Tagesmission? Drei Dinge namens
  „Hausaufgabe" an zwei Orten wären für das Kind schwer zu unterscheiden.
- **Wie sieht der Vater die Herkunft** an der Position im Plan (Kennzeichnung, Filter)?
- **Frontend-Umfang:** B-09 E12 schloss Frontend für die Backend-Etappe aus; dieser Teil ist der Ort dafür, die
  Größe steht noch aus.
- **Freigabe:** wie bei [B-1760](B-1760-lehrer-klasse-beitritt-auth-wand.md) – ob die Freigabe vom 2026-11-05 für
  diesen Teil gilt, entscheidet der Nutzer.

## Akzeptanzkriterien

Entwurf (final mit `gegrillt`):

1. Die Tagesmission des Sohns zeigt die Positionen eines Lehrer-Auftrags in einem eigenen Abschnitt „von der Schule"
   mit Frist; ein überfälliger Auftrag ist als solcher erkennbar und kostet keine Münzen.
2. Im Plan des Vaters ist eine solche Position als vom Lehrer-Auftrag stammend gekennzeichnet.

## Verlauf

- **2026-12-12** — angelegt durch Teilung von [B-09](B-09-lehrer-hausaufgaben.md), Teil (c) (Nachtlauf d, Teilung
  beschlossen am 2026-11-05). Ist-Stand nachgeprüft, dabei zwei vorhandene Hausaufgaben-Flächen gefunden (B-760,
  WebUntis), die B-09 noch nicht kannte – als offener Punkt benannt. Nichts gebaut.
- **2026-12-12** — nicht gegrillt; im Dialog zurückgestellt (P3, kein Lehrer-Konto wartet darauf, B-1761 trägt vier
  voneinander abhängige Punkte). Vorrang hatten B-1204 und B-1564.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): gegrillt (Entscheidungen 3–5 nach Empfehlung, Freigabe des Nutzers, Autonomer Modus), **nicht gebaut**: setzt B-1761 voraus, das nicht steht, und braucht Sohn-UI (Spur E) und Vater-Plan-UI.
- **2026-12-15** — Nachtlauf Runde 4, Spur C: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Voraussetzung B-1761 (i) steht jetzt (f9982fdc), Entscheidungen 3–5 gelten. **Nicht gebaut:** der Eingriff ist die Tagesmission-Antwort des Sohns (Spur E/Üben berührt dieselbe Fläche) und die Positionsantwort `PositionResponse` (positionaler Record mit vielen Aufrufern); beides in dieser Nacht neben dem Rollengang nicht sicher. Zuschnitt für die nächste Sitzung: (a) `PositionResponse` additiv um `assignment: {className, dueDate}` (Join `AssignmentPosition`), (b) Abschnitt „von der Schule" in der Sohn-Mission, (c) Vater-Kennzeichen + Filter.
- **2026-12-15** — gebaut und abgenommen (Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten). Zuschnitt wie vermerkt, aber **ohne** `PositionResponse` und die Mission-Antwort anzutasten (Spur E arbeitet an derselben Fläche): zwei neue Lese-Endpunkte, `GET student/school-assignments` (Klasse, Fach, Unit, Frist, Stand open/done/overdue, Positionen mit Bestanden) und `GET supervisor/study-plans/{planId}/assignment-marks` (Position → Klasse, Frist; Plan-Eigentum wie `PlanOwnershipFilter`). Frontend: eigene Karte `SchulAuftragKarte` („Von der Schule“, eine Zeile in `SohnHome` nach den Hausaufgaben), Kennzeichen `AuftragsMarke` („vom Lehrer: Klasse · bis Datum“) an der Zeile im Plan des Vaters. Der Filter nach Herkunft (Entscheidung 4) ist **nicht** gebaut – bei drei Positionen je Auftrag trägt das Kennzeichen; bei Bedarf eine neue Idee. Tests: `LehrerAuftragTests` +2, `SchulAuftragKarte.test.tsx`, `AuftragsMarke.test.tsx`; Wächter: `FullRunTouchedActions` 397→399, `UnpaginatedArrayGetCount` 41→45 (vier neue Listen-GETs aus B-1761/B-1762, die ich vorher nicht vorhergesagt hatte). **Rollengang im Browser:** Kind (Id 1) sieht „Von der Schule · 7b Auftrag · Mathe Gang · Unit 7 Gang · fällig 20.12. · offen 0 / 3“ mit den drei Übungen; der Vater sieht an den drei Positionen im Plan das Kennzeichen „vom Lehrer: 7b Auftrag · bis 20.12.2026“.
