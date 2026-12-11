---
tags: [typ/story, status/abgenommen, bereich/training, bereich/backend, rolle/student]
aliases: [Tipp-Abruf Ränder]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-04-ijkl-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-223]
wartet_auf: ""
nachgeschaut: 2026-12-11
---

# B-1542 · Tipp-Abruf: zwei seltene Ränder (Doppelabruf auf frischer Karte, Karte zweimal in der Runde)

Gefunden im Merge-Review der Nachtläufe i–l (2026-12-04), an [B-223](B-223-gestufte-hinweise-vor-der-antwort.md).

## User Story

Als **Sohn** möchte ich, dass ein doppelter Tipp-Abruf (zweimal schnell getippt, zweiter Tab) mir einfach den Tipp
zeigt, damit ich nicht vor einer Fehlermeldung sitze und nicht weiß, ob der Tipp jetzt gezählt hat.

## Ist-Stand am Code (geprüft 2026-12-09, Spur d)

1. `Hint` (`Controllers/Student/PositionPracticeController.cs:619-626`) stempelt `HintedOn` über
   `PositionPlayService.ProgressForAsync` (`Services/Shared/PositionPlayService.cs:1123-1142`), das die Zeile anlegt, wenn es
   keine gibt. Eine Karte ohne Zeile gibt es im echten Weg: eine Regelaufgabe (oder jeder Typ ohne Lernkarte) hat vor der
   ersten Antwort keine. Zwei gleichzeitige Abrufe legen beide an; der Unique-Index lässt einen durch, der andere endet als
   **500**. Nachgestellt: `TippAbrufWettlaufTests.Doppelter_Tippabruf_Auf_Frischer_Karte_Endet_Nie_Im_500` rot mit
   `InternalServerError` am Stand `cefb46a4`.
2. Die Platzwahl (`PositionPracticeController.cs:608-610`) nimmt den Cursor, wenn er auf der Karte steht, sonst die erste
   Stelle. Der Client fragt nur die gezeigte Karte (`frontend/src/sohn/SohnPractice.tsx:554`, `card.itemIndex` der
   aktuellen Karte), und die steht am Cursor – steht die Wiederholung am Cursor, gewinnt sie. Der 404 entsteht nur für
   einen veralteten Client, der eine Karte abseits des Cursors fragt.

## Die echte Lücke

Nur Punkt 1: ein 500 im Spielweg des Sohns, wenn auch selten.

## Entscheidungen

1. **Punkt 1 wird repariert wie `ExerciseRatingsController.Upsert`:** verliert das Einfügen, den Tracker leeren, die Zeile
   neu lesen und stempeln. Begründung: der Gewinner hat dieselbe Zeile angelegt, der Verlierer will nur denselben Stempel
   – das ist ein Überschreiben, kein Fehler. Kosten: ein zweiter Lesezugriff im seltenen Fall. Der Stempel wandert dafür
   in einen Dienst (`PositionPlayService.StampHintAsync`), der Controller bleibt dünn.
2. **Punkt 2 bleibt, wie er ist.** Begründung: im echten Weg nicht erreichbar (siehe Ist-Stand); eine andere Platzwahl
   für eine Karte abseits des Cursors müsste raten, welche der zwei Stellen gemeint ist, und das kann der Server nicht
   besser als heute. Kosten: ein veralteter zweiter Tab sieht „Kein Tipp“ als Toast (`practice.hintFailed`).
3. **`Review` hat dieselbe Klasse** (erste Antwort auf frischer Karte, doppelt geschickt) – nicht in dieser Story, das
   Ziel ist ohne sie erfüllt: eigene Story [B-1601](B-1601-review-doppelt-auf-frischer-karte.md).

## Akzeptanzkriterien

1. Zwei gleichzeitige Tipp-Abrufe auf einer Karte ohne Fortschrittszeile antworten beide `200` mit dem Tipp; danach steht
   genau eine Zeile. *Rot, wenn:* der Verlierer nicht abgefangen wird (500). Dass der Wiederholungsweg selbst stempelt, trägt
   kein Test: der Gewinner hat denselben Tag schon gestempelt, ein fehlender zweiter Stempel ist nicht beobachtbar.
2. Der einzelne Abruf stempelt weiter wie bisher (`TippKostetTests`). *Rot, wenn:* der Umzug in den Dienst den Stempel
   verliert.

## Schätzung

- **Größe S**, `wo: backend`, keine Migration, kein Vertragsbruch.
- **Risiko:** `ChangeTracker.Clear()` löst auch `pos` aus dem Tracker; der Wiederholungsweg liest nur `pos.Id` und die
  gespielte Übung, beides geladen.
- **Angriffsplan:** `StampHintAsync` im Dienst (lesen/anlegen, speichern, bei `DbUpdateException` Tracker leeren und
  wiederholen); `Hint` ruft ihn auf.
- **Testweg:** `TippAbrufWettlaufTests` (Wettlauf in zehn Runden), `TippKostetTests` als Regression; Mutante „ohne catch“.

## Verlauf

- **2026-12-04** — angelegt aus dem Merge-Review der Nachtläufe i–l (`pugling-reviewer`, 🟢 ×2); vor dem Bau am Code
  reproduzieren.
- **2026-12-09** — Spur d ([Protokoll](../pm-sitzung-2026-12-09-d.md)): am Code reproduziert (Punkt 1 rot mit 500, Punkt 2
  nicht im echten Weg), allein gegrillt (Defekt) und geschätzt.
- **2026-12-10** — gebaut (Spur d). AK 1 → `TippAbrufWettlaufTests.Doppelter_Tippabruf_Auf_Frischer_Karte_Endet_Nie_Im_500`,
  Mutante „catch wirft weiter“ (`PositionPlayService.cs:1160`, `if (itemIndex != 12345) throw;`) → rot (die erste Fassung
  `throw;` war `ungemessen`, CS0162). AK 2 → `TippKostetTests`, Mutante „falscher Tag“ (`:1169`) → rot. Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Debug, nach dem letzten Code-Edit, Stand `7e28f7d6` + Arbeitsbaum, 2026-12-10 00:21; Zurückspielen grün). Suite `dotnet test Pugling.sln -c Release` 3446/3446 grün (`exit=0`; danach nur Kommentare geändert, Debug-Build der Probe grün), Vitest 1893/1893, E2E 8/8 (`formel`, `lueckentext-am-handy`, `nacharbeit`, `nacharbeit-bis-erledigt`, `uebungstypen`, Ports 5234/5184).
  `pugling-reviewer`: kein 🔴; Vorbehalt zum `ChangeTracker.Clear()` in Summary und Kommentar nachgezogen. Rollengang Sohn:
  der Doppelabruf ist nicht klickbar (der Client sperrt per `useAction`) – der Integrationstest ist der Gang; Regressionszeugen
  `formel.spec` (Sohn spielt Formel-Karte), `nacharbeit*.spec` grün.
