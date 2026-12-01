---
tags: [typ/story, status/idee, bereich/training, bereich/medien]
aliases: [Foto-Abgabe Grenzen nachschärfen]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-02-nachtlauf.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1321 · Foto-Abgabe: Anfragegrenze aus der Konfiguration, Fünfer-Grenze auch bei paralleler Abgabe

Zwei 🟢-Hinweise aus dem Review von [B-761](B-761-hausaufgaben-foto-ablage-mit-anmeldung-und-loeschfrist.md), bewusst zurückgestellt.

## Ist-Stand am Code

Pfade relativ zu `backend/Pugling.Api/`, Stand Nachtlauf 2026-12-02.

1. `Controllers/Student/MyHomeworkController.cs`: `MaxRequestBytes` rechnet fest mit 10 MB je Foto, die Prüfung je Datei liest
   `Media:MaxUploadBytes`. Wer die Konfiguration auf 20 MB hebt, bekommt bei fünf großen Fotos eine Model-Binding-`400` statt
   `media_upload_too_large`.
2. `Services/Shared/HomeworkService.cs` (`SubmitAsync`): zwei gleichzeitige Abgaben lesen beide dieselbe Zahl Fotos der Runde und
   schreiben zusammen bis zu zehn. Keine Geldwirkung, nur ein weicher Deckel.

## Akzeptanzkriterien

1. Die Grenze der ganzen Anfrage folgt `Media:MaxUploadBytes` (oder ein Wächtertest bindet die feste Zahl daran).
   *Rot, wenn* eine erhöhte Konfiguration fünf Fotos an der Anfragegrenze scheitern lässt.
2. Zwei parallele Abgaben überschreiten fünf Fotos je Runde nicht (z. B. Stempel an `Homework`, `concurrency_conflict`).
   *Rot, wenn* zwei gleichzeitige Aufrufe zusammen mehr als fünf Fotos speichern.

## Verlauf

- **2026-12-02** — angelegt aus dem Review von B-761 (Nachtlauf, 🟢, ohne Zählung zurückgestellt).
