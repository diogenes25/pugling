---
tags: [typ/story, status/idee, bereich/supervisor, rolle/supervisor]
aliases: []
status: idee
prio: P1
art: Defekt
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-12-10.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1635 · Vater-Startseite steht Sekunden lang auf „Lade…“ (`at-a-glance`)

**Beobachtet** am 2026-12-10 an einer Kopie der echten DB (`kopie-server.sh`, :5201, drei Kinder): Der Block „Heute“ der
Vater-Startseite (`/vater`) zeigt nach dem Login 10–25 s lang nur „Lade…“. Gemessen mit `curl` gegen
`GET supervisor/children/at-a-glance`: warm **4,4–5,2 s**, im Server-Log beim Seitenaufruf neben den anderen
Startseiten-Abfragen **im Mittel 10,6 s** (7 Aufrufe, der erste 24,6 s). Die übrigen Abfragen derselben Seite brauchen warm
unter 0,5 s; `student/children/{id}/today` je Kind 0,13–0,21 s.

Der Vater („was er im UI nicht sieht, gibt es für ihn nicht“) öffnet die Seite am Handy und sieht nichts.

**Vermutete Ursache (ungeprüft):** `ChildrenGlanceService.BuildAsync` rechnet je Kind nacheinander `DutyAsync` (über
`DashboardService.ChildDaysAsync` sieben ganze Tage), `HomeworkAsync` und `ClassTestsAsync` samt
`readiness.ComputeAsync`. Welcher Teil die Zeit frisst, ist nicht gemessen: erst je Teil messen, dann angreifen.

## Verlauf

- **2026-12-10** — angelegt (PM-Sitzung 2026-12-10, Rollengang Vater an der DB-Kopie).
