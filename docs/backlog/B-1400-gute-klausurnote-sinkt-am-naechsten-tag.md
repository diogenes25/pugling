---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, bereich/gamification, rolle/supervisor, rolle/student]
aliases: [Gute Klausurnote sinkt am nächsten Tag]
status: abgenommen
prio: P2
art: Frage
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-745
grund: ""
ersetzt_durch: []
wartet_auf: ""
nachgeschaut: "2026-12-02"
---

# B-1400 · Eine gute Klausurnote hält die Stufe nur bis zum nächsten Lauf

Gefunden vom `pugling-reviewer` beim Bau von [B-745](B-745-klausurnote-wirkt-auf-die-notenstufe.md) (Nachtlauf Spur a,
[Protokoll](../pm-sitzung-2026-12-03-a.md)). Bewusst **nicht** im Sprint behoben: Entscheidung 6 von B-745 sagt „das Senken
läuft wie bisher“, und eine Änderung wäre für Sohn und Vater sichtbar – das entscheidet der Vater, nicht der Lauf.

## Ist-Stand

Die Klausurnote setzt die Stufe aus Schnappschuss und Note (B-745). Ab dem nächsten Tag rechnet der tägliche Lauf
(`SubjectLevelService.Apply`) wieder aus dem Lernstand: liegt das Maß **schlechter** als die Stufe, senkt er sie um eine Stufe,
sobald die letzte Senkung sieben Tage zurückliegt (`LastLoweredOn`). Die Klausur setzt `LastLoweredOn` nicht.

**Beispiel:** Schnappschuss 3, Note 1,0 → Stufe 1 am Klausurtag. Am nächsten Tag misst der Lernstand weiter 3 → Stufe 2, eine
Woche später 3. Die gute Arbeit wirkt voll nur einen Tag. Abwärts entsprechend: Klausur 3 → 4, am nächsten Tag Maß 5 → Stufe 5,
also zwei Stufen in zwei Tagen.

## Frage an den Vater

Soll die Klausur auch das Senken bremsen? Möglichkeiten:

1. **Wie heute:** nach der Klausur gilt der Takt der letzten Senkung durch den Lernstand.
2. **Klausur startet den Sieben-Tage-Takt:** die Stufe sinkt frühestens eine Woche nach der Klausur um eine Stufe (die Klausur
   setzt `LastLoweredOn`). Kleiner Eingriff, keine Migration.
3. **Anker in beide Richtungen:** eine gute Note hält, bis der Lernstand sie sieben Tage lang bestätigt oder unterbietet.

## Entscheidungen

1. **Möglichkeit 2: Die Klausur startet den Sieben-Tage-Takt.** `ApplyExamAsync` setzt `LastLoweredOn` auf den Klausurtag
   (`ScheduledDate`) – beim Heben, Senken und bei gleicher Stufe. Die Stufe sinkt danach frühestens sieben Tage nach der Klausur
   um eine Stufe. Verworfen: wie heute (gute Note hält einen Tag), Anker in beide Richtungen (Migration, mehr Zustand).
   Keine Migration. *Stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02).*

## Akzeptanzkriterien

1. Nach einer Klausur, die die Stufe hebt, senkt der Tageslauf sie bei schlechterem Maß nicht vor dem siebten Tag nach dem
   Klausurtag, am siebten um eine Stufe. *Rot, wenn* sie am Tag nach der Eintragung sinkt.
2. Dasselbe nach einer Klausur, die senkt oder die Stufe hält. *Rot, wenn* der Takt nur beim Heben startet.
3. Der Takt zählt vom Klausurtag, nicht vom Tag der Eintragung. *Rot, wenn* eine drei Tage später eingetragene Note den Takt
   erst ab der Eintragung startet.
4. Eine ältere Arbeit, die nicht mehr wirkt (B-745 AK 4), setzt den Takt nicht. *Rot, wenn* ihre Korrektur `LastLoweredOn` ändert.

## Schätzung

**Größe: S** – eine Zeile in `ApplyExamAsync`, Doku an `LastLoweredOn`, vier Fälle in `KlassenarbeitStufeTests`.
`wo: backend`, keine Migration, kein Vertragsbruch.

## Verlauf

- **2026-12-01** — angelegt als `idee` aus dem Review von B-745 (Nachtlauf Spur a); Ist-Stand in der Dienst-Doku von
  `SubjectLevelService.ApplyExamAsync` beschrieben.
- **2026-12-02** — Frage beantwortet (Entscheidung 1), `geschaetzt` (S); Sprint 2 des Nachtlaufs Spur a.
- **2026-12-02** — gebaut und `abgenommen` (Sprint 2, Nachtlauf Spur a, [Protokoll](../pm-sitzung-2026-12-03-a.md)):
  `ApplyExamAsync` setzt `LastLoweredOn` auf den Klausurtag, höchstens auf heute (Review-Fund: ein in die Zukunft
  verschobenes Datum fröre sonst das Senken ein). Belege: AK 1 → `Gehobene_Stufe_sinkt_erst_sieben_Tage_nach_der_Klausur`
  (N1); AK 2 → `Gesenkte_und_gehaltene_Stufe_starten_den_Takt_ebenso` (N1, N4); AK 3 →
  `Takt_zaehlt_vom_Klausurtag_nicht_von_der_Eintragung` (N3); AK 4 → `Aeltere_Arbeit_setzt_den_Takt_nicht` (N5); Review-Fund
  → `Verschobenes_Klausurdatum_friert_das_Senken_nicht_ein` (N2). Rollengang an der Kopie: Note am Klausurtag →
  `LastLoweredOn` = Klausurtag. Die Gegenrichtung (späte Eintragung verkürzt den Takt) ist Frage
  [B-1402](B-1402-spaete-noteneintragung-verkuerzt-den-senk-takt.md).
- **2026-12-02** — nachgeschaut (Retro Sprint 3, Nachtlauf Spur a): kein Defekt an B-1400. B-1402 ändert die Zuweisung
  von `LastLoweredOn` auf „nur vorwärts“; die B-1400-Tests bleiben grün.
