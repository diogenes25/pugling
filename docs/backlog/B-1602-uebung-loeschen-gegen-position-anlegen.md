---
tags: [typ/story, status/abgenommen, bereich/katalog, rolle/creator, rolle/supervisor]
aliases: [Übung löschen gegen Position anlegen]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1530
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1602 · Eine Übung löschen, während der Vater sie in einen Plan legt, endet in einem 500

Nachbar von [B-1530](B-1530-ziel-loeschen-gegen-vorstufe-anlegen.md): `ExerciseControllerBase.Delete` prüft die
Verwendung (`ExerciseUsageQueries.CountBlockingAsync`) und löscht danach. Das Anlegen einer Plan-Position nahm keine
Sperre; lief es dazwischen, trifft eine der beiden Seiten den Fremdschlüssel `PlanPosition → Exercise` (`Restrict`).

## User Story

Als **Vater** möchte ich, dass „Übung in den Plan legen“ neben einem gleichzeitigen Löschen der Übung (ich selbst im
zweiten Tab, der Creator) entweder klappt oder klar sagt, dass die Übung weg ist – und als **Creator**, dass mein Löschen
entweder klappt oder sagt, dass die Übung verwendet wird. Nie ein Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-10, Spur b)

- Nachgestellt: `UebungLoeschenWettlaufTests.Uebung_Loeschen_Neben_Position_Anlegen_Endet_Nie_Im_500` (`POST position`
  neben `DELETE exercise`, 20 Runden) am Stand `dea48efb`: erwartet `400 invalid_reference`, gemessen **500** auf der
  **Anlage** – das Löschen gewann, die Anlage hatte die Übung vorher gelesen und traf beim Einfügen den Fremdschlüssel.
  Die Story vermutete die andere Seite (Löschen trifft die neue Position); beide Reihenfolgen haben dieselbe Ursache.
- `Delete` nahm die Bau-Pfad-Sperre (B-1530) erst **nach** der Verwendungsprüfung; der Kommentar dort nannte B-1602 als
  bewusst offen.

## Entscheidungen

1. **Beide Seiten unter dieselbe Schreibsperre.** `Delete` zählt die Verwendung in der Sperre, `PlanPositionsController.Create`
   nimmt sie vor dem Lesen der Übung und bestätigt sie nach dem Speichern. Begründung: dann gilt, was nacheinander gilt –
   die Anlage gewinnt (`201`, Löschen `409 exercise_in_use`) oder das Löschen (`204`, Anlage `400 invalid_reference`).
   Kosten: jede Positions-Anlage wartet kurz auf einen laufenden Schreiber (SQLite hat ohnehin nur einen).
2. **Nur diese zwei Schreiber.** Weitere Verweise auf die Übung mit derselben Form (Klassenarbeit-Übung, Ziel-Meilenstein,
   `ClassTestPrepService`) bleiben ungesperrt. Begründung: das Sprint-Ziel ist ohne sie erfüllt, und jeder braucht seine
   eigene Probe. Kosten: dort bleibt der seltene 500 möglich, als Hinweis im Protokoll.

## Akzeptanzkriterien

1. `POST position {E}` neben `DELETE E`: entweder `201` + `409 exercise_in_use` (E bleibt) oder `204` + `400
   invalid_reference`, nie `500`, in 20 Runden. *Rot, wenn:* die Anlage ohne Sperre liest (500 auf der Anlage) oder das
   Löschen die Verwendung außerhalb der Sperre zählt (500 auf dem Löschen).
2. Eine Position, die die Sperre nimmt, ist nach `201` gespeichert. *Rot, wenn:* das `CommitAsync` fehlt (die Position
   rollt mit der Transaktion zurück).
3. `ZielLoeschenWettlaufTests` (B-1530) bleibt grün.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** in `Delete` die Sperre vor die Verwendungsprüfung ziehen; in `Create` `BeginTransactionAsync` vor dem
  Lesen der Übung, `CommitAsync` nach dem Speichern.
- **Testweg:** `UebungLoeschenWettlaufTests`, Regression `ZielLoeschenWettlaufTests` und die Positions-Tests.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), aus dem Brief zu B-1530.
- **2026-12-10** — Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)): am Code reproduziert (erwartet `400`, gemessen
  500 auf der Anlage), allein gegrillt (Defekt) und geschätzt; gebaut.
- **2026-12-11** — AK 1 → `UebungLoeschenWettlaufTests.Uebung_Loeschen_Neben_Position_Anlegen_Endet_Nie_Im_500`, M5
  (Löschen ohne Sperre, `ExerciseControllerBase.cs:634`) → rot; M13 von Hand (Anlage ohne `BeginTransactionAsync` und
  `CommitAsync`, zwei Zeilen, `PlanPositionsController.cs:260/364`, Datei danach aus der Sicherung zurück und per `git diff`
  geprüft) → rot (500). AK 2 → M6 (`CommitAsync` → `RollbackAsync`, `:364`) → rot. AK 3 → `ZielLoeschenWettlaufTests` grün.
  Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `dea48efb` + Arbeitsbaum, 2026-12-11 00:41; Grundlinie nach dem Zurückspielen grün). `pugling-reviewer`: kein Fund zu B-1602; Nachbarn mit derselben Form (Klassenarbeit-Übung, Ziel-Meilenstein,
  `ClassTestPrepService`, zwei gleichzeitige Löschen) bleiben offen wie entschieden. **Rollengang Vater** an der Kopie der echten
  DB (`kopie-server.sh`, Port 5202, nach dem letzten Edit gestartet): Adult 1 legt eine frische Grammatik-Übung in Plan 19 und
  löscht sie zugleich, 20 Runden: 13× `201`/`409 exercise_in_use`, 7× `400 invalid_reference`/`204`, **0× 500**; Positionen auf
  der Kopie wieder entfernt.
- **2026-12-11** — abgenommen (Spur b, Sprint 1). Volle Suite Endstand `dotnet test Pugling.sln -c Release` 3483/3484, der eine Fall `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat` lief unter Last nach 3 min in ein `TaskCanceled` (Abruf des Vertragsdokuments, nicht im Diff) und war allein wiederholt grün (3/3, `exit=0`); vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`).
- **2026-12-12** — Nachschau (Spur b 2026-12-11): `ExerciseControllerBase.Delete` nimmt die Sperre über `BuildPathLockAsync` (`ExerciseControllerBase.cs:287`) vor der Verwendungsprüfung, `PlanPositionsController.Create` öffnet sie vor dem Lesen der Übung (`:260`) und schließt nach dem Speichern (`:364`) – sauber. Die dort als bewusst ungedeckt genannten Nachbarn (Klassenarbeit-Übung, Ziel-Etappe) sind B-1690 dieses Laufs; `ClassTestPrepService` ist als B-1712 abgelegt.
