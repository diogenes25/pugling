---
tags: [typ/story, status/idee, bereich/ki-agent, rolle/creator, rolle/supervisor]
aliases: [Zahlencheck der Zusammenfassung verwirft das Datum]
status: idee
prio: P3
art: Defekt
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-d.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1431 · Der Zahlencheck der Tageszusammenfassung verwirft das Datum, das er dem Modell selbst zeigt

## User Story

Als **Vater** möchte ich, dass ein Satz wie „Am 27.11.2026 hat er …“ die Zusammenfassung nicht scheitern lässt, damit der nächtliche Lauf nicht
an einer Formalie leer ausgeht.

## Ist-Stand am Code

Gefunden vom `pugling-reviewer` im Nachtlauf d vom 2026-12-03 (B-739, 🟡), **nicht behoben** – der Lauf endete am Fünfer-Zähler.

- `backend/Pugling.Agent.Creator/DaySummaryWriter.cs`: `Facts` beginnt mit `Tagesauswertung vom {day:dd.MM.yyyy}`, `AllowedNumbers` erlaubt aber
  nur `day.Day`. Monat (11) und Jahr (2026) gelten als erfundene Zahlen; eine zweite Nennung nach der Reparatur-Runde endet mit Exit 1, nichts
  gespeichert. Mit kleinen lokalen Modellen wahrscheinlich.
- Daneben (🟢, gleiche Stelle): `int.Parse` auf einer Ziffernfolge mit 10+ Stellen wirft `OverflowException` statt eines Regelverstoßes.

## Die echte Lücke

`day.Month`/`day.Year` erlauben oder das Datum ohne Ziffern zeigen; `int.TryParse` und eine nicht lesbare Zahl als Verstoß. Ein Fall in den
Agenten-Tests (`ZusammenfassungTests`) mit Datum im Entwurf.
