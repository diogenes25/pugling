---
tags: [typ/story, status/idee, bereich/katalog, rolle/creator]
aliases: [Ändern einer gerade gelöschten Zeile]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-a.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1731 · Ein Ändern, dessen Zeile gerade gelöscht wird, endet vermutlich in einem 500

Am Code gelesen beim Bau von [B-1713](B-1713-weitere-pruefen-dann-schreiben-stellen.md) (Spur a, 2026-12-12), nicht
nachgestellt. Andere Form als B-1690/B-1710/B-1713 (dort *verweist* ein Schreiber auf eine gelöschte Zeile und trifft
den Fremdschlüssel): Hier *ändert* ein Schreiber die Zeile selbst. `PATCH textbook-series/{id}`,
`PATCH …/units/{id}` und `PUT …/{typ}/{exerciseId}` lesen ihre Zeile vor jeder Sperre, prüfen und speichern. Läuft das
Löschen derselben Zeile dazwischen, trifft das `UPDATE` null Zeilen; EF wirft `DbUpdateConcurrencyException`, und
ohne Behandlung wird das ein 500 statt eines 404. Gleiche Lage vermutlich bei jedem PATCH auf eine löschbare Zeile –
Umfang vor dem Grillen per `grep` über `FirstOrDefaultAsync` + `SaveChangesAsync` in den Update-Actions bestimmen.

Vor dem Bau nachstellen (Muster `KatalogLoeschenFensterTests` mit `DeleteInWriteWindow`). Zu klären: ein Fix je Action
(Zeile unter der Sperre lesen) oder eine Stelle für alle (`DbUpdateConcurrencyException` aus null betroffenen Zeilen
→ 404 im Exception-Handler). Das Zweite wäre eine Senke, verdeckt aber auch echte Stempel-Konflikte (Wallet,
`concurrency_conflict`), die heute bewusst 409 sind.

## Verlauf

- **2026-12-12** — angelegt in Spur a ([Protokoll](../pm-sitzung-2026-12-12-a.md)), nicht nachgestellt.
