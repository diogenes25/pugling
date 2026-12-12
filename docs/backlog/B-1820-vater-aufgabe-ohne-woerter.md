---
tags: [typ/story, status/idee, bereich/lehrplan, bereich/training, rolle/supervisor]
aliases: [Vater-Aufgabe ohne Wörter]
status: idee
prio: P2
art: Frage
wo: backend
migration: nein
vertragsbruch: nein
quelle: B-1204
grund: ""
ersetzt_durch: []
---

# B-1820 · Darf der Vater eine Position ohne Wörter dazulegen?

Fund aus dem Review von [B-1204](B-1204-vater-legt-eine-tagesaufgabe-dazu.md) (Nachtlauf e, 2026-12-13), nicht entschieden.

## Frage

B-1204 Entscheidung 6 und AK 4 sagen: eine Vater-Aufgabe ohne fällige Wiederholungen **und** ohne neue Wörter wird mit
`409 task_has_nothing_to_do` abgelehnt; die Kostenzeile bestätigt „an einem Tag mit ausgeschöpftem Budget lassen sich nur
Positionen mit fälligen Wiederholungen dazulegen“. So ist es gebaut (`DailyPlanRules.AddedTask`).

Folge, die die Entscheidung nicht ausspricht: **Positionen ohne Wortbegriff** – Lückentext, Rechnen, Satzbau, alles ohne
Einführungsstufe (`DailyPlanner.CandidatesAsync`, `NewAvailable = 0`) – haben nie Wiederholungen oder neue Wörter und sind darum
**nie** dazulegbar. Ebenso eine Vokabel-Position, deren Wörter alle bekannt und heute nicht fällig sind. Der Planer selbst gibt
solchen Positionen durchaus Aufgaben (Boden, „am letzten Lerntag offen“); er schließt nur die *kalte* Position aus (B-1102).

Gebraucht wird vom Vater: Soll für Positionen ohne Wortbegriff (und für bekannte, nicht fällige Vokabeln) die Regel des Planers
gelten – abgelehnt wird nur, wer nichts *spielen* kann (kalt) –, oder bleibt es bei der wörtlichen Fassung?

## Verlauf

- **2026-12-13** — angelegt aus dem `pugling-reviewer`-Fund 🟡 zu B-1204 (Nachtlauf e). Nicht behoben, weil AK 4 und die
  Kostenzeile von Entscheidung 6 die wörtliche Fassung tragen (Freigabe 8: nicht selbst entscheiden).
