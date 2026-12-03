---
tags: [typ/story, status/abgenommen, bereich/training, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Aufräumen
groesse: S
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-03-efgh-merge.md
grund: ""
ersetzt_durch: []
wartet_auf: ""
---

# B-1495 · „Meine Wörter“ zeigt und liest Formeln als LaTeX

`frontend/src/sohn/WortZeile.tsx` ~27–30 gibt `word.translation` roh aus, und der neue Vorlesename aus B-1244 ebenso. Ein Eintrag mit `$…$` erscheint dort als LaTeX und wird so vorgelesen – anders als auf der Karte (B-638). Lösung: `<MathText>` für den sichtbaren Text, `spokenMath(…, t("play.formula"))` für den Namen. Randfall.

## User Story

Als **Sohn** möchte ich in „Meine Wörter“ eine Formel so sehen wie auf der Karte, damit ich sie wiedererkenne und mein
Screenreader kein LaTeX vorliest.

## Ist-Stand (Basis f3c4c208)

- `frontend/src/sohn/WortZeile.tsx:27` setzt die Vorgabe als `{word.translation}`, roh.
- `frontend/src/sohn/WortZeile.tsx:30` reicht dieselbe Vorgabe als `prompt` in den Knopfnamen (`words.revealFor`/`hideFor`).
- `frontend/src/sohn/WortZeile.tsx:34` setzt die Lösung als `{word.word}`, roh.
- Die Karte setzt dieselben Felder mit `MathText` (`sohn/Lektion.tsx`, B-638). Die Ansage nennt eine Formel „Formel“
  (`spokenMath`, `lib/mathText.ts`).

## Die echte Lücke

Drei Stellen einer Zeile. Ein Formel-Eintrag entsteht über den Vokabel-Store (E2E `formel.spec.ts`, Test 1 legt genau
so einen an). Er stünde in „Meine Wörter“ als `Löse $x^2 = 9$`.

## Entscheidungen

*Autonom gegrillt (Freigabe 1, `Aufräumen`), Nachtlauf j 2026-12-04.*

1. **Vorgabe und Lösung über `MathText`, der Knopfname über `spokenMath(…, t("play.formula"))`.** Begründung: Das sind
   dieselben Bausteine wie auf der Karte (B-638, Entscheidung 5). **Verworfen:** den Knopfnamen roh lassen (er läse
   LaTeX vor). **Kosten:** keine. Ohne `$` bleibt jeder Text ein nackter Textknoten.

## Akzeptanzkriterien

1. Eine Vorgabe und eine Lösung mit `$…$` stehen gesetzt da, ohne `$`. *Rot, wenn:* eine der beiden Stellen roh rendert.
2. Der Knopfname sagt „Formel“ statt des Quelltexts. *Rot, wenn:* der Name `$a^2$` enthält.

## Schätzung

**Größe: S** – eine Datei, zwei Vitest-Fälle in `Wissensgrad.test.tsx`. Keine Migration, kein Vertragsbruch.
**Risiko:** keins; ohne `$` unverändert (Bestandsfälle in `Wissensgrad.test.tsx` halten das). **Testweg:** Vitest; der
Rollengang Sohn läuft über die E2E `formel.spec.ts` (Karte), „Meine Wörter“ selbst nur per Komponententest.

## Verlauf

- **2026-12-03** — angelegt bei der Orchestrierung der Nachtläufe e–h (🟢-Hinweis aus dem Merge-Review).
- **2026-12-04** — Nachtlauf j: ausformuliert (Ist-Stand gegen f3c4c208 belegt, Behauptung „~27–30“ stimmt; dazu die
  Lösung in Z. 34), autonom gegrillt (Freigabe 1, `Aufräumen`), geschätzt (S). Im Sprint 1 neben B-1461 gebaut.
- **2026-12-04** — gebaut (5a8718a8): Vorgabe und Lösung über `MathText`, Knopfname über `spokenMath`. Belege: zwei
  neue Fälle in `Wissensgrad.test.tsx` (13 grün), Mutanten W1–W3 rot (Vorgabe roh, Lösung roh, Knopfname mit
  Quelltext), Vitest gesamt 1831 grün. Rollengang: nur Komponententest, ausdrücklich benannt (siehe
  `docs/pm-sitzung-2026-12-04-j.md`). `frontend-reviewer`: sauber. **abgenommen.**
