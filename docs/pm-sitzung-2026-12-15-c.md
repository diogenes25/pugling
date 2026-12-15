---
tags: [typ/protokoll, bereich/pm]
---

# Nachtlauf Runde 4, Spur C (Lehrer/Creator/Klausur-Scan/Mathe) – 2026-12-15

Branch `claude/nl-1215-c-lehrer-67a174`. Sonnet 5.5.

## Verlauf

- Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Runde 4 am 2026-12-15 freigegeben).
- B-1761 Teil (i) gebaut: `f9982fdc`, Migration `LehrerAuftrag` (additiv, zwei Tabellen). Rote Probe: Fristprüfung raus → 1 von 4 Tests rot (erwartet „overdue“, gemessen „done“).
- Rollengang im Browser (Wegwerf-DB, Ports 55200/55201): B-3202, B-3203, B-3300 abgenommen; B-3600/B-3601 nur Testlauf (8/8), bleiben `in-arbeit`.

## Entscheidungen

1. **B-1761 wird in (i) Server und (ii) Oberfläche geteilt; heute nur (i).** Begründung: Teilen-Mechanismus für faktisch L, `wo: beides`. Kosten: der Lehrer hat noch keine Oberfläche für Aufträge.
2. **Auftragsstatus als stabile Codes `done|open|overdue|pending`; ein verspätet bestandener Test bleibt `overdue`.** Begründung: Entscheidung 3 der Story („vor der Frist“). Kosten: ein spät fertiges Kind sieht beim Lehrer nie „erledigt“.
3. **Auftrag-Positionen buchen keine Ziel-/Neu-Inhalt-/Bonus-Punkte, aber Wiederholungspunkte laufen weiter** (B-4500). Begründung: der Eingriff in `ScoringService` ist eine eigene Entscheidung. Kosten: AK 2 ist nur teilweise erfüllt.
4. **B-1762 nicht gebaut** (Sohn-Mission und `PositionResponse` sind fremde Fläche; Zuschnitt im Verlauf). **B-641/B-642 bleiben `idee`**: hängen an B-640, einem Beobachtungsurteil des Vaters.
5. **Unit/Fach-FKs des Auftrags kaskadieren** (statt Restrict): ein gelöschtes Katalog-Objekt beendet den Auftrag, die schon erzeugten Positionen bleiben im Plan.

## Bericht

- **Betroffene Bestandstests:** keine rot geworden. Gelaufen: `LehrerKlassenTests`, `SchemaGuardTests`, `ProblemTextGuardTests`, `FreiUebenGateTests`. Die volle Suite nicht gefahren.
- **Vorhergesagte Zähler:** `FullRunTouchedActions` 393→397 (+4 Routen, nachgezogen), `SchemaGuardTests` +6 FK-Zeilen (nachgezogen). Keine neue 409-Meldung.
- **Fünfer-Zähler:** 0 Funde (kein Reviewer-Lauf – Reviewer nicht gefahren, kein Selbst-Check beschriftet außer den Tests).
- **Offen:** B-1761 (ii) gebaut (`KlassenAuftraege.tsx`), ohne Browser-Rollengang, nicht abgenommen; B-1762, B-4500, Mutantenprobe der neuen Join-Tabelle gegen Lesen aus der DB (die Tests lesen `AssignmentPositions` per DB, nicht aus dem Speicher), Migrationsprobe an einer Kopie mit Daten.
