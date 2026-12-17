---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, rolle/student]
aliases: [Aufwärmlauf ohne Münzen]
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ""
vertragsbruch: nein
quelle: docs/backlog/B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md (Entscheidung 1)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3200 · Die Vorab-Übung aus der Morgen-Karte spielen, ohne Münzen

Das Kind soll die Übung „Zum Aufwärmen“ ([B-2302](B-2302-vorab-uebung-in-der-tageskarte-anzeigen.md)) antippen und spielen können. Sie hängt an keiner
Position, zahlt nichts und bucht nichts (B-1448 Entscheidung 1). Offen für das Ausformulieren: ein eigener Lauf-Endpunkt `student/children/{id}/warm-up/{exerciseId}/runs`
(Vorbild `ExtraTrainingController`, aber ohne Sperre und ohne Buchung; nur für die `prep`-Übung von morgen freigegeben) – oder die Mischrunde erweitern.
Anti-Cheat: Antworten nur nach Abgabe zeigen wie sonst; kein Lernstand-Schreiben, damit das Aufwärmen keinen Leitner-Fortschritt kauft.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) als Teil aus B-2302; nicht ausformuliert.

## Entscheidungen

1. **Zustandsloser Lauf statt Lauf-Tabelle.** `POST …/warm-up/{exerciseId}/runs` liefert Karten (`runId` immer 0, alle Münzen 0), `POST …/check` wertet und zeigt die Lösungen. Begründung: ohne Zeile keine Migration, nichts Fortsetzbares, kein Weg zu Münzen oder Leitner. Kosten: `check` ohne Antworten zeigt alle Lösungen – bei einem Aufwärmen ohne Münzen und ohne Lernstand ohne Folge.
2. **Freigegeben ist genau die `prep`-Übung von morgen** (aus `DayPreviewService`); jede andere → 404. Nur das Kind spielt (Vater 403).
3. **Form = erste Form des Bonus-Trainings** (Vokabeln als Karteikarte, sonst die geprüfte Stufe); wo die Übung keine geprüfte Form hat, 404.

## Verlauf (Fortsetzung)

- **2026-12-15** — Nachtlauf Runde 4, Spur B ([Protokoll](../pm-sitzung-2026-12-15-b.md)): Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `WarmUpService`/`WarmUpController`, Frontend `SohnBonusRun aufwaermen`, Link in `MorgenKarte`. Tests: `DayPreviewTests` 7/7 grün, Vitest 41/41. Rote Proben: Prep-Prüfung entfernt → 1 von 7 fällt (erwartet ≥1, gemessen 1); Frontend-Modus auf den Bonus-Pfad umgebogen → 1 von 39 fällt (erwartet ≥1, gemessen 1).
- **2026-12-15** — Rollengang im Browser (eigene Ports 55100/55101, Wegwerf-DB): Kind meldet sich an, Morgen-Karte zeigt „Zum Aufwärmen“ mit Link, Lauf `/sohn/warmup/13`, 42 getippt → „1 / 1 richtig“, Münzen bleiben 0. Gefunden und behoben: Rück-Knopf sagte „Zurück zum Bonus-Training“, Hinweis „keine Münzen *mehr*“ → eigene Texte `dayPreview.warmUpBack/warmUpHint`. **abgenommen**.
