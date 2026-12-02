---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/gamification, rolle/supervisor, rolle/student]
aliases: [Späte Noteneintragung verkürzt den Senk-Takt]
status: abgenommen
prio: P3
art: Frage
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1400
grund: ""
ersetzt_durch: []
wartet_auf: ""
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

## Entscheidungen

1. **Möglichkeit 2: Der spätere Tag gewinnt.** `ApplyExamAsync` setzt `LastLoweredOn = max(bisher, Klausurtag)`, der
   Klausurtag wie in B-1400 höchstens heute. Eine echte Senkung nach der Klausur bleibt der Anfang des Takts, und der Takt
   wird nie verkürzt. Verwandt: Wird nur das Datum verschoben, ohne die Note zu ändern, bleibt alles wie heute. *Stellvertretend
   auf Anweisung des Nutzers (Orchestrierung, 2026-12-02).*

## Akzeptanzkriterien

1. Hat der Lernstand die Stufe zwischen Klausurtag und Eintragung gesenkt, zählt der Takt nach der Eintragung von dieser
   Senkung: Klausur Montag, Senkung Mittwoch, Note Donnerstag → keine Senkung am folgenden Montag, erst am Mittwoch danach.
   *Rot, wenn* die Eintragung den Takt auf den Klausurtag zurücksetzt.
2. Ohne Senkung dazwischen gilt weiter B-1400: Der Takt startet am Klausurtag. *Rot, wenn* der Vergleich den Klausurtag
   verdrängt (gedeckt von den Tests aus B-1400).

## Schätzung

**Größe: S**: eine Zeile in `ApplyExamAsync`, Doku, ein Test. Keine Migration, kein Vertragsbruch.

## Verlauf

- **2026-12-02** — angelegt als `idee` aus dem Review von B-1400 (Nachtlauf Spur a, Sprint 2), ohne Zählung.
- **2026-12-02** — Frage beantwortet (Entscheidung 1), `geschaetzt` (S); Sprint 3 des Nachtlaufs Spur a.
- **2026-12-02** — gebaut und `abgenommen` (Sprint 3, Nachtlauf Spur a, [Protokoll](../pm-sitzung-2026-12-03-a.md)):
  `ApplyExamAsync` setzt `LastLoweredOn` nur noch vorwärts. Belege: AK 1 → `Spaete_Eintragung_verkuerzt_den_Takt_nicht`
  (Montag/Mittwoch/Donnerstag; Mutanten P1, P5); AK 2 → `Senkung_vor_der_Klausur_verdraengt_den_Klausurtag_nicht`
  (Review-Fund: ohne ihn hielt keine Mutante AK 2; P6). Bewusst mitgenommen, weil die Entscheidung es wörtlich so will
  (Reviewer 🟢): Eine spätere Notenkorrektur setzt den Takt ebenfalls nicht zurück. Ein falsch eingetragenes, später
  zurückverschobenes Datum verlängert den Takt, bis eine Senkung ihn neu setzt.
