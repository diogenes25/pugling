---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/student]
aliases: [Nachzug liest Kandidaten vor der Sperre]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-11-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-13"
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

## User Story

Als **Sohn** möchte ich mich anmelden können, auch wenn der Vater gerade eine Übung löscht, die mein Lernplan für die
Klassenarbeit nachziehen wollte – ohne Serverfehler.

## Ist-Stand am Code (geprüft 2026-12-12, Spur a)

- Nachgestellt am Stand `b38015cb`: `NachzugLoeschenWettlaufTests` (Arbeit im Fenster, Bündel über ein Schlagwort, Start
  lässt die Übung ohne Freigabe aus, dann Freigabe an den Vater, Login neben `DELETE vocabulary/{E}`). Erwartet Login
  `200`, gemessen **500**: als Rennen (20 Runden) in 2 von 3 Läufen, mit `DeleteInWriteWindow` in jedem Lauf.
- Ursache wie beschrieben: `PullInAsync` liest Bündel und Kandidaten vor `BeginTransactionAsync`; das Löschen prüft
  unter der Sperre und findet keinen Verweis (nur das Schlagwort), die neue Position trifft `PlanPosition → Exercise`.
- Das enge Fenster liegt zwischen dem letzten Lesen (`CandidateOfAsync`) und dem Transaktionsbeginn: ein Löschen *vor*
  dem Kartenlesen lässt den Kandidaten selbst verschwinden (keine Karten), das ist schon richtig.

## Entscheidungen

1. **`PullInAsync` nimmt die Sperre vor dem Lesen von Bündel und Kandidaten**, wie `StartAsync` (Kandidaten in der
   Transaktion). Begründung: das Löschen sperrt schon (B-1602); ein Nachzug ohne Kandidaten rollt einfach zurück.
   Kosten: ein Login mit offenem Nachzug-Rest nimmt die Schreibsperre auch dann kurz, wenn nichts nachkommt.

## Akzeptanzkriterien

1. Login neben `DELETE` der nachzuziehenden Tag-Übung, im Fenster zwischen Lesen und Schreiben: Login `200`, Löschen
   `409 exercise_in_use`, die Position steht. *Rot, wenn:* der Nachzug seine Kandidaten vor der Sperre liest.
2. Der Nachzug selbst bleibt (B-947): `VorbereitungsPflichtTests` grün. *Rot, wenn:* der Umbau Snapshot, Anteil oder
   Einmaligkeit ändert.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch, kein neuer Fehlercode.
- **Angriffsplan:** in `PullInAsync` die Transaktion vor `ClassTestBundle.ExerciseIdsAsync`.
- **Testweg:** `NachzugLoeschenWettlaufTests` (neu, mit `DeleteInWriteWindow`), Regression `VorbereitungsPflichtTests`,
  Rückspiel-Probe.

## Verlauf

- **2026-12-11** — angelegt in Spur b ([Protokoll](../pm-sitzung-2026-12-11-b.md)).
- **2026-12-12** — am Code nachgestellt (Stand `b38015cb`): Rennen mit 20 Runden 2 von 3 Läufen Login **500**; deterministisch mit `DeleteInWriteWindow` erwartet Login `200`/Löschen `409`, gemessen Login **500** in jedem Lauf. Allein gegrillt (Defekt, Freigabe 1), geschätzt S, gebaut ([Protokoll](../pm-sitzung-2026-12-12-a.md)).
- **2026-12-12** — AK 1 → `NachzugLoeschenWettlaufTests.Nachzug_Beim_Login_…` (Z. 57); Rückspiel-Probe `ClassTestPrepService.cs` auf `HEAD` → genau dieser Fall rot (Login 500), Grundlinie danach 6/6 grün. Mutante M1 (Sperre ganz weg, Z. 349) → rot. Vorher ein Rennlauf mit M1 **grün (abweichend)** – darum der deterministische Test. AK 2 → `VorbereitungsPflichtTests` 36/36 grün nach dem Fix (fünf Läufe).
- **2026-12-12** — `pugling-reviewer`: kein 🔴, ein 🟡 außerhalb des Diffs (weitere Schreiber → [B-1732](B-1732-weitere-katalog-verweise-ausserhalb-der-sperre.md), zählt nicht), 🟢 Doku-Umbruch und Reihenfolge `CreateClient`/`Armed` im Nachzug-Test behoben (ohne Zählung); Zähler Sprint 1: 0. Volle Suite `dotnet test Pugling.sln -c Release` (37 min unter vier parallelen Spuren): 3540/3541; der eine Fall `ImpersonationTests.Lesegang_Durch_Die_Sohn_Oberflaeche_Hinterlaesst_Nichts` brach mit HTTP-Timeout (100 s) ab und lief allein grün (23/23 mit den Fenster-Tests, Release) – Last, nicht der Diff. Kein Frontend berührt, Vitest nicht gelaufen.
- **2026-12-12** — abgenommen (Spur a, Sprint 1). Rollengang an der Kopie (Port 5201): alle vier Kinder melden sich an (`200`); die Kopie hat **keine** Klassenarbeit mit offenem Nachzug-Rest, den Nachzug selbst trägt darum der Integrationstest. Vater/Creator: Regressionszeugen siehe B-1713.
