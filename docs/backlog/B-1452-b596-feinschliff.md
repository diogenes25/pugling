---
tags: [typ/story, status/idee, bereich/frontend, bereich/katalog, rolle/supervisor, lerntechnik/vokabeln]
aliases: [B-596 Feinschliff]
status: idee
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
