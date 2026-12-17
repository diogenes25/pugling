---
tags: [typ/protokoll, bereich/pm]
aliases: [Nachtlauf d 2026-12-17]
---

# Nachtlauf d 2026-12-17 – Schule/WebUntis und Vater-Web

Branch `claude/nachtlauf-2026-12-17-d-5291e9`, Basis `b5d07c75`. Rolle: Vater, Entscheidungen nach Empfehlung des Agenten (Freigabe des Nutzers, Autonomer Modus, 2026-12-17); jede Entscheidung steht als nummerierte `## Entscheidungen` in ihrer Story.

## Ergebnis

| Story | Ausgang |
|---|---|
| B-3500 Stundenplan nach Stundennummer | abgenommen – `LessonOrder.Key` in Vorschau und beiden Vater-Listen |
| B-3501 falsche Schüler-Id (`-8509`) | abgenommen – Code `school_student_id_rejected`, sperrt den Zugang nicht |
| B-5300 Pfad-Zeile „Türme: x von y Level“ | abgenommen – nur Frontend |
| B-5203 Mischrunde + Extra-Training in der Ansicht | abgenommen (Server + Oberfläche, zwei Sprints) – Migration `AnsichtBonusLaeufe` |
| B-1443 | schließt mit B-5203 (Verweise) |
| B-5205 Tagesbox öffnen | **verworfen** (Empfehlung der Story: eine simulierte Truhe lügt) |
| B-5204 Turmspiel in der Ansicht | bleibt `idee` (XL, zehn Endpunkte, Handy) – Vorschlag fürs Grillen im Verlauf |
| B-1841 Web-Push | nicht angefasst (Zustellung nur am Handy), Verlaufszeile |
| B-3204/B-3205/B-1445/B-1444/B-763 | wie beauftragt nicht angefasst |

## Zähler (Fünfer-Zähler, Freigabe 10–13)

Stand **2 von 5**: (1) Bestandstest `Stundenplan_In_Fremder_Form_Ist_Unreachable` pinnte `-8509` als Unreachable – gewollte Änderung, kein Brief nannte ihn vorher, zählt; (2) Frontend-Review 🟡 „Suffix im Bonus-Ergebnis ohne Test“ → Test ergänzt. Vorhergesagt ohne Zählung: Beispiel in `ImpersonationTests` (Mischrunden-Start als gesperrte Aktion → Turmspiel-Start) und die gepinnte Liste in `ConventionGuardTests` (+4 Aktionen).

## Rote Proben (erwartet / gemessen)

- B-3500: Vorschau nach Text sortiert → erwartet „Aaa“ (3. Stunde) vorn, gemessen „Ccc“ (08:00): rot.
- B-3501: alter Bestandstest hielt `-8509` als Unreachable; mit dem Parser ist Actual `StudentIdRejected` am alten Fall rot, Fall verschoben.
- B-5300: Bedingung `> 0` → `>= 0`: 2 von 30 rot.
- B-5203: Abfragefilter der drei Entitäten raus → 3 von 3 neuen Backend-Tests rot; `OwnRuns` ohne Ansichts-Zweig (Bonus) → 1 von 3; Migration ohne `[Impersonated] = 0` im Kinder-Index → Migrationstest rot (UNIQUE constraint failed); Startknopf wieder gesperrt → 3 Frontend-Tests rot.

## Läufe

Backend gezielt: DayPreview/Timetable/StundenplanDateiImport 33, WebUntisConnector/SchoolTimetable/SchoolHomework/Convention/ApiError 142 (dann 105 nach Anpassung), B-5203-Block (Mischrunde, ExtraTraining, Impersonation, Schema-/Konventionstore, alle `…MigrationTests`) 233 grün. **Volle Release-Suite nicht gefahren** (Auftrag). Frontend: ganze Suite 2317/2318 (`ExerciseFilterBar` fiel einmal unter Last, einzeln 3/3 grün); danach SohnBonus 41/41.

## Pflichtzeilen und Folgen für den Merge

- `ConventionGuardTests` (Impersonation-Liste): +4 Aktionen, schon im Branch nachgezogen.
- `EndpointCoverageGuard.FullRunTouchedActions`: keine neue Route, nichts zu tun.
- `SchemaGuardTests`: Migration `AnsichtBonusLaeufe` lief durch (Teil der 233); neue Spalten sind `bool`/`int?` ohne neue String-Länge.
- Migration `AnsichtBonusLaeufe` (nach `StudyTimeSince`): an Kopie nicht über `heimnetz.ps1` geprobt (keine Heimnetz-Läufe erlaubt), stattdessen `AnsichtBonusLaeufeMigrationTests` gegen die Kette bis `StudyTimeSince` mit Altzeilen. Vor dem Heimnetz-Start gegen eine Kopie der echten DB proben.
- Neuer Code `school_student_id_rejected`: `docs/api-examples/index.md` erhält die Zeile beim nächsten Docs-Lauf (DocsCapture schreibt dort ohnehin neu; im Branch zurückgesetzt, weil der Lauf zeitabhängiges Rauschen mitbrachte).
- Mutantenprobe „aus der DB gelesen?“ für die neuen Spalten: der Migrationstest liest roh (`Impersonated`), die Server-Tests laufen über die echte DB-Kette.

## Offen

- B-3501: ob die Schule `-8509` so liefert, zeigt erst ein echter Abruf (Datenlauf).
- B-5204 (Turmspiel), B-1841/B-3204/B-3205 (Handy).
- Browser-Rollengang für B-5203 (Vater öffnet Ansicht als Kind → Bonus → Mischrunde): nicht gefahren.

## Retro (nur Vorschlag)

Ein gemeinsamer Test „jeder Leser einer gefilterten Tabelle liest über den Filter“ fehlt: die Ansichts-Tabellen wachsen (Übung, Test, Bonus, Mischrunde, bald Turm) und jede bekommt die Filter-Zeile von Hand. Ein reflexiver Wächter über alle Entitäten mit `Impersonated` könnte prüfen, dass jede einen `HasQueryFilter` trägt.
