---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/katalog, rolle/supervisor, lerntechnik/vokabeln]
aliases: [B-596 Feinschliff]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: beides
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-e.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1452 · Feinschliff an B-596: Rückfrage nur bei „zu kurz“, Ausweg bei Tags, Testnaht

Vier 🟢-Hinweise des `pugling-reviewer` zu B-596 (Nachtlauf Spur e) und der ausstehende `frontend-reviewer`; nach dem Halt des
Laufs (Fünfer-Zähler bei 6) nicht mehr angefasst, ohne Zählung.

## Ist-Stand am Code

1. `frontend/src/vater/PlanPositions.tsx` (`AddPosition`, `zuweisen`): Die Rückfrage „Trotzdem zuweisen (kurze Liste)“ erscheint bei
   **jeder** Ablehnung einer kurzen Vokabelliste – auch wenn der Server wegen Stufe oder Dosis ablehnt; der zweite Klick scheitert
   dann am anderen Fehler. Ein eigener Fehlercode (etwa `vocabulary_list_short`) wäre robuster als eine Text-Heuristik – das wiche
   aber von B-596 Entscheidung 4 ab (`validation_error`), braucht also eine Entscheidung.
2. Dieselbe Datei: Die neuen Exporte `MIN_WOERTER_JE_LISTE`/`istKurzeVokabelliste` stehen zwischen dem JSDoc von `AddPosition`
   („Katalog-Übung über eine Filterleiste finden …“) und der Funktion – der Kommentar hängt am falschen Symbol.
3. `backend/Pugling.Api/Controllers/Creator/ExerciseControllers.cs` (`refs-from-tags`): die Meldung endet mit „Split the words into
   several exercises.“ – beim Tag-Schnappschuss ist der gehbare Ausweg „Tags eingrenzen (oder `matchAll`/`baseFormsOnly`)“.
4. `PlanPositionsController` nimmt `IConfiguration` direkt; die übrigen Schalter laufen über Options-Typen. Mittelfristig die
   Fixture-Vorgabe von `CreateVocabExerciseAsync` auf 5 Wörter heben, dann kann der Schalter `Exercises:MinWordsOnAssignEnabled`
   verschwinden (B-596 Risiko 1) – heute verdeckt er die Funde B-1450/B-1451 in der ganzen Suite.
5. Der `frontend-reviewer` ist für den B-596-Anteil im Vater-Web nicht mehr gelaufen.

## Verlauf

- **2026-12-02** — angelegt (Nachtlauf e, 🟢-Hinweise zu B-596, ohne Zählung).
- **2026-12-03** — Frage beantwortet, stellvertretend durch die Orchestrierung auf Anweisung des Nutzers („Ja, wie zuvor“ = Fragen nach Empfehlung der Orchestrierung beantworten, 2026-12-03): eigener Code `vocabulary_list_too_short` statt `validation_error`. Grund: die
  Vater-Web-Rückfrage hängt daran, ein Abgleich über den Meldungstext ist brüchig (Linie von B-101). **Weicht von B-596
  Entscheidung 4 ab** (dort `validation_error`). Sprint 1b des Nachtlaufs e baut es.
- **2026-12-03** — **abgenommen** (Nachtlauf e, Sprint 1b) mit Punkten 1, 2, 3 und 5: eigener Code `vocabulary_list_too_short` (Mutante M9 rot),
  Vater-Web-Rückfrage am Code statt an `itemCount` (F1/F3 rot), JSDoc wieder an `AddPosition`, `refs-from-tags` endet mit „narrow the tags, or
  combine them with matchAll or baseFormsOnly“ (M18 rot), `frontend-reviewer` gelaufen (drei 🟡 behoben, daraus B-1453). **Punkt 4**
  (Testnaht abbauen, `IConfiguration`) bewusst nicht gebaut → [B-1454](B-1454-testnaht-untergrenze-abbauen.md).
