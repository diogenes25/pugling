---
tags: [typ/story, status/idee, bereich/klassenarbeit]
aliases: []
status: idee
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-a.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1563]
wartet_auf: ""
---

# B-1650 · „Vorbereitung oben“ hebt nach einem Fachwechsel die geschlossene Position im alten Fach an

`PositionProgressService.PreparationFirstAsync` (`PositionProgressService.cs:613-618`, B-1563) hebt eine Position an den
Anfang des Tages, deren `SourceKlassenarbeitId` auf eine geplante, noch kommende Arbeit zeigt – ohne das Fach zu prüfen.
Seit B-1572 startet eine Arbeit nach einem Fachwechsel im neuen Fach neu; die geschlossene Position im alten Plan zeigt aber
weiter auf sie und steht dann oben, als wäre sie Probe.

**Wirkung:** nur die Reihenfolge. „Als Nächstes dran“ nimmt die erste offene Position, die geschlossene ist nicht offen.
Dasselbe gab es schon vor B-1572 beim Verkleinern des Fensters.

**Vorschlag:** im Join `&& k.SubjectId == plan.SubjectId`, wie die Deckungsregel in `ClassTestPrepService.AlignSpansAsync`.
Nicht im Nachtlauf a gebaut: die Datei liegt im Revier von Spur b.

## Verlauf

- **2026-12-10** — angelegt (Nachtlauf a, `pugling-reviewer` 🟢 1 zu Sprint 1, ohne Zählung).
- **2026-12-11** — erweitert bei der Nachschau zu B-1563: die `made`-Hälfte prüft weder Fach noch Fenster noch, ob die Position heute schuldet. Eine aus dem Fenster geschobene Arbeit (Position geschlossen) hebt ihre Position ebenso an. Vorschlag: `made` auf `OwesDuty`-Positionen und das Fach des Plans beschränken. `entgangen_bei: B-1563`.
