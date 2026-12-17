# Sitzung 2026-12-16b, Spur c: Schule / WebUntis / Stundenplan

Branch `claude/nachtlauf-1216b-c-schule-e8a64a`, Ports 5430 (API, Wegwerf-DB `pugling_c.db`) und 5431 (Vite). Rolle: Vater;
Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten.

## Entscheidungen

1. **B-1446 wird als Rückfallweg abgenommen, nicht verworfen.** Der Vater sagte am 2026-12-16, WebUntis biete bei ihnen
   keinen iCal-Export. Begründung: fertig, getestet, ein Kalender-Export lässt sich aus jedem Kalenderprogramm machen, und
   falls B-1445 an der Schule nicht trägt, ist es der einzige Weg ohne Handarbeit. Kosten: nur der Standard ist belegt, kein
   echter Export; ohne Nutzung in einem Jahr ist der Parser Totlast.
2. **B-1445 bleibt `in-arbeit`, aber mit enger `wartet_auf`** (nur die Probe am echten Endpunkt). Begründung: die
   Akzeptanzkriterien sind belegt; der Rest ist Risiko 1 der Schätzung und braucht echten Zugang, den dieser Lauf nicht hat.
   Kosten: die Story bleibt offen, bis der Datenlauf gelaufen ist.
3. **B-1447 wird abgenommen** – Rollengang gefahren, keine offene Bedingung.
4. **B-1444: nichts zu bauen.** Der Code ist komplett; offen ist allein der Datenschritt am Heimnetz.

## Klick-Rollengang (Browser-Pane, Wegwerf-Instanz)

Seed über die API (Fächer Englisch/Mathe/Latein, Buch mit Unit, Schulzugang auf `nessa.localhost`), WebUntis-Zeile per
SQLite (Quelle `WebUntis`, Thema). `WebUntis:AllowedHostSuffix=localhost` – kein Aufruf verlässt den Rechner.

| Schritt | Ergebnis |
|---|---|
| Vater-Web → Kind → Schule → Stundenplan | Einträge mit „· WebUntis · Thema“, Block „Morgen in der Schule (17.12.2026)“: Latein (Schule), Englisch (Buch), Mathe (kein Thema) |
| „Aus WebUntis übernehmen“ | 502, Meldung „…nicht erreichbar. Später noch einmal abrufen.“ – **Befund:** stand unter der Wochenliste, außerhalb des Bildschirms |
| „Aus Datei (.ics) übernehmen“ (erfundene Datei) | „2 Einträge. Ohne passendes Fach ausgelassen: Kunst.“, Einträge mit „· Datei“, Handeintrag und WebUntis-Zeile bleiben |
| Sohn-App, Startseite | Karte „Morgen in der Schule“ mit Fach-Chips und Themen |

Fix: Meldung direkt unter die Import-Knöpfe (`ChildCarePanels.tsx`). Test `meldet das Ergebnis direkt unter den
Import-Knöpfen, vor der Wochenliste`; rote Probe (Banner zurück ans Ende): 1 von 10 Fällen fällt, danach 10/10 grün.
Vitest `src/vater` 929 grün, `tsc -b` sauber.

Nicht geprüft: der Erfolgspfad des WebUntis-Knopfs im Browser (braucht eine HTTPS-Attrappe auf Port 443; Vitest und
`SchoolTimetableTests` decken ihn), Layout am Handy.

## Ernte

- B-3500 Stundenplan sortiert „10. Stunde“ vor „3. Stunde“ (Review-Rest B-1447).
- B-3501 falsche Schüler-Id (`-8509`) meldet „später erneut“ statt eines eigenen Texts (Review-Rest B-1445).

## Vorhersagen für den Koordinator

Keine neue Route, keine Migration, keine Backend-Änderung → `EndpointCoverageGuard` unberührt. Betroffene Bestandstests:
`stundenplanImport.test.tsx` (ein Fall neu). Der Rest der Spur ist reiner Backlog-/Doku-Stand.
