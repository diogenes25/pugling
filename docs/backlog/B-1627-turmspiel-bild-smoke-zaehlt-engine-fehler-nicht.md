---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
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
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1627 · Turmspiel: Der Bild-Smoke zählt Engine-Fehler nicht und hat selbst einen

## User Story

Als **Entwickler** möchte ich, dass `smoke_screens` wie `smoke_level` und `smoke_writing` jeden Engine-Fehler als
Abweichung zählt, damit ein Lauf mit Fehlermeldung nicht mehr „0 Abweichungen“ meldet und eine Handy-APK nicht auf
einem stillen Fehler aufbaut.

## Ist-Stand am Code (main `515597ff`)

- `game/tests/smoke_screens.gd:18` (`_ready`) registriert keinen Logger; `:313` schreibt „bild fertig, %d
  Abweichungen“ allein aus `_failed`. Gemessen: ein Lauf loggt `ERROR: Parameter "material" is null.` (at
  `material_get_instance_shader_parameters`, Dummy-Renderer) und endet mit „0 Abweichungen“, exit 0.
- `smoke_level.gd:47–60` und `smoke_writing.gd:21–34` tragen je eine eigene, gleichlautende Klasse `ErrorCount`
  (seit Sprint 203) und prüfen sie am Ende (`smoke_level.gd:71/100`, `smoke_writing.gd:53`).
- **Ursache der Meldung**, eingegrenzt im Smoke: Sie fällt zwischen „Stufe 2“ (Startseite mit dem **roten** Ritter
  wird freigegeben) und „Ritter anlegen“ (`smoke_screens.gd:125–127`). Mit `Models.tint` als No-op: 0 Meldungen statt 1.
  `game/world/models.gd:79–90` (`tint`) gab jeder Oberfläche ein frisches `material.duplicate()`, das nur der Mesh
  hielt; beim Freigeben starb das Material vor der Render-Instanz, die es noch nannte. Mini-Proben außerhalb des
  Smokes (Look allein, in `HomeStage`, im Control-Halter, 0–3 Frames) reproduzieren es nicht – die Reihenfolge
  der Freigabe im vollen Bildschirmwechsel gehört dazu.
- Zweiter Aufrufer von `Models.tint`: `game/combat/enemies.gd:48` (getönte Skelette). Niemand verändert ein getöntes
  Material nachträglich (`grep albedo_color =`, `surface_override_material`: nur Lesezugriffe in `smoke_level.gd`).
- `tests/smoke_export.sh:31–33` prüft die Schlusszeile „fertig, 0 Abweichungen“ – zählt der Smoke Engine-Fehler,
  fängt der Export-Lauf sie damit mit.

## Die echte Lücke

Zwei Smokes zählen Engine-Fehler, der dritte nicht, und der dritte hat genau so einen Fehler. Der Zähler darf erst
kommen, wenn die Meldung weg ist, sonst ist das Tor ab dem ersten Lauf rot.

## Entscheidungen (autonom gegrillt, Nachtlauf d 2026-12-13, Freigabe 1 – `Defekt`)

1. **Getönte Materialien werden je Ausgangsmaterial und Farbe einmal angelegt und für die Sitzung gehalten**
   (`Models._tinted`, statischer Cache wie `tower_weapon.gd:22`). Begründung: das Material überlebt dann jede
   Instanz, die es nennt; gleiche Tönung teilt sich ein Material. Kosten: ein paar Materialien bleiben bis Spielende
   im Speicher (je Skin- und Gegnerfarbe eines je Oberfläche).
2. **Ein gemeinsamer Zähler `EngineErrors`** (`game/tests/engine_errors.gd`) statt einer dritten Kopie;
   `smoke_level` und `smoke_writing` nehmen ihn ebenfalls. Kosten: neue `class_name` braucht einmal `--import`.
3. ~~Ob `smoke_export.sh` zusätzlich `ERROR:` greppen soll~~ – nein: die Schlusszeile trägt die Zählung, und die
   Leck-Meldungen beim Beenden (`RID allocations … leaked at exit`) kämen sonst als falsches Rot dazu.

## Akzeptanzkriterien

1. `smoke_screens` meldet keinen Engine-Fehler mehr (Fix an `Models.tint`).
2. `smoke_screens` zählt Engine-Fehler als Abweichung: mit der alten `tint` endet er rot (exit 1, „die Engine meldet
   keine Fehler (1)“).
3. `smoke_level` und `smoke_writing` zählen weiter (gemeinsame Klasse), alle drei Smokes grün.

## Schätzung

- **Größe S**, nur `game/` (`world/models.gd`, `tests/engine_errors.gd`, drei Smokes), keine Migration, kein Vertrag.
- **Risiken:** geteiltes Material über alle Skelette einer Art – nur wenn jemand es später ändert (geprüft: niemand).
- **Angriffsplan:** Ursache eingrenzen → Fix → Zähler → rote Probe (alte `tint`) → alle drei Smokes + Regeltests.
- **Testweg:** `smoke_screens`, `smoke_level`, `smoke_writing`, `run_tests.gd`, `tests/smoke_export.sh`.

## Verlauf

- **2026-12-10** — angelegt aus Sprint 203; bewusst nicht im Sprint, weil das Sprint-Ziel ohne sie erreicht ist.
- **2026-12-12** (Nachtlauf d) — `idee` → `ausformuliert` → `gegrillt` → `geschaetzt` → `in-arbeit` (Sprint 240).
  Befund reproduziert: auf `515597ff` (nach LF-Checkout, siehe [B-1810](B-1810-turmspiel-smoke-rot-bei-crlf-checkout.md))
  `smoke_screens` exit 0, „0 Abweichungen“, 1× `Parameter "material" is null`. Eingrenzung: Marker im Smoke
  (Fehler nach „Stufe 2“, vor „skin angelegt“), Probe `tint` als No-op → 0 Meldungen.
  **Rote Probe AK 2** (erwartet rot/1, gemessen): alte `models.gd` eingespielt → exit 1,
  „ABWEICHUNG: die Engine meldet keine Fehler (1)“, „bild fertig, 1 Abweichungen“; mit Fix exit 0, „0 Abweichungen“.
  AK 1 → derselbe Lauf mit Fix: 0 Engine-Fehler (vorher 1).
  AK 3 → `smoke_writing` exit 0, „0 Abweichungen“; `smoke_level` siehe unten; Regeltests 150/0.
  `smoke_level` exit 0, „check fertig, 0 Abweichungen“ (zählt weiter über `EngineErrors`).
- **2026-12-12** (Nachtlauf d) — **Review: `general-purpose`-Agent als GDScript-Reviewer** (kein eigener
  Turmspiel-Reviewer). Kein 🔴, drei 🟡:
  (1) Cache-Schlüssel `color.to_html()` klemmt auf 8 Bit – Gold (1,25) und 1,0 fielen zusammen → **behoben**
  (`var_to_str(color)`), Regeltest `test_a_colour_brighter_than_white_gets_its_own_copy` (`tests/test_model_tint.gd`);
  Probe `to_html` zurück → genau dieser Fall rot („got 0.625 and 0.625“), 152 Tests, 1 failed. **Zählt (1).**
  Dazu `test_the_same_material_and_colour_share_one_tinted_copy`; Probe Cache aus (`or true`) → genau dieser Fall rot.
  Beide Proben in `tests/rote_probe.sh`.
  (2) Fehler beim Beenden nach der Schlusszeile würden nicht gezählt → **geprüft, ohne Codeänderung**: das Logende
  nach „bild fertig“ ist mit und ohne Fix gleich (3× `RID allocations … leaked at exit`, je 16/23/1, plus zwei
  WARNINGs) – der Fix hat keinen Fehler ans Ende verschoben. `smoke_export.sh` grept `ERROR:` bewusst nicht
  (Entscheidung 3: die Leck-Meldungen stehen in jedem Lauf). Ohne Zählung.
  (3) Kommentar sagte nicht, dass die Kopie geteilt ist → nachgezogen, ohne Zählung (nur Kommentar).
  🟢: `*.import text eol=lf` in `game/.gitattributes` ergänzt (Import schrieb alle `.import` mit LF um); `run_tests.gd`
  nimmt ebenfalls `EngineErrors` statt einer vierten Kopie – beide ohne Zählung.
  Regeltests nach den Fixes **152/0**. **Zähler Sprint 240: 1.**
- **2026-12-12** (Nachtlauf d) — `in-arbeit` → `abgenommen` (Sprint 240). Rollengang als Maschinenlauf gegen das
  exportierte Testpaket (Stempel `16:19 · 515597ff+`): `smoke_screens` exit 0 / 0 Abweichungen, `smoke_writing`
  exit 0 / 0, `smoke_level` Engine-Fehler 0, zwei Last-Zeitmessungen einzeln nachgefahren grün (Protokoll,
  Runde 240). Regeltests 152/0. Review: `general-purpose`-Agent als GDScript-Reviewer. Commit siehe
  `git log --grep "Sprint 240"`.
- **2026-12-12** (Nachtlauf d, Retro 241) — nachgeschaut an `4545412d`: kein Durchschlupf; im vollen Smoke-Lauf
  von Sprint 241 meldet `smoke_screens`/`smoke_writing` 0 Engine-Fehler.
