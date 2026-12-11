---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [Problemwörter zeigen Formel roh]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-10-c.md
grund: ""
ersetzt_durch: []
nachgeschaut: ""
wartet_auf: ""
---

# B-1673 · Die schwachen Wörter der Auswertung zeigen eine Formel roh

`frontend/src/vater/VaterAuswertung.tsx:444-445` setzt `w.front`/`w.back` als Zeichenkette; eine Mathe-Karte stünde dort
als LaTeX. Dieselbe Reparatur wie im Lernstand (B-1480-Review, Nachtlauf c 2026-12-10) und im Positionsbericht (B-1670):
`MathText`. Nicht im Sprint mitgenommen: die Seite braucht einen eigenen Komponententest mit mehreren gefälschten Abrufen,
und das Sprint-Ziel (Lernstand, Rückmeldungen, Positionsbericht) hält ohne sie.

## User Story

Als **Vater** möchte ich in den Problemwörtern der Auswertung Wort, Übersetzung und die letzte falsche Antwort einer
Formel-Karte gesetzt sehen, damit ich lesen kann, woran mein Kind scheitert.

## Ist-Stand am Code

- `VaterAuswertung.tsx:444` `{w.front}`, `:445` `{w.back}`, `:448` `„{w.lastWrongAnswer}“` – alle roh. `:448` ist die Antwort
  des Kindes, dieselbe Satzart wie B-1603 (`VaterLernstand.tsx:360` setzt sie seitdem mit `MathText`).
- Grep `{x.front}`/`{x.back}`/`{x.word}`/`…Answer}` über `frontend/src`: übrig sind Editoren und der Vokabel-Store, also
  Quelltext, der bearbeitet wird – dort bleibt er roh.

## Offene Punkte

1. ~~Nur die zwei Zellen der Story oder auch die Antwort?~~ → Entscheidung 1.
2. ~~Wie testen ohne nachgebauten Bildschirm?~~ → Entscheidung 2.

## Entscheidungen

Allein gegrillt (Defekt, Freigabe 1).

1. **`MathText` an `:444`, `:445` und `:448`.** *Begründung:* dieselbe Zeile, dieselbe Satzart wie B-1603; `MathText` lässt Text
   ohne `$` als Textknoten. *Kosten:* keine.
2. **`Problemwoerter` wird exportiert** und allein gerendert, ein gefälschter Abruf (`childProblemWords`) – ein Baustein, kein
   nachgebauter Bildschirm. *Kosten:* ein Export mehr.

## Akzeptanzkriterien

1. Wort (`front`) einer Formel-Karte steht gesetzt. *Rot, wenn:* `:444` roh bleibt.
2. Übersetzung (`back`) steht gesetzt. *Rot, wenn:* `:445` roh bleibt.
3. Die letzte falsche Antwort steht gesetzt, in „…“. *Rot, wenn:* `:448` roh bleibt.

## Schätzung

- **Größe XS**, `wo: frontend`, keine Migration, kein Vertragsbruch.
- **Testweg:** Vitest `VaterAuswertung.problemwoerter.test.tsx`, eine Mutante je Zelle; E2E `auswertung-verlauf` (liest die
  Tabelle „Problemwörter“) als Regressionszeuge.

## Verlauf

- **2026-12-10** — angelegt im Nachtlauf Spur c ([Protokoll](../pm-sitzung-2026-12-10-c.md)), 🟡-Nebenfund des
  `frontend-reviewer` zu Sprint 1, außerhalb des Diffs (ohne Zählung).
- **2026-12-11** — ausformuliert, allein gegrillt (Defekt, Freigabe 1), geschätzt XS im Nachtlauf Spur c
  ([Protokoll](../pm-sitzung-2026-12-11-c.md)); `:448` (Antwort des Kindes) beim Grep dazugenommen.
- **2026-12-11** — gebaut im Nachtlauf Spur c, Sprint 1. Rote Probe `VaterAuswertung.problemwoerter.test.tsx`: erwartet 3
  gesetzte Formeln, gemessen 0 (rot). AK 1 → Mutante F6 (`{w.front}`, `VaterAuswertung.tsx:446`) rot; AK 2 → F7 (`:447`) rot;
  AK 3 → F8 (`:450`) rot. Review `frontend-reviewer`: keine 🔴/🟡; 🟢 `as` → `satisfies` behoben, 🟢 breite Formel am Handy
  nicht verfolgt (ungemessen).
- **2026-12-11** — **abgenommen**. Rollengang maschinell: E2E `auswertung-verlauf` passed (liest die Tabelle „Problemwörter“
  samt getippter Antwort); eine Formel-Karte fährt keine E2E – der Beleg dafür ist der Vitest mit drei Mutanten.
