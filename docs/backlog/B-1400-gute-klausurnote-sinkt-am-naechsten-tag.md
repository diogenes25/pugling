---
tags: [typ/story, status/idee, bereich/klassenarbeit, bereich/gamification, rolle/supervisor, rolle/student]
aliases: [Gute Klausurnote sinkt am nächsten Tag]
status: idee
prio: P2
art: Frage
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-745
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: soll eine gute Klausurnote die Stufe gegen das Senken schützen?"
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

## Verlauf

- **2026-12-01** — angelegt als `idee` aus dem Review von B-745 (Nachtlauf Spur a); Ist-Stand in der Dienst-Doku von
  `SubjectLevelService.ApplyExamAsync` beschrieben.
