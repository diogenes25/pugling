---
tags: [typ/story, status/abgenommen, bereich/training, bereich/medien]
aliases: [Foto-Abgabe Grenzen nachschärfen]
status: abgenommen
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
nachgeschaut: "2026-12-11"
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

## Entscheidungen

Gegrillt im Nachtlauf c am 2026-12-09 (art `Aufräumen`, autonom).

1. **Beide Grenzen aus der Konfiguration:** ein Ressourcen-Filter an der Abgabe setzt Anfrage- und Multipart-Grenze auf
   `MaxPhotosPerHandIn × Media:MaxUploadBytes + 1 MB`. *Nachtrag beim Bau:* Die Multipart-Grenze gilt je Abschnitt (je Datei),
   nicht für die ganze Anfrage. Die ganze Anfrage begrenzt nur Kestrels `MaxRequestBodySize`, und der In-Process-TestServer
   setzt keine. Darum prüft ein Unit-Test den Filter selbst und keinen HTTP-Aufruf. Verworfen: ein Wächtertest auf die feste Zahl (verböte, die
   Konfiguration zu heben) und eine Startprüfung (dasselbe).
2. **Parallele Abgaben serialisiert der Stempel des Kindes** (`ConcurrencyStamp`, wie `AcceptAsync`): die Verliererin antwortet
   `409 concurrency_conflict` und löscht ihre schon geschriebenen Dateien. Verworfen: eigener Stempel an `Homework` (Migration
   für einen weichen Deckel). Kosten: eine Abgabe im selben Augenblick wie ein Kauf verliert ebenfalls („bitte nochmal“).

## Schätzung

**Größe: S**, `wo: backend`, keine Migration, kein Vertragsbruch (`409` kennt die Route schon).

## Akzeptanzkriterien

1. Die Grenze der ganzen Anfrage folgt `Media:MaxUploadBytes` (oder ein Wächtertest bindet die feste Zahl daran).
   *Rot, wenn* eine erhöhte Konfiguration fünf Fotos an der Anfragegrenze scheitern lässt.
2. Zwei parallele Abgaben überschreiten fünf Fotos je Runde nicht (z. B. Stempel an `Homework`, `concurrency_conflict`).
   *Rot, wenn* zwei gleichzeitige Aufrufe zusammen mehr als fünf Fotos speichern.

## Verlauf

- **2026-12-02** — angelegt aus dem Review von B-761 (Nachtlauf, 🟢, ohne Zählung zurückgestellt).
- **2026-12-09** — gegrillt und geschätzt im Nachtlauf c (Protokoll `pm-sitzung-2026-12-09-c.md`).
- **2026-12-10** — gebaut und **abgenommen** im Nachtlauf c, Commit `8ee9d15a`:
  - `HomeworkUploadLimitAttribute` setzt die Grenzen.
  - `SubmitAsync` liest den Stempel des Kindes vor dem Zählen, bumpt ihn, und bei einer Kollision antwortet die Verliererin
    `409 concurrency_conflict` und löscht ihre Dateien.
  - Tests: `HomeworkUploadLimitTests` (4) und `Parallele_Abgabe_Verliert_Und_Raeumt_Auf`. Die zweite Abgabe kommt dort aus
    einem Interceptor nach dem Lesen der Hausaufgabe.
  - Mutanten G1–G3, P1–P3 rot.

  Rollengang: maschinell, `hausaufgabe.spec.ts` lädt über die neue Grenze ab (passed). Der Wettlauf ist im Browser nicht
  herstellbar und ist im Integrationstest geprüft.
