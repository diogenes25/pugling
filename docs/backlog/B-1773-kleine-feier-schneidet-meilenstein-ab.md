---
tags: [typ/story, status/idee, bereich/gamification, rolle/student]
aliases: [Feier schneidet Meilenstein ab]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1773 · Eine kleine Feier schneidet einen laufenden Meilenstein ab

`Celebration.tsx` (~Z. 59–64, 97–108): Nur Meilenstein-nach-Meilenstein wird gereiht (B-221); `small` und `encourage` rufen `show()` direkt. Ein Abzeichen oder eine Leiterstufe, die gerade gefeiert wird und schon als gesehen markiert ist, verschwindet dann für immer – etwa wenn das Kind innerhalb von ~2,5 s von „Erfolge“ zum Üben wechselt und richtig antwortet. Kleines Fenster. Vorschlag: einen unterbrochenen Meilenstein vorn wieder einreihen.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
