---
tags: [typ/story, status/abgenommen, bereich/frontend, bereich/test]
aliases: [E2E-Specs zählen den Tag in UTC]
status: abgenommen
nachgeschaut: "2026-12-04"
prio: P3
art: Defekt
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-g.md
grund: ""
ersetzt_durch: []
entgangen_bei: [B-730]
wartet_auf: ""
---

# B-1470 · E2E-Specs zählen „heute“ in UTC und scheitern zwischen 0 und 1 Uhr deutscher Zeit

## User Story

Als **Entwickler** möchte ich, dass die E2E-Specs „heute“ so zählen wie der Server (Lerntag, deutsche Zeit), damit ein
Lauf nach deutscher Mitternacht nicht rot wird, obwohl das Produkt richtig rechnet – ein unechtes Rot im Rollengang
kostet eine Nacht Vertrauen.

## Ist-Stand am Code

Seit B-730 rechnet der Server den Lerntag in deutscher Zeit; das Frontend hat dafür `heuteImLerntag()`
(`frontend/src/lib/datum.ts:146`). Specs, die ihre Erwartung aus dem UTC-Kalender ableiten (`grep` nach
`toISOString`/`getUTCDay` über `frontend/e2e`, 2026-12-03):

| Spec | Stelle | Rechnung |
| --- | --- | --- |
| `assistent-klassenarbeit.spec.ts` | `:16` `iso(n)`, genutzt `:62`, `:64`, `:83`, `:90`, `:143` | `Date.now() + n·24h` → UTC-Tag |
| `klassenarbeit-countdown.spec.ts` | `:14`, genutzt `:39`, `:41` | dito |
| `klassenarbeit-stoff-dicht.spec.ts` | `:15`, genutzt `:62` | dito |
| `klassenarbeit-vorbereitung.spec.ts` | `:14`, genutzt `:49`, `:69` | dito |
| `erfolge-woche-frist.spec.ts` | `:27` `now.getUTCDay()` | UTC-Wochentag |
| `auswertung-verlauf.spec.ts` | `:82`, `:106` | **richtig**: rechnet vom `heuteImLerntag()` aus, `toISOString` nur auf einem reinen Tag |

Gemessen im Nachtlauf g (E2E-Lauf 3, Start ~0:10 Uhr deutscher Zeit): `assistent-klassenarbeit.spec.ts:87`/`:126` und
`erfolge-woche-frist.spec.ts:33` rot, beide vorher grün.

## Die echte Lücke

Fünf Specs bauen sich „heute + n“ bzw. den Wochentag aus der UTC-Uhr. Es gibt keine geteilte Rechnung „Lerntag in n
Tagen“, also schreibt jede Spec ihre eigene.

## Offene Punkte

- ~~Wohin gehört die Rechnung?~~ → Entscheidung 1.
- ~~Wie bekommt man eine rote Probe, ohne um Mitternacht zu warten?~~ → Entscheidung 2.

## Entscheidungen

1. **Zwei kleine Funktionen in `src/lib/datum.ts`** neben `heuteImLerntag`: `lerntagIn(tage, jetzt?)` (Lerntag heute + n
   als `DateOnly`-Text, Textrechnung wie `tagDanach`) und `wochentagImLerntag(jetzt?)` (0 = Sonntag, deutsche Zeit). Die
   fünf Specs importieren sie wie schon `auswertung-verlauf`/`tagesplan-*`. Begründung: eine Stelle statt fünf
   Kopien; `datum.ts` ist die eine Zonen-Rechnung des Frontends. **Kosten:** zwei Exporte, die heute nur E2E nutzt.
2. **Rote Probe über Vitest mit fester Uhr** (`2026-12-03T23:30Z` = 00:30 deutscher Zeit, und ein Sonntag 23:30Z =
   Montag), nicht über den E2E-Lauf: der Server der E2E läuft mit echter Uhr, das Fenster lässt sich dort nicht
   herstellen. Die alte UTC-Rechnung als Mutante muss die Vitest-Fälle rot machen. **Kosten:** Die E2E selbst belegen
   nur „grün außerhalb des Fensters“; dass sie im Fenster grün sind, folgt aus der gemeinsamen Funktion, nicht aus
   einem Lauf um Mitternacht.

## Akzeptanzkriterien

1. `lerntagIn(1)` um 00:30 deutscher Zeit nennt den deutschen Morgen, nicht den UTC-Morgen (Vitest, rot mit der alten
   Rechnung).
2. `wochentagImLerntag()` an einem Sonntag 23:30 UTC nennt Montag (Vitest, rot mit `getUTCDay`).
3. Die fünf Specs rechnen nur noch über diese Funktionen; `grep` nach `toISOString().slice`/`getUTCDay` über
   `frontend/e2e` findet nur noch reine Tagesrechnungen.
4. Die fünf Specs laufen grün („N passed“, nicht der Exit-Code), dazu die volle E2E-Suite.

## Schätzung

- **Größe S**. `migration: nein`, `vertragsbruch: nein`, `wo: frontend` (Lib + E2E).
- **Risiken:** Die Kommentare der Specs nennen „UTC, wie der Server zählt“ – mitziehen. Die volle E2E-Suite dauert lange;
  eigene Ports.
- **Angriffsplan:** Vitest-Fälle rot gegen eine UTC-Fassung → Funktionen → Specs umstellen → `tsc -b`, Vitest, die fünf
  Specs, volle E2E.
- **Testweg:** `src/lib/datum.test.ts` (neu oder ergänzt), E2E der fünf Specs und volle Suite mit eigenen Ports.

## Verlauf

- **2026-12-03** — angelegt im Nachtlauf g ([Protokoll](../pm-sitzung-2026-12-03-g.md)), aus E2E-Lauf 3.
- **2026-12-03** — Nachtlauf l ([Protokoll](../pm-sitzung-2026-12-04-l.md)): am Code gegrept (fünf Specs falsch,
  `auswertung-verlauf` richtig), ausformuliert, autonom gegrillt (Freigabe 1, `art: Defekt`), geschätzt.
- **2026-12-03** — `in-arbeit`, gebaut: `lerntagIn`/`wochentagImLerntag` in `frontend/src/lib/datum.ts:166-174`; sechs Specs
  umgestellt, `klassenarbeit-countdown.spec.ts` prüft jetzt genau „in 5 Tagen“. Vitest 1806/1806 (164 Dateien).
  - AK 1 → `datum.test.ts` „zählt ‚heute + n‘ vom Lerntag aus …“, Mutante N1 (alte UTC-Rechnung) → rot.
  - AK 2 → `datum.test.ts` „nennt den Wochentag der Lernwoche …“, Mutante N2 (`getUTCDay`) → rot.
  - AK 3 → `grep -rn "toISOString().slice\|getUTCDay" frontend/e2e/` leer (gemessen nach dem Umbau).

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | N1 lerntagIn in UTC | `datum.ts:168` | rot | rot |
  | N2 Wochentag in UTC | `datum.ts:173` | rot | rot |

- **2026-12-03** — `frontend-reviewer`: keine 🔴/🟡, fünf 🟢 (ohne Zählung). Behoben: beide Vitest-Fälle laufen in
  `inZone("America/New_York")`, dazu ein Sommerzeit- und ein Rückwärts-Fall (`lerntagIn(-1)` über ein Monatsende); der
  veraltete Kommentar „rechnet der Server in UTC“ in `GamificationPanels.test.tsx`. Danach neu gemessen: N1, N2 rot, dazu
  **N3** (`lerntagIn` über die lokale Uhr, `getDate()` + `toLocaleDateString("sv-SE")`) → rot – vorher wäre N3 auf einem
  Rechner in deutscher Zeit grün geblieben. Nicht übernommen, bewusst: `klassenarbeit-abweichung.spec.ts:22` und
  `tagesplan-schatten.spec.ts:30-37` rechnen schon in deutscher Zeit, nur mit eigener Kopie – kein Defekt; die
  Sekunden-Lücke um Mitternacht zwischen POST und Prüfung in `klassenarbeit-countdown` trifft jede Datums-Spec gleich.
- **2026-12-03** — AK 4: die sechs Specs **8 passed** (Ports 5274/5194, 22:03 UTC), volle E2E-Suite **223 passed**, kein
  `failed`/`flaky` (gelesen an der Zusammenfassung, nicht am Exit-Code). Vitest 1806/1806, `tsc -b` grün.
- **2026-12-03** — **rote Probe im echten Fenster** (Rollengang Entwickler): Start 23:02:20 UTC = 00:02 deutscher Zeit, ein
  Playwright-Lauf mit den Fassungen von `f3c4c208` als `zz-alt-*`-Kopie neben den neuen. Erwartet: alt rot, neu grün.
  Gemessen: alt **3 failed** – `assistent-klassenarbeit:87` und `:140` (`getByText('Frühestens am 05.12.2026')` nicht
  sichtbar, die Seite nennt den deutschen Tag), `erfolge-woche-frist:33` (erwartet „noch 4 Tage inkl. heute“, gezeigt
  „noch 3 Tage“); alt `klassenarbeit-countdown` grün (nur wegen der Toleranz `/in [45] Tagen/`). Neu: alle vier **ok**.
  Die Kopien danach gelöscht (`git status` sauber).
- **2026-12-03** — **abgenommen.** Commit `be7b1764`; Review siehe oben; Zähler Sprint 2: 0.
