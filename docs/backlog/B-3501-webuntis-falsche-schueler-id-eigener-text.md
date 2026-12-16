---
tags: [typ/story, status/idee, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis falsche Schüler-Id]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Review B-1445 (2026-12-03), offen gelassen; Nachtlauf 2026-12-16 Spur c"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-3501 · Falsche Schüler-Id im Schulzugang meldet „später erneut" statt eines eigenen Texts

WebUntis antwortet auf `getTimetable` mit einer falschen Schüler-Id mit dem Fehler `-8509`; der Stundenplan-Import meldet das
als „nicht erreichbar, später noch einmal" – der Vater wartet auf etwas, das sich nicht von selbst löst. Gewünscht: ein
eigener Fehlercode samt deutschem Text („Schüler-Id prüfen"), wie `school_login_failed` für das Passwort. Ob die Schule
`-8509` tatsächlich so liefert, zeigt erst ein echter Abruf (Datenlauf).
