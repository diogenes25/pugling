---
tags: [typ/story, status/ausformuliert, bereich/klassenarbeit, rolle/supervisor]
aliases: [Notenschlüssel je Klassenarbeit]
status: ausformuliert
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

## Akzeptanzkriterien

Vorläufig, bis die Punkte 1–2 entschieden sind: ein am Vater-Formular gesetzter Schlüssel ändert die Prognose-Note der
Probe dieser Arbeit (`GradeKey.ShareToGrade` mit dem Schlüssel der Arbeit statt `Grading:Thresholds`); ein ungültiger
Schlüssel (nicht fünf streng fallende Grenzen) → 400; die Notenstufe (B-682) bleibt beim Default.

## Verlauf

- **2026-12-12** — angelegt beim Teilen von B-249 (Nachtlauf Spur c). Nicht geschätzt: beide Punkte sind Formfragen, die
  B-249 nicht hergibt; Reihenfolge nach B-1750.
