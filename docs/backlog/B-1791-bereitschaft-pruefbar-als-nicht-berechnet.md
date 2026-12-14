---
tags: [typ/story, status/abgenommen, bereich/klassenarbeit]
aliases: [hasCheckableCards nicht berechnet]
status: abgenommen
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-13-b.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1791 · Der geteilte Bereitschafts-Dienst liefert `HasCheckableCards: false`, obwohl er es nicht berechnet

Seit B-1754 trägt `ClassTestReadinessResponse` das Feld `HasCheckableCards`. Gefüllt wird es nur vom Kind-Endpunkt
(`ChildClassTestsController.Readiness`); `ClassTestReadinessService.ComputeAsync` setzt es auf `false`, und der Vater-Blick
(`ChildrenGlanceService`) liest es nicht. Für einen künftigen Leser von `ComputeAsync` hieße `false` „nichts abzufragen“,
gemeint ist „nicht berechnet“. Ein `bool?` (null = nicht berechnet) oder ein eigener Rückgabetyp des Dienstes machte das
ehrlich. Heute ohne Wirkung; 🟢-Hinweis aus dem Backend-Review von Sprint 220 (Nachtlauf b), bewusst nicht mitgenommen,
weil er die Vertragsform ändert und das Sprint-Ziel ohne ihn gilt.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)), Review-Fund 3 zu B-1754.
- **2026-12-14** — Nachtlauf b: gebaut (`ClassTestReadiness` ohne Flag, `ToResponse` am Kind-Endpunkt), Verhalten unverändert, Suite grün, Reviewer ohne Fund. Commit 55f1a77e. **abgenommen**.
