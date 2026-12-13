---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/supervisor]
aliases: [Notenschlüssel je Klassenarbeit]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: B-249
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1753 · Der Vater stellt den Notenschlüssel einer Klassenarbeit ein

Teil 4 von [B-249](B-249-probeklausur-mit-notenprognose.md), Entscheidung G-7 des Nutzers (2026-10-23): ein fester Default
(heute `Grading:Thresholds`, `backend/Pugling.Api/appsettings.json:44-47`, B-740), den der Vater **je Klassenarbeit** ändern
kann. Die Probeklausur (B-1750) rechnet heute nur mit dem Default.

## User Story

Als *Vater* möchte ich den Notenschlüssel einer Arbeit an den der Lehrerin anpassen, damit die Prognose der Probeklausur
nach demselben Maß rechnet wie die echte Arbeit.

## Ist-Stand am Code

- `Klassenarbeit` trägt keinen Schlüssel (`Models/KlassenarbeitEntities.cs`); `GradeKey.PercentToGrade` nimmt die Tabelle als
  Parameter (`Services/Shared/GradeKey.cs:25`), eine Überschreibung braucht also nur eine nullbare Spalte und einen Leser.
- B-682 Entscheidung 2 hält fest: die Notenstufe nutzt nur den Default, die Überschreibung gilt allein für die Probe.

## Offene Punkte

1. Form im Vater-Formular: fünf Grenzen als Zahlenfelder oder eine Auswahl vorgefertigter Schlüssel (Gymnasium/Realschule)?
2. Gilt ein geänderter Schlüssel rückwirkend für schon geschriebene Proben (Neuberechnung beim Lesen) oder nur für neue?

## Entscheidungen (2026-12-13, nach Empfehlung, Vater delegiert)

1. **Fünf Zahlenfelder (Prozent-Grenzen für 1–5), vorbefüllt mit dem Default, dazu „Standard wiederherstellen“.**
   Begründung: der Vater überträgt den Schlüssel, den die Lehrerin unter die Arbeit schreibt – der passt selten genau
   auf eine Vorlage; vorgefertigte Schulart-Schlüssel wären eine zweite Quelle, die gepflegt werden müsste.
2. **Rückwirkend: der Schlüssel gilt beim Lesen für alle Proben der Arbeit.** Begründung: eine Runde speichert nur
   `GradedCount`/`CorrectCount` (`ProbeRun`, `Models/KlassenarbeitEntities.cs`), die Note entsteht beim Lesen – und der
   Schlüssel beschreibt die echte Arbeit; eine an einem falschen Schlüssel gemessene alte Probe wäre schlicht falsch.

## Akzeptanzkriterien

Ein am Vater-Formular gesetzter Schlüssel ändert die Prognose-Note der
Probe dieser Arbeit (`GradeKey.ShareToGrade` mit dem Schlüssel der Arbeit statt `Grading:Thresholds`); ein ungültiger
Schlüssel (nicht fünf streng fallende Grenzen) → 400; die Notenstufe (B-682) bleibt beim Default.

## Schätzung

**Größe: M** — Schema, Schreibweg mit Prüfung, ein Leser an zwei Stellen, Vater-Formular.

**Risiken**

- *Migration (echte DB):* eine nullbare Spalte an `Klassenarbeit` (`Models/KlassenarbeitEntities.cs`), `null` = Default
  – vorhandene Zeilen bleiben unberührt. Als JSON-Liste braucht sie einen `ValueComparer` (Tor G7); fünf einzelne
  `decimal?`-Spalten wären die Alternative ohne JSON. Kette nur verlängern, an der Kopie der echten DB proben.
- *Prüfung an einer Stelle:* `GradeKey.IsValid` gibt es schon (`Program.cs:187` prüft damit die Konfiguration) – derselbe
  Prüfer für die Eingabe, ungültig → 400 mit eigenem Code (Guard-Checkliste: `GERMAN_PROBLEM_TEXT`).
- *PATCH-Semantik:* `UpdateClassTestDto` ist teilweise; „zurück auf Standard“ braucht ein eigenes Signal (Muster
  `ClearGrade`), sonst ist `null` = „nicht ändern“ nicht von „löschen“ zu trennen.
- *Senke für den Schlüssel:* jede Probe-Note entsteht in `ProbeService.GradeOf` (`:251`, Ergebnis, Übersicht) – dort
  den Schlüssel der Arbeit statt `grading.Value.Thresholds` lesen; `SubjectLevelService` bleibt beim Default (B-682
  Entscheidung 2). Mit B-1752 liest auch die Vater-Liste über dieselbe Stelle.
- *Reihenfolge zu B-1752:* unabhängig baubar; wer zuerst kommt, legt die geteilte Note-Stelle fest.

**Angriffsplan**

1. Backend: Spalte + Migration; `UpdateClassTestDto` + Schlüssel/`ResetGradeKey`; Prüfung über `GradeKey.IsValid`;
   `KlassenarbeitResponse` trägt den wirksamen Schlüssel (und ob er der Default ist) fürs Formular.
2. `ProbeService.GradeOf` liest den Schlüssel der Arbeit.
3. Integrationstests: eigener Schlüssel ändert die Prognose einer schon geschriebenen Probe (rückwirkend);
   ungültig (nicht fünf, nicht streng fallend) → 400; Zurücksetzen → Default; `SubjectLevelService` unverändert.
4. Frontend: im Detail der Arbeit (`VaterClassTests.tsx`, `ClassTestDetail`) fünf Zahlenfelder, vorbefüllt, „Standard
   wiederherstellen“, ein Speichern (B-534).

**Testweg:** Integrationstests wie oben; `SchemaGuardTests` (Drift, G7); Vitest fürs Formular; Migration an einer Kopie
der echten DB proben (`kopie-server.sh`), Rollengang dort am Vater-Formular.

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 (Nachtlauf Spur c). Nicht geschätzt: beide Punkte sind Formfragen, die
  B-249 nicht hergibt; Reihenfolge nach B-1750.
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
- **2026-12-13** — geschätzt (Nachfrage nach Nachtlauf b, „Ja, schätzen“), gegen den Code gelesen.
- **2026-12-13** — gebaut in Sprint 222: Spalte `Klassenarbeit.GradeThresholds` (JSON, `JsonValueComparer`, Migration `NotenschluesselJeArbeit`), `PATCH` mit `gradeThresholds`/`clearGradeThresholds`, Prüfung über `GradeKey.IsValid` → 400 `validation_error`; `ProbeService.GradeOf` rechnet mit dem Schlüssel der Arbeit (Übersicht, Abgabe, Vater-Liste); `SchluesselEditor` im Detail.
- AK, eigener Schlüssel ändert eine schon geschriebene Probe (Entscheidung 2, rückwirkend) in Liste und Übersicht; PATCH ohne Feld behält ihn; Zurücksetzen → Default → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:153`, B6 (Schlüssel ignoriert) rot, B7 (Übersicht) rot, B9 (Liste) rot, B11 (nicht gespeichert) rot, B12 (fremder PATCH löscht) rot, B13 (Clear wirkungslos) rot.
- AK, Abgabe rechnet mit dem Schlüssel → `backend/Pugling.Api.Tests/ProbeKlausurTests.cs:246`, B8 rot.
- AK, ungültig → 400 je Form (vier Grenzen, gleich, steigend, über 100, null) → `backend/Pugling.Api.Tests/ProbePrognoseVaterTests.cs:185`, B10 rot. Clear-Schalter zusätzlich im reflexiven Tor `PatchSemanticsTests.cs:289`.
- AK, Notenstufe bleibt beim Default: strukturell – `SubjectLevelService` liest `Grading:Thresholds`, kein Leser von `GradeThresholds` außer `ProbeService` (grep, vom `pugling-reviewer` bestätigt); Absichtserklärung, kein Mutant.
- Entscheidung 1, Formular: vorbefüllt, Speichern, „Standard wiederherstellen“ nur mit eigenem Schlüssel, Komma, Sperre bei ungültig → `frontend/src/vater/VaterClassTests.test.tsx:400–449`, F4–F12 und F22 rot. Review-Fund 🟡 1 (zwei Speichern auf der Detailkarte einer geplanten Arbeit) als Frage abgelegt → [B-1793](B-1793-detailkarte-klassenarbeit-zwei-speichern.md).
- **2026-12-13** — **abgenommen**: Migration an der Kopie der echten DB eingespielt (7 Arbeiten erhalten, Schlüssel `null`); Rollengang dort per API: Schlüssel 95/90/80/70/60 macht Friedrichs Probe (60 %) von Note 4 zu Note 5 in Liste und Detail, steigender Schlüssel → 400, Zurücksetzen → Note 4. Nicht im Browser geklickt: das Formular selbst (Vitest trägt es).
