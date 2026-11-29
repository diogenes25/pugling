---
tags: [typ/story, status/abgenommen, bereich/training, rolle/supervisor, lerntechnik/vokabeln]
aliases: [falsche Platzhalter-Art falsch geschrieben]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-990-eigene-platzhalter-kuerzel-des-kindes.md
grund: ""
ersetzt_durch: []
nachgeschaut: 2026-11-29
---

# B-994 · Eine Antwort mit der falschen Platzhalter-Art erscheint als „falsch geschrieben“

Seit B-990 vergleicht „falsch geschrieben“ (`AnswerGrader.IsMisspelled`) nach der Kürzel-Abbildung. „turn to smth“ für
„(to) turn to sb.“ wird zu „turn to sth“ gegen „turn to sb“ – zwei Zeichen, also „falsch geschrieben“. Nach B-990
Entscheidung 3 kennt das Kind die Wendung dann nicht ganz; der Report des Vaters zeigt einen Schreibfehler statt einer
Lücke. Nur die Anzeige, die Wertung bleibt falsch. Vorher war der Abstand 3 („smth“ gegen „sb“). Beim Rollengang von
B-990 an der Kopie gesehen; bewusst nicht im Sprint, weil das Sprint-Ziel ohne ihn erfüllt ist.

## User Story

Als *Vater* möchte ich im Report sehen, ob mein Kind eine Wendung nicht ganz kennt oder sich nur verschrieben hat, damit ich
den falschen Platzhalter nicht für einen Tippfehler halte.

## Ist-Stand am Code

- `AnswerGrader.IsMisspelled` (`backend/Pugling.Api/Services/Shared/AnswerGrader.cs:54-71`) misst den Abstand auf der Form von
  `Comparable`, also nach `AnswerVariants.CanonicalSlots` (`AnswerVariants.cs:162`). „turn to smth“ wird zu „turn to sth“,
  zwei Zeichen von „turn to sb“, und liegt damit in der Toleranz (Lösung über fünf Zeichen: 2).
- Dieselbe Regel liefert die Fehlerart (`SpellingSlip`, `:103`), die `AnswerErrorClassifier` speichert und der Report zeigt.

## Entscheidungen

Autonom gegrillt im Nachtlauf R (2026-11-29), `art: Defekt`.

1. **Ein Abstand, der ganz oder teilweise aus der Platzhalter-Art kommt, ist kein Schreibfehler.** Gemessen wird der Abstand
   noch einmal mit maskierten Platzhaltern (`AnswerVariants.MaskSlots`). Ist er dort kleiner, steckt die Art des Platzhalters
   im Unterschied. Begründung: B-990 Entscheidung 3 (das Kind kennt die Wendung nicht ganz). Ein Tausch der Art kostet genau 2 und
   damit die ganze Toleranz; ein zusätzlicher Tippfehler liegt schon vorher außerhalb. Kosten: Eine solche Antwort erscheint als
   „anderes Wort“ statt „falsch geschrieben“.

## Akzeptanzkriterien

1. „turn to smth“ für „(to) turn to sb.“ ist nicht falsch geschrieben. *Rot ohne* den maskierten Vergleich.
2. „turn smb up/down“ für „(to) turn sth. up/down“ (der Tausch in die andere Richtung) ebenfalls nicht. *Rot, wenn* nur eine
   der beiden Arten maskiert wird.
3. Ein Tippfehler neben dem richtigen Platzhalter bleibt falsch geschrieben (B-990, bestehender Test).

## Schätzung

**Größe XS**, `wo: backend`, keine Migration, kein Vertragsbruch. Testweg: `AnswerGraderTests`, `FehlerartTests`.

## Verlauf

- **2026-11-25** — angelegt aus dem Rollengang von B-990 (Vorschau an Übung 15).
- **2026-11-29** — ausformuliert, autonom gegrillt, geschätzt und gebaut im Nachtlauf R (Sprint R3). `IsMisspelled` vergleicht
  zusätzlich mit maskierten Platzhaltern (`AnswerVariants.MaskSlots`).
- AK 1 und 2 → `AnswerGraderTests.cs` `Falsche_Platzhalter_Art_Ist_Nicht_Falsch_Geschrieben` (2 Fälle); M1 (Maskenvergleich aus),
  M2 (nur `sth` maskiert), M3 (nur `sb` maskiert) → rot. AK 3 → `Tippfehler_Neben_Kuerzel_Ist_Falsch_Geschrieben` bleibt grün
  (75 Tests in `AnswerGraderTests`/`FehlerartTests`).

Mutanten-Probe (`mutant-probe.py`, Debug, 2026-11-29 02:32):

| Mutante | Stelle | erwartet | gemessen |
|---|---|---|---|
| M1 | AnswerGrader.cs:66 | red | red |
| M2 | AnswerVariants.cs:171 | red | red |
| M3 | AnswerVariants.cs:171 | red | red |

- Review (`pugling-reviewer`): 🟡 die zweite Testzeile („trun to sth“) lag schon außerhalb der Toleranz und konnte nie fallen →
  ersetzt durch den Tausch in die andere Richtung (`sb` statt `sth`), Kommentar berichtigt. 🟡 AK 2 war so nicht erreichbar →
  umformuliert (Entscheidung 1 nennt jetzt den Grund). 🟢 als Story: [B-1152](B-1152-platzhalter-art-franzoesisch-deutsch.md)
  (qc/qn und jdn/jdm werden nicht maskiert, B-990 galt nur für Englisch).
- Mutanten-Probe nach der letzten Änderung (2026-11-29): M1 (AnswerGrader.cs:67), M2, M3 (AnswerVariants.cs:171) rot.
- Suite (Release): 2785 grün, 1 rot (B-1150, außerhalb des Diffs).
- Rollengang (Vater) an der Kopie der echten DB, Vorschau-Prüfung von Übung 15, Karte 15 („sich jm. zuwenden“): „turn to smth“ →
  falsch, nicht falsch geschrieben; „trun to sb“ → falsch geschrieben; „turn to sb“ → richtig.
- **2026-11-29** — `abgenommen` (Nachtlauf R).
- **2026-11-29** — Nachschau (Retro Sprint R4): ohne Befund. Geprüft: Der Ergebnisbogen des Tests (`PositionTestsController.cs:478`) und die gespeicherte Fehlerart (`AnswerErrorClassifier`, über `SpellingSlip`) lesen dieselbe Methode `IsMisspelled`; die Regel kann zwischen Anzeige und gespeicherter Art nicht auseinanderlaufen.
