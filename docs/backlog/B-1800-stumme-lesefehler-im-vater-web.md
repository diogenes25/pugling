---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [Stumme Lesefehler, useAsync ohne Fehleranzeige]
status: abgenommen
prio: P3
art: Defekt
groesse: ""
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-c.md
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1800 · Stumme Lesefehler im Vater-Web: `useAsync` ohne jede Fehleranzeige

Beim Ausformulieren von [B-1744](B-1744-listenausfall-mit-platzhalter-daneben.md) gefunden: Abfragen, deren `.error` die Datei
nirgends liest – scheitert das Laden, steht eine leere Liste oder eine leere Auswahl, ohne Kasten und ohne „Erneut laden“.
Gemessen per Skript über `src/vater/*.tsx` (eine `const x = useAsync`-Variable, deren Datei weder `x.error` noch
`abfrage={x}` enthält), Stand `515597ff`: **41 Abfragen**. Die meisten speisen Auswahlfelder (Fächer, Reihen, Units, Tags –
dort ist die Hausregel aus B-172, den Ausfall neben die Liste zu stellen, noch nicht durchgezogen); auffällig, weil
Hauptinhalt: die **Katalogsuche der Klassenarbeit** (`VaterClassTests.tsx:317/361`, nach gescheiterter Suche steht nichts) und
der **Vokabel-Store im Übung-Anlegen** (`VaterExerciseCreate.tsx:378/539`, leeres Raster).

Nicht in B-1744 gezogen: eine andere Form (kein Kasten da, der falsch steht, sondern keiner), und je Stelle zu entscheiden, ob
ein Kasten hingehört (eine Auswahl, die ein anderer Kasten schon deckt, braucht keinen zweiten).

## Sichtung (2026-12-13, vom Vater delegiert: „nach deiner Empfehlung“)

1. **Zuerst die Hauptinhalte:** Katalogsuche der Klassenarbeit (`VaterClassTests.tsx`) und Vokabel-Store im Übung-Anlegen
   (`VaterExerciseCreate.tsx`) – dort sieht der Vater nach einem Fehler eine leere Fläche und hält sie für „nichts gefunden“.
   Beide bekommen die Senke `LadenOderAusfall`.
2. **Danach die Auswahlfelder** nach der Hausregel aus B-172 (Ausfall neben der Liste), aber nur, wo kein anderer Kasten
   derselben Seite den Ausfall schon nennt – je Stelle beim Ausformulieren entscheiden, keine 41 Kästen.
3. **Ein Wächter als Ratsche** (`useAsync`-Variable ohne `.error`/`abfrage=` in der Datei), Stand 41, darf nur sinken – damit
   keine neue stumme Stelle dazukommt, während die alten abgebaut werden.

Teil 1 kann als eigener kleiner Sprint laufen, Teil 2 und 3 danach.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)) beim Ausformulieren von B-1744; nicht gebaut.
- **2026-12-13** — gesichtet nach Empfehlung (Vater delegiert): Reihenfolge Hauptinhalte → Auswahlfelder → Ratsche; bleibt
  `idee` bis zum Ausformulieren gegen den Code.
- **2026-12-14** (Nachtlauf 2/C) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Sichtung vom 2026-12-13 gilt). Teil 1 gebaut: Katalogsuche der Klassenarbeit (`LadenOderAusfall`) und Vokabel-Store plus Tag-Auswahl im Übung-Anlegen (`LadenOderAusfall`/`ListenAusfall`). Teil 3: Ratsche `stumme Abfragen im Vater-Web` in `lesefehler.test.ts`, Stand 43 → 40 (gemessen mit demselben Zähler). Rote Probe: Datei `VaterClassTests.tsx` auf HEAD zurück → 41 statt 40. Teil 2 (Auswahlfelder, 40 Stellen) bleibt offen; `in-arbeit`.
- **2026-12-14** (Nachtlauf 3/C) — Teil 2 (40 Auswahlfelder) nicht angefasst: die Spur gehörte dem Push; Stand der Ratsche weiter 40. Bleibt `in-arbeit`.
- **2026-12-16** (Nachtlauf 1, Spur D) — Freigabe des Nutzers (Autonomer Modus), Sichtung vom 2026-12-13 gilt. Teil 2 in drei Paketen (13 + 14 + 13 Stellen): jede stumme Abfrage zeigt ihren Ausfall über `ListenAusfall` (je Seite ein geteilter Kasten), Wächter-Stand 40 → 0 mit drei begründeten Ausnahmen (`VATER_ABSICHTLICH_STILL`) und der Weitergabe `{ ...x, data }` als versorgt. Vitest 203/2299 grün, rote Proben je Paket. **Offen:** Rollengang im Browser, daher weiter `in-arbeit`; `ScopePicker` zeigt den Ausfall je Lernziel mehrfach.
- **2026-12-16** (Nachtlauf 1b, Spur b) — Freigabe des Nutzers (Autonomer Modus) 2026-12-16, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Wächter `lesefehler.test.ts` steht bei 0 stummen Abfragen. Rollengang als E2E (`b1800-auswahlfelder-fallen-aus.spec.ts`, Ports 5420/5421, Wegwerf-DB): Fächer der Übungsliste fallen aus → Kasten, „Erneut laden“ → Kasten weg; Plan-Seite zeigt den Ausfall genau einmal. Rote Probe: `ListenAusfall` in `VaterExercises` auskommentiert → 1 von 2 Fällen rot. **abgenommen.**

## Entscheidungen (Nachtlauf 1b, 2026-12-16)

1. **`ScopePicker` bleibt je Instanz mit eigenem Kasten.** Er lädt erst nach gewähltem Fach; ein mehrfacher Kasten erscheint nur, wenn mehrere Wähler ein Fach haben *und* die Reihen-Abfrage scheitert – jeder Kasten gehört dann zu seiner eigenen Wahl. Kosten: eine wiederholte Meldung im seltenen Doppelfall; Abfragen nach oben ziehen hieße, den Wähler von den Lernziel-Karten zu entkoppeln.
