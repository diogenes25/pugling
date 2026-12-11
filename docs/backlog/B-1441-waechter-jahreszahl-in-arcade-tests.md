---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/test, rolle/student]
aliases: [Jahreszahl-Wächter für Arcade-Tests]
status: abgenommen
nachgeschaut: 2026-12-11
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: "Retro-Vorschlag Nachtlauf b 2026-12-03, Sprint 3 (B-1417)"
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1441 · Ein Wächter gegen Jahreszahlen als Literal in Arcade-Komponententests

Aus der Retro von Nachtlauf b (Sprint 3): Vier Komponententests prüften ein Datum mit Jahr als Literal
(„16.11.2026“) bei echter Uhr. Sie fielen durch die gewollte Formatänderung von B-1417 und wären am 1.1.2027 ohnehin
gekippt. Gelandet ist am 2026-12-02 nur Freigabe 13 in `docs/nachtlauf.md`; ein Tor wird nach der Regel „Neue Regel
scharf stellen? Erst messen“ nicht ungeprüft eingeführt.

## User Story

Als **Entwickler** möchte ich, dass ein Arcade-Komponententest kein angezeigtes Datum mit Jahr gegen die echte Uhr prüft,
**damit** die Suite nicht am Jahreswechsel oder an einer gewollten Formatänderung kippt, ohne dass sich Verhalten geändert hat.

## Ist-Stand am Code (gemessen 2026-12-10, Basis `f7c5b5b9`)

- `arcadeDatum` (`src/lib/datum.ts`) lässt das Jahr weg, wenn es dem Jahr von „heute" entspricht (B-1417); „heute" ist
  ohne Argument die echte Uhr. Benutzt nur unter `src/sohn/` und in `src/lib/datum.test.ts`.
- `src/sohn/**/*.test.ts(x)`: 18 Dateien enthalten eine Jahreszahl, **keine** setzt eine feste Uhr (`vi.setSystemTime`).
  Fast alle sind Eingabedaten (ISO, `dueBy: "2026-11-22"`).
- Jahreszahlen **in einer Erwartung**: 8 Zeilen, alle ISO oder mit festem „heute" als Argument (`HausaufgabenKarte.test.tsx:54`,
  `MyObjectives.test.tsx:226` `not.toContain("2026-11-20")`, `Warteschlange.test.tsx:271–280` mit `TAG`,
  `notenstufe.test.ts:46/48` mit `heute`). **Keine** prüft ein angezeigtes Datum `T.M.JJJJ` oder `M/T/JJJJ`.
- Die vier Fälle vor B-1417 (`git show e2d2663d`): `getByText(/1\.8\.2026/)`, `getByText(/8\/1\/2026/)` (HistoryTab),
  `toContain("28.11.2026")` (KlassenarbeitKarte), `toContain("Nächste Fälligkeit: 16.11.2026")` (Lektion),
  `toContain("20.11.2026")` (MyObjectives).
- Das Vater-Web formatiert immer mit Jahr (`formatDate`), seine Tests (`blick.test.ts`, `ChildrenTimeline.test.tsx`) sind
  uhrunabhängig – darum nicht im Geltungsbereich.

## Die echte Lücke

Nichts hält ein neues `toContain("3.2.2027")` in einem Arcade-Test auf; es ist bis Silvester grün.

## Akzeptanzkriterien

1. Ein Vitest-Wächter meldet in `src/sohn/**/*.test.ts(x)` jede Zeile, die ein angezeigtes Datum mit vierstelligem Jahr
   enthält – `T.M.JJJJ` oder `M/T/JJJJ`, auch regex-escaped (`1\.8\.2026`, `8\/1\/2026`) –, sofern die Datei keine feste
   Uhr setzt (`vi.setSystemTime(`).
2. ISO-Daten (`2026-11-20`) werden nicht gemeldet: sie sind Eingaben oder Rohwerte, keine Anzeige.
3. Meldung mit Datei, Zeile und Ausweg (Tag ohne Jahr prüfen, `vi.setSystemTime`, oder `arcadeDatum` mit festem „heute").
4. Ausnahmeliste mit Grund je Eintrag; heute leer.
5. Rote Probe: die fünf Zeilen vor B-1417 werden gemeldet.

## Entscheidungen (autonom gegrillt, Freigabe 1 – `art: Aufräumen`)

1. **Scharf stellen: ja**, 0 Treffer heute, 5 von 5 historischen Formen gefangen. *Kosten:* ein weiterer Quelltext-Wächter.
2. **Gemeldet wird jede Zeile, nicht nur Erwartungen.** *Begründung:* die Erwartung steht oft eine Zeile unter dem
   `expect(` (`.toEqual(…)`), und ein angezeigtes Datum mit Jahr hat in Arcade-Eingabedaten nichts zu suchen (die API
   liefert ISO). *Kosten:* ein Kommentar mit Beispieldatum wird gemeldet – Kommentare werden darum vorher entfernt.
3. **Feste Uhr wird an `vi.setSystemTime(` erkannt, je Datei.** *Begründung:* das ist der einzige Weg, die Uhr von
   `arcadeDatum` ohne Argument festzulegen; feiner (je `it`) bräuchte einen Parser. *Kosten:* eine Datei mit fester Uhr in
   nur einem Block darf überall Jahre prüfen – hingenommen.
4. **Geltungsbereich nur `src/sohn/`** – nur dort wirkt das Weglassen des Jahres.

## Schätzung

- `groesse: S`, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Risiken:** Fehlalarm durch Versionsnummern o. Ä. im Muster `1.2.2026` – heute keine.
- **Angriffsplan:** in denselben Wächter `src/sohn/arcadeA11y.test.ts`? Nein – eigene Datei `src/sohn/jahreszahl.test.ts`,
  weil das Thema ein anderes ist (Testhygiene statt A11y). Einheitsfälle aus den historischen Zeilen, dann Lauf über den Baum.
- **Testweg:** Vitest; Mutante: eine Arcade-Testzeile mit `"16.11.2026"`, Mutante am Erkenner (setSystemTime-Ausnahme).

## Verlauf

- **2026-12-02** — angelegt (Orchestrierung, Merge der Nachtläufe 2026-12-03): Retro-Vorschlag aus Spur b, Freigabe 13
  gelandet, Tor zurückgestellt, bis die Zählung vorliegt.
- **2026-12-10** — Nachtlauf d: gemessen (s. Ist-Stand), ausformuliert, autonom gegrillt (Freigabe 1, Aufräumen), geschätzt
  (S), `in-arbeit` ([Protokoll](../pm-sitzung-2026-12-10-d.md)).
- **2026-12-10** — gebaut in `4ffcbf9c` (`frontend/src/sohn/jahreszahl.test.ts`). Belege je AK (Probe wie B-1416, 18/18 rot):
  - AK 1, angezeigtes Datum mit Jahr im echten Baum → `KlassenarbeitKarte.test.tsx:44` mit `"28.11.2026"` → **M3 rot**; escaped
    (`1\.8\.2026`) → Fall „HistoryTab, escaped" → M16 rot; feste Uhr → „useFakeTimers mit now" → M14 rot; Uhr nur im Kommentar
    (Review-Fund) → M15 rot.
  - AK 2, ISO nicht gemeldet → Fälle „ISO-Eingabe" (trägt `[.\/]` als Trenner) und eine als Absichtserklärung beschriftete Zeile.
  - AK 3 → „die Meldung nennt Datei und Zeile"; Kommentare entfernt → M17 rot. AK 4 → Ausnahmeliste leer. AK 5 → die fünf Zeilen vor
    B-1417 als Einheitsfälle.
  - Messung heute: 0 Funde. Vitest, `tsc`, Review und Rollengang wie B-1416. → `abgenommen`.
- **2026-12-11** — Nachschau (Retro Nachtlauf d 2026-12-11): Die im Merge-Review benannte Grenze („feste Uhr gilt je Datei“) gegen den Code geprüft – `findeJahreszahlen` gibt bei `FESTE_UHR.test(ohne)` für die ganze Datei `[]` zurück (`jahreszahl.test.ts:44`), die Grenze steht wahr im Kopf. Lauf auf `1c6f01fe`: grün. Kein neuer Defekt: die Grenze ist benannt und im Merge-Review entschieden (`28233f5a`).
