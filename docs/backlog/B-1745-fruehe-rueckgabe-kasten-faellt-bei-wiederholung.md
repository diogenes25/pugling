---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [Frühe Rückgabe: Kasten fällt bei Wiederholung über geladenen Daten]
status: abgenommen
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1745 · Frühe Rückgabe: scheitert ein Nachladen, verschwindet der Kasten beim „Erneut laden“

Fund des Reviews zu B-369 (🟢 3). An Stellen mit früher Rückgabe (`if (!inhaltBereit(x)) return <LadenOderAusfall …/>`) hält der
Kasten nur bei der **ersten** Ladung. Scheitert ein `reload` über schon geladenen Daten, ersetzt der Kasten die ganze Fläche; beim
Klick auf „Erneut laden“ gilt `inhaltBereit` wieder (Daten da, kein Fehler), die Fläche kehrt zurück, der Kasten verschwindet, der
Fokus fällt auf `<body>`.

Spürbar vor allem in `VaterKind.tsx` (`child` lädt nach dem Speichern neu; ein Fehlschlag nimmt die Formulare aus dem DOM). Weitere
Stellen: `VaterPlanDetail.tsx`, `PlanPositions.tsx` (Report), `ExerciseFeedbackPanel.tsx`, `VaterLernstand.tsx` (5).
Kein Rückschritt gegenüber vorher (dort ohne Knopf) – B-369 AK 1 spricht nur von der ersten Ladung.

## User Story

Als **Vater** möchte ich, dass der Kasten „… konnten nicht geladen werden“ stehen bleibt, während ich „Erneut laden“ drücke –
auch wenn die Seite vorher schon einmal geladen war –, damit ich sehe, dass gerade nachgeladen wird, und der Fokus nicht ins
Leere fällt.

## Ist-Stand am Code (nachgemessen 2026-12-12, Spur c, Stand `515597ff`)

`grep -n "if (!inhaltBereit("` über `src/`: **9 frühe Rückgaben**, alle im Vater-Web –
`ExerciseFeedbackPanel.tsx:18`, `PlanPositions.tsx:1150`, `VaterKind.tsx:71`, `VaterPlanDetail.tsx:38`,
`VaterLernstand.tsx:294/350/417/451/487`. Mechanik (`components/LadenOderAusfall.tsx:13-15`): `inhaltBereit` ist
`!error && !(loading && data === null)`. `useAsync.reload()` setzt `error = null, loading = true` in einem Schritt
(`lib/useAsync.ts:62-63`); mit `data !== null` ist `inhaltBereit` danach wahr, die frühe Rückgabe fällt weg, und mit ihr die
`LadenOderAusfall`-Instanz, deren `useGemerkterFehler` den Fehler über den Start der Wiederholung gehalten hätte.
Die Inline-Stellen (`<LadenOderAusfall/>` oben, `{inhaltBereit(x) && …}` darunter) sind nicht betroffen: dort bleibt die
Instanz montiert.

## Die echte Lücke

Das Gedächtnis des Fehlers lebt in der Senke, die Entscheidung „Inhalt oder Kasten“ fällt aber in der Seite, **bevor** die
Senke rendert. Die Seite braucht dasselbe Gedächtnis.

## Entscheidungen (autonom gegrillt, `art: Defekt`, Freigabe 1)

1. **Neuer Hook `useInhaltBereit(abfrage, schluessel)`** in `components/LadenOderAusfall.tsx`: `inhaltBereit` und zusätzlich
   „kein gemerkter Fehler“ (`useGemerkterFehler`). Die frühen Rückgaben nehmen ihn statt der Funktion. Begründung: die Regel
   „Ausfall vor Inhalt, auch während der Wiederholung“ steht dann wieder an einer Stelle; je Stelle ändert sich eine Zeile.
   Kosten: ein Hook mehr; der `schluessel` steht an zwei Stellen (Hook und Senke) und muss gleich sein. Rückwärtskompatibel:
   `inhaltBereit` und `LadenOderAusfall` bleiben unverändert, keine Sohn-Seite nutzt die Senke.
2. **Der Kasten ersetzt die Fläche weiter, bis die Wiederholung gelingt** – auch über geladenen Daten. Verworfen: „Kasten über
   der stehenbleibenden Fläche“ (die Fläche bliebe, Formulare behielten ihren Zustand): verlangte je Stelle einen zweiten Kasten
   in jedem `return` danach (`PlanPositions` hat drei) und änderte ein Verhalten, das B-369 Entscheidung 5 bewusst so gesetzt
   hat. Dass ein gescheitertes Nachladen in `VaterKind` die Formulare aus dem DOM nimmt, ist eine Gestaltungsfrage →
   [B-1801](B-1801-gescheitertes-nachladen-nimmt-formulare-mit.md).
3. **Wächter:** `lesefehler.test.ts` meldet `if (!inhaltBereit(x)) … return` (die Funktion in einer frühen Rückgabe), mit
   Selbsttest; der Hook ist erlaubt. Beim Bau erweitert um `const b = inhaltBereit(x)` (dieselbe Falle über eine Variable).
   Bewusst blind (Review 🟢 4, heute keine Stelle): `if (a && !inhaltBereit(x))` und ein Ternär `!inhaltBereit(x) ? <Senke/> : …`.

## Akzeptanzkriterien

1. Ist die Fläche geladen, scheitert ein Nachladen und drückt der Vater „Erneut laden“, bleibt der Kasten mit „Lädt…“ stehen,
   der Fokus liegt auf ihm. *Rot, wenn:* die Fläche während der Wiederholung zurückkehrt und der Kasten verschwindet.
2. Gelingt die Wiederholung, steht die Fläche wieder; scheitert sie, steht der Kasten mit dem neuen Fehler.
   *Rot, wenn:* der Kasten nach Erfolg stehen bleibt.
3. Wechselt der Schlüssel (andere Abfrage) nach einem Fehler, gilt der alte Fehler nicht weiter (B-227).
   *Rot, wenn:* der Hook den Schlüssel nicht vergleicht.
4. Der Wächter meldet die frühe Rückgabe über die Funktion. *Rot, wenn:* eine der 9 Stellen zurück auf `!inhaltBereit(x)` fällt.

## Schätzung

- **Größe S**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest für den Hook in `LadenOderAusfall.test.tsx` (AK 1–3, Übergänge per `rerender`), Wächter (AK 4) rot gegen
  den Bestand mit Zahl; Mutanten. Rollengang: E2E im echten Browser – `VaterPlanDetail` (Plan lädt, ein Speichern löst ein
  Nachladen aus, das per `page.route` scheitert; „Erneut laden“ mit festgehaltener Antwort).
- **Angriffsplan:** Hook + Tests → Wächter rot → 9 Stellen → grün → Mutanten → E2E.

## Verlauf

- **2026-12-12** — angelegt aus dem `frontend-reviewer` zu [B-369](B-369-lesefehler-in-ternaer-form.md) im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md));
  nicht nachgebaut, nicht in B-369 gezogen (andere Form als die Liste der Story).
- **2026-12-12** — Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)): ausformuliert gegen `515597ff` (9 Stellen bestätigt,
  keine weitere), autonom gegrillt (`Defekt`, Freigabe 1, Entscheidungen 1–3) und geschätzt S.
- **2026-12-13** — Nachtlauf c, Sprint 230: gebaut (Hook `useInhaltBereit` in `components/LadenOderAusfall.tsx:27-30`, 9 Stellen
  umgestellt, Wächter-Muster `FRUEHE_RUECKGABE_OHNE_GEDAECHTNIS`). Wächter rot gegen den Bestand: 9 frühe Rückgaben (erwartet 9).
  - AK 1, Wiederholung über geladenen Daten → `LadenOderAusfall.test.tsx:110`, Mutante U1 (`LadenOderAusfall.tsx:29`) → red;
    im Browser `e2e/b1745-nachladen-scheitert.spec.ts:50-53` (Kind-Hub, Nachladen nach dem Speichern scheitert), Mutante E3
    (`VaterKind.tsx:71`) → red.
  - AK 2, Erfolg → `LadenOderAusfall.test.tsx:129` und E2E `:59-60`; erneuter Fehlschlag → `LadenOderAusfall.test.tsx:141` (beide
    von U1 mitgetragen).
  - AK 3, Schlüsselwechsel → `LadenOderAusfall.test.tsx:154`, Mutante U2 (`LadenOderAusfall.tsx:28`, Schlüssel ignoriert) → red.
  - AK 4, Wächter → Selbsttest `lesefehler.test.ts:116-120`, Mutante W1 (`VaterLernstand.tsx:295` zurück auf die Funktion) → red,
    W3 (`lesefehler.test.ts:64` Muster aus) → red.
  - Review `frontend-reviewer` gemeinsam mit B-1744 (Tabelle im Protokoll); für diese Story nur 🟢 4 (Wächter-Lücken, oben benannt).
  - **Rollengang:** Vater per E2E im echten Browser (Playwright-eigener Server, Temp-DB, Ports 5213/5313, nach dem letzten Edit
    gestartet) – abgenommen. Creator/Sohn Regressionszeugen: Vitest 2080/2080, breite E2E-Auswahl 41 passed / 1 skipped
    (`tagesplan-schatten`, vor 6 Uhr), kein Sohn-Pfad im Diff. **abgenommen.**
