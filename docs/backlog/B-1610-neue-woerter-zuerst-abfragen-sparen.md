---
tags: [typ/story, status/idee, bereich/training]
aliases: []
status: idee
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-09-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1610 · Klausurstoff zuerst: Plan- und Bündel-Abfragen je Aufruf sparen

`PositionPlayService.NewContentFirstAsync` stellt je Aufruf eine Plan-Abfrage, eine Klassenarbeits-Abfrage und je Fach eine
Bündel-Abfrage (`ClassTestBundlesInWindowAsync`, B-1563); die Tagesübersicht rechnet die Bündel in
`PositionProgressService.PreparationFirstAsync` ein zweites Mal. Kein Fehler, nur Last: bei mehreren Fächern und Positionen
wächst die Zahl der Abfragen je Seitenaufruf. Vor dem Bau messen, ob es spürbar ist.

## Verlauf

- **2026-12-10** — angelegt (Merge-Review der Nachtläufe 2026-12-09, `pugling-reviewer` Fund 5; Spur a).
- **2026-12-11** — gemessen (Nachtlauf a, Wegwerf-Messtest mit `CommandCounter`, nicht eingecheckt): `GET student/children/{id}/today`, je Position 30 fällige Karten über der Kappe von 20. Ohne Arbeit 1 Position **32** Befehle, 3 Positionen **50**; mit Arbeit im Fenster (alle Übungen im Bündel) **37** bzw. **59**. Der Anteil von „Klausurstoff zuerst“ wächst also um **2 Befehle je weiterer Position** (1 Klassenarbeits-, 2 Bündel-Abfragen statt 0) bei einer Grundlast von **9 je Position**; Positionen unter der Kappe fragen gar nicht. Nicht spürbar. **Empfehlung an den Vater: verwerfen** (Aufräumen ohne Nutzen); Status bleibt `idee`, weil Verwerfen eine menschliche Entscheidung ist.
