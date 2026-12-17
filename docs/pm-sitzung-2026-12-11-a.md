---
tags: [typ/protokoll, bereich/pm, bereich/klassenarbeit]
---

# PM-Sitzung: Nachtlauf a – Klassenarbeit-Vorbereitung und Planer robust (B-1650, B-1651, B-1671, B-1153)

**Datum:** 2026-12-11 (Lauf „2026-12-11-a“)  ·  **Moderation:** PM
**Teilnehmer:** Vater (Supervisor) · Sohn (Student) · Entwickler
**Ziel:** Oben auf dem Tag des Kindes steht nur, was wirklich auf die nächste Arbeit vorbereitet; das nächtliche Test-Tor
kippt nicht an der Uhr; zwei Aufräum-Stories werden gemessen statt vermutet.

Auftrag: Spur a von vier parallelen Nachtläufen (a–d), Worktree `nachtlauf-2026-12-11-a-cf5c4f`, Branch
`claude/nachtlauf-2026-12-11-a-cf5c4f`. Der Worktree stand beim Start auf der vereinbarten Basis `main` `1c6f01fe`
(geprüft mit `git log -1`, kein Fast-Forward nötig). Kein Push, kein Merge nach `main`. Neue Ids nur B-1700–B-1709 (keine
gebraucht). Kopie-Server auf `:5201`. Freigaben 1–13 aus [nachtlauf.md](nachtlauf.md) gelten. Nicht angefasst: B-1610,
B-1639 (warten auf den Vater), Turmspiel.

## Runde 1 — Prüfung am Code und an der Kopie

- **B-1650** stimmt (`PositionProgressService.cs:612-618`): die `made`-Hälfte von `PreparationFirstAsync` prüft weder Fach
  noch Pflicht. **Präzisiert:** zwei getrennte Fälle – Pflicht gestern geschlossen (Kadenz heute `None`) und Fachwechsel
  nach heute erfüllter Pflicht (`DutyUntil = heute`, Kadenz noch täglich). Jeder wird nur von einer der zwei Prüfungen
  gefangen. Auf der Kopie: keine Position eines aktiven Plans trägt eine `SourceKlassenarbeitId` – der Defekt wirkt heute
  an keinem echten Kind.
- **B-1651**: Die Diagnose der Idee („0–1 Uhr deutscher Zeit“) **stimmt nicht**. Test und Server rechnen in der Suite beide
  in UTC (`PuglingWebAppFactory.cs:78`). Der Fall kippt, wenn er selbst über UTC-Mitternacht läuft: Stunden für das alte
  „morgen“ eingetragen, Vorschau nach Mitternacht gefragt → nur Kunst („übermorgen“) trifft → 1 statt 3. Mit einer
  simulierten Kreuzung exakt reproduziert.
- **B-1671**: an der Kopie gemessen (EF-Befehlslog): je `today`-Abruf höchstens 15 von 220 Befehlen auf
  Klassenarbeit-Tabellen, je 0–1 ms, Antwort 68–295 ms. Nicht spürbar → autonom gegrillt: **nicht bauen**, Empfehlung
  `verworfen` (setzt der Vater). Tabelle in der Story.
- **B-1153**: erneut angehalten – `art: Verbesserung` liegt außerhalb der geschlossenen Liste, die Art umzuschreiben wäre
  Selbstfreigabe. Nachgeprüft: `DutyCalendar.cs:27-38` weiter ohne Untergrenze; auf der Kopie sind `DailyPlans` leer,
  `DailyTaskPenalties` 0 Zeilen, alle Kinder `PlannerMode = Off`. **Offener Punkt an den Vater:** die drei Fragen vom
  2026-12-02 (Art `Aufräumen`? jetzt oder nach Messung? Fenster je Aufrufer).

**Wartende Stories (pm-loop Step 2.3):** keine dieser Spur nennt einen echten Lauf als `wartet_auf`.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Der Sohn sieht oben auf seinem Tag nur eine Übung, die heute auf eine Arbeit ihres Fachs vorbereitet, und
der Entwickler bekommt aus `DayPreviewTests` zu jeder Uhrzeit dasselbe Ergebnis.

**Umfang:** B-1650, B-1651 (beide `Defekt`, autonom gegrillt nach Freigabe 1; Entscheidungen in den Stories).

**Entwickler-Brief.**

- **Quelle der Wahrheit:** `PositionProgressService.PreparationFirstAsync` ist die einzige Senke der Reihenfolge „Vorbereitung
  oben“. Die Regel landet dort, an der `made`-Hälfte; die Bündel-Hälfte bleibt unverändert.
- **Drei Nachbarn je neu gelesenem Feld:**
  - `PositionStatus.Cadence` (neu gelesen in `made`) – **Schreiber:** `CadenceOn` (`:139`), bildet Planer-Aufgaben und
    `DutyUntil` ab. **Zurückhaltende Regel an derselben Stelle:** die Bündel-Hälfte prüft `OwesDuty && IsDailyDuty`; `made`
    nimmt bewusst nur `IsDailyDuty` (Sonntag, Entscheidung 2 von B-1650).
  - `StudyPlan.SubjectId` im Join – **Schreiber des Gegenstücks** `Klassenarbeit.SubjectId`: Anlegen, PATCH (Fachwechsel,
    B-1572). **Gleiche Regel woanders:** `AlignSpansAsync` (Deckung nur im Fach), `HandOverAsync`.
  - `SourceKlassenarbeitId` – weitere Leser, die „bereitet Arbeit X vor“ deuten, prüft der Reviewer (Brief an ihn).
- **Tore-Checkliste:** keine neue Route, kein Fehlercode, kein Routenparameter-Typ, keine Migration.
- **Vorhergesagte Bestandstest-Änderung (Freigabe 13):** `VorbereitungObenTests.AttachTest` (`:41-56`) bekommt das Fach
  des Plans an die Arbeit; ohne es fiele `A_position_preparing_a_planned_test_stands_on_top` an der Fachprüfung.
- **Testweg:** Integrationstests in `VorbereitungObenTests` (B-1650) und `DayPreviewTests` (B-1651), Mutanten mit
  `.claude/scripts/mutant-probe.py` in Debug (Datei unter `scratchpad/lauf-2026-12-11-a/`). Rollengang: `today` der
  echten Kinder auf der Kopie `:5201`.

## Iteration 1 — umgesetzt

- **Rote Proben vor jedem Fix:** B-1650 zwei neue Fälle, je erwartet [gewöhnlich, Vorbereitung] / gemessen
  [Vorbereitung, gewöhnlich] (2 rot von 11). B-1651 mit simulierter Kreuzung (Server-Uhr vor der Abfrage auf 00:00:01 UTC
  des eingetragenen „morgen“): erwartet 3 / gemessen 1.
- **Backend:** `PreparationFirstAsync` – `made` nur für Positionen mit täglicher Pflicht am Tag und Arbeiten des
  Plan-Fachs (B-1650). **Test:** `DayPreviewTests` friert die Fabrik-Uhr je Fall ein, `Tomorrow` aus derselben Uhr
  (B-1651).
- **Mutanten (B-1650), gemessen an `1c6f01fe + Arbeitsbaum`, 2026-12-11 22:04:**

| Mutante | Stelle | erwartet | gemessen | Anmerkung |
|---|---|---|---|---|
| M1 Pflicht | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:615 | red | red |  |
| M2 Fach | backend/Pugling.Api/Services/Shared/PositionProgressService.cs:620 | red | red |  |

  Grundlinie nach dem Zurückspielen: green. M1 fällt nur an `A_closed_preparation_position_is_not_lifted`, M2 nur an
  `A_preparation_position_of_a_test_moved_to_another_subject_is_not_lifted` (`fails` im Probe-Skript geprüft).

- **B-1651 ohne Mutante:** eine Mutante „Einfrieren entfernt“ bliebe tagsüber grün; der Beleg ist strukturell (ein
  Zeitpunkt für Test und Server) plus die rote Probe oben.

**Suite:** erster voller Lauf (Release) brach nach 945 Tests mit einem Absturz des Testprozesses ab (Exit −1073741819),
zwei Fälle davor rot (`ClientRouteGuardTests…` „client aborted“, `TowerGameCollectTests.Ende_Bucht…` erwartet 6 /
gemessen 7, 4 min 14 s) – Last aus vier Spuren plus Kopie-Server plus Reviewer, beide außerhalb des Diffs. Kopie-Server
beendet, zweiter Lauf: **3510 von 3511 grün** (27 min 37 s); der eine Fall
`ContractDocumentTests.Vertragsdokument_BeschreibtDieLeitungWahrheitsgemaess` brach nach 4 min 54 s beim Laden des
OpenAPI-Dokuments ab („client aborted“). Die drei auffälligen Klassen einzeln wiederholt: **24/24 grün**. Kein Fund auf
dem Zähler (außerhalb des Diffs). `dotnet format whitespace --verify-no-changes` auf den drei Dateien: sauber.

**Review (`pugling-reviewer`, Sprint 1):** keine 🔴/🟡 – **Fehler-Zähler Sprint 1: 0** (Freigaben 3/10/11). Vier 🟢,
ohne Zählung: (1) Arbeit im selben Fach aus dem Fenster geschoben, Position heute schon erfüllt → bleibt bis Mitternacht
oben; bewusst gelassen (erfüllt, „Als Nächstes dran“ überspringt sie), Begründung in B-1650. (2) `null == null` im
Fachvergleich – deckungsgleich mit `AlignSpansAsync`, gelassen. (3) Doku-Zeile umbrochen (behoben, Kosmetik). (4) Der
Tagesplaner liest das Bündel ohne Fach (`DailyPlanner.cs:259`, `:268`) – außerhalb des Diffs, ob das ein Fehler ist,
ist eine Produktfrage → **B-1700** (`Frage`, `idee`). Zu B-1651: kein Durchsickern der gefrorenen Uhr (Fabrik je Klasse,
JWT auf der Systemuhr, Import liest `learningDay.Today`); `TimetableEntry.CreatedAt` auf der Wanduhr hält im
Mitternachtsfall (Rand 7 gegen 6 Tage, vom Reviewer nachgerechnet).

## Runde 2 — Rollengang

Kopie der echten DB auf `:5201`, gestartet **nach** dem letzten Code-Edit von B-1650 (Build 21:58; danach nur ein
Doku-Umbruch und Testcode). Lauf zeitgesteuert ohne Browser-Rollengang – Ersatz nach Freigabe 6: Live-Probe gegen die API.

- **Sohn (Rolle der Änderung):** Login als Kind 1, 3, 4 (`auth/child`), `GET student/children/{id}/today`. Kind 3
  (Friedrich, Mathe-Arbeit am 16.12. im Fenster) hat die Mathe-Position 211 (täglich, offen) oben – die Bündel-Hälfte
  wirkt unverändert. Kind 1 und 4 ohne Arbeit im Fenster: Planreihenfolge. Auf der Kopie trägt **keine** Position eines
  aktiven Plans eine `SourceKlassenarbeitId` – der behobene Fall kommt in den echten Daten heute nicht vor; die beiden
  Fälle selbst trägt `VorbereitungObenTests` (Integrationstest gegen den echten Server-Pfad). **Abgenommen:** „Oben steht
  meine Mathe-Übung für Mittwoch, nichts Altes.“
- **Vater (Zeuge):** kein Pfad von ihm im Diff; Klassenarbeits-Tests (`Vorbereitungs*`) in der Suite grün.
- **Entwickler (B-1651):** `DayPreviewTests` 5/5 grün mit eingefrorener Uhr; die rote Probe mit simulierter Kreuzung
  belegt den Mechanismus.
- **Creator:** kein Pfad im Diff; Suite grün.

## Retrospektive

**Nachschau:** Vorsprint der Spur a (Nachtlauf 2026-12-10-a): B-1572 und B-1574 waren schon nachgesehen (PM-Sitzung
2026-12-11); **B-1571, B-1573, B-1575, B-1581** heute nachgesehen, je mit benanntem Prüfpunkt in ihrem `## Verlauf`
(B-1571: Divisor von `DoseDays` ≥ 1 auf beiden Pfaden; B-1573: 0-Karten-Kandidat fällt in `NewCandidatesAsync:263`
heraus; B-1575: Filter des Abgleichs gegen beide Wiederöffnungs-Glieder gerechnet; B-1581: Tor scannt Klassen- und
Sammlungs-Fixtures, Selbstschutz vorhanden). Kein neuer Defekt; `nachgeschaut: 2026-12-11` gesetzt. Index vor dem
Eintrag: Nachgeschaut 658 von 768.

**Was die eigenen Tore durchgelassen haben:** B-1650 selbst ist ein Durchschlupf aus B-1563 (Nachschau 2026-12-11): eine
Senke („Vorbereitung oben“) las ein Feld (`SourceKlassenarbeitId`), dessen Bedeutung ein späterer Umbau (B-1572:
geschlossene Position zeigt weiter auf die Arbeit) verändert hat. Der Brief von B-1572 nannte die Leser des Felds
(`PositionProgressService.cs:614` stand dort) – aber nur als Liste, ohne Folgerung je Leser.

**Vorschlag (nicht gelandet, Freigabe 3):** (A) Im Entwickler-Brief je genanntem Leser eines Felds, dessen Bedeutung sich
ändert, eine Zeile „bleibt richtig, weil …“ oder einen Testfall – heute steht dort oft nur der Name des Lesers.
Mechanismus-Kandidat: keiner als Tor (die Bedeutung eines Felds ist nicht maschinell lesbar); Prosa in `pm-loop` Step 4.
(B) B-1651 zeigte eine falsche Diagnose in einer `idee` („deutsche Zeit“), die erst die rote Probe widerlegte – kein
Mechanismus nötig, die Stufe „ausformuliert“ hat genau das geleistet.

**Bewusst ungedeckt:** Testfälle, die die Wanduhr mit einer eingefrorenen Server-Uhr mischen (`TimetableEntry.CreatedAt`)
– nur per Nachrechnung gehalten.

## Offene Roadmap · Änderungsstand

**Abgenommen:** B-1650, B-1651. **Gegrillt, nicht gebaut:** B-1671 (Empfehlung `verworfen`, `wartet_auf` Vater).
**Angehalten:** B-1153 (`art: Verbesserung`; drei Fragen an den Vater). **Neu:** B-1700 (`Frage`, `idee`, Tagesplaner
liest Bündel ohne Fach). **Nachgeschaut:** B-1571, B-1573, B-1575, B-1581. Keine Migration, kein Vertragsbruch.

**Offene Punkte an den Vater:** (1) B-1671 verwerfen? (2) B-1153: Art, Zeitpunkt, Fenster (Fragen vom 2026-12-02).
(3) B-1700: soll der Tagesplaner das Fach der Arbeit prüfen? (4) Retro-Vorschlag A (Brief: je Leser eines umgedeuteten
Felds eine Folgerung).

**Änderungsstand (Branch `claude/nachtlauf-2026-12-11-a-cf5c4f`):** `PositionProgressService.PreparationFirstAsync`
(B-1650), `VorbereitungObenTests` (+2 Fälle, `AttachTest` mit Fach), `DayPreviewTests` (Uhr eingefroren, B-1651), Stories
und dieses Protokoll. Commit `7b6e18c2` (Code, Tests, Stories, Protokoll).
