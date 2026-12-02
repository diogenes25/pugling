---
tags: [typ/story, status/idee, bereich/ki-agent, rolle/supervisor]
aliases: [Veraltete Tage über die erste Seite hinaus]
status: idee
prio: P3
art: Defekt
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1434 · Der nächtliche `summary`-Lauf sieht veraltete Tage nur auf der ersten Seite der Auswertung

## User Story

Als **Vater** möchte ich, dass jede durch einen Nachtrag veraltete Zusammenfassung im Fenster nachts neu geschrieben wird, auch wenn das Kind
viele Fächer hat.

## Ist-Stand am Code

🟢-Hinweis des `pugling-reviewer` im Nachtlauf d vom 2026-12-02 (B-1432), ohne Zählung zurückgestellt (Freigabe 10):
`DaySummaryWriter.StaleDaysAsync` liest `SupervisorApi.ListEvaluationsAsync` ohne `take`; der Server liefert höchstens
`PagingExtensions.DefaultTake = 100` Zeilen, neueste zuerst. Eine Zeile je Tag und Fach: ab vier Fächern (≈ 112 Zeilen) fallen die ältesten
Tage von der Seite und behalten ihr Flag. Die Familie hat heute 2–3 Fächer je Kind (56–84 Zeilen).

## Die echte Lücke

Seiten bis `X-Total-Count` lesen oder ein größeres `take` übergeben; ein Fall mit mehr als 100 Zeilen im Test.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf d (Re-Review zu B-1432).
