---
tags: [typ/story, status/idee, bereich/test, rolle/student]
aliases: [Testlücken freies Üben]
status: idee
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-14-merge2.md
unverifiziert: true
grund: ""
ersetzt_durch: []
---

# B-3601 · Das freie Üben (B-821) hat Testlücken bei Rolle, Nacharbeit, nicht eingeführten Karten und Metrik

Review zu B-821: in `PositionPlayModesTests` fehlen (1) Nacharbeits-Position → 409 für das Kind, (2) Supervisor darf trotz
Fälligem starten, (3) eine nicht eingeführte Karte kommt nicht vor, (4) fremdes Kind → 404 und inaktiver Plan →
`plan_inactive`, (5) `MetricsService` `MinutesPracticed` ohne Frei-Sitzung, (6) Wallet/Leitner/Münzen nach Frei
ausdrücklich unverändert (bisher nur `ReviewEvents` leer). Dazu zwei 🟢: Frei-Sitzungen zählen in `DailyEvaluationService`
und `DailyTaskStrikeService` als „angefasst" (kurzer Kommentar oder Filter), und auf nicht getippten Stufen liefert `Review`
in Frei 204 ohne die versprochene Lösung (`FreelyShowable` prüfen).

## Verlauf

- **2026-12-14** — angelegt im Merge-Review von B-821.
