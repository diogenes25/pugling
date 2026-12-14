---
tags: [typ/story, status/geschaetzt, bereich/lernstand, rolle/supervisor]
aliases: []
status: geschaetzt
prio: P3
art: Frage
groesse: M
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1493 · „Teilweise richtig“ zählt im Wissensgrad als ganzer Fehler

Üben und Mischrunde halten bei einer Teilantwort (B-625) den Kasten, geben `ItemProgressService.RecordAsync` aber nur `accentSlip` mit, nicht `partlyRight`. Der Wissensgrad (`KnowledgeCalculator.cs` ~99: ×¾ für Akzentfehler) und der Akzent-Bericht werten die Teilantwort darum als vollen Fehler (÷2). Beide Wege sind sich einig. Zu entscheiden: Soll der Wissensgrad die Hälfte auch sehen?

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf E).

  ## Entscheidungen

  1. **Ja: eine teilweise richtige Antwort (mindestens die Hälfte der Teile) zählt im Wissensgrad ×¾ wie ein Akzentfehler,
     nicht ÷2.** *Begründung:* Üben und Mischrunde halten dabei den Kasten; der Wissensgrad, der dasselbe Ereignis als vollen
     Fehler halbiert, widerspricht dem. *Kosten:* ein weiterer Pfad in `KnowledgeCalculator`.
  2. **Nicht über `AccentSlip` wiederverwenden.** Der Akzent-Bericht (`PositionReportService`) zählt `AccentSlip`-Zeilen; Teilantworten
     würden dort als Akzentfehler erscheinen. Gebraucht wird eine eigene Spalte `PartlyRight` an `ItemReviewEvent`
     (Migration, G9-Zeile für das Bool, Test des Rohwerts per SQL).

  **Geschätzt M** (Migration, Üben + Mischrunde schreiben die Spalte, Rechner, Bericht unverändert). Angriffsplan: Spalte +
  Migration; `ItemProgressService.RecordAsync(partlyRight)`; Aufrufer `PositionPracticeController` ~960 und
  `MixedReviewService` ~266; `KnowledgeCalculator.Answer` um `PartlyRight`; Tests je Pfad mit eigener Mutante. Nicht im
  Nachtlauf E gebaut (Schema-Eingriff, P3).
