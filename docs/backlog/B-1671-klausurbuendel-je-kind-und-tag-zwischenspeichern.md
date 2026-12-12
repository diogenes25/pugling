---
tags: [typ/story, status/verworfen, bereich/training, rolle/student]
aliases: []
status: verworfen
prio: P3
art: Aufräumen
groesse: ""
wo: backend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
grund: >
  Gemessen im Nachtlauf a vom 2026-12-11: je Abruf der Tagesansicht höchstens 15 von 220 Datenbank-Befehlen auf den
  Klassenarbeits-Tabellen, je etwa 0 ms – kein spürbarer Gewinn. Vom Nutzer am 2026-12-12 verworfen.
ersetzt_durch: []
wartet_auf: ""
---

# B-1671 · Klausur-Bündel je Kind und Tag im Request zwischenspeichern

Abgetrennt aus [B-1570](B-1570-friedrich-sprint-restpunkte-aus-den-reviews.md) (Punkt 1), weil es im Nachtlauf vom
2026-12-10 im Revier der Spur b (Robustheit Lernen/Plan) lag.

`PositionPlayService.NewContentFirstAsync` läuft in `DueItemIndicesAsync` je Position mit wirksamer Kappe und stellt dabei je
2–3 Abfragen (`ClassTestBundlesInWindowAsync`); das läuft in jedem `ComputeChildDayAsync` (Truhe, Bonus, Heute, Queue).
Vorschlag aus dem Review: die Bündel je (Kind, Tag) im Request zwischenspeichern. Erst messen, ob es spürbar ist.

## User Story

Als Entwickler möchte ich, dass die Tagesansicht die Klausur-Bündel eines Kindes nicht je Position neu liest, damit die
Ansicht schnell bleibt, wenn ein Kind viele Positionen an der Tageskappe hat.

## Ist-Stand am Code

- `PositionPlayService.DueItemIndicesAsync` (`PositionPlayService.cs:656-661` auf `1c6f01fe`) ruft
  `NewContentFirstAsync` nur, wo die Tageskappe (20, `:27`) schneidet; der Aufruf kostet eine Plan-Abfrage, eine
  Abfrage der Arbeiten und je Fach mit Arbeit im Fenster zwei Bündel-Abfragen (`:792-826`, `ClassTestBundle.cs:15-25`).
- `PositionPlayService` ist `Scoped` (`Program.cs:228`); ein Zwischenspeicher je Request wäre ein Feld.

## Die echte Lücke

Gemessen an der Kopie der echten DB (`:5201`, Stand `main` `1c6f01fe` + B-1650, 2026-12-11, EF-Befehlslog
`Microsoft.EntityFrameworkCore.Database.Command`), je `GET student/children/{id}/today` nach dem Aufwärmen:

| Kind | Positionen (an der Kappe) | Arbeit im Fenster | Befehle gesamt | davon auf `Klassenarbeit*`/`KlassenarbeitTags` | Antwort |
|---|---|---|---|---|---|
| 1 | 38 (4) | nein | 116 | 5 | 105–190 ms |
| 3 | 84 (7) | ja (16.12.) | 220 | 15 | 83–295 ms |
| 4 | 49 (4) | nein | 138 | 3 | 68–232 ms |

Die Bündel-Abfragen sind höchstens 15 von 220 Befehlen, jeder im Log mit 0–1 ms. **Nicht spürbar.** Ein Zwischenspeicher
brächte dagegen eine neue Pflicht (nicht am Code geprüft, nur benannt): jeder Request, der eine Arbeit oder ihr Bündel
ändert und danach den Tag rechnet (Klassenarbeits-PATCH → Abgleich), müsste den Speicher verwerfen, sonst liest er ein
veraltetes Bündel.

## Entscheidungen

Autonom gegrillt (Freigabe 1, `art: Aufräumen`).

1. **Nicht bauen.** Begründung: die Messung oben; der Gewinn liegt unter der Streuung der Antwortzeit, das Risiko eines
   veralteten Bündels nicht. Kosten: steigt die Zahl der Positionen an der Kappe stark (etwa ein Schuljahr Vokabeln je
   Fach), wäre neu zu messen. **Empfehlung: verwerfen** – die Stufe `verworfen` setzt der Vater.

## Akzeptanzkriterien

Keine – die Story wird nicht gebaut.

## Verlauf

- **2026-12-10** — abgetrennt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)).
- **2026-12-11** — Nachtlauf a ([Protokoll](../pm-sitzung-2026-12-11-a.md)): am Code geprüft und an der Kopie gemessen
  (Tabelle oben), autonom gegrillt: nicht bauen. `wartet_auf` Vater für `verworfen`.
- **2026-12-12** — **verworfen** auf Entscheidung des Nutzers („gemäß deiner Empfehlung“, Merge der Nachtläufe
  2026-12-11, [Protokoll](../pm-sitzung-2026-12-11-merge.md)).
