---
tags: [typ/story, status/idee, bereich/klassenarbeit, bereich/gamification, rolle/supervisor, rolle/student]
aliases: [Späte Noteneintragung verkürzt den Senk-Takt]
status: idee
prio: P3
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1400
grund: ""
ersetzt_durch: []
wartet_auf: "Vater"
---

# B-1402 · Eine spät eingetragene Note kann den Senk-Takt verkürzen

Gefunden vom `pugling-reviewer` beim Bau von [B-1400](B-1400-gute-klausurnote-sinkt-am-naechsten-tag.md) (🟡, Nachtlauf
Spur a, Sprint 2, [Protokoll](../pm-sitzung-2026-12-03-a.md)). Nicht im Sprint geändert: Die Behebung ändert sichtbares
Verhalten, also entscheidet der Vater.

## Ist-Stand

Seit B-1400 startet die Klausur den Sieben-Tage-Takt am Klausurtag (`LastLoweredOn = ScheduledDate`, höchstens heute).
Hat der Lernstand die Stufe **zwischen** Klausurtag und Eintragung gesenkt, setzt die Eintragung den Takt zurück auf den
Klausurtag.

**Beispiel:** Klausur am Montag. Am Mittwoch senkt der Lernstand die Stufe (Takt ab Mittwoch). Am Donnerstag trägt der Vater
die Note ein, der Takt gilt jetzt ab Montag. Die nächste Senkung ist schon ab dem folgenden Montag möglich, also fünf Tage
nach der letzten echten Senkung statt sieben.

Verwandt: Wird nur das Datum einer schon benoteten Arbeit verschoben, ohne die Note zu ändern, wirkt die Note nicht erneut,
und der Takt behält das alte Datum.

## Frage an den Vater

1. **Wie heute:** Der Takt zählt immer vom Klausurtag (B-1400 Entscheidung 1 wörtlich).
2. **Der spätere Tag gewinnt:** `LastLoweredOn = max(bisher, Klausurtag)`. Eine Senkung nach der Klausur bleibt der Anfang
   des Takts.
