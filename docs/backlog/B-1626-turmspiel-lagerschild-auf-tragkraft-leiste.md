---
tags: [typ/story, status/in-arbeit, bereich/turmspiel, rolle/student]
aliases: []
status: in-arbeit
prio: P3
art: Defekt
groesse: S
wo: game
migration: nein
vertragsbruch: nein
quelle: Sprint 203, Emulator-Rollengang bzw. Review am 2026-12-10 (docs/pm-sitzung-2026-12-10-turmspiel.md)
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: "Vater: Runde am Handy"
---

# B-1626 · Turmspiel: Das Schild eines eingelagerten Wortes liegt auf der Tragkraft-Leiste des Ritters

Steht der Ritter im Lager, liegt das Schild des Wortes auf dem Platz unter dem Zelt genau auf seiner Tragkraft-Leiste
(Bücher und Fortschritt aus B-1623); im Emulator auf der Lichtung zu sehen („quay“ über den Bücherplätzen). Beides
bleibt lesbar, aber die Leiste ist halb verdeckt. Kandidaten: die Leiste über den Kopf, die Wortschilder der
Lagerplätze kleiner oder höher. Nicht entgangen: gefunden beim Rollengang vor der Abnahme von B-1621/B-1623.

## User Story

Als **Sohn** möchte ich im Lager meine Tragkraft-Leiste und die eingelagerten Wörter zugleich lesen, damit ich sehe,
wie viele Wörter ich noch nehmen kann.

## Ist-Stand am Code (main `515597ff`)

- `game/ui/overlay.gd:57–61`: das Schild eines eingelagerten Buchs steht 1,1 m über dem Buch (18 pt, blass).
- `overlay.gd:114` und `:141–155` (`_draw_strength`): die Tragkraft-Leiste beginnt 44 px unter den Füßen
  (4 Bücher à 18×22, Balken bis +76 px).
- Die Lagerplätze liegen im Kreis um das Zelt (`WordBooks.slot_position`), der Held steht zum Einlagern dazwischen
  (`smoke_level.gd:726`, 1,8/0,6 vom Zelt) – ein Platz unter oder neben ihm projiziert auf seine Leiste.
- Dieselbe Ursache wie [B-1811](B-1811-turmspiel-schilder-weichen-einander-und-hud-aus.md): kein Schild kennt die
  Fläche des Helden.

## Die echte Lücke

Die Leiste des Helden ist kein Hindernis für Schilder. Der konkrete Fall des Lagers ist der Beleg für B-1811s
Planer: der Held mit seinen Leisten ist gesperrt, das Lagerwort rückt.

## Entscheidungen (autonom gegrillt, Nachtlauf d, Freigabe 1 – `Defekt`)

1. **Das Lagerwort weicht, die Leiste bleibt** (B-1811, Entscheidungen 1–2): die Leiste unter den Füßen ist seit
   B-1623 der Ort, an dem der Sohn seine Tragkraft sucht; sie über den Kopf zu legen träfe die getragenen Wörter.
   Kosten: das Lagerwort steht ein Stück über bzw. unter seinem Platz, solange der Held davor steht.
2. ~~Lagerwörter kleiner~~ – nicht nötig, sie sind schon 18 pt; kleiner wird unlesbar.

## Akzeptanzkriterien

1. Steht der Ritter mitten im vollen Lager, liegt kein Lagerwort auf seiner Leiste, auf ihm oder auf einem anderen
   Schild (`smoke_level`, `_store`).
2. Am Handy: im Lager sind Leiste und Wörter lesbar (Runde des Vaters).

## Schätzung

- **Größe S** auf B-1811 (gleicher Planer, eine Smoke-Prüfung). Keine Migration, kein Vertrag.
- **Testweg:** `smoke_level` (`_check_signs_apart("Lager voll, Ritter mittendrin")`), Regeltest
  `test_a_sign_never_lands_on_what_is_blocked`; Rollengang = Handy-Runde.

## Verlauf

- **2026-12-10** — angelegt aus Sprint 203; bewusst nicht im Sprint, weil das Sprint-Ziel ohne sie erreicht ist.
- **2026-12-12** (Nachtlauf d) — `idee` → `ausformuliert` → `gegrillt` → `geschaetzt` → `in-arbeit` (Sprint 241,
  zusammen mit B-1811).
- **2026-12-12** (Nachtlauf d, Sprint 241) — gelöst über den Planer aus B-1811: Lagerschild und Lagerwörter weichen
  Held, Leisten und getragenen Wörtern aus.
  - AK 1 → `smoke_level` `_store` „Lager voll, Ritter mittendrin" 0 Überdeckungen (11 Schilder, 6 Flächen) und
    „Wort in der Hand" 0 (11/8); Mutant Suche aus → 6 Überdeckungen, Held nicht gesperrt → 1 (rot).
  - AK 2 (lesbar am Handy) bleibt der Runde des Vaters; APK gebaut, nicht installiert.
