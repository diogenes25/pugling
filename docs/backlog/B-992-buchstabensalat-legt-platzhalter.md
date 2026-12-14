---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student, lerntechnik/vokabeln]
aliases: [Salat mit qc, Buchstabensalat Platzhalter]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-11-25.md#iteration-162--umgesetzt
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-992 · Der Buchstabensalat legt die Buchstaben eines Platzhalters mit

Beim Bau von [B-626](B-626-antwort-verlangt-mehr-als-die-vokabel.md) am Code gefunden: Die Kästchen setzen Platzhalter fest
(`StageMechanics.EntryLetterBoxPattern`), der Buchstabensalat nicht. Ein Eintrag aus Buchstaben und Leerzeichen
(„marcher sur qc“, `StageMechanics.IsScramblable`) wird als Salat gespielt, und `VocabularyExerciseType.LetterTileSource`
gibt den ganzen Eintrag als Plättchen heraus – das Kind legt „q“ und „c“ mit. Ein Eintrag mit Punkt oder Klammer
(„point sth. out“) ist nicht salatfähig und fällt ohnehin auf die Kästchen zurück.

Entscheidung 2 von B-626 spricht nur von den Kästchen; Entscheidung 4 („überall, wo getippt wird“) lässt offen, ob Plättchen
legen „tippen“ ist.

## Offene Punkte

1. Soll der Salat den Platzhalter als festen Text zeigen (Wortgrenzen-Maske `ScrambleWordPattern` mit festem „qc“) oder ihn
   weglassen?

## Verlauf

- **2026-11-25** — angelegt beim Bau von B-626; bewusst nicht mitgebaut, weil Entscheidung 2 nur die Kästchen nennt.
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Nachtlauf 2/E).

  ## Entscheidungen

  1. **Ein Eintrag mit Platzhalter oder Klammerteil wird nicht als Salat gespielt, sondern fällt auf die Kästchen zurück**
     (`StageMechanics.IsScramblableEntry`). *Begründung:* die Kästchen fixieren den Platzhalter ohnehin (B-626); der Salat
     bräuchte eine eigene Maske, für zwei Buchstaben „qc“ lohnt sie nicht. *Kosten:* solche Einträge verlieren die Salat-Stufe.
  2. Gilt im Üben, Test, Bonus-Training und im Turmspiel (Hilfe „Buchstaben legen“).

  Gebaut und abgenommen: `LetterScrambleTests.Ein_Eintrag_Mit_Platzhalter_Wird_Nicht_Gemischt` (5 Fälle); 152 gefilterte Tests grün (Debug).
  Review (🟡 Turm-Pfad ohne Test) → `TowerUpgradeTests.Buchstaben_FuerEinNichtMischbaresWort_WerdenAbgelehnt` als Theorie mit Platzhalter-Zeile. Rote Probe (`IsScramblableEntry` = `IsScramblable`): 2 von 7 Zeilen rot (Turm-Zeile und „marcher sur qc“); die übrigen Vokabel-Zeilen sind schon durch Punkt/Klammer nicht salatfähig.
