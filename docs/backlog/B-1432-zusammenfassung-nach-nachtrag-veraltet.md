---
tags: [typ/story, status/idee, bereich/auswertung, rolle/supervisor]
aliases: [Veraltete Zusammenfassung nach Nachtrag]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1432 · Eine Tageszusammenfassung bleibt stehen, wenn der Tag durch einen Nachtrag neu berechnet wird

## User Story

Als **Vater** möchte ich erkennen, wenn die Sätze zu einem Tag älter sind als seine Zahlen, damit ich nicht zwei widersprüchliche Angaben lese.

## Ist-Stand am Code

Hinweis des `pugling-reviewer` im Nachtlauf d vom 2026-12-03 (B-739, 🟢). B-739 legt die Zusammenfassung bewusst in eine eigene Tabelle
(`DailySummary`), damit sie das Neuberechnen eines Tages (B-1028) übersteht – dann kann ihr Text aber den neuen Zahlen widersprechen.
`DailySummary.WrittenAt` ließe sich gegen `EvaluatedDay.CreatedAt` halten.

Daneben (🟢): Der Agent bildet „heute“/„gestern“ aus der Uhr des Rechners (`DateTime.Now`), der Server aus `LearningDay`; zu Hause gleich,
`FoerderAgentTests` kann um Mitternacht flattern.

## Offene Frage an den Vater

Ausblenden, kennzeichnen („geschrieben vor dem Nachtrag“) oder beim Nachtrag löschen? Produktentscheidung – nicht autonom.
