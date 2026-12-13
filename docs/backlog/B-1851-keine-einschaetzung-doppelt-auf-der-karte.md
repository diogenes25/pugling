---
tags: [typ/story, status/abgenommen, bereich/frontend, rolle/supervisor]
aliases: [„noch keine Einschätzung“ doppelt]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/pm-sitzung-2026-12-13-g.md (Rollengang an der Kopie, Sprint 270)
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
---

# B-1851 · „noch keine Einschätzung“ steht auf der Vater-Karte zweimal

Rollengang an der Kopie der echten DB am 2026-12-13 (375 px): Friedrichs nächste Arbeit ist Mathe, für Mathe gibt es
keine Notenstufe. Die Karte sagt darum zweimal dasselbe – „📊 Notenstufe: noch keine Einschätzung“ und auf der Arbeitszeile
„Mathe: Klassenarbeit · in 3 Tagen … · noch keine Einschätzung“. Ursache: `BlickZeilen` (`frontend/src/vater/VaterDashboard.tsx`)
hängt `chanceText(test)` an die Arbeitszeile, auch wenn `lernstandText` die fehlende Stufe schon nennt. Richtig wäre wohl: den
Zusatz an der Arbeit nur zeigen, wenn die Notenstufen-Zeile ein **anderes** Fach nennt (heute nie, weil die Stufe dem Fach der Arbeit
folgt) – also ganz streichen und AK 5 von B-748 über die Notenstufen-Zeile halten. Bewusst nicht im Lauf g behoben: der
Freigabe-Zähler stand bei 5, das Sprint-Ziel hält ohne die Änderung (AK 5 erfüllt, nur doppelt).

## Entscheidung (im Auftrag des Nutzers, 2026-12-13)

Der Nutzer hat am 2026-12-13 im Dialog beauftragt: „bau B-1851 gleich mit“. Die Stufen ausformuliert → gegrillt → geschätzt liefen darum
in einem Schritt. **Der Zusatz an der Arbeitszeile bleibt in einem Fall:** wenn die Arbeit kein Fach hat und die Notenstufen-Zeile darum
die Stufe eines **anderen** Fachs zeigt (`ChildrenGlanceService.LevelAsync`). Dann sagt nur die Arbeitszeile, dass es für diese Arbeit
keine Einschätzung gibt. Das „ganz streichen“ oben ist damit verworfen. Ohne Stufe sagt es nur die Notenstufen-Zeile.

## Akzeptanzkriterien

1. Je Karte steht „noch keine Einschätzung“ höchstens einmal.
2. Hat eine Arbeit keine Einschätzung, sagt die Karte das, entweder auf der Notenstufen-Zeile oder auf der Arbeitszeile.

## Verlauf

- **2026-12-13** — angelegt aus dem Rollengang des Nachtlaufs g (Sprint 270).
- **2026-12-13** — gebaut und abgenommen (Sprint 271, Auftrag des Nutzers). Senke `chanceText(test, level)` in `frontend/src/vater/blick.ts`.
  - AK 1, Arbeit ohne Stufe: einmal, auf der Notenstufen-Zeile → `frontend/src/vater/blick.test.ts:96`,
    `frontend/src/vater/VaterDashboard.test.tsx:191`, E2E `frontend/e2e/vater-morgenblick.spec.ts:50` (Seed-Kind „Aa-Morgen ohne
    Stufe“, Mathe-Arbeit). Mutante F10 (`level != null` gestrichen) → rot; die E2E unter derselben Mutante → rot an `toHaveCount(1)`
    (2 statt 1).
  - AK 2, Arbeit ohne Fach neben der Stufe eines anderen Fachs: die Arbeitszeile sagt es → `blick.test.ts:98`,
    `VaterDashboard.test.tsx:196-198`. Mutanten F4 und F11 (die Stufe wird nicht an `chanceText` gereicht) → rot.
  - Rollengang an der Kopie (:5207, 375 px): Friedrichs Karte zeigt „Notenstufe: noch keine Einschätzung“ einmal, die Arbeitszeile
    „Mathe: Klassenarbeit · in 3 Tagen, Mi 16.12.2026 · 2 Noten fehlen“. Die Karte ist 283 px hoch statt 303 px.
  - `frontend-reviewer`: kein 🔴/🟡; vier 🟢 (Kommentare zur Herkunft der Arbeit, veraltetes „zwei Kinder“), alle nachgezogen.
