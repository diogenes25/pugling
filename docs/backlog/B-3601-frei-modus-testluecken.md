---
tags: [typ/story, status/abgenommen, bereich/test, rolle/student]
aliases: [Testlücken freies Üben]
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-14-merge2.md
unverifiziert: false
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
- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Tests (1)–(6) gebaut in `FreiUebenGateTests`;
  rote Proben: Info-Gate raus 403→201, Modus-Prüfung raus 400→201, Minuten-Filter raus erwartet 0, gemessen 1. Fremdes Kind ist 403 (nicht 404, wie die Story vermutete).
  Das 🟢 „Frei zählt als angefasst" ist im Strike-Dienst gefiltert (ohne eigenen Test), in der Tagesauswertung nur kommentiert.
  Offen: `Review` in Frei auf nicht getippten Stufen (204 ohne Lösung) – nicht angefasst.
- **2026-12-15** — Runde 4 Spur C: `FreiUebenGateTests` 8/8 grün; kein UI. Bleibt `in-arbeit` (offener Punkt „Review in Frei auf nicht getippten Stufen“ ungeklärt).
- **2026-12-15** — Abnahme (Runde 4 Spur C): Tests (1)–(6) in `FreiUebenGateTests` 8/8 grün, Info-/Frei-Gate zusätzlich live gemessen (siehe B-3600). Der offene Punkt „Review in Frei auf nicht getippten Stufen“ ist keine Testlücke, sondern ein möglicher Defekt und steht jetzt als [B-4501](B-4501-review-in-frei-auf-nicht-getippten-stufen.md). Abgenommen.
