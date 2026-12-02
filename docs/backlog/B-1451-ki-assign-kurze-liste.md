---
tags: [typ/story, status/idee, bereich/agent, bereich/lehrplan, rolle/supervisor, lerntechnik/vokabeln]
aliases: [assign und kurze Liste]
status: idee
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
wartet_auf: "Vater: darf der unbeaufsichtigte Agent eine kurze Liste selbst freigeben?"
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
