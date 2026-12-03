---
tags: [typ/story, status/ausformuliert, bereich/lehrplan, rolle/supervisor]
aliases: [Hausaufgaben-Check vor Schulbeginn]
status: ausformuliert
prio: P1
art: Wunsch
wo: backend
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 2 N4)
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Zeitpunkt des Checks, Herkunft der Vorab-Übung und ihr Weg in den Tag (Offene Punkte 1–3)"
---

# B-1448 · Hausaufgaben-Check vor Schulbeginn

Als **Supervisor** möchte ich, dass vor einem Schultag geprüft wird, ob die Hausaufgabe jedes Fachs erledigt ist, und
dass eine offene Hausaufgabe zu einer Vorab-Übung zum Stoff der Stunde führt, damit das Kind vorbereitet in die Stunde geht.

## Ist-Stand am Code

Geprüft am 2026-12-03 auf `nachtlauf/2026-12-03-stundenplan` (nach B-1445 und B-1447).

- Hausaufgabe: `Homework` mit Fach, Text, Fälligkeit und Status (`backend/Pugling.Api/Models/HomeworkEntities.cs:9-41`).
  Sie trägt **keinen Bezug zu einer Übung**. Der Malus aus B-760 bucht `HomeworkService` einmal je Hausaufgabe nach dem
  Fälligkeitstag (`backend/Pugling.Api/Services/Shared/HomeworkService.cs:153-181`, Idempotenz über `HomeworkPenalty`).
- Aus WebUntis kommen Hausaufgaben über den täglichen Import (B-1260, `SchoolHomeworkImportService`).
- Eine **Übung aus einer Hausaufgabe** erzeugt nur der KI-Creator als Konsolen-Agent (B-656 abgenommen:
  `backend/Pugling.Agent.Creator/AgentCommands.cs:237,379`, `create --homework`) – von Hand gestartet, mit einem lokalen
  Modell. Der Server erzeugt keine Übungen selbst.
- Der Tagesplan (`DailyPlanner`, `backend/Pugling.Api/Services/Supervisor/DailyPlanner.cs:8-14`) plant nur **Positionen
  aktiver Pläne**; er steht je Kind auf `Off`, `Shadow` oder `Enforced` (`backend/Pugling.Api/Models/AdminEntities.cs:131`,
  Vorgabe `Off`). Laut Nachtlauf A 2026-11-29 hat die echte DB noch keinen Planer an.
- Seit B-1447 liefert `student/children/{childId}/day-preview` die Fächer und das Thema von morgen – die Stelle, an der ein
  Check „Hausaufgabe des Fachs offen?" ansetzen könnte.

## Die echte Lücke

Ein Abgleich „Fach morgen ↔ offene Hausaufgabe des Fachs" und eine Übung, die daraufhin in den Tag des Kindes kommt.
Wie diese Übung entsteht und wie sie in den Tag kommt, ist im Code an keiner Stelle vorgezeichnet.

## Entwurf der Akzeptanzkriterien

1. Ist für ein Fach von morgen eine Hausaufgabe offen, erscheint für das Kind eine Vorab-Übung zum Stoff der Stunde.
2. Der Malus aus B-760 bleibt unverändert; der Check bucht nichts (Entscheidung 1). Rot: eine zweite Buchung.
3. Ist die Hausaufgabe erledigt (abgegeben/abgenommen), entsteht keine Vorab-Übung.

## Offene Punkte

1. **Zeitpunkt des Checks.** Die Story nennt „Abend vor dem Schultag"; ob ein fester Zeitpunkt (Uhrzeit) oder beim Öffnen
   der App am Vortag, ist nicht entschieden.
2. **Woher kommt die Vorab-Übung?** (a) eine vorhandene Übung der aktuellen Unit des Fachs (B-1447 kennt sie), oder (b) eine
   vom KI-Creator aus dem Hausaufgabentext erzeugte (B-656) – dann: wer startet den Agenten, und was gilt, solange es keine gibt?
3. **Wie kommt sie in den Tag?** Als Aufgabe des Tagesplaners (wirkt nur mit eingeschaltetem Planer), als eigene Position im
   aktiven Plan des Fachs (dann mit Pflicht und eigenem Malus – widerspräche „keine zweite Strafe"), oder nur als Vorschlag in
   der Tagesvorschau (B-1447)?

## Entscheidungen

1. **Unerledigte Hausaufgabe: nur der bestehende Malus, keine zweite Strafe.** Dazu kommt eine Übung zum Stoff der Stunde,
   damit das Kind vorbereitet in die Stunde geht. Folge: Die Vorab-Übung ist eine Hilfe, kein zweiter Malus. Kosten: Der
   Check muss die Übung erzeugen und den bestehenden Malus unverändert lassen (B-760).

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 2 (N4). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert**, dann
  **angehalten**: Entscheidung 1 sagt *dass* eine Übung kommt und *dass* kein zweiter Malus entsteht, aber nicht wann geprüft
  wird, woher die Übung stammt und wie sie in den Tag kommt (Offene Punkte 1–3). Jede Wahl wäre eine neue Produktentscheidung.
