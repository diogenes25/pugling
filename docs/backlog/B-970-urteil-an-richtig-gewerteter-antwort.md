---
tags: [typ/story, status/abgenommen, rolle/supervisor, rolle/student, bereich/training]
aliases: [Berechtigt ohne Korrektur]
status: abgenommen
prio: P3
art: Frage
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "docs/pm-sitzung-2026-11-24-k.md (frontend-reviewer, Sprint 151)"
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-970 · „Berechtigt“ an einer im Test richtig gewerteten Antwort: was soll es heißen?

Seit B-767 zeigt das Vater-Web „Berechtigt“ an jeder Meldung mit Test-Antwort, auch wenn der Test die Antwort **richtig**
gewertet hat (etwa Grund „zu schwer“). Der Server nimmt das an, rechnet nichts nach (`FeedbackCorrectionService`, keine
berichtigte Antwort) und macht die Meldung trotzdem endgültig. Die Rückfrage im Vater-Web und der Hinweis an das Kind
sagen dann „der Test ist nachgerechnet“, obwohl nichts zu rechnen war.

Offene Frage: Soll „berechtigt“ dort heißen „du hattest recht, die Karte ist zu schwer“ (dann andere Texte, kein
„nachgerechnet“), oder soll das Urteil nur an einer falsch gewerteten Antwort angeboten werden (dann `409` oder kein
Knopf)? Gefunden im Review von Sprint 151, bewusst nicht im Sprint entschieden (Produktfrage).

## Verlauf

- **2026-11-24** — angelegt (Nachtlauf K, Sprint 151, Review-Hinweis 🟢 ohne Zählung).
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf 2/E).

  ## Entscheidungen

  1. **Das Urteil „berechtigt“ wird nur an einer im Test falsch gewerteten Antwort angeboten – nicht umgedeutet.** *Begründung:* „berechtigt“
     heißt „nachgerechnet und gutgeschrieben“ (B-768); an einer richtig gewerteten Antwort gibt es nichts zu rechnen, und „du hattest
     recht, die Karte ist zu schwer“ ist „erledigt“. *Kosten:* keine neuen Texte.
  2. **Nachprüfung am Code:** das Vater-Web bietet den Knopf dort schon nicht an (`testAnswerCorrect`, Test in `VaterRueckmeldungen.test.tsx`); der Server
     nahm das Urteil trotzdem an. Jetzt `409 feedback_without_test_answer` (Meldungstext benennt die richtig gewertete Antwort), `FeedbackController`
     lädt dafür `TestItemResult`.

  Gebaut und abgenommen: `ExerciseFeedbackTests.Berechtigt_an_richtig_gewerteter_Testantwort_wird_abgelehnt`; Mutant (Prüfung `false`): 1 von 1 rot;
  63 gefilterte Feedback-Tests grün (Debug).
