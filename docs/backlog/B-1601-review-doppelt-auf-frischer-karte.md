---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/student]
aliases: [Review doppelt auf frischer Karte]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1542
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: "2026-12-12"
wartet_auf: ""
---

# B-1601 · Zwei gleichzeitige erste Antworten auf eine Karte ohne Fortschrittszeile enden in einem 500

Nachbar von [B-1542](B-1542-tipp-abruf-raender.md): `Review` legt die Fortschrittszeile über
`PositionPlayService.ProgressForAsync` an wie der Tipp-Abruf. Zwei gleichzeitig geschickte erste Antworten (Doppeltipp
am Client vorbei, zweiter Tab) fügen beide ein; der Unique-Index lässt eine durch, die andere endet als 500.

## User Story

Als **Sohn** möchte ich, dass eine doppelt abgeschickte erste Antwort (zweimal getippt, zweiter Tab) einfach als Antwort
zählt, damit ich nicht vor einer Fehlermeldung sitze und nicht weiß, ob meine Antwort angekommen ist.

## Ist-Stand am Code (geprüft 2026-12-10, Spur b)

- `PositionPracticeController.Review` schreibt die ganze Antwort (Fortschrittszeile, `ReviewEvent`, Punkte, Lernstand
  über `ItemProgressService.RecordAsync`, Cursor) in **einem** `SaveChangesAsync`; die Lernkarte
  (`LearnCardReviewAsync`) ebenso, in einem eigenen. Danach laufen nur Missionen und der Abschlussbonus.
- Nachgestellt: `AntwortWettlaufTests.Doppelte_Erste_Antwort_Auf_Frischer_Karte_Endet_Nie_Im_500` (Regelaufgabe, zwei
  gleichzeitige Antworten, 10 Runden) am Stand `dea48efb`: erwartet `< 500`, gemessen **500** `internal_error`.
- Eine zweite Antwort **nacheinander** auf dieselbe Karte ist heute schon erlaubt: sie wird gewertet wie jede Antwort,
  zahlt nichts (`alreadyScoredToday`) und rückt den Cursor weiter.

## Entscheidungen

1. **Der Verlierer wird nach dem Gewinner neu gerechnet**, nicht mit `409` abgewiesen. Verliert das Speichern der
   Antwort das Einfügen (SQLite-Code 19), wird der Tracker geleert und die Antwort **einmal** aus dem gespeicherten Stand
   neu gerechnet – genau wie eine zweite Antwort, die kurz danach käme. Begründung: dasselbe Ergebnis wie nacheinander
   (der Maßstab aller Wettlauf-Stories, B-1530/B-1542), und der Sohn sieht keinen Fehler. Kosten: der Verlierer rückt den
   Cursor ein zweites Mal weiter, wie es eine nacheinander doppelt geschickte Antwort heute schon tut; ein dritter
   gleichzeitiger Versuch bleibt ein 500 (nicht im echten Weg: der Client sperrt per `useAction`).
2. **Wiederholt wird nur das Speichern der Antwort** (`TrySaveAnswerAsync`), nicht was danach läuft (Missionen,
   Abschlussbonus) – sonst rechnete ein Fehler nach dem Commit die Antwort doppelt. Begründung: nur vor dem Speichern ist
   „nichts geschrieben“ wahr. Kosten: zwei Rückgabewege (`null` = verloren) statt einer Ausnahme.
3. **Beide Speicherstellen**, Hauptweg und Lernkarte. Begründung: die Lernkarte legt die Zeile für ein nie gesehenes Wort
   genauso an. Kosten: ein zweiter Testfall.

## Akzeptanzkriterien

1. Zwei gleichzeitige richtige erste Antworten auf eine Regelaufgabe ohne Fortschrittszeile antworten beide `200`, danach
   steht genau eine Zeile, genau eine Antwort zahlt (`awarded > 0`) und genau ein `ReviewEvent` ist ein Treffer.
   *Rot, wenn:* der verlorene Einfügeversuch nicht abgefangen wird (500), oder der Verlierer ein zweites Mal zahlt.
2. Dasselbe für die Lernkarte eines nie gesehenen Worts: beide `200`, eine Zeile. *Rot, wenn:* die Lernkarte ohne
   `TrySaveAnswerAsync` speichert.
3. Der Tipp-Abruf (B-1542) bleibt grün. *Rot, wenn:* der Umbau den gemeinsamen Dienst verändert.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, keine neue Route, kein neuer Fehlercode.
- **Risiko:** `ChangeTracker.Clear()` löst alles aus dem Tracker; der zweite Versuch liest Sitzung, Plan und Position neu.
- **Angriffsplan:** `Review` → `ReviewOnceAsync` (Rumpf unverändert), `TrySaveAnswerAsync` an beiden Speicherstellen,
  `Review` ruft bei `null` einmal neu.
- **Testweg:** `AntwortWettlaufTests` (zwei Fälle, je 10 Runden), `TippAbrufWettlaufTests`/`TippKostetTests` als Regression.

## Verlauf

- **2026-12-09** — angelegt im Nachtlauf Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)), aus dem Brief zu B-1542.
- **2026-12-10** — Spur b ([Protokoll](../pm-sitzung-2026-12-10-b.md)): am Code reproduziert (erwartet `< 500`, gemessen 500),
  allein gegrillt (Defekt) und geschätzt; gebaut.
- **2026-12-11** — AK 1 → `AntwortWettlaufTests.Doppelte_Erste_Antwort_Auf_Frischer_Karte_Endet_Nie_Im_500`, Mutanten M1
  (Hauptweg speichert ohne `TrySaveAnswerAsync`, `PositionPracticeController.cs:1061`) → rot, M3 (`Clear()` → `DetectChanges()`,
  `:744`) → rot; Teil „zahlt einmal“: M4 (`alreadyScoredToday` aus) → **grün, abweichend** – die Wiederholung zahlt auch so
  nicht, weil die gewonnene Antwort die Karte fällig in die Zukunft schiebt; M4b (`due && !alreadyScoredToday` aus, `:896`)
  → rot. AK 2 → `Doppelte_Lernkarten_Antwort_Auf_Frischer_Karte_Endet_Nie_Im_500`, M2 (`:1206`) → rot. AK 3 →
  `TippAbrufWettlaufTests`/`TippKostetTests` grün. Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `dea48efb` + Arbeitsbaum, 2026-12-11 00:41; Grundlinie nach dem Zurückspielen grün). Die Wettläufe hängen am Zeitverhalten (10 Runden); dass der
  Verlierer-Zweig tatsächlich lief, zeigen die roten Mutanten, nicht ein Zähler im Test (Review 🟢-4, als Absicht benannt).
  `pugling-reviewer`: kein 🔴/🟡; 🟢-1 (Wiederholung schluckte auch NOT NULL/CHECK) behoben – Filter auf
  `SqliteExtendedErrorCode` 2067/1555/787, ohne Zählung; 🟢-2 Kommentar; 🟢-3 Cursor-Sprung bei doppelter Antwort →
  [B-1660](B-1660-doppelte-antwort-ueberspringt-karte.md) (Frage, bestand vorher). Rollengang Sohn: der Doppeltipp ist nicht
  klickbar (Client sperrt per `useAction`) – der Integrationstest ist der Gang, wie bei B-1542.
- **2026-12-11** — abgenommen (Spur b, Sprint 1). Volle Suite Endstand `dotnet test Pugling.sln -c Release` 3483/3484, der eine Fall `ContractDocumentTests.Vertragsdokument_TraegtKeinQuelltextFormat` lief unter Last nach 3 min in ein `TaskCanceled` (Abruf des Vertragsdokuments, nicht im Diff) und war allein wiederholt grün (3/3, `exit=0`); vor den 🟢-Nachbesserungen 3484/3484 (`exit=0`).
- **2026-12-12** — Nachschau (Spur b 2026-12-11): `Review` räumt nach dem verlorenen Einfügen den Tracker (`PositionPracticeController.cs:743`) und wiederholt genau einmal, der zweite Verlust wirft mit `lostSave` als Ursache; der Filter auf 2067/1555/787 sitzt jetzt geteilt in `Data/SaveRace.cs:26` (von B-1691 übernommen, Verhalten gleich, Mutante M20 rot) – sauber.
