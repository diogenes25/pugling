---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: [Doppelte Test-Antwort auf frischer Karte]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-merge.md
nachgeschaut: "2026-12-12"
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1691 · Zwei gleichzeitige erste Antworten im Abschlusstest enden vermutlich in einem 500

Hinweis aus dem Review des Merges vom 2026-12-10 (`pugling-reviewer`, 🟢), am Code gelesen, nicht nachgestellt.
[B-1601](B-1601-review-doppelt-auf-frischer-karte.md) hat den Wettlauf zweier erster Antworten auf eine frische Karte
für Üben und Lernkarte behoben. Der Abschlusstest (`PositionTestsController.Answer`, Wege `IntroduceAnsweredAsync` und
`ImprintAnsweredAsync`) legt die Fortschrittszeile über `ProgressForAsync` an und speichert mit einem einzigen
`SaveChangesAsync` – zwei gleichzeitige Antworten treffen dort denselben eindeutigen Index.

Vor dem Bau nachstellen (Muster: `AntwortWettlaufTests`); Reparatur vermutlich wie bei B-1601 (`TrySaveAnswerAsync`).

## User Story

Als **Sohn** möchte ich, dass ein doppelt abgeschickter Tipp im Abschlusstest (zweiter Tab, Netz-Wiederholung) keinen
Serverfehler zeigt – der Test läuft weiter, als hätte ich zweimal nacheinander geantwortet.

## Ist-Stand am Code (geprüft 2026-12-11, Spur b)

- Nachgestellt: `TestAntwortWettlaufTests.Doppelte_Erste_Testantwort_Auf_Kaltem_Wort_Endet_Nie_Im_500` (Vokabel-Übung,
  zwei nie gesehene Wörter, freie Eingabe, zwei `POST …/answer` zugleich, 10 Runden) am Stand `1c6f01fe`: erwartet `200`,
  gemessen **500**.
- Ursache am Code: `PositionTestsController.Answer` führt das erste Beantworten eines kalten Worts über
  `IntroduceAnsweredAsync` → `PositionPlayService.IntroduceAsync` → `ProgressForAsync`, das die Fortschrittszeile
  anlegt; ein einziges `SaveChangesAsync` am Ende. Beide Anfragen stehen auf derselben Frage (Cursor 0), beide legen die
  Zeile an, der eindeutige Index (Position, Übung, Item) lässt eine durch.
- Bulk-`Submit` hat denselben Introduce-Weg, ist aber durch B-702 (bedingtes Abschluss-Update in einer Transaktion) gegen
  den doppelten Abschluss gesichert; der Verlierer antwortet `409 test_already_submitted` vor dem Speichern.

## Entscheidungen

1. **Wie B-1601:** verliert das Speichern der Antwort das Einfügen (SQLite 2067/1555/787), wird die Antwort nach
   `ChangeTracker.Clear()` **einmal** neu gerechnet – so, als käme sie nach der des Gewinners. Begründung: dieselbe Regel an
   allen Antwortwegen; nacheinander geschickt verhält sich der Test heute genauso. Kosten: eine doppelt geschickte Antwort
   beantwortet die **nächste** Frage (wie nacheinander) – das ist die Frage aus [B-1660](B-1660-doppelte-antwort-ueberspringt-karte.md)
   für den Test, dort notiert, hier nicht entschieden.
2. **Ein Helfer für beide Controller.** Die Erkennung „Einfügen verloren“ wandert aus `PositionPracticeController` an
   eine geteilte Stelle, statt kopiert zu werden. Kosten: B-1601-Code wird angefasst (seine Tests bleiben der Beleg).

## Akzeptanzkriterien

1. Zwei erste Antworten zugleich auf ein kaltes Wort: beide `200`, in 10 Runden. *Rot, wenn:* `Answer` ohne Wiederholung
   speichert (500) oder ohne `Clear()` wiederholt (der Tracker hält die verlorene Zeile, zweiter Verlust → 500). Bewusst
   **nicht** zugesichert: wo der Cursor endet (siehe Verlauf 2026-12-11, gemessen `[1,1]` in einer von vier Läufen).
2. `AntwortWettlaufTests` (B-1601) bleibt grün mit dem geteilten Helfer. *Rot, wenn:* der Helfer einen der drei Codes nicht
   mehr fängt.
3. Ein zweiter Verlust wirft mit der Ursache als `InnerException` (wie B-1601).

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Risiken:** die Wiederholung darf nichts doppelt tun – vor dem Speichern schreibt `Answer` nur in den Tracker
  (Ergebniszeile, Set-Gutschrift, Fortschritt), Münzen bewegt erst `Submit`; die Wallet-Invariante ist nicht berührt.
- **Angriffsplan:** Helfer `TrySaveLosingRaceAsync` (Data), `PositionPracticeController.TrySaveAnswerAsync` darauf;
  `Answer` → `AnswerOnceAsync` (gibt `null` bei verlorenem Speichern), `Answer` leert den Tracker und wiederholt einmal.
- **Testweg:** `TestAntwortWettlaufTests` (neu), Regression `AntwortWettlaufTests`, Test-Bestand, Mutanten-Probe.

## Verlauf

- **2026-12-11** — angelegt bei der Orchestrierung der Nachtläufe vom 2026-12-10 ([Protokoll](../pm-sitzung-2026-12-10-merge.md)).
- **2026-12-11** — Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)): am Code reproduziert (erwartet `200`, gemessen
  **500**, Stand `1c6f01fe`), allein gegrillt (Defekt, Freigabe 1) und geschätzt.
- **2026-12-11** — gebaut. AK 1 → `TestAntwortWettlaufTests.Doppelte_Erste_Testantwort_Auf_Kaltem_Wort_Endet_Nie_Im_500`, M18
  (`PositionTestsController.cs:366`, verlorenes Speichern wirft) → rot; M19 (`:297` ohne `Clear()`) → rot. Die zuerst
  zugesicherte Cursor-Folge `[1,2]` lief in einem von vier Läufen `[1,1]` (zweite Antwort las den Versuch vor, die Zeile nach
  dem Speichern der ersten) – zurückgenommen, an [B-1660](B-1660-doppelte-antwort-ueberspringt-karte.md) notiert (Zähler-Fund 1).
  AK 2 → `AntwortWettlaufTests` grün mit `SaveRace`, M20 (`SaveRace.cs:26` ohne 2067) → rot. AK 3 → `lostSave` als
  `InnerException` wie B-1601 (gelesen, `PositionTestsController.cs:299`). Mutanten-Probe (Debug, nach dem letzten Code-Edit, Tabelle im [Protokoll](../pm-sitzung-2026-12-11-b.md)). `pugling-reviewer`: Wiederholung sicher (vor dem
  Speichern nur Tracker-Schreibungen, keine Münzen), kein Fund.
- **2026-12-12** — abgenommen (Spur b, Sprint 1, [Protokoll](../pm-sitzung-2026-12-11-b.md)). Rollengang: Sohn: der Doppeltipp ist im Client nicht klickbar (`useAction`); der Gang ist der Integrationstest `TestAntwortWettlaufTests` (10 Runden), wie bei B-1601. Ersatzbeleg. Volle Suite `dotnet test Pugling.sln -c Release` 3521/3521 bestanden; `exit=1` allein aus der Abdeckungs-Ratsche (`EndpointCoverageGuard`: 364 berührt statt 362, `TestResults/endpoint-coverage.txt` „0 offen“) – steht schon auf der Basis `1c6f01fe` (Spur c maß dasselbe ohne Route im Diff), dieser Diff fügt keine Action hinzu; nicht nachgezogen, Wert nach dem Gesamtmerge setzen.
- **2026-12-12** — nachgeschaut im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md), `pugling-reviewer`, nur gelesen): Wiederholung `PositionTestsController.cs:296-299` nach `ChangeTracker.Clear()`, zweiter Verlust wirft mit `lostSave` (AK 3); `SaveRace.cs` fängt genau 2067/1555/787; Wiederhol-Sperre `:335` bucht nach dem Gewinner nichts. Sauber.
