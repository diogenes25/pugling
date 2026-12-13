---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/vater]
aliases: [ListenAusfall oben, Platzhalter daneben]
status: abgenommen
prio: P3
art: Defekt
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-12-b.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1744 · `ListenAusfall` oben, „Lade…“ und Inhalt daneben

Fund des Reviews zu B-369 (🟢 6). Eine verwandte Form, die der Wächter `src/lesefehler.test.ts` nicht sieht, weil `x.error`
vor dem Platzhalter steht: oben `<ListenAusfall … fehler={x.error} …/>`, darunter `x.loading && x.data === null ? Lade… : (Inhalt)`.

- Während „Erneut laden“ steht „Lade…“ **neben** dem gemerkten Kasten.
- Nach einem Fehlschlag der ersten Ladung (`loading=false`, `data=null`) rendert der Inhaltszweig neben dem Fehler – etwa eine
  leere Tabelle oder „Noch keine …“ (die Fehlform aus B-369 AK 2).

## User Story

Als **Vater** möchte ich, dass eine gescheiterte Liste genau **eine** Aussage macht – „konnte nicht geladen werden“ mit
„Erneut laden“ –, damit ich nicht gleichzeitig „Lade…“, eine leere Tabelle oder „Noch keine Bilder“ lese, die das Gegenteil
behaupten.

## Ist-Stand am Code (nachgemessen 2026-12-12, Spur c, Stand `515597ff`)

Gezählt per `grep -B5 'className="loading"'` über `src/vater/*.tsx`, jede Stelle gelesen. Drei Unterformen:

- **F1 – Kasten oben, Ternär `x.loading && x.data === null ? Lade… : (Inhalt)`, 11 Stellen.** Beide Fehlbilder: „Lade…“ neben
  dem Kasten während der Wiederholung, und nach gescheiterter erster Ladung der Inhaltszweig neben dem Fehler.
  `ChildMaterialSection.tsx:577-578` (leere Tabelle), `ChildrenTimeline.tsx:72-75` (Variante `data === null || stale`),
  `ClozeTexts.tsx:90-91` (leere Tabelle), `InterestTagAdmin.tsx:64-65`, `PublisherAdmin.tsx:82-83`, `VaterFachlehrer.tsx:69-75`,
  `VaterLehrwerke.tsx:239/245` (Kasten der Reihen, dazwischen die Kästen der Optionslisten),
  `VaterLernstand.tsx:113/121` und `:383-384`, `VaterMedia.tsx:63-65`, `VocabMediaPanel.tsx:106-108` („Noch keine Bilder“ neben
  dem Fehler).
- **F2 – Kasten oben, `{x.loading && x.data === null && Lade…}`, Inhalt hängt an `x.data`, 5 Stellen.** Nur das erste Fehlbild
  („Lade…“ neben dem Kasten während der Wiederholung): `BuildPathField.tsx:48-49`, `ExerciseEditModal.tsx:571-576`,
  `ExerciseRatingPanel.tsx:61-62`, `NotenstufenSection.tsx:29-30`, `Tagesplaene.tsx:123-125`.
- **F3 – handgebauter Kasten, 1 Stelle:** `PlanPositions.tsx:823/851-858` (`sucheGescheitert` mit „Erneut suchen“), darunter
  `:878` `exercises.loading && exercises.data === null ? Lade…` – „Lade…“ neben dem Kasten während der Wiederholung. Der
  Zwilling `VaterWizard.tsx:891` hängt an `showPlaceholder` und ist nicht betroffen.
- **Nachgetragen aus dem Review (🟡 2):** `VaterKatalog.tsx:41-51` – Kasten der Fächer, Platzhalter **zweizeilig**
  (`{subjects.loading && subjects.data === null` / `? Lade…`), danach `CatalogAdmin` mit `[]` neben dem Fehler. Der erste Zählgang
  sah sie nicht, weil er `className="loading"` auf derselben Zeile wie `.loading` suchte. → Entscheidung 6.
- **Nicht dabei:** die `showPlaceholder`-Stellen (`ChildMaterialSection.tsx:73/144`, `PlanPositions.tsx:109`,
  `VaterDashboard.tsx:62`, `VaterKind.tsx:130`, `VaterLehrwerke.tsx:650`) – `showPlaceholder` bleibt nach dem ersten Versuch
  falsch, also steht dort kein „Lade…“ neben dem Kasten (`lib/useAsync.ts:80`).
- **Wächter:** `src/lesefehler.test.ts:26` (`PLATZHALTER_VOR_AUSFALL`) sucht nur Platzhalter **vor** `x.error`; die Form hier
  steht umgekehrt.

## Die echte Lücke

Die Senke `LadenOderAusfall` (B-369) gibt es, und sie löst beides – sie wurde nur an den Stellen nicht eingesetzt, wo der
Kasten schon `ListenAusfall` war.

## Entscheidungen (autonom gegrillt, `art: Defekt`, Freigabe 1)

1. **F1 wird `LadenOderAusfall` + `inhaltBereit(x)`**, wie die 21 Stellen aus B-369 und die Hausregel in `frontend/CLAUDE.md`.
   Begründung: eine Regel für alle Listen. Kosten: scheitert ein Nachladen über geladenen Daten, verschwinden die Zeilen hinter
   dem Kasten (B-369 Entscheidung 5, dort schon hingenommen) – vorher blieben sie stehen; offene Zeilen-Editoren
   (`InterestTagAdmin`, `PublisherAdmin`), in `VaterLehrwerke` das offene `SeriesRow`-Bearbeiten samt `UnitPanel` und in
   `VaterMedia` der Zustand von `AssetRow` (`usage`, `tagInput`) gehen dabei verloren (Review 🟢 3). Gestaltungsfrage dazu:
   [B-1801](B-1801-gescheitertes-nachladen-nimmt-formulare-mit.md).
2. **F2 tauscht nur Kasten und Platzhalter gegen `LadenOderAusfall`**; die Inhaltszeilen hängen schon an `x.data` und bleiben,
   wie sie sind. Begründung: das zweite Fehlbild gibt es dort nicht, also keine Verhaltensänderung darüber hinaus.
3. **`ChildrenTimeline`** reicht `{ ...overview, data: overview.stale ? null : overview.data }` in die Senke (Vorbild
   `VaterHausaufgabenUebersicht.tsx:88`), damit der Rasterwechsel weiter „Lade…“ zeigt (B-116).
4. **F3** bekommt `&& !sucheGescheitert` in die Platzhalter-Bedingung; der Kasten bleibt handgebaut (eigener Text „Erneut
   suchen“, Zähltext darüber). Der Wächter sieht diese Form nicht – bewusst, es gibt sie einmal.
5. **Wächter:** neues Muster in `lesefehler.test.ts` – `fehler={x.error}` und in den folgenden bis zu acht Zeilen
   `{x.loading … className="loading"`, mit Selbsttest-Fällen. Die Senke selbst (`if (abfrage.loading …`) trifft es nicht, weil
   das Muster die JSX-Klammer verlangt. Nach Review 🟡 2 darf `className="loading"` auch eine Zeile nach `.loading` stehen.
6. **`VaterKatalog`** nimmt die Senke, `CatalogAdmin` steht unter `subjects.data !== null` statt `inhaltBereit` – der Kommentar
   dort verlangt, dass `CatalogAdmin` über jedes Nachladen montiert bleibt (seine Fach-Auswahl lebt in eigenem State); das
   behebt beide Fehlbilder, ohne die Regel zu brechen. Kosten: scheitert ein Nachladen über geladenen Fächern, steht der
   Kasten über einem Katalog mit den alten Fächern (wie vorher).
7. **F3 nach Review 🟡 1:** der Leerhinweis „Keine Treffer“ hängt an `!sucheGescheitert` statt `!exercises.error` – sonst
   stand er während „Erneut suchen“ neben dem Kasten, sobald der Platzhalter weg war (wie im Zwilling `VaterWizard`, B-216).

## Akzeptanzkriterien

1. Scheitert die erste Ladung und drückt der Vater „Erneut laden“, steht nur der Kasten mit „Lädt…“ – kein „Lade…“ daneben.
   *Rot, wenn:* eine Stelle wieder Kasten und Platzhalter nebeneinander rendert.
2. Nach gescheiterter erster Ladung steht kein Inhalt neben dem Kasten (keine leere Tabelle, kein „Noch keine …“).
   *Rot, wenn:* der Inhaltszweig bei `data === null` und Fehler rendert.
3. Der Wächter meldet die Form F1/F2. *Rot, wenn:* eine Stelle in alter Form zurückkehrt.

## Schätzung

- **Größe M**, `wo: frontend`, keine Migration, kein Vertragsbruch. 17 Stellen, mechanisch; das geteilte Primitiv bleibt
  unverändert.
- **Testweg:** Wächter rot gegen den Bestand (Zahl im Verlauf), dann grün; Mutanten mit `mutant-probe.py`. (Die zuerst
  geplanten Komponententests an einer F1-/F2-Stelle entfallen – die Stellen laden über `useAsync` am echten Client, ein
  nachgebauter Bildschirm mit gefälschtem `fetch` ist hier ausgeschlossen, `frontend/CLAUDE.md`; die Senke selbst ist seit B-369
  belegt, die Form hält der Wächter, den Weg die E2E.) Rollengang: E2E im
  echten Browser gegen den Kopie-Server – eine F1-Seite, deren erste Ladung per `page.route` scheitert.
- **Angriffsplan:** Wächter-Muster + Selbsttest → rot gegen den Bestand → Stellen umstellen → grün → Komponententests →
  Mutanten → E2E.

## Verlauf

- **2026-12-12** — angelegt aus dem `frontend-reviewer` zu [B-369](B-369-lesefehler-in-ternaer-form.md) im Nachtlauf Spur b ([Protokoll](../pm-sitzung-2026-12-12-b.md));
  nicht nachgebaut, nicht in B-369 gezogen (andere Form als die Liste der Story).
- **2026-12-12** — Nachtlauf c ([Protokoll](../pm-sitzung-2026-12-13-c.md)): ausformuliert gegen `515597ff` (17 Stellen statt der
  4 genannten, Unterformen F1–F3), autonom gegrillt (`Defekt`, Freigabe 1, Entscheidungen 1–5) und geschätzt M. Beim Suchen
  gefunden und **nicht** hierher gezogen, weil eine andere Form: stumm verschluckte Lesefehler ohne jeden Kasten →
  [B-1800](B-1800-stumme-lesefehler-im-vater-web.md).
- **2026-12-13** — Nachtlauf c, Sprint 230: gebaut (11 F1-Stellen auf Senke + `inhaltBereit`, 5 F2-Stellen auf die Senke, F3 per
  `!sucheGescheitert`, `VaterKatalog` per Entscheidung 6, Wächter-Muster `AUSFALL_VOR_PLATZHALTER`). Wächter rot gegen den Bestand:
  16 (erwartet 16), gegen den alten `VaterKatalog` 1 (erwartet 1).
  - AK 1, F1 während der Wiederholung → `e2e/b1744-kasten-ohne-platzhalter.spec.ts:41-45`, Mutante E2 (`ClozeTexts.tsx:91`,
    Platzhalter zurück) → red; F3 → `e2e/wiederholknopf-bleibt.spec.ts:93`, Mutante E4 (`PlanPositions.tsx:879`) → red; F3 „Keine
    Treffer“ (Review 🟡 1) → `:94`, Mutante E5 (`PlanPositions.tsx:957`) → red.
  - AK 2, kein Inhalt neben dem Fehler → `e2e/b1744-kasten-ohne-platzhalter.spec.ts:38`, Mutante E1b (`ClozeTexts.tsx:91`,
    Inhalt auch bei Fehler) → red. (Erste Fassung E1 strich den einzigen `inhaltBereit`-Aufruf und kompilierte nicht – ungemessen,
    ersetzt durch E1b.)
  - AK 3, Wächter → Selbsttest `lesefehler.test.ts` (Fälle „Kasten über …“), Mutante W2 (`lesefehler.test.ts:63` Muster aus) → red.
  - Review `frontend-reviewer`: 🟡 1 und 🟡 2 behoben (Entscheidungen 6, 7), 🟢 3/5 dokumentiert; Zähler Sprint 230: 2.
  - **Rollengang:** Vater per E2E im echten Browser (Lückentexte, Positionssuche im Planbau, nach dem letzten Edit gestartet) –
    abgenommen. Creator/Sohn Regressionszeugen: Vitest 2080/2080, breite E2E-Auswahl 41 passed / 1 skipped, kein Sohn-Pfad im
    Diff. **abgenommen.**
