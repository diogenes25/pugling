---
tags: [typ/story, status/idee, bereich/lehrplan, rolle/supervisor]
aliases: [Stundenplan nach Stundennummer sortieren]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Review B-1447 (2026-12-03), offen gelassen; Nachtlauf 2026-12-16 Spur c"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-3500 · „Morgen in der Schule" und der Stundenplan sortieren „10. Stunde" vor „3. Stunde"

`TimeOfDay` ist freier Text; die Tagesvorschau (`DayPreviewService`) und die Vater-Liste ordnen nach dem Text, nicht nach
der Stundennummer. Ab der 10. Stunde steht sie vor der 3. – ein Kind mit Nachmittagsunterricht sieht die Reihenfolge verkehrt.
Zu klären beim Ausformulieren: die führende Zahl aus dem Text lesen (auch „1./2. Stunde", „08:00") statt eines neuen Felds.
