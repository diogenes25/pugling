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

## Fortsetzung (Auftrag des Koordinators: Rollengänge, B-1762, B-641/B-642, punktfrei klären)

*Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten.*

### Verlauf

- **B-1761 abgenommen.** (i) Server + (ii) Lehrer-Oberfläche (`KlassenAuftraege.tsx`); punktfrei (AK 2) geklärt statt offen gelassen: `PositionPracticeController` bucht für eine Position der Join-Tabelle `AssignmentPosition` nichts (Wiederholungsbasis, Combo/Speed, Claim, Neu-Wort); keine neue Spalte, daher keine zweite Migration. Rote Probe: Prüfung auf `false` → Test „Expected 0, Actual 7“. Mutantenprobe der Join-Tabelle: ohne den Idempotenz-`AnyAsync` fällt `Ohne_Plan_Ausstehend_Und_Materialize_Ist_Idempotent`. Migrationstest an Bestand (`LehrerAuftragMigrationTests`: eine Migration zurück und vor, Plan/Position bleiben, Auftrag + Join speicherbar). Browser-Rollengang auf Wegwerf-DB (API 55200, Vite 55201): Klasse, Auftrag über Fach → Lehrwerk → Unit + Frist, späterer Beitritt zieht nach („1 offen“, „Theo · offen · 0 / 3“). B-4500 damit behoben und abgenommen.
- **B-1762 abgenommen.** Zwei neue Lese-Endpunkte statt Umbau von `PositionResponse`/Mission (Spur E arbeitet an der Fläche): `student/school-assignments`, `supervisor/study-plans/{id}/assignment-marks`; Karte „Von der Schule“ beim Kind (eine Zeile in `SohnHome`), Kennzeichen „vom Lehrer“ im Plan des Vaters; beides im Browser gesehen. Der Filter nach Herkunft (Entscheidung 4) ist nicht gebaut.
- **B-3600/B-3601 abgenommen.** Live gemessen: Info Vater 201 / Kind 403, Modus 7 → 400, Frei für das Kind 409. Offener Punkt von B-3601 → neue Idee B-4501.
- **B-3202/B-3203/B-3300** waren schon im ersten Gang abgenommen (Browser); kein zweiter Lauf nötig.
- **B-641/B-642 nicht gebaut.**

### Entscheidungen (Fortsetzung)

6. **Punktfrei über die Join-Tabelle, nicht über eine Spalte.** Begründung: keine Migration, eine Quelle der Wahrheit (die Join-Tabelle sagt ohnehin, was ein Auftrag ist), und ein später aus dem Auftrag gelöster Plan-Eintrag zahlt wieder normal. Kosten: je Review eine kleine Abfrage mehr (`AnyAsync` auf einen Index).
7. **B-1762 als zwei neue Lese-Endpunkte, nicht als Erweiterung von `PositionResponse`.** Begründung: der positionale Record hat viele Aufrufer, die Mission-Antwort trägt Spur E gerade um. Kosten: zwei Leseaufrufe mehr (Kind-Startseite, Plan-Seite des Vaters).
8. **B-641/B-642 bleiben `idee`** (Entscheidung 2 in den Stories): die Bedingung „Mathe wird angenommen“ ist unbeobachtet, der Bau XL. Kosten: Mathe bleibt Rechen-Drill plus Gleichungs-Typ.

### Bericht

- **Branch** `claude/nl-1215-c-lehrer-67a174`, Commits bis `db35242e`. Nichts gepusht, nichts nach main gemergt.
- **Migration:** nur `LehrerAuftrag` (rein additiv), jetzt auch gegen Bestand geprobt (Migrationstest).
- **Wächter (nachgezogen, aber die volle Suite lief nicht):** `FullRunTouchedActions` 393 → 399 (+6 Routen: 4 Aufträge, 2 Lese-Endpunkte); `SchemaGuardTests` +6 FK-Zeilen; `UnpaginatedArrayGetCount` 41 → 45 (die zuvor **nicht** vorhergesagten vier Listen-GETs). Die Zahl 399 ist aus der Summe der Routen hergeleitet, nicht in einem Volllauf gemessen.
- **Bestehende Tests betroffen:** keiner fiel rot; im Frontend `lesefehler.test.ts` (stumme Abfragen) zwang die Auswahl-Abfragen der Auftragsmaske in `LadenOderAusfall`; `Klassen.test.tsx` mockt jetzt `classAssignments`/`subjects`.
- **Offen:** Herkunftsfilter im Plan (B-1762 Entscheidung 4), B-4501 (Review in Frei, ungeprüft), B-641/B-642, Hörprobe/Handy nicht berührt, ein Volllauf der Suite und ein Review durch `pugling-reviewer`/`frontend-reviewer` stehen aus (Koordinator).

