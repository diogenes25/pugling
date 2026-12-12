---
tags: [typ/story, status/idee, bereich/frontend, rolle/student]
aliases: [Runde erneut starten]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: frontend
migration: ""
vertragsbruch: ""
quelle: docs/backlog/B-1774-runden-bildschirm-fehlerzustand-von-hand.md
unverifiziert: true
grund: ""
ersetzt_durch: []
wartet_auf: "Vater: Entscheidung, ob nach einem gescheiterten Start ein „Erneut versuchen“ erscheint"
---

# B-1790 · Nach einem gescheiterten Start von Probe oder Mischrunde „Erneut versuchen“ anbieten

Scheitert der Start einer Probeklausur (`SohnProbe.tsx`) oder Mischrunde (`SohnMischrunde.tsx`) – Netz weg, Server kurz
nicht erreichbar –, zeigt die Seite nur den Fehlerkasten und „Zur Startseite“. Ein „Erneut versuchen“ an Ort und Stelle
spart dem Kind den Umweg über Karte bzw. Bonus-Training. Abgespalten aus B-1774 (Nachtlauf b, 2026-12-12), weil es eine
neue Fähigkeit ist und keine Aufräumarbeit.

**Gebrauchte Entscheidung (Vater):** Soll der Knopf erscheinen, und wenn ja bei jedem Start-Fehler oder nur bei
Netz-/Serverfehlern (nicht bei `no_checkable_content`, `class_test_not_upcoming`, gesperrtem Bonus-Training, wo ein
neuer Versuch dasselbe sagt)?

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)) aus B-1774; angehalten (Wunsch,
  Freigabe 1).
