---
tags: [typ/story, status/geschaetzt, bereich/klassenarbeit]
aliases: [Probe-Test ohne Leiter]
status: geschaetzt
prio: P3
art: Aufräumen
groesse: XS
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-merge.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1770 · Der Test „Probe bucht nichts“ sieht die Auszeichnungs-Leiter nicht

`ProbeKlausurTests.Probe_Bucht_Nichts_Und_Beruehrt_Keinen_Lernstand` prüft Ledger, `ItemProgress`, `ReviewEvents` und `PositionItemProgress`, aber nicht `LadderAwards` – Spur c entstand vor der Leiter aus [B-221](B-221-level-leiter-fuer-auszeichnungen.md). Ein bloßes `Assert.False(LadderAwards.Any(…))` könnte nie fallen: ein frisches Kind steht überall auf 0. Tragend wird der Fall erst, wenn das Kind vorher auf einer Zählkennzahl mindestens 5 hat (etwa fünf bestandene Tests) und die Probe die Leiter trotzdem leer lässt; rot macht ihn ein Gamification-Aufruf im Abgeben.

## User Story

Als Entwickler möchte ich, dass der Test „Probe bucht nichts“ auch die Auszeichnungs-Leiter abdeckt, damit ein künftiger
Gamification-Aufruf im Probe-Pfad (etwa „nach der Abgabe auswerten“) rot wird, statt dem Kind Leiterstufen aus einer
Prognose-Runde zu buchen.

## Ist-Stand am Code

- `ProbeKlausurTests.cs:268–282` prüft vier Tabellen, nicht `LadderAwards`.
- Die Leiter bucht an Schreibnähten über `GamificationService.EvaluateAndAwardAsync` → `AwardLadderAsync`
  (`GamificationService.cs:75`, `:97–124`): jede erreichte, noch nicht gebuchte Stufe einer Zählkennzahl.
- `ProbeService.SubmitAsync` ruft keine Gamification (`ProbeService.cs:159–210`) – heute richtig.
- Vorbild für einen erreichten, ungebuchten Stand: `AuszeichnungsLeiterTests.NewChildWithWaveAsync` (`:21–46`) legt
  einen Turm-Lauf mit Welle ≥ 5 an; die Leiter zeigt die Stufe, gebucht wird sie erst an der nächsten Naht.

## Die echte Lücke

Wie in der Notiz; ein Kind mit fünf bestandenen Tests ist teuer aufzubauen – ein Turm-Lauf mit Welle ≥ 5 erreicht
dieselbe Lage (Zählkennzahl `TowerBestWave` gehört zu `CountMetrics`) mit einer Zeile.

## Offene Punkte

1. ~~Wie wird die Zusicherung tragend?~~ → Entscheidung 1.

## Entscheidungen

1. **Vorbedingung im Test sichtbar machen:** das Probe-Kind bekommt vorher einen beendeten Turm-Lauf mit Welle 27
   (Stufen 5/10/25 erreicht, ungebucht). Nach der Probe ist `LadderAwards` leer; danach ruft der Test selbst
   `EvaluateAndAwardAsync` und sieht drei Zeilen – der Beweis, dass die leere Leiter nicht am Aufbau liegt. Kosten: der
   Test hängt an der Leiter-Schwelle 5; sinkt sie nie unter 27, bleibt er gültig.

## Akzeptanzkriterien

1. Die Probe lässt die Leiter eines Kindes mit erreichter, ungebuchter Stufe leer; dieselbe Auswertung, die eine
   Schreibnaht ausführt, bucht danach Stufen (Kontrollzeile im Test).
2. Ein Aufruf von `EvaluateAndAwardAsync` in `SubmitAsync` macht den Test rot (Mutante).

## Schätzung

**Größe: XS** — ein Testfall. Kein Produktionscode. Testweg: `ProbeKlausurTests`, Mutante in `SubmitAsync`.

## Verlauf

- **2026-12-12** — angelegt im Review des Merges der Nachtläufe a–d ([Protokoll](../pm-sitzung-2026-12-12-merge.md)), nur am Code gelesen.
- **2026-12-12** — Nachtlauf b ([Protokoll](../pm-sitzung-2026-12-13-b.md)): ausformuliert gegen den Code, autonom
  gegrillt (Aufräumen, Freigabe 1), Entscheidung 1; geschätzt XS.
