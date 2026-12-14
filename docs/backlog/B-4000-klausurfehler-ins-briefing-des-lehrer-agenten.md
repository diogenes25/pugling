---
tags: [typ/story, status/idee, bereich/ki-agent, bereich/klassenarbeit, rolle/creator]
aliases: [Klausurfehler im Briefing]
status: idee
prio: P3
art: Wunsch
groesse: S
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-3203 (Nachtlauf 3/d, 2026-12-14)
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-4000 · Die Klausurfehler fließen in das Briefing des KI-Creators

B-3203 speichert die vom Vater eingetragenen Fehler einer korrigierten Arbeit (`GET supervisor/class-tests/{id}/errors`). Das Briefing des Konsolen-Agenten (`Pugling.Agent.Creator/Briefing`) liest heute weder Klassenarbeiten noch diese Fehler; die Rückmeldungen der Kinder (`FeedbackFacts`, B-630) sind das Muster: ein Faktenblock, der als Regelzeilen in den Prompt geht, begrenzt (`MaxNotes`), nach Wirkungsbereich gefiltert (nur beim Bauen für dieses Kind), mit stabiler Reihenfolge.

Offen beim Ausformulieren: nur Fehler der Arbeiten des Kindes im Fach der Unit? Wie weit zurück? Die Rechte des Agenten (Supervisor-Konto nötig, im allgemeinen Modus ohne Kind kein Block). Prompt-Text je `Art` (Schreibweise → "Fallen vermeiden bzw. gezielt üben", Inhalt → "Stoff wiederholen").

## Verlauf

- **2026-12-14** — angelegt im Nachtlauf 3/d aus B-3203 (Spur-Regel: Folgefunde nur als `idee`).
