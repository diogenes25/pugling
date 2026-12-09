---
tags: [typ/story, status/geschaetzt, bereich/schule, bereich/backend, rolle/supervisor]
aliases: [Fachzuordnung einheitlich]
status: geschaetzt
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1541 · Hausaufgabe und Stundenplan ordnen ein WebUntis-Fach in verschiedener Reihenfolge zu

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04), nach [B-1444](B-1444-webuntis-fachkuerzel-auf-faecher.md).

## User Story

Als **Vater** möchte ich, dass Hausaufgabe und Stundenplan derselben Stunde am selben Pugling-Fach hängen, damit der
Planer nicht zwei Fächer für eine Stunde sieht.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

- `Services/Supervisor/SchoolHomeworkService.cs:235-238` sucht zuerst über den Rohnamen, dann über die Langnamen (treffen
  sie verschiedene Fächer, keins) – so entschieden in B-1444 (Entscheidung 1, gehalten von
  `SchoolHomeworkTests.Kuerzel_Trifft_Das_Fach_Ueber_Den_Langnamen`, Fall 22).
- `Services/Supervisor/SchoolTimetableService.cs:45-47` sucht umgekehrt: Langname zuerst, dann Kürzel.
- Abweichung nur, wenn Kürzel und Langname **verschiedene** Pugling-Fächer treffen; an den beiden echten Schulen kommt das
  nach den Abrufen vom 2026-11-29 nicht vor.

## Entscheidungen

1. **Eine Regel für beide: Rohname/Kürzel zuerst, dann die Langnamen; treffen diese verschiedene Fächer, keins.**
   Begründung: die Hausaufgaben-Regel ist die ältere, in B-1444 entschiedene und von einem Test gehaltene; der Stundenplan
   kam später ohne eigene Entscheidung. Kosten: im Kollisionsfall wandert eine Stundenplan-Zeile zum Fach des Kürzels
   – bei den echten Daten keine Zeile.
2. Die Regel lebt als statische Funktion neben `SubjectIdsByNameAsync` (die gemeinsame Fachliste beider Dienste); die
   Anzeige-Regel der Hausaufgabe (einziger Langname, sonst Rohname) bleibt dort, wo sie ist.

## Akzeptanzkriterien

1. Für dieselbe Stunde (Kürzel trifft Fach A, Langname trifft Fach B) hängen Hausaufgabe und Stundenplan-Zeile an A.
   *Rot, wenn:* der Stundenplan den Langnamen vorzieht.
2. Kürzel ohne Treffer, Langname trifft → das Fach des Langnamens (wie bisher, `SchoolTimetableTests`). *Rot, wenn:* der
   Langname nicht mehr gefragt wird.
3. Die Hausaufgaben-Fälle 20–25 bleiben grün.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch.
- **Testweg:** ein Integrationstest mit dem `FakeWebUntisConnector`, der beide Importe mit derselben Kollision fährt;
  bestehende Fälle als Regression; Mutante „Langname zuerst“.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`pugling-reviewer`, 🟢).
- **2026-12-09** — Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)): am Code bestätigt, allein gegrillt (Aufräumen),
  geschätzt.
