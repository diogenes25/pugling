---
tags: [typ/story, status/gegrillt, bereich/klassenarbeit, rolle/supervisor]
aliases: [Notenschlüssel je Klassenarbeit]
status: gegrillt
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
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

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 (Nachtlauf Spur c). Nicht geschätzt: beide Punkte sind Formfragen, die
  B-249 nicht hergibt; Reihenfolge nach B-1750.
- **2026-12-13** — Vater hat die Fragen delegiert („nach deinen eigenen Empfehlungen“, Nachfrage zum Abschluss von Nachtlauf b, [Protokoll](../pm-sitzung-2026-12-13-b.md)); Entscheidungen oben, `wartet_auf` geräumt → gegrillt.
