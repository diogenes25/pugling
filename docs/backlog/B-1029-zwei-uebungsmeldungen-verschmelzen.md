---
tags: [typ/story, status/geschaetzt, bereich/training, rolle/supervisor, rolle/student]
aliases: [Übungsmeldungen verschmelzen]
status: geschaetzt
prio: P3
art: Defekt
groesse: S
wo: backend
migration: ja
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-11-26.md#iteration-193--umgesetzt
grund: ""
ersetzt_durch: []
entgangen_bei: [B-767]
nachgeschaut: ""
---

# B-1029 · Zwei Meldungen zu zwei verschiedenen Übungsantworten verschmelzen zu einer

Fund des `pugling-reviewer` zu B-1027 (2026-11-26), bewusst aus Sprint 193 herausgelassen. Der Zusammenlege-Schlüssel einer Meldung
(`ExerciseFeedbackService.cs:51-53`) enthält die beim Melden eingefrorene **Testantwort**; für eine Antwort aus dem **Üben** ist er
`null`. Tippt das Kind „amazong“, meldet „zu streng“, tippt „amazinng“ und meldet wieder, entsteht ein Eintrag mit Zahl 2, der nur
noch „amazinng“ zeigt – gegen Entscheidung 3 von B-767 („ein Eintrag je Antwort“). B-1027 begrenzt die gezeigte Antwort auf die
letzte Meldung; welche Antwort die erste Meldung meinte, geht trotzdem verloren.

Naheliegend: die Übungsantwort beim Melden einfrieren wie die Testantwort (Id der `ItemReviewEvent`-Zeile) und in den Schlüssel
nehmen.

## User Story

Als *Vater* möchte ich je gemeldeter Übungsantwort einen eigenen Eintrag sehen, damit ich weiß, welche Antwort mein Kind
mit einer Meldung meinte, auch wenn es dieselbe Karte zweimal meldet.

## Ist-Stand am Code

- Der Zusammenlege-Schlüssel (`backend/Pugling.Api/Services/Shared/ExerciseFeedbackService.cs:51-53`) besteht aus Kind,
  Übung, Karte, Grund, `TestItemResultId` und Status „offen“. Die Testantwort wird beim Melden eingefroren (`:39-45`),
  eine Übungsantwort nicht.
- Übungsantworten einer Vokabelkarte stehen je Antwort als `ItemReviewEvent` (`Models/ItemProgressEntities.cs:79`), geschrieben
  nur von `ItemProgressService.cs:60`. Gelöscht wird eine Zeile nie einzeln, nur mit dem Kind (Cascade).
- Angezeigt wird die letzte gespeicherte Antwort bis zur **letzten** Meldung (`ChildAnswerAsync`, `:150-180`, B-1027). Bei zwei
  verschmolzenen Meldungen bleibt nur die zweite Antwort sichtbar.
- Eine Übungsantwort auf eine Karte ohne Vokabel-Item wird nirgends gespeichert. Für sie gibt es nichts einzufrieren.

## Die echte Lücke

Eine Meldung aus dem Üben trägt keinen Bezug auf die Antwort, die sie meint. Darum fallen zwei Meldungen zu verschiedenen
Übungsantworten zusammen.

## Entscheidungen

Autonom gegrillt im Nachtlauf R (2026-11-28), `art: Defekt`.

1. **Die letzte Übungsantwort wird beim Melden eingefroren**, als neue nullable Spalte `ExerciseFeedback.ItemReviewEventId`
   (FK, `SetNull`). Sie gehört in den Schlüssel wie `TestItemResultId`. Begründung: dasselbe Muster wie B-767 Entscheidung 1.
   Die Id ist eindeutig, ein Vergleich über den Antworttext würde zwei gleiche Fehlversuche fälschlich trennen. Kosten: eine
   Migration (nur eine Spalte, Bestandszeilen bleiben `null`).
2. **Die Anzeige nimmt die eingefrorene Übungsantwort**, wenn eine da ist. Ohne sie (Altbestand, Karte ohne Vokabel-Item)
   bleibt die Regel von B-1027. Der Vergleich „Test oder Üben, was ist jünger“ bleibt. Kosten: keine.
3. **Altbestand verschmilzt nicht mit neuen Meldungen**, sobald eine Übungsantwort existiert: ein offener Alt-Eintrag (`null`)
   und eine neue Meldung (Id gesetzt) haben verschiedene Schlüssel. Das ist richtig, weil der Alt-Eintrag nicht sagt, welche
   Antwort er meinte. Kosten: höchstens ein zweiter Eintrag je Karte in der Übergangszeit.

## Akzeptanzkriterien

1. Kind tippt „amazong“, meldet „zu streng“, tippt „amazinng“, meldet wieder: zwei offene Einträge mit Zahl 1, der erste zeigt
   „amazong“, der zweite „amazinng“. *Rot, wenn* die Event-Id nicht im Schlüssel steht (ein Eintrag, Zahl 2).
2. Zweimal melden ohne neue Antwort dazwischen: ein Eintrag mit Zahl 2. *Rot, wenn* jede Meldung eine eigene Zeile anlegt.
3. Ein Eintrag zeigt die eingefrorene Antwort, auch wenn das Kind danach und vor einer weiteren Meldung zu einem anderen Grund
   anders getippt hat. *Rot, wenn* die Anzeige weiter „die letzte bis zur letzten Meldung“ liest.
4. Die Migration nimmt Bestandszeilen mit (`ItemReviewEventId` `null`), und Kind-Löschen nimmt Meldung und Event ohne Fehler mit.

## Schätzung

**Größe S**, `wo: backend`, `migration: ja` (eine Spalte), `vertragsbruch: nein` (der Vertrag ändert sich nicht).

### Risiken

- Die Tabelle der FK-Löschregeln in `SchemaGuardTests` braucht eine Zeile (G-Tor).
- Lauf Q baut parallel Migrationen. Beim Merge muss die spätere Migration auf die frühere aufgesetzt werden.

### Angriffsplan

1. Spalte + Navigation, EF-Konfiguration (`SetNull`), Zeile im Schema-Tor, Migration `FeedbackPracticeAnswer`.
2. `ReportAsync`: Event-Id einfrieren (Kind, `ExerciseItemId`, Antwort nicht `null`, neueste), in den Schlüssel.
3. `ChildAnswerAsync`: eingefrorene Antwort bevorzugen.

### Testweg

`ExerciseFeedbackTests`: AK 1–3 über echte Übungsantworten (`/practice/review`), AK 4 über den Migrationstest-Mechanismus bzw.
Kind-Löschen. Reviewer `pugling-reviewer`.

## Verlauf

- **2026-11-26** — angelegt aus dem Review von B-1027 (Sprint 193).
- **2026-11-28** — ausformuliert, autonom gegrillt (`art: Defekt`) und geschätzt im Nachtlauf R: S, Migration.
