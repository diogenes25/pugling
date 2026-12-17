---
tags: [typ/story, status/abgenommen, bereich/anti-cheat, rolle/student]
aliases: [Info-Modus umgeht das Frei-Gate]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-14-merge2.md
unverifiziert: false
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
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: die Sohn-App
  startet nur `Lern`/`Frei` (`api.startSession`), `Info` hat keinen Kunden außer 13 Testdateien. Gebaut in Nachtlauf e3 ([Protokoll](../pm-sitzung-2026-12-14-e3.md)), Rest siehe dort.

## Entscheidungen

1. **`Info` ist die Vorschau des Vaters, das Kind bekommt 403.** Begründung: der Modus zeigt jederzeit die Lösung des ganzen Pools; ihn mit dem Frei-Gate zu belegen hieße, einen toten Modus für das Kind zu pflegen. Kosten: 13 Testdateien starten `Info` jetzt über den Vater-Client.
2. **Ein nicht definierter Modus-Wert ist 400 `validation_error`**, nicht still der Nicht-Lern-Zweig. Kosten: keine.
3. **Auch der Vater unter „Ansicht als Kind" bekommt 403** (er trägt dort die Student-Rolle); die Vorschau läuft über sein eigenes Token. Gewollt.

- **2026-12-15** — Runde 4 Spur C: kein UI, der „Gang“ ist der Testlauf: `FreiUebenGateTests` 8/8 grün. Bleibt `in-arbeit`, weil ein Rollengang des Vaters (Info-Vorschau über sein Token im Browser) nicht gefahren wurde.
- **2026-12-15** — Rollengang (Runde 4 Spur C, Wegwerf-DB, API 55200) gegen den laufenden Server, mit Vater- und Kind-Token auf derselben Mathe-/Vokabelposition: Info → Vater 201, Kind 403 `forbidden`; undefinierter Modus `7` → 400 für beide; Frei → Kind 409 `free_practice_unavailable`. Die Sohn-App startet `Info` nicht, ein UI gibt es dafür nicht – der Gang ist der Aufruf. Abgenommen.
