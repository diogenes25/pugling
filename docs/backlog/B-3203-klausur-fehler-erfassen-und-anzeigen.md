---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit, rolle/supervisor]
aliases: []
status: abgenommen
prio: P3
art: Wunsch
groesse: M
wo: beides
migration: ja
vertragsbruch: nein
quelle: docs/backlog/B-684-korrigierte-klausur-einscannen.md (Teilung Nachtlauf 2/C)
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-3203 · Klausur fehler erfassen und anzeigen

Fehler-Teil von [B-684](B-684-korrigierte-klausur-einscannen.md) (Entscheidung 4): `KlassenarbeitFehler` (Freitext, Art, optionaler Übungsverweis) mit CRUD am Klassenarbeits-Endpunkt, Anzeige im Detail der Arbeit neben dem Foto (Web), Aufnahme in das Briefing des Lehrer-Agenten. Hängt an B-3202 für die Foto-Anzeige, die Fehlerliste selbst ist unabhängig.

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) aus B-684; Entscheidungen dort.
- **2026-12-14** — Nachtlauf 3/d (Sonnet), Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten: Backend gebaut — `KlassenarbeitFehler` (Text ≤ 500, `Art` Spelling/Content/Other, optional `exerciseId` + `itemIndex`), `GET/POST/DELETE supervisor/class-tests/{id}/errors`, höchstens 100 je Arbeit, Migration `KlassenarbeitFehler`. Entscheidungen: **kein Bearbeiten** (ein Tippfehler = löschen und neu eintragen; spart ein PATCH mit Klar-Schaltern), die Übungsverknüpfung fällt bei gelöschter Übung auf `null` und der Text bleibt (SetNull). Drei Tests (`KlausurFehlerTests`), rote Proben 2/2. Aufnahme in das Briefing des Lehrer-Agenten: als B-4000 ausgelagert (Agent-Briefing liest heute keine Klassenarbeit).
- **2026-12-15** — Rollengang im Browser (Wegwerf-DB, API 55200, Vite 55201, Runde 4 Spur C, 2026-12-15): Fehler „Akzent vergessen“ eingetragen (erscheint in der Liste), Löschen → „Noch keine Fehler eingetragen.“. Nicht geprüft: Aufnahme ins Briefing des Lehrer-Agenten (Agent-Seite, nicht im Gang). **Abgenommen** für Erfassen/Anzeige/Löschen.
