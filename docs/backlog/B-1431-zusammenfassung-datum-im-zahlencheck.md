---
tags: [typ/story, status/abgenommen, bereich/ki-agent, rolle/creator, rolle/supervisor]
aliases: [Zahlencheck der Zusammenfassung verwirft das Datum]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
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

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Defekt`):

1. **Monat und Jahr des Tages sind erlaubte Zahlen**, wie schon der Tag selbst: der Agent zeigt dem Modell das Datum, also darf es stehen.
   Verworfen: das Datum ohne Ziffern zeigen (das Modell schriebe es trotzdem).
2. **Eine Ziffernfolge, die kein `int` ist, ist ein Regelverstoß**, keine Ausnahme (`int.TryParse`).

## Akzeptanzkriterien

1. „Am 27.11.2026 …“ besteht den Zahlencheck für den 27.11.2026. *Rot, wenn* Monat oder Jahr fehlen.
2. Eine Zahl mit 12 Stellen ergibt einen Verstoß statt einer Ausnahme. *Rot, wenn* `int.Parse` zurückkehrt.
3. Eine erfundene Zahl bleibt ein Verstoß (Bestand, B-739). *Absichtserklärung* – hält schon `Erfundene_Zahl_geht_in_die_Reparatur_Runde`.

## Verlauf

- **2026-12-02** — angelegt im Nachtlauf d (Reviewer-Fund zu B-739); `idee` → `in-arbeit` in Sprint 2 von Nachtlauf d (autonom gegrillt
  und geschätzt nach Freigabe 1, XS, keine Migration).
- **2026-12-02** — `in-arbeit` → `abgenommen` (Nachtlauf d, Sprint 2). Rote Probe vor dem Fix: `Zahlencheck_laesst_das_Datum_zu_und_wirft_nie`
  fiel an Zeile 407 (erwartet keine Verstöße für „27.11.2026“, gemessen Verstöße für 11 und 2026). Fix: Monat und Jahr erlaubt, `int.TryParse`.
  Mutanten M22 (Monat/Jahr weg) und M23 (zurück auf `int.Parse` → `OverflowException`) rot.
