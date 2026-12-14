---
tags: [typ/story, status/idee, bereich/frontend, bereich/auth, rolle/creator]
aliases: [Lehrer-Konto UI, Klasse anlegen im Frontend]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: B-1760 (Nachtlauf 2/D, 2026-12-14)
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-3300 · Ein Lehrer-Konto legt im Frontend eine Klasse an und sieht den Beitrittscode; der Vater tritt mit dem Code bei

B-1760 liefert nur die API (Entscheidung 5: kein Frontend). Damit ein echter Lehrer und ein echter Vater die Klasse benutzen können, braucht es zwei kleine Flächen: im Creator-Bereich „Meine Klassen" (anlegen, Code zeigen/erneuern, Mitgliederzahl, löschen) und beim Kind des Vaters „Klasse beitreten" (Code + Alias, Liste, Austritt). Ein Lehrer-Konto (nur Creator) braucht dafür einen Eintrag in `NEUTRAL_PREFIXES`/Perspektive des Frontends. Gesehen beim Bauen der Posteingangs-Kasten von B-1546: auch der liegt unter `/vater/exercises`, das ein Lehrer-Konto heute womöglich nicht erreicht – vor dem Ausformulieren am Code prüfen.

## Verlauf

- **2026-12-14** — angelegt im Nachtlauf 2/D als Folge von B-1760 (Spur-Regel: andere Funde nur als `idee`).
