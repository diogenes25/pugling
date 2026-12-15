---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/auth, rolle/creator]
aliases: [Lehrer-Konto UI, Klasse anlegen im Frontend]
status: abgenommen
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
- **2026-12-14** — Nachtlauf 3/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: gebaut. Am Code nachgeprüft: ein Lehrer-Konto (`perspectivesFor("Creator")`) sieht nur die Perspektive Erstellen – `/vater/exercises` (Posteingang aus B-1546) ist also erreichbar; `NEUTRAL_PREFIXES` brauchte keinen Eintrag, weil die neue Seite `/vater/klassen` als Eintrag in „Erstellen" steht. Fläche 1: `VaterKlassen` (anlegen, Code zeigen, neuer Code und Löschen je mit Rückfrage, Mitgliederzahl). Fläche 2: `KlassenBeitritt` im Reiter „Schule" des Kindes (Code + Alias, Liste, Austritt). Vier Vitest-Fälle. **Nicht `abgenommen`:** kein Rollengang im Browser, kein E2E.
- **2026-12-15** — Rollengang im Browser (Wegwerf-DB, API 55200, Vite 55201, Runde 4 Spur C, 2026-12-15): Lehrer-Konto (nur Creator) öffnet `/vater/klassen`, legt „7b Gang“ an, Code erscheint; Vater tritt beim Kind im Reiter „Schule“ mit schlampig getipptem Code („q5uu aqux“) und Alias bei → „7b Gang (Gang Lehrerin) · der Lehrer sieht „Theo““ mit „Austreten“. Nicht im Browser geprüft: Neuer Code, Löschen, Austreten (Komponententest `Klassen.test.tsx`). **Abgenommen**.
