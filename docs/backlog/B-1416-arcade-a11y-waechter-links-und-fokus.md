---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/qualitaet, rolle/student]
aliases: [A11y-Wächter Arcade-Links, Fokusrahmen-Wächter]
status: abgenommen
nachgeschaut: 2026-12-11
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-b.md#retrospektive
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1416 · Ein Vitest-Wächter für Arcade-Links ohne Vorlesenamen und Fokus ohne Rahmen

Retro-Vorschlag aus Sprint 1 des Nachtlaufs Spur b (B-220): zwei der vier Frontend-Funde (B-1411 Fokusrahmen, B-1412
Vorlesename) standen am Nachbarn derselben Seite schon richtig (`Knoten` in `sohn/SohnHome.tsx`, `.pfad-knoten` in
`index.css`). Ein Wächter könnte das mechanisch halten.

## User Story

Als **Sohn mit Screenreader oder Tastatur** möchte ich, dass jeder Link der Arcade einen sauberen Vorlesenamen und
jeder Tastaturfokus einen sichtbaren Rahmen hat, **damit** ich nicht an einem Eintrag hänge, dessen Name aus
aneinandergeklebten Teilen besteht oder dessen Fokus ich nicht sehe.

## Ist-Stand am Code (gemessen 2026-12-10, Basis `f7c5b5b9`)

- `src/sohn/**/*.tsx` (ohne Tests) trägt **13** `<Link`, **5** `<NavLink` und **2** `<a`.
  - Mit `aria-label`: `SohnBonus.tsx:187`, `SohnHome.tsx:420` (Pfad-Knoten), `Sparziel.tsx:64`, `Warteschlange.tsx:161`.
  - Ohne `aria-label`, Inhalt **nur Übersetzungstext** (`{t(…)}` bzw. ein Ternär aus zwei `t(…)`): die übrigen 9 `<Link`
    (`NochEinmal.tsx:79`, `SohnBonus.tsx:92/140`, `SohnInterests.tsx:286`, `SohnKonto.tsx:32`, `SohnProgress.tsx:22/158/159`,
    `SohnWoerter.tsx:60`) und beide `<a` in `TurmSpielInstallieren.tsx:31/62`.
  - `SohnApp.tsx:229–233`: `<NavLink>` mit `<span … aria-hidden="true">`-Symbol plus `{t(…)}` – Vorlesename ist nur der Text.
- Der Defekt von B-1412 sah so aus (`git show 6cd589c6:frontend/src/sohn/Warteschlange.tsx:75`): `<Link …>{inhalt}</Link>`,
  `inhalt` ein JSX-Baum aus Titel, Fach und Frist – vorgelesen ohne Trenner.
- `src/index.css`: **20** Selektoren mit `:focus-visible`; jeder trägt in irgendeiner Regel ein `outline`.
  `index.css:955` (`a.queue-eintrag:hover, a.queue-eintrag:focus-visible { background … }`) hat allein keins, aber
  `index.css:957` setzt es für denselben Selektor nach. Vor B-1411 (`git show 6cd589c6:frontend/src/index.css:919`) fehlte
  genau diese zweite Regel.
- Vorbild für quelltextlesende Wächter: `src/liveRegions.test.ts` (`import.meta.glob(…, { query: "?raw" })`, Ausnahmeliste
  mit Grund je Eintrag).

## Die echte Lücke

Kein Tor hält die beiden Muster. Der Pfad-Knoten zeigt das richtige Vorbild, aber die Warteschlange daneben ist ohne es
gebaut worden, und erst der `frontend-reviewer` fand es.

## Akzeptanzkriterien

1. Ein Vitest-Wächter meldet in `src/sohn/**/*.tsx` (ohne Tests) jeden `<Link`, `<NavLink` oder `<a` ohne `aria-label`/
   `aria-labelledby`, dessen Inhalt – nach Abzug von JSX-Kommentaren und `aria-hidden="true"`-Elementen – etwas anderes ist
   als Klartext und `{…}`-Ausdrücke mit einem `t(`-Aufruf. Ein selbstschließender Link ohne Namen wird ebenfalls gemeldet.
2. Derselbe Wächter meldet in `src/index.css` jeden Selektor mit `:focus-visible`, für den keine Regel ein `outline` setzt,
   und jede `:focus-visible`-Regel mit `outline: none`/`outline: 0`.
3. Die Meldung nennt Datei, Zeile und die Regel samt Vorbild (Pfad-Knoten).
4. Ausnahmeliste mit Grund je Eintrag; heute leer.
5. Rote Probe: der B-1412-Zustand der Warteschlange und der B-1411-Zustand von `index.css` werden gemeldet.

## Entscheidungen (autonom gegrillt, Freigabe 1 – `art: Aufräumen`)

1. **Scharf stellen: ja.** Die Messung oben ergibt heute **0** Treffer bei 20 Links und 20 Fokus-Selektoren, und beide
   historischen Defekte würden gemeldet. *Begründung:* „erst messen" ist erfüllt, kein Fehlalarm. *Kosten:* ein halber
   Parser mehr; ein neuer Link mit zusammengesetztem Inhalt braucht künftig ein `aria-label` oder einen Ausnahme-Eintrag.
2. **Text gilt nur als Text, wenn er übersetzt ist** (`t(` im Ausdruck). *Begründung:* `{inhalt}` war der Defekt; ein
   beliebiger Ausdruck kann JSX sein, das der Parser nicht sieht. *Kosten:* ein künftiger Link mit nur `{pos.title}` wird
   gemeldet, obwohl er korrekt vorgelesen würde – dann `aria-label` oder Ausnahme.
3. **Fokus wird je Selektor aggregiert, nicht je Regel.** *Begründung:* `index.css:955/957` trennen Hintergrund und Rahmen
   bewusst; die Story-Idee „jede Regel" hätte das als Fehlalarm gemeldet. *Kosten:* keine.
4. **Geltungsbereich Fokus = ganze `index.css`** (auch Vater-Selektoren). *Begründung:* die Datei ist gemeinsam, gemessen 0
   Treffer, und ein Fokus ohne Rahmen ist im Vater-Web derselbe WCAG-2.4.7-Fehler. *Kosten:* keine heute.

## Schätzung

- `groesse: S`, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Risiken:** Fehlalarme durch den halben Parser (Attribute mit `>` in Ausdrücken); Gegenmittel ist die Ausnahmeliste.
- **Angriffsplan:** `src/sohn/arcadeA11y.test.ts` mit exportierten Erkennern, Einheitsfälle aus den historischen Formen,
  dann der Lauf über den echten Baum.
- **Testweg:** Vitest (Wächter + Einheitsfälle); Mutanten an `Warteschlange.tsx` (Label weg) und `index.css:957` (Regel weg).

## Verlauf

- **2026-12-02** — angelegt stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) als `idee` (Retro-Vorschlag Sprint 1, Spur b; die Checkliste dazu landet die
  Orchestrierung nach dem Merge in `frontend/CLAUDE.md`).
- **2026-12-10** — Nachtlauf d: gemessen (s. Ist-Stand), ausformuliert, autonom gegrillt (Freigabe 1, Aufräumen), geschätzt
  (S), `in-arbeit` ([Protokoll](../pm-sitzung-2026-12-10-d.md)).
- **2026-12-10** — gebaut in `35b55bbf` (`frontend/src/sohn/arcadeA11y.test.ts`). Belege je AK, Fall → Test → Mutante (Probe am Endstand,
  `dea48efb + Arbeitsbaum`, 23:37, 18/18 rot, Grundlinie danach grün):
  - AK 1, freier Ausdruck (B-1412-Form) → Fall „freier Ausdruck (B-1412)" → M5 rot; echter Baum ohne Label → Wächter-Fall → **M1 rot**.
  - AK 1, Elemente zwischen Übersetzungen → „zwei übersetzte Elemente" → M9 rot; `||`/`??`/freier Zweig → M5, M5b rot.
  - AK 1, aria-label/aria-hidden → „mit aria-label" → M4 rot; „Symbol aria-hidden plus Übersetzung" → M6 rot.
  - AK 1, nicht lesbares Tag / ohne Ende (Review-Fund) → M10, M11 rot.
  - AK 2, nur Hintergrund (B-1411-Form) → echter Baum ohne Regel `index.css:957` → **M2 rot**; je Selektor → M7 rot; `outline-offset` → M8
    rot; `outline: 0px` → M13 rot; `:not(:focus-visible)` kein Fehlalarm → M12 rot.
  - AK 3 → Fall „die Meldung nennt Datei und Zeile" (Zeilen nach Blockkommentar). AK 4 → Ausnahmeliste leer, Selbstprüfung wie
    `liveRegions.test.ts`. AK 5 → M1/M2.
  - Messung heute: 0 Funde (rote Probe: erwartet 0, gemessen 0; mit M1/M2 erwartet rot, gemessen rot).
  - Vitest **1976/1976** (170 Dateien) vor den letzten 🟢-Kosmetiken, Endstand 1977/1977; `tsc -b` exit 0.
  - `frontend-reviewer` zwei Runden: 4 🟡 behoben, Nachprüfung ohne 🔴/🟡 ([Protokoll](../pm-sitzung-2026-12-10-d.md)).
  - **Rollengang:** Wächter ändern kein Verhalten; Sohn als Regressionszeuge per E2E `pfad.spec.ts` + `warteschlange.spec.ts` gegen eigenen
    frischen Server (5204/5177): 2 passed, exit 0. → `abgenommen`.
- **2026-12-11** — Nachschau (Retro Nachtlauf d 2026-12-11): Behauptung „0 Funde im Baum“ auf `1c6f01fe` nachgerechnet – `vitest run src/sohn/arcadeA11y.test.ts` grün (zusammen mit B-1441 58/58 Tests); das Merge-Review vom 2026-12-10 nannte für diese Datei keinen Fund. Kein Defekt.
