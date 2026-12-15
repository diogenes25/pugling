---
tags: [typ/story, status/abgenommen, bereich/ki-agent, bereich/klassenarbeit, rolle/creator]
aliases: [Klausurfehler im Briefing]
status: abgenommen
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

## Entscheidungen

1. **Nur Arbeiten dieses Kindes im Fach der Unit, nur `Written`, die letzten 3 nach Datum.** Begründung: geplante Arbeiten tragen keine Fehler, fremde Fächer würden den Prompt verwässern. Kosten: ein Fach ohne geschriebene Arbeit bekommt keinen Block.
2. **Höchstens 15 Fehler je Art** (`MaxMistakes`, Dubletten fallen weg). Kosten: bis zu 30 Zeilen im Prompt statt 15 (Reviewer 🟢, ohne Zählung).
3. **Nur mit Kind (`dressedChild`), nie im allgemeinen Modus** – Kinderdaten gehören nicht in den geteilten Katalog. 403/404 des Supervisor-Zugriffs heißt „keine Fehler“.
4. **`Other` erreicht den Prompt nicht** (Zeitnot, Aufgabe missverstanden sagt nichts über den Stoff); `Spelling` → „Schreibfallen gezielt üben“, `Content` → „Stoff wiederholen“.

## Verlauf (Spur g, 2026-12-15)

- Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Am Code geprüft: Briefing las Klassenarbeiten bisher nicht. Gebaut: `ClassTestFacts` (1a20741a). Tests `ClassTestBriefingTests` 2/2 grün, FeedbackBriefingTests 14/14 weiter grün. Rote Probe: Fach-Filter entfernt → 1 von 1 fällt (`Assert.DoesNotContain`, gefundener Text „OHNE-FACH-FEHLER“). Backend-Reviewer: keine 🔴/🟡, 🟢 Deckel je Art (ohne Zählung). Rollengang-Ersatz: Integrationstest gegen die echte API im TestServer (Agent-Konsole, kein Browser-Gang). **Abgenommen.**
