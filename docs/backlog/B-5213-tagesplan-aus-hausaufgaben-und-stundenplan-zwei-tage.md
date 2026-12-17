---
tags: [typ/story, status/geschaetzt, bereich/tagesplaner]
aliases: [Plan folgt Hausaufgaben, Zwei-Tage-Plan]
status: geschaetzt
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
