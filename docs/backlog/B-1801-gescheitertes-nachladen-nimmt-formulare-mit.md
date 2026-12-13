---
tags: [typ/story, status/idee, bereich/frontend, rolle/vater]
aliases: [Formulare weg nach gescheitertem Nachladen]
status: idee
prio: P3
art: Frage
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Vater"
---

# B-1801 · Scheitert ein Nachladen, verschwinden Formulare und Zeilen hinter dem Kasten

Aus dem Grillen von [B-1745](B-1745-fruehe-rueckgabe-kasten-faellt-bei-wiederholung.md) (Entscheidung 2) und
[B-1744](B-1744-listenausfall-mit-platzhalter-daneben.md) (Entscheidung 1). Die Hausregel aus
[B-369](B-369-lesefehler-in-ternaer-form.md) Entscheidung 5 lässt einen Ausfall den Inhalt **ersetzen**, auch wenn schon Daten
geladen waren. In `VaterKind.tsx:66-71` sagt der Kommentar dagegen, ein Nachladen nach dem Speichern dürfe die Formulare nicht
aus dem DOM nehmen (B-184) – genau das tut ein **gescheitertes** Nachladen. Ebenso verlieren offene Zeilen-Editoren
(`InterestTagAdmin`, `PublisherAdmin`, `SeriesRow`/`UnitPanel` in `VaterLehrwerke`, `AssetRow` in `VaterMedia`) ihren Zustand.

**Frage an den Vater:** Soll ein gescheitertes Nachladen über geladenen Daten den Kasten **über** die stehenbleibende Fläche
setzen (Formulare behalten ihren Zustand, die Daten sind womöglich veraltet) – oder bleibt es beim Ersetzen (eindeutig, aber
Eingaben gehen verloren)? Kosten der ersten Variante: je frühe Rückgabe ein zweiter Kasten in jedem späteren `return`.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)); `art: Frage`, darum nicht gegrillt (Freigabe 1).
