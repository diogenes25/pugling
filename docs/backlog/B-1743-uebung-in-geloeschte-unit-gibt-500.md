---
tags: [typ/story, status/idee, bereich/backend, rolle/vater]
aliases: [Übung in gelöschte Unit anlegen gibt 500]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: [B-1710]
wartet_auf: ""
---

# B-1743 · Übung in eine gerade gelöschte Unit anlegen → 500

Fund der Nachschau im Nachtlauf Spur b vom 2026-12-12 (`pugling-reviewer`, 🟢, nicht nachgebaut). Das Anlegen einer Übung in
`ExerciseControllerBase` nimmt die Sperre nur mit Bauziel (`:465`); `WeakWordReviewService` liest die Unit bei `:78`, öffnet seine
Transaktion erst bei `:106`. Beide können in eine eben gelöschte Unit einfügen → FK-Fehler, 500. Selten (derselbe Creator oder
eine handverlesene Förderübung), darum 🟢.

## Verlauf

- **2026-12-12** — angelegt aus der Nachschau von B-1710 im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md)); Backend, außerhalb des Reviers dieser
  Spur, darum nicht gebaut.
