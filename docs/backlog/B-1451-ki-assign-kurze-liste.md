---
tags: [typ/story, status/abgenommen, bereich/agent, bereich/lehrplan, rolle/supervisor, lerntechnik/vokabeln]
aliases: [assign und kurze Liste]
status: abgenommen
prio: P2
art: Defekt
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-e.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1451 · `assign` bricht an einer Vokabelübung unter fünf Wörtern mitten im Lauf ab

Gefunden vom `pugling-reviewer` zu B-596 (Nachtlauf Spur e, Sprint 1, 🟡); wegen des Fünfer-Zählers nicht mehr behoben.

## Ist-Stand am Code

`backend/Pugling.Agent.Creator/PlanAssigner.cs` (um Zeile 177–195) folgt „erst alles lesen, dann schreiben“: was nicht zuweisbar
ist, lehnt die Vorprüfung (`!i.Assignable`) vor dem ersten POST ab. Eine Vokabelübung unter 5 Wörtern kennt diese Vorprüfung nicht;
seit B-596 lehnt erst der Server sie ab.

- Tag mit 6 Übungen, die vierte hat 4 Wörter: drei Positionen sind geschrieben, dann Exit 1. Ein zweiter Lauf scheitert an
  derselben Übung – der halbe Stand bleibt.

## Offene Frage an den Vater

Zwei Wege, und die Wahl ist eine Produktfrage, keine technische:

1. **Vorprüfung**: die Wortzahl in die Lesephase nehmen und vor dem ersten Schreiben ablehnen (kein Override, der Vater weist im
   Vater-Web mit Rückfrage zu).
2. **Schalter** `--kurze-liste`, der `AllowShortList` durchreicht – dann gibt ein unbeaufsichtigter Lauf die Rückfrage selbst frei.

Weg 1 ist auf jeden Fall nötig (der halbe Stand ist der Defekt); Weg 2 nur, wenn der Vater es will.

## Verlauf

- **2026-12-02** — angelegt (Nachtlauf e, Review-Fund 🟡 zu B-596, nicht behoben: Fünfer-Zähler bei 6). `wartet_auf` für Weg 2.
- **2026-12-03** — Frage beantwortet, stellvertretend durch die Orchestrierung auf Anweisung des Nutzers („Ja, wie zuvor“ = Fragen nach Empfehlung der Orchestrierung beantworten, 2026-12-03): Der unbeaufsichtigte `assign` gibt eine Liste unter 5 Wörtern **nie selbst** frei. Er
  überspringt die Position, nennt sie in der Ausgabe („übersprungen: Liste zu kurz, n Wörter“) und läuft mit den übrigen weiter – kein
  Abbruch mitten im Lauf. Schalter `--kurze-liste` erlaubt, Vorgabe aus; ein Mensch, der ihn tippt, trifft die Vater-Entscheidung.
  Nachtläufe und Skripte setzen ihn nicht. `wartet_auf` geleert; Sprint 1b des Nachtlaufs e baut es.
- **2026-12-03** — **abgenommen** (Nachtlauf e, Sprint 1b). `assign` fängt `vocabulary_list_too_short`, nennt die Übung („übersprungen: Liste zu
  kurz (…)“, Wortzahl aus der Server-Antwort) und läuft weiter; Exit 0, wenn nur übersprungen wurde. `--kurze-liste` (Vorgabe aus) schickt
  `AllowShortList`. Tests: `ShortListAgentTests.Kurze_Liste_Wird_Uebersprungen_Und_Genannt`, `Mit_Kurze_Liste_Wird_Sie_Zugewiesen`; Mutanten
  M11 (bricht ab), M12 (Schalter nicht gesendet), M13 (Schalter nicht gelesen) rot. Trockenlauf sagt kurze Listen nicht voraus (steht im Bericht).
