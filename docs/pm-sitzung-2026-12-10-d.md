---
tags: [typ/protokoll, bereich/pm, bereich/frontend, bereich/qualitaet]
---

# PM-Sitzung: Nachtlauf d 2026-12-10 (Wächter und Daten-Aufräumer)

**Datum:** 2026-12-10  ·  **Moderation:** PM (Nachtlauf, unbeaufsichtigt, Spur d von vier)
**Teilnehmer:** Sohn (Student) · Entwickler · Vater (Regressionszeuge)
**Auftrag:** [nachtlauf.md](nachtlauf.md#der-auftragstext), Freigaben 1–13, Spur d: Sprint 1 = B-1416 + B-1441 (Vitest-Wächter),
Sprint 2 (falls nicht gehalten) = B-1312 + B-649 (Daten-Aufräumen, nur gegen eine DB-Kopie). Worktree
`.claude/worktrees/nachtlauf-2026-12-10-d-8fd317`, Branch `claude/nachtlauf-2026-12-10-d-8fd317`, Basis `f7c5b5b9`, während des Baus per Fast-Forward auf
`main` `dea48efb` gehoben (der Auftrag nennt diese Basis; keine der berührten Dateien kollidierte).
Nichts gepusht, nichts nach `main`.

## Refinement (nicht Teil der Sprintgröße)

Beide Stories standen auf `idee`, `art: Aufräumen` – autonom grillbar (Freigabe 1). Beide verlangten „erst messen":

| Story | gemessen heute | historische Defekte gefangen |
| --- | --- | --- |
| B-1416 Links | 20 Links in `src/sohn` (13 `Link`, 5 `NavLink`, 2 `a`), 4 mit `aria-label`, Rest nur `t(…)`-Text → **0** Treffer | B-1412 (`{inhalt}` in `Warteschlange.tsx` vor `f0202743`) |
| B-1416 Fokus | 21 `:focus-visible`-Vorkommen in `index.css`, alle mit `outline` je Selektor → **0** Treffer | B-1411 (`a.queue-eintrag:focus-visible` nur mit Hintergrund) |
| B-1441 | 18 Arcade-Testdateien mit Jahreszahl, 8 Zeilen in Erwartungen, alle ISO oder mit festem „heute" → **0** Treffer | 5 Zeilen vor B-1417 (`e2d2663d`) |

Ausformuliert, gegrillt (Entscheidungen mit Begründung und Kosten in den Stories), geschätzt (beide S), auf `in-arbeit`.

## Sprint 1 — Ziel & Umfang

**Sprint-Ziel:** Ein Entwickler, der in der Arcade einen Link mit zusammengesetztem Inhalt ohne Vorlesenamen, einen
Fokus ohne Rahmen oder einen Test mit einem angezeigten Jahr gegen die echte Uhr einbaut, bekommt vor dem Commit eine rote
Vitest-Meldung mit Datei, Zeile und Ausweg – und der Sohn hört und sieht dadurch dauerhaft, was B-1411/B-1412 ihm gaben.
**Umfang:** B-1416, B-1441.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** die Quelltexte selbst (`import.meta.glob(…, { query: "?raw" })`, Muster `src/liveRegions.test.ts`).
- **Senke:** je Wächter eine exportierte, reine Erkenner-Funktion (Datei, Quelltext) → Funde; der Baum-Lauf und die
  Einheitsfälle rufen dieselbe Funktion.
- **Nachbarn:** keine Schreiber – reine Tests. Andere Quelltext-Wächter (`liveRegions`, `radioGroups`, `steuerzeichen`,
  `leerfall`) bleiben unberührt. Keine Datei unter `src/sohn/*.tsx` wird geändert (Spur c besitzt den Komponenten-Feinschliff).
- **Vorhergesagte Pflichtzeilen:** keine Ratsche, keine Route, kein Fehlercode, keine Migration. `steuerzeichen.test.ts`
  prüft die neuen Dateien mit – Escapes darum nur per Write, nie per Heredoc.
- **Erwartete Bestandstests, die kippen:** keine (Wächter treffen heute 0).
- **Testweg:** Vitest (ganze Suite), `tsc -b`, Mutanten-Probe (`.claude/scripts/mutant-probe.py`, Datei unter
  `scratchpad/nachtlauf-2026-12-10-d/`), `frontend-reviewer`. Rollengang: Wächter ändern kein Verhalten – der Sohn ist
  Regressionszeuge über die E2E-Pfadspecs gegen einen eigenen Server (Port 5204).

## Verlauf

- Worktree: `npm install` im `frontend/` (exit 0).
- Gebaut: `frontend/src/sohn/arcadeA11y.test.ts` (B-1416) und `frontend/src/sohn/jahreszahl.test.ts` (B-1441). Erster Lauf:
  2 Einheitsfälle rot – Vitest liefert CSS über `?raw` leer (→ `readFileSync` wie `HausaufgabenKarte.test.tsx`), und `outline: none`
  meldete doppelt; im Jahreszahl-Wächter fing die Lookbehind `/` vor dem Regex-Literal ab (3 Fälle rot). Alles Eigenbau vor dem ersten
  grünen Stand, keine Behebung an fertigem Code – **ohne Zählung** (Funde in noch nicht fertigem eigenem Code, kein Review-Fund).
- Grün: beide Wächter 45/45; ganze Vitest-Suite **1929/1929** (168 Dateien) an `f7c5b5b9`; `tsc -b` exit 0. Nach dem Fast-Forward
  auf `dea48efb` beide Wächter erneut 45/45 (0 Funde im Baum).
- **Rote Proben** (Auflage 5): die historischen Defektformen gegen den echten Baum – M1 `Warteschlange.tsx:162` ohne `aria-label`
  (B-1412-Zustand), M2 `index.css:957` ohne Rahmen (B-1411-Zustand), M3 `KlassenarbeitKarte.test.tsx:44` mit `"28.11.2026"`
  (B-1417-Zustand): je erwartet rot, gemessen rot. Ohne Mutante: erwartet 0 Funde, gemessen 0.
- **Mutanten-Probe** (`.claude/scripts/mutant-probe.py`, Datei `scratchpad/nachtlauf-2026-12-10-d/mutanten.jsonl`, gemessen an
  `f7c5b5b9 + Arbeitsbaum`, 2026-12-10 23:26):

| Mutante | Stelle | erwartet | gemessen |
| --- | --- | --- | --- |
| M1 Warteschlange ohne aria-label (B-1412) | `src/sohn/Warteschlange.tsx:162` | red | red |
| M2 index.css ohne Rahmen-Regel (B-1411) | `src/index.css:957` | red | red |
| M3 Arcade-Test mit Jahr (B-1417) | `src/sohn/KlassenarbeitKarte.test.tsx:44` | red | red |
| M4 aria-label zählt nicht | `src/sohn/arcadeA11y.test.ts:65` | red | red |
| M5 freier Ausdruck gilt als Text | `src/sohn/arcadeA11y.test.ts:54` | red | red |
| M6 aria-hidden-Kinder zählen mit | `src/sohn/arcadeA11y.test.ts:46` | red | red |
| M7 Fokus je Regel statt je Selektor | `src/sohn/arcadeA11y.test.ts:105` | red | red |
| M8 outline-offset gilt als Rahmen | `src/sohn/arcadeA11y.test.ts:91` | red | red |
| M9 feste Uhr wird nicht erkannt | `src/sohn/jahreszahl.test.ts:33` | red | red |
| M10 Escape nicht erlaubt | `src/sohn/jahreszahl.test.ts:24` | red | red |
| M11 Kommentare nicht entfernt | `src/sohn/jahreszahl.test.ts:38` | red | red |

  Grundlinie nach dem Zurückspielen: grün; `git status` danach ohne Änderung an den mutierten Bestandsdateien.

- **`frontend-reviewer`, Runde 1:** kein 🔴, vier 🟡, alle behoben (je mit tragendem Einheitsfall):
  1. `<` in einem Attribut bzw. fehlendes Schlusstag ließ einen Link still durchrutschen → Abgleich jedes `<Link|NavLink|a` mit den
     gelesenen Tags, „nicht lesbar" wird gemeldet (sichere Richtung).
  2. `{inhalt || t("x")}`/`{x ?? t("x")}` galten als Text (ein `t(` irgendwo genügte) → jede Ergebnisposition muss ein `t(…)` sein.
  3. `vi.setSystemTime(` nur in einem Kommentar stellte die ganze Datei frei → Uhr erst nach der Kommentar-Entfernung suchen.
  4. Die `<`-Prüfung in `nurText` trug kein Fall → Fall „zwei übersetzte Elemente".
  🟢 ohne Zählung, behoben: svg-`aria-hidden`-Fall, `@media`-Fall mit Erwartung 1, `outline: 0px`/`none !important`,
  `:focus:not(:focus-visible)` kein Fehlalarm, `data-aria-label` kein Name, `vi.useFakeTimers({ now })` als feste Uhr, toter Filter und
  doppelter Fall gestrichen, ein Fall als Absichtserklärung beschriftet, Grenzen beider Parser im Kopfkommentar.
- **Zähler Sprint 1: 4** (vier 🟡, Freigabe 10). Keine der Behebungen war vom Brief vorhergesagt.
- **Mutanten-Probe nach den Behebungen** (Datei wie oben, gemessen an `dea48efb + Arbeitsbaum`, 2026-12-10 23:33): 17 Mutanten, **17 rot**,
  Grundlinie danach grün – M1–M3 wie oben (historische Defektformen gegen den echten Baum), dazu je eine Mutante für `aria-label`,
  „jede Ergebnisposition `t(`", `aria-hidden`, Fokus je Selektor, `outline-offset`, `<` im Inhalt, nicht lesbares Tag, Tag ohne Ende,
  `:not(:focus-visible)`, `outline: 0px`, feste Uhr, Uhr im Kommentar, Escape, Kommentar-Entfernung.
- **`frontend-reviewer`, Runde 2 (Nachprüfung):** die vier 🟡 behoben, kein neuer 🔴/🟡; drei 🟢 (geschachtelter Ternär mit freiem
  erstem Zweig rutscht durch; `{c && t(…)}` und `{n > 0 ? t(…) : ""}` sind Fehlalarme; ein `<a>` in einem Kommentar meldet jetzt
  „nicht lesbar").
- **Rollengang (Regressionszeuge Sohn):** Die Wächter ändern kein Verhalten, darum kein eigener Weg. `PUGLING_E2E_API_PORT=5204
  PUGLING_E2E_WEB_PORT=5177 playwright test e2e/pfad.spec.ts e2e/warteschlange.spec.ts` gegen einen frisch gestarteten eigenen Server:
  **2 passed, exit 0** – die beiden Flächen, deren A11y die Wächter halten, laufen unverändert.
- Nach der Nachprüfung drei 🟢 ohne Zählung: geschachtelter Ternär (`/^[^?:]*\?\s*:$/`, neuer Fall), die beiden Fehlalarme und das `<a>` im
  Kommentar als bekannte Fehlalarme im Kopfkommentar. **Mutanten-Probe am Endstand** (`dea48efb + Arbeitsbaum`, 2026-12-10 23:37): 18
  Mutanten (M1–M17 und M5b geschachtelter Ternär), **18 rot**, Grundlinie danach grün.
- Commits: `35b55bbf` (B-1416), `4ffcbf9c` (B-1441).

## Runde 2 — Re-Review / Abnahme

- **Sohn:** Regressionszeuge. Die Wächter ändern keine Zeile der Arcade; `pfad.spec.ts` und `warteschlange.spec.ts` laufen gegen einen
  frisch gestarteten eigenen Server grün (2 passed, exit 0). Was er hört und sieht, halten jetzt zwei Tore statt eines Reviewers.
- **Entwickler (Ziel-Rolle des Sprints):** Sprint-Ziel gehalten – die drei historischen Defektformen werden gegen den echten Baum rot
  (M1–M3), mit Datei, Zeile und Ausweg in der Meldung.
- **Vater:** Regressionszeuge, keine Datei seiner Fläche im Diff; Vitest-Suite grün.
- B-1416 und B-1441 → `abgenommen`.

## Retrospektive

**Nachschau:** B-1411, B-1412, B-1417 – die drei Stories, deren Fixes die neuen Wächter halten. Geprüft: `index.css:956–957`
(Rahmen-Regel steht, M2 zeigt das Tor), `Warteschlange.tsx:161–163` gegen `Warteschlange.test.tsx:126` (genauer Vorlesename),
`arcadeDatum` (`datum.ts:75–84`, Jahr in der Anzeige-Zone gegen `heuteImLerntag`) gegen die fünf umgeschriebenen Tests. Kein Befund;
`nachgeschaut: 2026-12-10` an allen dreien. Index vor dem Lauf: Nachgeschaut 635 von 730.

- **Was die eigenen Tore durchgelassen haben:** alle vier 🟡 des Reviewers sind dieselbe Familie – ein halber Parser, der **still** in die
  unsichere Richtung scheitert (ein Tag, das der Regex nicht trifft, ein `t(` irgendwo im Ausdruck, ein Schlüsselwort im Kommentar).
  Die eigenen Einheitsfälle waren je Bedingung nach der Form gebaut, die ich vor Augen hatte – „benennt jeder Fall, welche Änderung ihn rot
  macht?" fing das nicht, weil die Frage nach *fehlenden* Fällen fragt, die niemand schreibt. Kein Fund kam von außerhalb des Sprints.
- **Vorschlag (DE), nicht gelandet (Freigabe 3):** Jeder Quelltext-Wächter zählt die **Rohvorkommen** seines Musters gegen die Stellen, die
  er tatsächlich beurteilt hat, und meldet die Differenz als „nicht lesbar" (Muster `LINK_ANFANG`/`gelesen` in `arcadeA11y.test.ts`).
  Ort: eine Zeile in `frontend/CLAUDE.md` beim Absatz über Wächter, oder als Prüfung in den bestehenden Wächtern `liveRegions`,
  `radioGroups`, `leerfall`, `lesefehler`, `rueckfrage` nachrüsten (erst messen, ob einer von ihnen heute still überspringt). Ob, entscheidet
  der Vater.
- **Bewusst ungedeckt:** die in beiden Kopfkommentaren genannten Grenzen (`/*` in einem String, doppelt escapte Daten, lange
  Datumsformen, `outline` in `@media print`).

## Abschlussbericht

- **Abgenommen:** B-1416 (`35b55bbf`), B-1441 (`4ffcbf9c`); Abnahme-Commit dieses Protokolls.
- **Halt nach Sprint 1:** Beide Stories *sind* neue Tore. Laut Verfahren (README „Der Backlog-Lauf", Punkt 2) und Auftrag dieser Spur hält
  der Lauf an, damit der Vater sie sieht, bevor sie weitere Arbeit prägen; `docs/nachtlauf.md` sagt für Stories, deren Inhalt das Tor ist,
  nichts anderes. **Sprint 2 (B-1312, B-649) nicht begonnen** – beide unverändert.
- **Branch:** `claude/nachtlauf-2026-12-10-d-8fd317` (Basis `dea48efb` per Fast-Forward), ungepusht, nicht gemergt.
- **Tests:** Vitest 1976/1976 (170 Dateien) vor den letzten 🟢-Kosmetiken; Endstand **1977/1977** (170 Dateien, exit 0); `tsc -b` exit 0. Kein .NET-Code
  geändert, darum kein `dotnet test`. E2E `pfad` + `warteschlange` 2 passed, exit 0. Mutanten 18/18 rot.
- **Zähler Sprint 1:** 4 (vier 🟡). **Migrationen:** keine. **Geteilte Ratschen:** keine.
- **Dateien anderer Spuren:** nicht angefasst (nur zwei neue Testdateien unter `src/sohn/`, beide lesen nur).
- **Fragen an den Vater:** (1) Die zwei neuen Tore so behalten? (2) Retro-Vorschlag (DE) landen – als Regel in `frontend/CLAUDE.md` oder
  als Nachrüstung der bestehenden Wächter? (3) Sprint 2 (B-1312, B-649, Daten-Aufräumen gegen eine DB-Kopie) in einem nächsten Lauf fahren?
