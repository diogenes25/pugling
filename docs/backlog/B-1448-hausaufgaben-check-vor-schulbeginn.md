---
tags: [typ/story, status/abgenommen, bereich/lehrplan, rolle/supervisor]
aliases: [Hausaufgaben-Check vor Schulbeginn]
status: abgenommen
prio: P1
art: Wunsch
wo: backend
quelle: docs/plan-stundenplan-tagesvorbereitung.md (Chat 2026-12-03, Schritt 2 N4)
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

1. ~~**Zeitpunkt des Checks.** Die Story nennt „Abend vor dem Schultag"; ob ein fester Zeitpunkt (Uhrzeit) oder beim Öffnen
   der App am Vortag, ist nicht entschieden.~~ → Entscheidung 2.
2. ~~**Woher kommt die Vorab-Übung?** (a) eine vorhandene Übung der aktuellen Unit des Fachs (B-1447 kennt sie), oder (b) eine
   vom KI-Creator aus dem Hausaufgabentext erzeugte (B-656) – dann: wer startet den Agenten, und was gilt, solange es keine gibt?~~
   → Entscheidung 3.
3. ~~**Wie kommt sie in den Tag?** Als Aufgabe des Tagesplaners (wirkt nur mit eingeschaltetem Planer), als eigene Position im
   aktiven Plan des Fachs (dann mit Pflicht und eigenem Malus – widerspräche „keine zweite Strafe"), oder nur als Vorschlag in
   der Tagesvorschau (B-1447)?~~ → Entscheidung 4.

## Entscheidungen

1. **Unerledigte Hausaufgabe: nur der bestehende Malus, keine zweite Strafe.** Dazu kommt eine Übung zum Stoff der Stunde,
   damit das Kind vorbereitet in die Stunde geht. Folge: Die Vorab-Übung ist eine Hilfe, kein zweiter Malus. Kosten: Der
   Check muss die Übung erzeugen und den bestehenden Malus unverändert lassen (B-760).
2. **Der Check läuft beim Öffnen der App am Vortag, ohne Zeitgeber** (Entscheidung des Nutzers, Chat 2026-12-03; Offener Punkt 1).
3. **Die Vorab-Übung ist eine vorhandene Übung der aktuellen Unit des Fachs; kein KI-Creator. Gibt es keine, entfällt sie**
   (Entscheidung des Nutzers, Chat 2026-12-03; Offener Punkt 2).
4. **Sie kommt als Aufgabe des Tagesplaners in den Tag, ohne eigenen Malus** (Entscheidung des Nutzers, Chat 2026-12-03; Offener
   Punkt 3).

## Verlauf

- **2026-12-03** — angelegt aus dem Plan `docs/plan-stundenplan-tagesvorbereitung.md`, Schritt 2 (N4). `unverifiziert` bleibt bis zum Ausformulieren.
- **2026-12-03** — Entscheidungen übernommen: alle fünf Empfehlungen aus `docs/fragen-vater-stundenplan-2026-12-03.md`, bestätigt durch den Nutzer (Quelle: Chat 2026-12-03). Stufe bleibt `idee`, bis ausformuliert.
- **2026-12-03** — Nachtlauf Stundenplan ([Protokoll](../pm-sitzung-2026-12-03-stundenplan.md)): **ausformuliert**, dann
  **angehalten**: Entscheidung 1 sagt *dass* eine Übung kommt und *dass* kein zweiter Malus entsteht, aber nicht wann geprüft
  wird, woher die Übung stammt und wie sie in den Tag kommt (Offene Punkte 1–3). Jede Wahl wäre eine neue Produktentscheidung.
- **2026-12-03** — Entscheidung des Nutzers (Chat 2026-12-03, eingetragen beim Merge der Nachtläufe i–l am 2026-12-04): Offene Punkte 1–3 entschieden (Entscheidungen 2–4): Check beim Öffnen der App am Vortag ohne Zeitgeber; Vorab-Übung ist eine vorhandene Übung der aktuellen Unit (kein KI-Creator, ohne eine entfällt sie); sie kommt als Aufgabe des Tagesplaners in den Tag, ohne eigenen Malus. `wartet_auf` geleert; die Stufe bleibt `ausformuliert`.
- **2026-12-14** — Nachtlauf C: geteilt. Teil 1 (Ermitteln und Anzeigen im Server) = [B-2300](B-2300-vorab-uebung-in-der-tagesvorschau.md), abgenommen; Teil 2 (Einbau als Planer-Aufgabe, braucht eine Vormerkung, weil der Plan von morgen erst um 6 Uhr entsteht) = [B-2301](B-2301-vorab-uebung-als-planer-aufgabe.md), `idee` für die Planer-Spur. Diese Story bleibt `ausformuliert` als Klammer.
- **2026-12-14** — Nachtlauf 3/B: Teil 2 (B-2301) wartet auf den Lauf-Weg ohne Münzen (B-3200); die Klammer bleibt `ausformuliert`.
- **2026-12-15** — Nachtlauf 2026-12-15 Spur A: Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. AK 1 und 3 sind mit B-2300 (Ermitteln) und B-3200 (spielbar, ohne Münzen, in der Morgen-Karte am Vortag) erfüllt; AK 2 gilt (nichts wird gebucht, Test prüft: keine Lauf-Zeile, kein Ledger-Eintrag). **Entscheidung 5:** Der Einbau als Warteschlangen-Eintrag am Tag selbst (B-2301, Entscheidung 4 „Aufgabe des Tagesplaners“) bleibt eigene Story; die Morgen-Karte ist der Weg „beim Öffnen der App am Vortag“ (Entscheidung 2). Offen: Rollengang im Browser.

- 2026-12-15 Auftrag des Nutzers im Chat: „Baue B-1448 jetzt“. Gebaut wird der Rest (B-2301 Entscheidungen 2–4): Tabelle `PrepReminder` (Migration `PrepReminder`, nur CreateTable), Vormerkung beim Öffnen der Tagesvorschau (idempotent über den Unique-Key), Warteschlangen-Art `prep` am Tag selbst (nur scharfer Planer, nur solange die Hausaufgabe offen ist, ohne Preis), Link auf `warm-up/{Übung}` (B-3200). Test `Vorab_Uebung_Wird_Vorgemerkt_Und_Steht_In_Der_Warteschlange_Von_Morgen`. Offen: Rollengang im Browser, Probe der Migration an einer DB-Kopie.
- 2026-12-15 Rollengang (Wegwerf-DB, Browser): Warteschlange „Heute" zeigt die Vorab-Übung mit Hinweis, „freiwillig" und Link `/sohn/warm-up/{Übung}`; Migration `PrepReminder` an Kopie geprobt (Down/Up, `integrity_check` ok, `foreign_key_check` leer, Kind-Zeilen erhalten). Abgenommen.
