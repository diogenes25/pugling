---
tags: [typ/story, status/idee, bereich/anti-cheat, rolle/student]
aliases: [Info-Modus umgeht das Frei-Gate]
status: idee
prio: P2
art: Defekt
groesse: S
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-14-merge2.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-3600 · Der Info-Modus zeigt dem Kind jederzeit alle Lösungen und umgeht damit das Gate von „Frei"

Review zu B-821 (2026-12-14): `PositionPracticeController.Start` sperrt `PlayMode.Frei` für das Kind, bis heute nichts mehr fällig
ist. Ein Kind kann aber weiter `{"mode":"Info"}` schicken: `dueOnly:false`, kein Eingeführt-Filter, kein Rollencheck; auf
Lernkarten-Tagen zeigt `CardStage` dort die Anzeigestufe. Die Lösung des ganzen Pools ist so jederzeit abrufbar – auch bei
Fälligem, für nie eingeführte Wörter und bei Nacharbeit. Der Weg ist nicht neu in B-821, unterläuft aber dessen Absicht.
Ein numerischer Enum-Wert außerhalb (z. B. 7) landet im selben Nicht-Lern-Zweig.

**Zu prüfen (am Code, `unverifiziert`):** nutzt die Sohn-App `Info` noch (`api.startSession` kennt laut Review nur Lern/Frei)?
Wenn nein: `Info` für `User.IsStudent()` abschalten oder mit demselben Gate belegen; `Enum.IsDefined` am Rand.

## Verlauf

- **2026-12-14** — angelegt im Merge-Review von B-821 (🟡 des `pugling-reviewer`), bewusst nicht im Merge geändert.
