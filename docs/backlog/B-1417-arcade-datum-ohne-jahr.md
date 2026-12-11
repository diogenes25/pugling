---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/student]
aliases: [Arcade-Datum ohne Jahr]
status: abgenommen
prio: P3
art: Wunsch
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1415-warteschlange-kleinigkeiten.md
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: 2026-12-10
wartet_auf: ""
---

# B-1417 · Ein kurzes Datum ohne Jahr in der Arcade

Ausgelagert aus B-1415, Punkt 3 (🟢-Hinweis des `frontend-reviewer` zu B-220).

## Ist-Stand am Code

`frontend/src/lib/datum.ts` `arcadeDatum` formatiert ein Datum mit Jahr („bis 20.11.2026“). In der Warteschlange
(`sohn/Warteschlange.tsx`) und an anderen Arcade-Stellen (`KlassenarbeitKarte`, `MyObjectives`, `Lektion`) steht es in
schmalen Zeilen; ein Kind braucht das Jahr bei Fristen der laufenden Woche nicht.

## Offene Punkte

1. Soll `arcadeDatum` eine Kurzform ohne Jahr anbieten (etwa für Tage im laufenden Jahr), und wo gilt sie? Das berührt den
   Wächter `src/lib/datum.test.ts` (B-447) und jede Arcade-Stelle – eine Produktfrage (Lesbarkeit für das Kind), keine
   Reparatur.

## Entscheidungen

*Getroffen stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02).*

1. **`arcadeDatum` lässt das Jahr weg, wenn das Datum im laufenden Jahr liegt** („bis 20.11.“), und zeigt es sonst
   („bis 5.1.2027“) – an allen Arcade-Stellen, die `arcadeDatum` nutzen. Das laufende Jahr kommt aus dem **Lerntag**
   (deutsche Zeit, `heuteImLerntag`), nicht aus der UTC-Uhr oder der Zone des Geräts.
2. Der Wächter `src/lib/datum.test.ts` (B-447) wird **erweitert**, nicht abgeschwächt.

## Akzeptanzkriterien

1. Ein Tag im laufenden Lernjahr erscheint ohne Jahr, einer im nächsten oder vorigen Jahr mit Jahr. Rot, wenn das Jahr
   immer oder nie steht.
2. An der Jahresgrenze zählt der Lerntag: am 31.12. um 23:30 UTC (in Berlin schon der 1.1.) gilt das neue Jahr. Rot, wenn das
   Jahr aus der UTC-Uhr oder der Gerätezone kommt.
3. Ein Zeitstempel (nicht nur ein Tag) folgt derselben Regel. Rot, wenn nur reine Tage gekürzt werden.

## Verlauf

- **2026-12-02** — angelegt (aus B-1415, Nachtlauf Spur b).
- **2026-12-02** — entschieden stellvertretend auf Anweisung des Nutzers (Orchestrierung, 2026-12-02) (Entscheidungen 1–2), ausformuliert, geschätzt (S, frontend, keine Migration) und in-arbeit (Nachtlauf Spur b, Sprint 3).
- **2026-12-02** — gebaut, **angehalten auf `in-arbeit`** (Lauf am Fünfer-Zähler beendet (Sprint 3, Zähler 6 > 5)). `lib/datum.ts` `arcadeDatum`: Jahr weg, wenn das angezeigte Jahr (in der Zone der Anzeige) dem Jahr des Lerntags (`heuteImLerntag`) entspricht; viertes Argument `heute` nur für Tests. Tests in `datum.test.ts`: AK 1 „lässt das Jahr im laufenden Lernjahr weg und zeigt es sonst“, AK 2 „nimmt das laufende Jahr aus dem Lerntag …“ (Uhr fest auf 2026-12-31T23:30Z, Gerätezone Los Angeles), AK 3 „kürzt auch einen Zeitstempel …“; die Zonen-Fälle von B-447/B-517 halten ihre volle Jahreszahl über ein festes `heute` in einem anderen Jahr. **Wächter B-447 erweitert:** Arcade-Quellen rufen `arcadeDatum` mit genau zwei Argumenten (Zone und `heute` sind Testhebel), mit Selbsttest. Jahresunabhängig gemacht (rote Bestandstests, gezählt): `KlassenarbeitKarte.test.tsx`, `MyObjectives.test.tsx`, `Lektion.test.tsx` (Revier Spur c – Freigabe der Orchestrierung, Spur c gemergt), `HistoryTab.test.tsx`; ihre Literale („28.11.“, „16.11.“ …) prüfen weiter das gezeigte Format, das Jahr-Verhalten steht in `datum.test.ts`. Review (`frontend-reviewer`): nichts ab 🟡; 🟢 Parser des Wächters kennt keine Strings/Kommentare (heute ohne Treffer) – zurückgestellt.
- **2026-12-02** — **Mutantenprobe nachgeholt** (Merge-Review, Branch `fix-1203-frontend`, `python -I .claude/scripts/mutant-probe.py`, je AK-Fall mindestens eine Mutante, jede muss am benannten Test fallen). Gemessen an `99c0ba7d`:

  | Mutante | Stelle | erwartet | gemessen |
  |---|---|---|---|
  | M1 AK 1 Jahr immer (`jahr === 12345`) | `lib/datum.ts:82` | rot | rot |
  | M2 AK 1 Jahr nie (`jahr > 0`) | `lib/datum.ts:82` | rot | rot |
  | M3 AK 2 Lernjahr aus der UTC-Uhr (`toISOString`) | `lib/datum.ts:75` | rot | rot |
  | M4 AK 2 Lernjahr aus der Gerätezone (`toLocaleDateString("sv")`) | `lib/datum.ts:75` | rot | rot |
  | M5 AK 3 nur reine Tage gekürzt (`&& NUR_TAG.test`) | `lib/datum.ts:83` | rot | rot |
  | M6 AK 3 Jahr der Anzeige aus der Gerätezone | `lib/datum.ts:81` | rot | rot |

  Grundlinie nach dem Zurückspielen grün. Alle AK tragen; **nicht** selbst abgenommen – die Orchestrierung nimmt nach dem Re-Review ab.
- **2026-12-02** — abgenommen (Orchestrierung, Merge der Nachtläufe 2026-12-03). Mutantenprobe M1–M6 rot (f5fd29aa). Belege auf `merge-1203` (92eedda0): .NET-Suite 3164/3164 grün (Release, Exit 0), Vitest 1676/1676, `tsc -b` sauber, `dotnet format --verify-no-changes` sauber; `frontend-reviewer`/`pugling-reviewer` im Merge-Review und Re-Review. Rollengang: E2E `warteschlange`, `konto-waehrung-und-datum` grün (Teil von 10/10, Ports 5211/5181).
- **2026-12-10** — Nachschau (Nachtlauf d, Retro Sprint 1): `arcadeDatum` (`datum.ts:75–84`) vergleicht das Jahr in der Anzeige-Zone mit `heuteImLerntag`; die fünf umgeschriebenen Tests prüfen nur „T.M.“, der neue Wächter meldet heute 0 – kein Befund.
