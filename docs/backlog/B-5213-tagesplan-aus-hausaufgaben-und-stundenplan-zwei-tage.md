---
tags: [typ/story, status/abgenommen, bereich/tagesplaner]
aliases: [Plan folgt Hausaufgaben, Zwei-Tage-Plan]
status: abgenommen
prio: P1
art: Wunsch
groesse: L
wo: "backend"
migration: ja
vertragsbruch: nein
quelle: "Sitzung 2026-12-16 (Vater, Handy-Test als Testjunge)"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-5213 · Tagesaufgaben folgen Hausaufgaben und Stundenplan, täglich aktualisiert, Stoff für zwei Tage

## User Story

Als Vater möchte ich, dass sich die Tagesaufgaben an den Hausaufgaben und am Stundenplan halten, sich täglich aktualisieren und
Stoff für zwei Tage vorhalten, damit das Kind erst für die Schule lernt und auch unterwegs ohne Netz weiterlernen kann
(Träger: [B-5210](B-5210-turmspiel-offline-pakete-und-sync.md)).

## Ist-Stand am Code

- Der Planer (`DailyPlanner`, `DailyPlanRules`) kennt vom Stundenplan nur `LessonSoon` (Fach hat heute oder morgen Unterricht) als
  Sortierkriterium hinter der Klassenarbeit (`DailyPlanRules.cs:107`); eine Stunde erzeugt keine Aufgabe.
- Hausaufgaben (WebUntis-Import, `HomeworkStoffParser`, B-1260) erreichen die Warteschlange nur als Aufwärm-Erinnerung
  (`Kinds.Prep`, `ChildQueueService.cs:87`): kein Ziel, kein Malus.
- Der Planer plant einen Lerntag. Es gibt keinen Zwei-Tage-Horizont.
- Ohne `PlannerMode.Enforced` je Kind entstehen keine Tagespläne mit Pflicht (`Models/AdminEntities.cs:136`, Standard `Off`).

## Die echte Lücke

Hausaufgaben und Stundenplan beeinflussen den Plan nur als Reihenfolge, nicht als Pflicht, und der Plan reicht nur bis heute.
Ein Kind ohne Netz hat morgen nichts im Gepäck.

## Entscheidungen (Vater, 2026-12-16)

1. **Hausaufgabe wird Pflichtaufgabe:** Zu jeder Hausaufgabe entsteht eine Pflichtposition im Tagesplan des Fachs. Sie steht ab dem
   Vortag im Plan; der Münz-Malus greift **erst am Fälligkeitstag** und ist der **bestehende** „nicht abgegeben"-Malus
   (B-760, `HomeworkService.SettleAsync`); die Pflichtposition trägt **keinen eigenen Malus** (bestätigt 2026-12-16, Doppel-Malus
   ausgeschlossen). *Begründung:* das Kind soll vorarbeiten dürfen, ohne bestraft
   zu werden, aber nicht schleifen lassen. *Kosten:* ein Fälligkeitsbegriff je Pflicht neben der Periode, Anzeige „fällig am …".
2. **Material:** zuerst eine vorhandene Übung der passenden Unit zuordnen; fehlt sie, erzeugt der KI-Creator nachts eine
   (Skill `ki-creator`). Bis die Übung da ist, bleibt es beim Aufwärmen. *Begründung:* keine Lücke im Plan und kein Handarbeiten des
   Vaters. *Kosten:* Qualitätsprüfung der KI-Übung vor dem Spielen ist offen (siehe zurückgestellt).
3. **Zwei Tage:** heute plus morgen werden berechnet; morgen als Entwurf, der nachts erneuert wird. *Begründung:* Offline-Paket
   ([B-5210](B-5210-turmspiel-offline-pakete-und-sync.md)) und Planbarkeit. *Kosten:* Plan-Zeilen für morgen im Entwurfsstatus.
4. **Planer „Enforced" für alle drei Kinder sofort,** sobald dieses und [B-5212](B-5212-mindestlernzeit-als-pflicht.md) gebaut sind.
   Der Vater schaltet um; die Story ändert nicht selbst die echte DB. *Begründung:* ohne die neuen Teile gäbe es Malus ohne Hausaufgaben-Bezug.
   *Kosten:* echte Münzbewegungen bei den Söhnen; Probe zuerst an einer DB-Kopie.

## Zurückgestellt

- Änderung der Hausaufgabe nach dem Entwurf (zurückgenommen oder nachgetragen): beim ersten Bau am Nachtlauf entscheiden.
- Prüfung der KI-erzeugten Hausaufgaben-Übung vor dem ersten Spielen.
- Fächer ohne Stundenplan-/Hausaufgaben-Eintrag am Tag: weiterhin Lehrplan-Positionen als Auffüllung (heutiges Verhalten bleibt).

## Akzeptanzkriterien

1. Eine importierte Hausaufgabe erzeugt eine Pflichtposition im Plan des Fachs, sichtbar ab dem Vortag mit Fälligkeitsdatum.
2. Der Malus ist der bestehende „nicht abgegeben"-Malus; er wird erst gebucht, wenn der Fälligkeitstag ohne Abgabe endet, vorher nie,
   und die Pflichtposition bucht keinen zweiten.
3. Gibt es keine passende Übung, entsteht ein Auftrag für den KI-Creator; bis zum Eintreffen steht nur die Aufwärm-Erinnerung in der Liste.
4. Der Planer liefert für heute und morgen je einen Plan (morgen als Entwurf, nachts neu berechnet).
5. Die Pläne laufen unter `Enforced` und sind byte-stabil bei gleichem Datenstand (Planer ist rein, `DailyPlanRules`).
6. Integrationstests: Hausaufgabe → Pflicht, Malus erst am Fälligkeitstag, kein Material → Auftrag, Entwurf wird erneuert.

## Schätzung

**Größe L** (6–9 Arbeitstage, am besten in zwei Schnitten: erst Hausaufgabe → Pflicht, dann Zwei-Tage-Entwurf und KI-Auftrag).

**Fund beim Schätzen (Doppel-Malus):** Es gibt schon ein Hausaufgaben-System (B-760, `HomeworkEntities.cs`) mit eigenem
Fälligkeitstag, Abgabe per Foto/Haken und einem Münz-Malus „nicht abgegeben" (`HomeworkService.SettleAsync`, `HomeworkPenalty`,
`Child.HomeworkPenaltyCoins`). Der Planer kennt `Homework` bisher gar nicht (`DailyPlanner.cs`: null Treffer), nur den Stundenplan.
Macht man die Hausaufgabe zusätzlich zur Pflichtposition mit eigenem Malus, zahlt das Kind **zweimal** für dieselbe Aufgabe.
**Empfehlung für den Bau:** die Pflichtposition aus dem Stoff der Hausaufgabe (`StoffSeriesUnitId`, `StoffWordFrom/To`, B-3100) trägt
**keinen eigenen Malus**; der Malus bleibt der bestehende „nicht abgegeben" am Fälligkeitstag. Die Pugling-Übung macht den Stoff
bereit, die Abgabe bleibt der Beleg. Das ist eine Auslegung von Entscheidung 1, vom Vater am 2026-12-16 bestätigt.

- **Migration ja:** Verknüpfung Hausaufgabe → erzeugte Plan-Aufgabe, Entwurfs-Kennzeichen für den Folgetag, Tabelle für den
  KI-Auftrag (nachts erzeugte Übung je Hausaufgabe). Bestandszeilen per `UPDATE`.
- **Vertragsbruch nein:** additiv (Fälligkeit und Entwurf als neue Felder der Tagesplan-Antwort).

**Angriffsplan (Backend zuerst):**

1. Planer-Eingang: `PlannerCandidate` bekommt die Hausaufgabe des Tages (Fach, Fälligkeit, Stoff) → Pflicht-Kandidat vor allen
   anderen außer Klassenarbeit, jenseits der Aufgaben-Obergrenze wie `PrepBundle` (B-1449).
2. Zuordnung Stoff → vorhandene Übung (Unit, Wortbereich); fehlt sie, Auftrag für den KI-Creator (`assign`/`create`).
3. Zwei-Tage-Planung: `DailyPlanTimer` rechnet heute und morgen; morgen als Entwurf, nachts neu.
4. Frontend: Fälligkeit und „Entwurf für morgen" in der Warteschlange.
5. Erst danach: `Enforced` für die Kinder (Vater schaltet um, Probe an Kopie).

**Risiken:**

- Doppel-Malus (siehe oben) und die Abgrenzung zur Aufwärm-Erinnerung `Prep` (B-2301): dieselbe Hausaufgabe darf nicht in
  der Liste doppelt stehen.
- KI-Übungen ungeprüft vor dem Spielen; Nacht-Erzeugung hängt an Ollama (lokal) und Qualität des Hausaufgaben-Textes.
- Hausaufgaben-Text ohne erkennbaren Stoff (Freitext aus WebUntis): bleibt Aufwärmen, keine Pflicht.
- Die Zwei-Tage-Entwurfsregel ist offen (Änderung nach dem Entwurf, siehe zurückgestellt).

**Testweg:** Integrationstests am Planer (reine Funktion, `DailyPlanRulesTests`-Muster) und am Service; E2E für den Weg
Hausaufgabe → Warteschlange; Rollengang Vater/Sohn an der laufenden App vor `abgenommen`. Migration an Kopie proben.

## Verlauf

- **2026-12-16** — angelegt (Quelle: Handy-Test, Vater).
- **2026-12-16** — gegrillt (Entscheidungen 1–4).
- **2026-12-16** — geschätzt (L).
- **2026-12-16** — Vater entscheidet die zurückgestellte Entwurfsregel: **der Entwurf für morgen folgt der neuesten Hausaufgabe, bis der Tag beginnt;** danach ist er eingefroren, spätere Änderungen kommen als Zusatz ohne Malus. Offener Punkt „Zwei-Tage-Entwurfsregel“ damit geschlossen.
- **2026-12-17** — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten (Spur b, Nachtlauf).
- **2026-12-17** — Nachprüfung am Code: Ist-Stand stimmt (Planer kannte `Homework` nicht, `LessonSoon` nur Sortierung). Schnitt 1 gebaut (Hausaufgabe → Pflichtposition, ohne eigenen Malus); Schnitt 2 (Zwei-Tage-Entwurf, KI-Auftrag) bleibt offen.
- **2026-12-17** — Rote Probe: Malus-Ausnahme (`HomeworkId == null` in `AddMissedTaskPenaltiesAsync`) entfernt → `Hausaufgaben_Aufgabe_Kostet_Keinen_Eigenen_Malus` erwartet 1 Strafzeile, gemessen 2.

## Entscheidungen (Agent, Autonomer Modus 2026-12-17)

5. **Schnitt 1 zuerst, Zwei-Tage-Entwurf und KI-Auftrag später.** *Begründung:* Die Story empfiehlt zwei Schnitte; Schnitt 1 ist ohne Ollama und ohne Echtdaten prüfbar. *Kosten:* Solange Schnitt 2 fehlt, steht die Hausaufgabe erst im Plan des Tages, an dem der Tagesplan nach dem Import entsteht (frühestens am Vortag, wenn der Import vor 6 Uhr lief; sonst am Fälligkeitstag).
6. **Zuordnung Stoff → Übung über die bestätigte Unit** (`Homework.StoffSeriesUnitId` = `Exercise.SeriesUnitId` der gespielten Übung des ersten passenden Positions-Eintrags nach Plan-Reihenfolge); der Wortbereich (`StoffWordFrom/To`) wird noch nicht eingeengt. *Begründung:* kleinster ehrlicher Schnitt; Freitext ohne bestätigte Unit bleibt Aufwärmen. *Kosten:* Bei Wortbereich spielt die Position die ganze Dosis der Übung.
7. **Vorrang wie das Klassenarbeits-Bündel** (`PlannerCandidate.Priority`): vor allem anderen, nie vom Deckel geschnitten. *Begründung:* die Pflicht muss ins Gepäck, Deckel-Kürzung würde sie lautlos fallenlassen. *Kosten:* Ein Tag mit vielen Hausaufgaben sprengt den Deckel (Warnung existiert).
8. **Fenster:** vom letzten Lerntag vor der Fälligkeit bis zum Fälligkeitstag; abgegeben/angenommen (`Submitted`/`Accepted`) erzeugt nichts. Aufwärm-Erinnerung (`Prep`) entfällt für eine Hausaufgabe, die heute Aufgabe ist (Dedupe in `ChildQueueService`).
9. **Migration `DailyTaskHomework`:** nullable `DailyTasks.HomeworkId` (FK `SetNull`), keine Rückfüllung nötig; Bestandszeilen bleiben `NULL` = Planer-Aufgabe.

## Stand Schnitt 1

Gebaut: `DailyTask.HomeworkId`, `PlannerCandidate.HomeworkId/HomeworkDueOn/Priority`, `DailyPlanner.HomeworksAsync`, Malus-Ausnahme, Queue-Dedupe. Tests: `PlanerHausaufgabeTests` (Regeln), `TagesplanerTests.Hausaufgabe_im_Fenster_geht_vor_die_Tagesuebung` (5 Fälle), `TagespflichtScharfTests.Hausaufgaben_Aufgabe_Kostet_Keinen_Eigenen_Malus`; `SchemaGuardTests`-FK-Zeile vorhergesagt nachgezogen (ohne Zählung). Offen: Anzeige „fällig am …" im Frontend (Begründungstext trägt es bereits), Schnitt 2, `Enforced` schaltet der Vater.
- **2026-12-17** — Review (`pugling-reviewer`) ae92a066: vier 🟡, alle behoben (Zähler 4 von 5): (1) die Ansichten nannten für die Hausaufgaben-Aufgabe den Betrag des Kindes → `EnforcedDuty.HomeworkTasks`, Preis 0 (Test `Hausaufgaben_Aufgabe_Kostet_Keinen_Eigenen_Malus` prüft jetzt `TaskPenaltyCoinsOn`: 0 statt 3); (2) Löschen der Hausaufgabe nullte den Link und machte die Aufgabe nachträglich strafbar → `HomeworkService.DeleteAsync` streicht ihre Aufgaben (rote Probe: erwartet 1 Strafzeile, gemessen 2, `Geloeschte_Hausaufgabe_Macht_Ihre_Aufgabe_Nicht_Strafbar`); (3) nur eine Position mit Spielbarem trägt die Hausaufgabe (kalte wird von den Regeln verworfen); (4) Warm-up-Dedupe zusätzlich nach Übung. Offen laut Reviewer: eine eingereichte Hausaufgabe lässt ihre ungespielte Aufgabe als verpasst (Serie/Truhe) stehen, ohne Münzverlust – bewusst so, Pflichtposition bleibt Pflicht; für Schnitt 2 zu entscheiden.

- **2026-12-18** — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Schnitt 2 steht mit [B-6200](B-6200-planer-zwei-tage-entwurf-und-ki-auftrag.md) (abgenommen): Entwurf für morgen (abgeleitet statt gespeichert, Abweichung von Entscheidung 3 „Entwurfskennzeichen“ begründet dort), KI-Auftrag abgeleitet, Anzeige im Vater-Web. Die zurückgestellte Frage der eingereichten Hausaufgabe ist in B-6200 Entscheidung 4 entschieden, die KI-Prüfung nach B-7101 ausgelagert. `Enforced` für die Kinder schaltet der Vater, nicht die Story. **abgenommen.**
