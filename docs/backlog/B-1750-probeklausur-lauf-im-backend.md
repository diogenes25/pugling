---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/auswertung, rolle/student]
aliases: [Probeklausur-Lauf]
status: abgenommen
prio: P2
art: Wunsch
groesse: L
wo: backend
migration: ja
vertragsbruch: nein
quelle: B-249
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1750 · Probeklausur über das Bündel einer Klassenarbeit (Server)

Teil 1 von [B-249](B-249-probeklausur-mit-notenprognose.md) (geteilt am 2026-12-12, faktisch XL). Der Server bietet dem
Kind eine Probeklausur über das Bündel einer geplanten Klassenarbeit an: eine Frage nach der anderen, Rückmeldung erst bei
der Abgabe, am Ende Prozent und eine Prognose-Note nach dem Notenschlüssel. Keine Münzen, keine Pflicht.

## User Story

Als *Schüler* möchte ich vor der Klassenarbeit eine Probe über deren Stoff schreiben und eine voraussichtliche Note
sehen, damit ich weiß, wo ich stehe.

## Ist-Stand am Code (2026-12-12, `main` b38015cb)

Pfade relativ zu `backend/Pugling.Api/`.

- Das Bündel einer Arbeit (direkte Übungen und Tag-Übungen) löst `Services/Shared/ClassTestBundle.cs:12` auf – seit B-752
  geteilt, nicht mehr privat im Vater-Controller (der Ist-Stand von B-249 ist hier überholt).
- Der Kind-Lesepfad zur Klassenarbeit steht (B-750/B-751): `Controllers/Student/ChildClassTestsController.cs`
  (`upcoming`, `readiness`), „anstehend“ heißt `ClassTestReadinessService.Upcoming` (`:17`): geplant und heute oder später.
- Der Notenschlüssel steht (B-740): `Services/Shared/GradeKey.cs` (`PercentToGrade`), Tabelle `Grading:Thresholds`
  (`appsettings.json:44-47`, Kommentar nennt die Probeklausur ausdrücklich).
- Vorbild für einen Lauf über mehrere Übungen: die Mischrunde (`Services/Student/MixedReviewService.cs`, Entitäten
  `Models/GamificationEntities.cs:284-326`) – Karten mit `ExerciseId`/`ItemIndex`/`Order`/`Stage`/`ContentHash`, Kartenbild
  über `PositionPlayService.CardFacets`, Wertung über `ExercisePreviewService.CheckAsync` je Übung und Stufe.
- Die geprüfte Stufe einer Übung ohne Position wählt das Bonus-Training (`ExtraTrainingService.cs:410-431`): eigene
  `DefaultStage`, sonst `type.PreviewStage`, nur wenn getippt.

## Entscheidungen

Aus B-249 übernommen (Nutzer 2026-10-23 G-7, Delegation 2026-11-05): fester Default-Schlüssel; keine Münzen; beliebig
oft, jede Runde neu gemischt; die Prognose eines Tages zählt nur die erste Runde. Für die Ausführung (Freigabe 9, Quelle
B-249) getroffen und hier begründet – keine davon wählt zwischen zwei Produktrichtungen:

1. **Eigene Entität `ProbeRun`/`ProbeCard`** ohne Plan- und Positionsbezug (B-249 Offener Punkt 1, Empfehlung). Grund: eine
   Position brächte Pflicht, Malus und `GoalMet`. Kosten: eine Migration.
2. **Strikt eine Frage nach der anderen, serverseitig:** Start friert Auswahl und Reihenfolge ein; `next` gibt nur die Karte
   am Cursor, `answer` speichert die Antwort und rückt vor, kein Zurück; gewertet wird erst bei `submit`. Grund: das ist der
   Klausur-Modus, den die Idee nennt. Kosten: drei Routen statt einer.
3. **Auswahl:** alle Items der Bündel-Übungen mit einer geprüften Stufe (Vokabeln getippt, sonst wie das Bonus-Training);
   Typen, die als Menge werten (`GradesAsSet`), und Übungen ohne geprüfte Stufe bleiben draußen (B-249 Punkt 8). Je Runde
   höchstens `Probe:MaxQuestions` (Konfiguration, Default 20) Karten, zufällig gezogen und gemischt (B-249 Punkt 2;
   „jede Runde neu gemischt“ wörtlich: Auswahl und Reihenfolge).
4. **Die Prognose eines Tages ist die zuerst gestartete Runde des Tages;** eine offene Runde wird beim Start fortgesetzt,
   die erste gestartete ist also die erste abgegebene. Ein Mittel über Tage bildet der Server nicht – er liefert je Tag eine
   Zeile (B-249 Punkt 3, Alternative bleibt offen für den Vater-Teil B-1752).
5. **Nur das Kind schreibt die Probe.** Der Supervisor darf die Ergebnisse lesen, aber keine Runde starten: sie würde die
   erste Runde des Tages verbrauchen. Antwort `403` ohne eigenen Code (Muster Mischrunde, `MixedReviewController.Start`).
6. **Keine Nebenwirkung:** kein Eintrag in `ItemProgress`/Lernstand, keine Leitner-Box, keine Münze, kein Ledger. Grund:
   die Probe misst, sie übt nicht; ein Eintrag würde Bereitschaft (B-751) und Wissensgrad verschieben.
7. **Note als ganze Zahl** aus `GradeKey.ShareToGrade` über den genauen Anteil richtiger Karten, nicht über die gerundete
   Prozentzahl – ein Anteil knapp unter einer Grenze darf nicht über sie gerundet werden (B-740: Zehntel bleiben offen).
8. **Eine offene Runde von gestern wird verworfen** (`probe_stale`, 409), beim Start wie bei Antwort und Abgabe: sonst
   stünde sie nach einer Nacht des Nachschlagens als Prognose ihres Tages da (Muster `mixed_review_stale`).
9. **Eine Runde ohne gewertete Karte gibt keine Prognose** (Review 2026-12-12): sind alle ihre Übungen seit dem Start
   geändert, kommen `percent`/`forecastGrade` als `null`, sie zählt nicht als Prognose des Tages, und die nächste gewertete
   Runde des Tages nimmt den Platz ein. Eine Karte, deren Übung oder Wort mitten in der Runde verschwindet, wird ohne
   Antwort übergangen statt die Runde anzuhalten.

**Bewusst so gelassen** (Review 2026-12-12, je ohne Münze oder Lernstand dahinter): Sagt der Vater die Arbeit mitten in
einer Runde ab, darf das Kind sie noch abgeben – geprüft wird „anstehend“ nur beim Start. Und wer die erste Runde des
Tages nicht abgibt, hat für diesen Tag keine Prognose (die Runde verfällt am nächsten Tag als `probe_stale`), statt dass
eine spätere Runde sie ersetzt; eine nicht abgegebene Runde zu werten (offene Fragen als falsch) wäre die Alternative,
wenn der Vater das anders will (B-1752).

## Akzeptanzkriterien

1. Start zu einer geplanten, anstehenden Arbeit liefert Karten aus direkten **und** Tag-Übungen; abgesagt, geschrieben oder
   vorbei → `class_test_not_upcoming` (409). *Rot, wenn nur `KlassenarbeitExercise` gelesen oder `Status` ignoriert wird.*
2. Start/Fortsetzen liefert genau die aktuelle Karte ohne Lösungsfeld; `answer` rückt vor; eine Antwort auf eine andere als die
   aktuelle Karte → 409. *Rot, wenn der Cursor nicht eingefroren ist.*
3. `submit` liefert Prozent und Prognose-Note nach `Grading:Thresholds`. *Rot, wenn die Umrechnung fehlt.*
4. Eine zweite Runde am selben Tag ändert die Prognose des Tages nicht. *Rot, wenn die letzte statt der ersten zählt.*
5. Die Probe bucht nichts: kein `ChildPointsEntry`, keine `PositionItemProgress`-/`ItemReview`-Zeile.
6. Fremdes Kind → 404 (wie ein unbekanntes Kind, `ChildOwnershipFilter`); Supervisor-Start → 403, Supervisor-Lesen → 200.
7. Ein Bündel ohne wertbare Karte → `no_checkable_content` (400, bestehender Code `ApiErrors.cs:367`) statt einer leeren Probe.
8. Doppelte Abgabe derselben Runde wertet einmal (409 beim zweiten Mal).

## Angriffsplan

Entitäten + Migration `ProbeRun` (an die Kette gehängt) → `ProbeService` (Start/Next/Answer/Submit/Ergebnisse) →
`Controllers/Student/ChildClassTestsController` um `…/{id}/probes` → DTOs in `Pugling.Contracts/Student` → Client →
Integrationstests `ProbeKlausurTests`. Risiken: Lösungsfeld-Regel (Karten-DTO ohne `Answer`/`Solution`); Ratsche
`EndpointCoverageGuard` (+neue Routen); neue Fehlercodes → `GERMAN_PROBLEM_TEXT`.

## Testweg

Integrationstests je AK; Migration an einer Kopie der echten DB; Rollengang über B-1751 (Kind-UI).

## Schätzung

**L.** Zwei Tabellen mit Migration, ein Dienst mit vier Wegen (Start, Antwort, Abgabe, Übersicht), Ownership und
Wettlaufschutz; die Wertung selbst ist Wiederverwendung (`ExercisePreviewService.CheckAsync`, `GradeKey`, Kartenbild aus
`PositionPlayService`).

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 und geschätzt (Nachtlauf Spur c; Quelle B-249 trägt die Freigabe des
  Nutzers vom 2026-10-23). Entscheidungen 1–8 stellvertretend für die Ausführung, unbestätigt.
- **2026-12-12** — gebaut (Nachtlauf Spur c): `ProbeService`, `ChildProbesController`, Tabellen `ProbeRuns`/`ProbeCards`,
  Migration `20261212085752_ProbeKlausur` (an einer Kopie der echten DB geprobt: Tabellen da, Trockenlauf mit Kind 3 an der
  einzigen anstehenden Arbeit, 20 Fragen). Review `pugling-reviewer` zweimal, Funde behoben (Sitzungslog).
- **2026-12-12** — AK-Abbildung, Mutanten in `Debug` nach dem letzten Edit (`mutant-probe.py`, Tabelle im Sitzungslog):
  AK 1 direkt+Tag → `ProbeKlausurTests.cs`:107 `Probe_Fragt_Direkte_Und_Tag_Uebungen`, M1 (nur `KlassenarbeitExercise`) → rot; abgesagt/
  geschrieben → :128, M2b (Status-Prüfung weg) → rot; vorbei → :141, M2a (Stichtag `MinValue`) → rot.
  AK 2 Cursor → :154, M3 (Antwort ohne aktuelle Karte) und M4 (Abgabe trotz offener Karte) → rot.
  AK 3 Prozent/Note → :195, M5 (falsch gezählt) und M6 (Schwellen um 20 verschoben) → rot.
  AK 4 erste Runde zählt → :215, M7 (jede gewertete Runde zählt) und M8 (`Last` statt `First`) → rot.
  AK 5 bucht nichts → :238; **keine Mutante**: kein Codepfad bucht, eine Mutante müsste eine Buchung neu schreiben – die
  Zeile ist Absichtserklärung gegen einen künftigen Umbau auf den Positionsweg.
  AK 6 → :255, M9 (Student-Prüfung weg) und M10 (Kind-Filter weg) → rot. AK 7 → :277, M11 (Satz-Typen nicht
  ausgeschlossen) und M17 (Leer-Prüfung weg) → rot; andere Typen auf fester Stufe → :291, M12 (keine feste Stufe) → rot.
  AK 8 → :305, M13 → rot. Entscheidung 8 (veraltete Runde) → :319 M14 und :345 M15 → rot; Kappe → :445 M16 → rot;
  Entscheidung 9 → gelöschte Übung :361 M18, entferntes Wort :385 M19, bearbeitete Übung :406 M20–M23 → rot.
  Nachgebessert und neu gemessen: M2a, M2b, M6, M12, M16, M19 (erste Fassung grün bzw. nicht kompilierbar).
- **2026-12-12** — abgenommen. Rollengang Kind = E2E `probeklausur.spec.ts` gegen frisch gestarteten Server (Port 5203/5303,
  2 passed mit `klassenarbeit-countdown.spec.ts`); volle Release-Suite 3554/3554. Vater und Creator sind
  Regressionszeugen: kein Pfad ihrer Ebene im Diff außer dem Supervisor-Lesen (AK 6, getestet).
