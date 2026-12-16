---
tags: [typ/story, status/verworfen, bereich/tagesplaner]
aliases: [Pflichtkalender liest ganze Malus-Historie]
status: verworfen
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: Merge-Review Nachtlauf Q+R (2026-11-29), Fund 6
unverifiziert: false
grund: "Gerechnet statt gemessen (echte DB ohne Planer): beide Abfragen sind je eine Projektion, begrenzt auf eine Zeile je Aufgabe und verbindlichem Tag, ein Jahr bei fünf Aufgaben sind rund 1 800 Zeilen; ein Fenster je Aufrufer würde eine rechnerisch unkritische Abfrage mit Abgrenzungsfehlern an allen Lesern erkaufen."
ersetzt_durch: []
wartet_auf: "Messung an echten Monaten mit scharfem Planer (die echte DB hat noch keinen Planer an)"
---

# B-1153 · `DutyCalendar.ForChildAsync` liest die ganze Malus- und Tagesplan-Historie des Kindes

`DutyCalendar.ForChildAsync` lädt bei jedem Aufruf (Tagesansicht, Abrechnung, Login) alle `DailyTaskPenalties` und alle
verbindlichen `DailyPlans` des Kindes, ohne Untergrenze. Beide Mengen wachsen um höchstens eine Zeile je Aufgabe und
verbindlichem Tag. Solange der Planer über die API nicht scharf zu schalten ist (B-737), sind beide leer. Es geht also nur um
die Leistung, falsch rechnet dadurch nichts.

Eine Grenze bräuchte von jedem Aufrufer ein Fenster: wie weit die Abrechnung zurückblickt und welchen Zeitraum die Zeitleiste
zeigt. Erst messen, wenn ein Kind einige Monate verbindlich geplant wurde.

## Entscheidungen

1. **Art: `Aufräumen`** (Leistung, kein falsches Ergebnis). 2. **Erst nach Messung, nicht jetzt.** Begründung: Ohne scharfen Planer sind
   `DailyPlans` und `DailyTaskPenalties` leer, ein Fenster je Aufrufer ist Arbeit an allen Lesern von `DutyCalendar` für eine Zahl, die
   keiner kennt. Kosten: bis dahin wächst die Abfrage ungebremst, um höchstens eine Zeile je Aufgabe und verbindlichem Tag. 3. **Wenn
   gemessen wird:** Fenster je Aufrufer wie am 2026-12-02 vorgeschlagen (Abrechnung 14 Tage, Serie 45 Tage, Zeitachse 92 Tage, Verlauf ganze Planlaufzeit).

## Verlauf

- **2026-11-29**: angelegt aus dem Merge-Review von Nachtlauf Q und R. Bewusst nicht im Merge behoben, weil es keinen Defekt
  gibt und der Eingriff alle Aufrufer berührt.
- **2026-12-02** — Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)): Behauptung am Code bestätigt
  (`DutyCalendar.cs:27-39`, beide Abfragen ohne Untergrenze). **Angehalten, nicht gegrillt:** `art: Verbesserung` steht nicht
  in der geschlossenen Liste des README, für die das autonome Grillen geregelt ist; die Art selbst umzuschreiben wäre eine
  Selbstfreigabe. Fragen an den Vater: (1) `Aufräumen`? (2) jetzt oder erst nach Messung an echten Monaten mit scharfem
  Planer? (3) Fenster je Aufrufer – Abrechnung 14 Tage, Serie 45 Tage bzw. unbegrenzt in der Planübersicht, Zeitachse bis
  92 Tage, Verlauf über die ganze Planlaufzeit.
- **2026-12-11** — Nachtlauf a ([Protokoll](../pm-sitzung-2026-12-11-a.md)): erneut **angehalten**, aus demselben Grund
  (`art: Verbesserung` außerhalb der geschlossenen Liste; die Art umzuschreiben wäre Selbstfreigabe). Nachgeprüft:
  `DutyCalendar.cs:27-38` lesen beide Abfragen weiter ohne Untergrenze; auf der Kopie der echten DB (Stand 2026-12-11)
  sind `DailyPlans` leer, `DailyTaskPenalties` 0 Zeilen, alle vier Kinder `PlannerMode = Off` – es gibt nichts zu
  messen. Die drei Fragen an den Vater vom 2026-12-02 bleiben offen.
- **2026-12-14** — Fragen 1–3 entschieden (Entscheidungen oben); Story bleibt `idee`, bis die Messung möglich ist. Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-14-b.md)).
- **2026-12-14** — Nachtlauf 2/B ([Protokoll](../pm-sitzung-2026-12-14-b2.md)): erneut nachgeschaut, weiterhin **nicht messbar**. Prüfpunkt: Kopie `pugling.db.bak-auto-20261214-081947` (Wegwerf-Server :5423 nach Migration): `DailyPlans` 0 Zeilen; Planer in der echten DB weiter aus. Eine künstliche Messung mit selbst gesäten Zeilen sagt nichts über echte Monate, darum nicht gebaut; Entscheidung 2 gilt.
- **2026-12-16** — Nachtlauf 2026-12-16b Spur a. Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: `DutyCalendar.cs:28-39` – `plans` und `booked` sind je eine Projektion ohne Nachladen je Zeile (kein N+1); die echte DB hat weiter keinen scharfen Planer (Prüfpunkt: Stand 2026-12-14, `DailyPlans` 0 Zeilen). **Entscheidung 4:** Obergrenze der Zeilen = Aufgaben × verbindliche Tage; selbst bei einem Jahr mit fünf Aufgaben (~1 800 Zeilen, zwei Projektionen über indizierte Kind-Schlüssel) liegt das weit unter dem, was die Seite sonst je Aufruf liest. Eine selbst gesäte Messung sagte nichts über echte Monate (so schon am 2026-12-14 entschieden). Ein Fenster je Aufrufer ist dagegen Arbeit an allen Lesern mit der Gefahr, eine Abrechnung zu verkürzen – dort rechnete dann etwas falsch. *Kosten:* wächst die Zeilenzahl einmal in andere Größenordnungen, öffnet sich eine neue Story mit echter Messung. `verworfen`, nichts gebaut.
