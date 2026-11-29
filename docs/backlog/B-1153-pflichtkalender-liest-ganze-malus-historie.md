---
tags: [typ/story, status/idee, bereich/tagesplaner]
aliases: [Pflichtkalender liest ganze Malus-Historie]
status: idee
prio: P3
art: Verbesserung
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: Merge-Review Nachtlauf Q+R (2026-11-29), Fund 6
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-1153 · `DutyCalendar.ForChildAsync` liest die ganze Malus- und Tagesplan-Historie des Kindes

`DutyCalendar.ForChildAsync` lädt bei jedem Aufruf (Tagesansicht, Abrechnung, Login) alle `DailyTaskPenalties` und alle
verbindlichen `DailyPlans` des Kindes, ohne Untergrenze. Beide Mengen wachsen um höchstens eine Zeile je Aufgabe und
verbindlichem Tag. Solange der Planer über die API nicht scharf zu schalten ist (B-737), sind beide leer. Es geht also nur um
die Leistung, falsch rechnet dadurch nichts.

Eine Grenze bräuchte von jedem Aufrufer ein Fenster: wie weit die Abrechnung zurückblickt und welchen Zeitraum die Zeitleiste
zeigt. Erst messen, wenn ein Kind einige Monate verbindlich geplant wurde.

## Verlauf

- **2026-11-29**: angelegt aus dem Merge-Review von Nachtlauf Q und R. Bewusst nicht im Merge behoben, weil es keinen Defekt
  gibt und der Eingriff alle Aufrufer berührt.
