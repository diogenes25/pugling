---
tags: [typ/story, status/idee, bereich/klassenarbeit, rolle/student]
aliases: [Nachzug liest Kandidaten vor der Sperre]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1712 · Der Nachzug einer Klassenarbeits-Vorbereitung liest seine Übungen vor der Sperre

Am Code gelesen beim Bau von [B-1690](B-1690-buendel-und-keyresult-gegen-uebung-loeschen.md) (Spur b, 2026-12-11), nicht
nachgestellt. `ClassTestPrepService.PullInAsync` (B-947) liest Bündel und Kandidaten (`NewCandidatesAsync`) **vor**
`BeginTransactionAsync` und legt danach Positionen an. Eine Übung, die nur über ein Tag im Bündel steht, blockiert das
Löschen nicht (`ExerciseUsageQueries` zählt nur direkte Verweise); wird sie dazwischen gelöscht, trifft die neue Position
den Fremdschlüssel – ein 500 beim Login des Kindes. `StartAsync` liest seine Kandidaten dagegen in der Transaktion.
Enges Fenster: nur ein nachgezogener Rest (Ausführungsrecht kam später) über ein Tag-Bündel.

Vor dem Bau nachstellen (Muster `BuendelLoeschenWettlaufTests`; Aufbau: Tag-Bündel, zurückgelassene Übung, Freigabe,
Login neben `DELETE`). Nicht in Sprint 1 der Spur b: die Probe braucht den ganzen B-947-Aufbau und das Sprint-Ziel hängt
nicht daran.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)).
