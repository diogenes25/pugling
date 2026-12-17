---
tags: [typ/story, status/verworfen]
aliases: []
status: verworfen
prio: P3
art: Frage
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Rückmeldungen von Theodor an Karten (ExerciseFeedbacks Id 4 und 5, 2026-11-21) und Chat mit dem Vater, 2026-11-21"
unverifiziert: true
grund: "Entscheidung 2026-12-14: B-422 gilt unverändert, die Karte zeigt „Falsch geschrieben“ bereits"
ersetzt_durch: []
---

# B-784 · Theodor meldet „zu streng“ bei Tippfehlern, die er nicht aus Unwissen macht

Am 2026-11-21 meldete Theodor zwei Karten als „zu streng“: „remote control“ (er tippte „remote controll“) und
„towards the station/Mr Bell“ (er tippte „towards the statiom/mr bell“). Der Verlauf zeigt, dass er beide Wörter
kann – „remote control“ stand schon am 2026-11-11 genauso falsch. Sein Fehler ist ein Buchstabe, nicht das Wissen.

[B-422](B-422-beinahe-treffer-tippfehler.md), Entscheidung 1, hat bewusst entschieden: ein Beinahe-Treffer bleibt im
Üben **falsch** und wird nur als „Falsch geschrieben“ gekennzeichnet, weil die Schule ihn ebenfalls als Fehler zählt
und Friedrichs Schwäche sonst im Üben unsichtbar bliebe. Die Frage hier: gilt das für Theodor unverändert, oder
trägt seine Meldung eine neue Entscheidung (etwa nur im Üben, nie im Test)?

Offen, bevor die Story ausformuliert wird: ob die Karte „Falsch geschrieben“ schon zeigt (`AnswerGrader.IsMisspelled`),
und ob Theodor die Kennzeichnung sieht oder nur den Fehlerkasten.

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf 2/E).

  ## Entscheidungen

  1. **B-422 gilt für Theodor unverändert: ein Beinahe-Treffer bleibt im Üben falsch und wird als „Falsch geschrieben“ benannt.**
     *Begründung:* die Schule wertet ihn als Fehler, und ein Üben, das Theodors Tippfehler verschweigt, bereitet ihn auf den Test nicht vor.
     *Nachprüfung am Code:* das Blatt zeigt „Falsch geschrieben“ samt Lösung (`SohnPractice.test.tsx:668`, `de.ts:801`) – er sieht die
     Kennzeichnung, nicht nur den Fehlerkasten. Seine „zu streng“-Meldung ist damit beantwortet.
  2. **Keine Sonderregel für Theodor und keine Milderung nur im Üben.** *Kosten:* er meldet weiter einzelne Tippfehler; der Vater
     beantwortet sie über die Rückmeldungen („berechtigt“ nur bei falscher Wertung im Test).
