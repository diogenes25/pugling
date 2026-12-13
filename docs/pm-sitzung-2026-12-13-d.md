# PM-Sitzung: Nachtlauf d – Turmspiel-Defekte (Smoke-Tor, Schilder)

**Datum:** 2026-12-12 abends (Nachtlauf vom 2026-12-13)  ·  **Moderation:** PM (autonom, Nachtlauf Spur d)
**Teilnehmer:** Creator · Vater (Supervisor) · Sohn (~11, Student) · Entwickler
**Ziel:** B-1627, B-1626 und B-1047 abnehmen, begründet anhalten oder auf die Handy-Runde stellen.
**Branch:** `claude/nachtlauf-2026-12-13-d-5b2e4f`, per FF auf main `515597ff` gebracht (der Worktree war auf
`1c6f01fe` angelegt, 49 Commits dahinter) · **Id-Block:** B-1810–B-1819 · **Sprints:** ab 240

Freigaben 1–13 aus `docs/nachtlauf.md` gelten wörtlich. Revier: nur `game/` und seine Smoke-/Testskripte; kein
Backend, keine Migration, kein Server nötig (alle Smokes laufen gegen `FakeApi`). APK darf gebaut, nicht installiert
werden. Reviewer: es gibt keinen Turmspiel-Reviewer – ein **`general-purpose`-Agent als GDScript-Reviewer** mit Brief
auf Korrektheit und die Konventionen in `game/`.

## Runde 1 — Vorstellung & Feedback

Kein Rollengang an der App vor dem Bau: die drei Stories stammen aus der Emulator-Runde vom 2026-11-28 und dem
Rollengang von Sprint 203 (2026-12-10) und sind Spiel-Layout bzw. Prüfwerkzeug. Der Sohn ist die betroffene Rolle
(Lesbarkeit im Lauf), Creator und Vater sind Regressionszeugen.

## Refinement

- **B-1627** (`Defekt`) — am Code belegt und autonom gegrillt (Freigabe 1). Befund reproduziert (1× `Parameter
  "material" is null`, trotzdem „0 Abweichungen“). Ursache eingegrenzt auf `Models.tint`.
- **B-1810** (neu, `Defekt`) — beim Reproduzieren gefunden: der Bild-Smoke ist in einem frischen Windows-Worktree rot
  (CRLF in den mehrzeiligen Literalen). Im selben Sprint bearbeitet (Freigabe 3), Bestand außerhalb des Diffs.

## Sprint 240 — Ziel & Umfang

**Sprint-Ziel (Entwickler):** Jeder der drei Godot-Smokes wird rot, wenn die Engine während des Laufs einen Fehler
meldet, und ist in einem frischen Checkout grün.
**Umfang:** B-1627, B-1810.

**Entwickler-Brief:**

- **Quelle der Wahrheit:** die Schlusszeile „… fertig, N Abweichungen“ jedes Smokes; `tests/smoke_export.sh` liest
  genau sie. Der Zähler gehört also in die Abweichungen, nicht in einen eigenen Grep.
- **Senke:** `Models.tint` ist die eine Stelle, an der getönte Materialien entstehen (Aufrufer: `knight_look.gd:26`,
  `enemies.gd:48`). Der Fix sitzt dort, nicht in `HomeStage` oder im Bildschirmwechsel.
- **Drei Nachbarn:** weitere Schreiber eines Override-Materials – `projectiles.gd:164`, `tower_weapon.gd:114`
  (beide schon mit statischem Cache), `fx.gd` (frische Materialien an kurzlebigen Effekten, nicht getönt); Leser des
  getönten Materials – `smoke_level.gd:1209/1263` (nur lesen); niemand ändert ein getöntes Material nachträglich.
- **Vorhergesagte Brüche (Freigabe 12/13):** keine Liste, kein Zählwert. Die neue `class_name EngineErrors` braucht
  einmal `--import`.
- **Testweg:** rote Probe = alte `tint` im Smoke; `run_tests.gd`, alle drei Smokes, `tests/smoke_export.sh`.

## Iteration 240 — umgesetzt

- **`game/world/models.gd`** (`tint` → `_tinted`): getönte Materialien je Ausgangsmaterial und genauer Farbe einmal,
  für die Sitzung gehalten. Behebt `ERROR: Parameter "material" is null` beim Freigeben des roten Ritters.
- **`game/tests/engine_errors.gd`** (`EngineErrors`): ein Logger für alle – `smoke_screens` (neu), `smoke_level`,
  `smoke_writing` und `run_tests.gd` (bisher drei gleiche innere Klassen `ErrorCount`).
- **`game/.gitattributes`**: LF für `.gd/.tscn/.tres/.godot/.cfg/.import` (B-1810).
- **`game/tests/test_model_tint.gd`** + zwei Proben in `tests/rote_probe.sh`.
- **Rote Proben** (je erwartet/gemessen): alte `tint` → `smoke_screens` 1 Abweichung „die Engine meldet keine Fehler
  (1)“, exit 1 (mit Fix 0, exit 0); CRLF-Checkout → `smoke_screens` 2 Abweichungen (mit LF 0); `to_html`-Schlüssel →
  genau `test_a_colour_brighter_than_white_gets_its_own_copy` rot; Cache aus → genau
  `test_the_same_material_and_colour_share_one_tinted_copy` rot.
- **Verifikation:** Regeltests 152/0; `smoke_screens`, `smoke_writing`, `smoke_level` je exit 0, 0 Abweichungen
  (Projektordner).
- **Review (`general-purpose`-Agent als GDScript-Reviewer):** kein 🔴; 🟡 Schlüssel `to_html` → behoben (**zählt: 1**);
  🟡 Fehler beim Beenden ungezählt → geprüft, Logende mit/ohne Fix gleich, ohne Codeänderung; 🟡 Kommentar →
  nachgezogen (nur Kommentar, ohne Zählung); 🟢 `*.import` LF, `run_tests.gd` auf `EngineErrors` – ohne Zählung.
  **Zähler Sprint 240: 1.**
- **Fund ohne Behebung:** `smoke_export.sh` hing nach dem Export (adb) → [B-1814](backlog/B-1814-turmspiel-export-smoke-haengt-an-adb.md),
  ohne Zählung (keine Code-Änderung).

## Runde 240 — Re-Review / Abnahme

Der Sprint ändert kein Verhalten des Spiels, das ein Kind sieht, außer dass der rote Ritter beim Bildschirmwechsel
keinen Engine-Fehler mehr wirft. Rollengang als Maschinenlauf gegen das **exportierte Paket**
(`build/testpaket/game.pck`, gebaut 16:19 aus dem Sprint-240-Stand; `smoke_export.sh` selbst hing danach, B-1814,
darum die drei Smokes von Hand gegen dasselbe Paket wie im Skript).

- **Entwickler (Rolle des Sprint-Ziels):** abgenommen – siehe Zahlen unten; jeder Smoke zählt Engine-Fehler, im
  frischen Checkout grün.
- **Sohn (Regressionszeuge):** `smoke_screens` fährt Login → Startseite → Truhen → Skins (Kauf, Wechsel) → Lauf →
  Ergebnis; `smoke_level` alle Karten und Szenarien – beide grün aus dem Paket.
- **Vater, Creator (Regressionszeugen):** kein Pfad im Diff (nur `game/`), kein Server berührt.
- **Zahlen aus dem Paket** (Stempel `2026-12-12 16:19 · 515597ff+`): `smoke_screens` exit 0, 65 Zeilen, 0 Abweichungen;
  `smoke_writing` exit 0, 0 Abweichungen; `smoke_level` exit 1 mit 2 Abweichungen – beide Zeitmessungen unter Last
  (Steinturm-Bogen „höchster Punkt 3.4 über Mündung 3.4“ in `_tower_ranks`, Nachladen 1,86 s statt < 1,8 s in
  `_hero_level_and_skin`), Engine-Fehler 0. Einzeln aus demselben Paket nachgefahren (`--only=`): beide exit 0,
  0 Abweichungen. Im Projektordner lief `smoke_level` vollständig grün (exit 0). Bekannter Lastwackler (Memory
  `turmspiel-gdscript`), nicht im Diff: weder Bogen noch Nachladen berührt.

## Retrospektive Sprint 240

**Nachschau:** die drei abgenommenen Stories des Vorsprints im Turmspiel (Sprint 203: B-1620, B-1621, B-1623) –
`nachgeschaut: 2026-12-12` mit benanntem Prüfpunkt je Story im `## Verlauf` (Testzahl 148 gegen 150 nachgerechnet,
AK 5 von B-1621 gegen `smoke_level.gd:735–739`, Proben in `rote_probe.sh:97–107`). Kein Entgangen: der verdeckte
Engine-Fehler stammt aus den Skins (Etappe 4), B-1626 war vor der Abnahme gemeldet. Index vor dem Lauf: 679 von 791.

**Was die eigenen Tore durchgelassen haben:** (1) Ein Smoke ohne Engine-Zählung sah seit Etappe 4 einen Fehler und
meldete „0 Abweichungen“ – Sprint 203 hatte die Zählung in zwei von drei Smokes gebaut, die dritte als Story
liegengelassen. (2) Die Smokes hingen an den Zeilenenden des Checkouts; Sprint 203 hatte das im eigenen Worktree von
Hand umgestellt und nur im Memory notiert. (3) `smoke_export.sh` kann hängen statt rot zu werden (B-1814).

**Der eine Mechanismus (nur Vorschlag, Freigabe 3):** eine Smoke-Probe nach dem Vorbild von `rote_probe.sh` –
`tests/smoke_probe.sh` startet jeden Smoke einmal mit einer Umgebungsvariable, die beim Start `push_error("probe")`
auslöst, und verlangt exit 1. Das hätte (1) am Tag der Einführung der Zählung gezeigt, dass `smoke_screens` sie nicht
hat, und hält künftig jeden neuen Smoke an derselben Regel. Kosten: ein Lauf je Smoke (~2 min für `smoke_level`
allein mit `--only`). Nicht gelandet.

**Bewusst ungedeckt:** der Hänger von `smoke_export.sh` (B-1814) – ein `timeout` im Skript wäre der billige Teil,
die Ursache (adb erbt die Pipe) ist nicht belegt.

## Refinement Sprint 241

- **B-1047** (`Defekt`, Bündel aus sechs Befunden) — nach „Teilen und Zusammenlegen“ geteilt (Freigabe 3):
  Punkte 1–4 → **B-1811** (`Defekt`, gemeinsame Ursache: kein Ort entscheidet, wo ein Schild stehen darf); Punkt 5 →
  **B-1812** (`Frage`: Vorrang von Banner und Meldezeile); Punkt 6 → **B-1813** (`Frage`: Zielstick-Ecke gegen Burg,
  erst Handy-Runde). B-1047 `verworfen` mit `grund: geteilt`.
- **B-1626** (`Defekt`) und **B-1811** am Code ausformuliert und autonom gegrillt (Freigabe 1); B-1626 ist der
  konkrete Fall von B-1811 (Leiste des Helden als Sperre).
- **Angehalten:** B-1812 und B-1813 (`Frage`, `ausformuliert`) – die gebrauchten Entscheidungen stehen unter
  „Offene Fragen an den Vater“.

## Sprint 241 — Ziel & Umfang

**Sprint-Ziel (Sohn):** Im Lauf liegt kein Schild auf einem anderen, auf HUD, Pause-Knopf oder Liste, auf dem Helden
oder seinen Leisten – im vollen Lager und am Turm mit „▲ Verbessern“ gemessen.
**Umfang:** B-1811, B-1626.

**Entwickler-Brief** (vor dem Bau als Plan festgelegt, hier nach dem ersten Entwurf des Planers nachgetragen – der
Brief kam zu spät ins Log, siehe Retro):

- **Senke:** `Overlay.plan(screen)` – jedes Schild auf dem Feld entsteht im Overlay; vor dem Zeichnen setzt ein
  `LabelLayout` alle. Keine zweite Stelle (Banner/Meldezeile sind B-1812).
- **Drei Nachbarn:** weitere **Leser** der Knopf-Flächen: `LevelControls.covers` (Zielstick) – dieselbe Liste,
  ausgelagert nach `shown_rects()`, Verhalten gleich; **Zurückhaltendes an derselben Ausgabe:** der kurze Name statt
  der vollen Bedeutung für ferne Türme (`short_label`) bleibt vor dem Layout; **andere Leser derselben Zahl:**
  `store_sign()` wird von `smoke_level.gd:736` gelesen (AK 5 von B-1621) – unverändert, das Layout verschiebt nur
  die gezeichnete Stelle.
- **Vorhergesagte Brüche:** keine Liste, kein Zählwert; neue `class_name LabelLayout` → `--import`.
- **Testweg:** `test_label_layout.gd` mit Probe je Fall in `rote_probe.sh`; `smoke_level` `_check_signs_apart` an
  zwei Stellen im Lager und am bereiten Turm, rote Probe je Sperre; volle Smokes; Export-Paket; APK.

## Iteration 241 — umgesetzt

- **`game/ui/label_layout.gd`** (neu): Planer; **`overlay.gd`**: `plan()` vor `_draw`, `TowerSign` trennt Lage und
  Zeichnen, `_pill_rect`/`_pill_in`; **`controls.gd`**: `shown_rects()`; **`level.gd`**: setzt `overlay.buttons`.
- **Eigene Funde beim Bauen (Zähler, Freigabe 11):**
  1. Im vollen Lager blieb 1 Überdeckung: eine Rand-Plakette oben rechts saß zwischen Bildrand und Aufheben-Liste
     (992,110, 260×336) fest – senkrecht kein Platz in 300 px → Planer weicht bei gleicher Entfernung zuletzt seitlich
     aus; Regeltest `test_a_sign_caught_between_the_top_edge_and_a_tall_list_moves_sideways`. **Zählt (1).**
  2. Die erste Smoke-Prüfung war tautologisch: sie zählte `layout.overlaps()`, und eine weggelassene Sperre fehlte
     dann auch in der Zählung – alle drei Sperr-Mutanten (Held, Knöpfe, getragene Wörter) blieben grün → der Smoke
     misst HUD, Knöpfe und Held selbst. **Zählt (2).**
  3. Die Probe „Reihenfolge oben/unten“ ließ `…on_the_nearer_side` grün (der Fall hat keinen Gleichstand) → eigener
     Fall `test_at_the_same_distance_above_and_below_a_sign_moves_up`, neue Probe für die Entfernungsregel.
     **Zählt (3).**
- **Rote Proben** (je erwartet rot, gemessen):
  - Planer ohne Ausweichen (`REACH * 0`): Lager 6 Überdeckungen, Turm 1 → beide rot.
  - Held nicht gesperrt: Lager 1 Überdeckung (B-1626) → rot; Turm 0 (dort kein Schild auf ihm).
  - Knöpfe nicht gesperrt: Lager 2, Turm 1 → rot.
  - HUD nicht gesperrt: Lager 1 → rot.
  - Getragene Wörter nicht gesperrt: **ungemessen** – in keiner Smoke-Szene (Lager mit Wort in der Hand, am Turm,
    hinter dem Turm probiert) liegt ein Schild in Kopfnähe; ein Zusatzfall „hinter dem Turm“ blieb auch mit Mutant
    grün und wurde wieder entfernt. Die Sperr-Mechanik selbst trägt `test_a_sign_never_lands_on_what_is_blocked`.
  - Regeltests: 12 Proben (`rote_probe.sh`, nur die neuen + `models.gd`), 12 rot am benannten Fall, Suite danach
    162/0.
- **Review (`general-purpose`-Agent als GDScript-Reviewer, nur gelesen):** kein 🔴.
  - 🟡 Die nie verborgene Aufheben-Liste schrumpft nicht von selbst; ihr altes Rechteck sperrte leere Fläche (auch die
    260×336 aus Fund 1 können ein Rest sein) → `_pick_panel.reset_size()` in `controls.layout()`. **Zählt (4).**
  - 🟡 „▲ Verbessern" ist breiter als eine kurze Tafel; die festen 49 px oben deckten die Seiten nicht → das
    Pillenrechteck (±4 px Wippen) geht in die `bounds`. **Zählt (5).**
  - Beide Reparaturen sind **ungemessen**: der Smoke misst `plan().signs()`, nicht das Gezeichnete (der Reviewer
    benennt das als blinden Fleck) – in B-1815 festgehalten.
  - 🟡 Rechenlast eines festsitzenden Schilds (200 Kandidaten je Bild) → **eigene Story B-1815**, bewusst nicht im
    Sprint: das Sprint-Ziel hält ohne sie; gemessen, dass sie die roten Zeitprüfungen nicht erklärt (Mutant ohne
    Suche, `REACH = 0`: 11 Abweichungen statt 0–3). Ungezählt.
  - 🟢 Pfeilspitze des Randabzeichens (12 px), Stufenring (2 px), ungeprüfte `REACH`/`GAP`, unbenutztes `taken()`,
    doppelte Pixelwerte in `_hero_bounds` → in B-1815 bzw. als Hinweis; ungezählt.
  - **Zähler Sprint 241: 5** (nicht über 5 – der Lauf darf den Sprint abschließen).
- **Verifikation nach dem letzten Edit:** Regeln 162/0. `smoke_level` voll (Projekt): Schilder-Prüfungen in allen vier
  Läufen 0 Überdeckungen (Lager 11 Schilder/6 bzw. 8 Flächen, Turm 6/7); Mutant `REACH = 0` → 6 / 6 / 1 (rot).
  Die Läufe selbst endeten mit 3, 1, 0 und 3 Abweichungen, jedes Mal andere **Zeitprüfungen** (Katapult-Rückstoß,
  Kanone, Armbrust ×3, Steinturm-Bogen, Wellenpause). HEAD `4545412d` ohne Sprint 241 lief um 17:09 mit 0; in
  denselben Minuten starteten ein Dutzend `dotnet`-Prozesse der parallelen Spuren. Der Diff berührt keine Welle, keine
  Waffe und keinen Turm-Schuss → **B-1816** (Zeitprüfungen rot unter Last), nicht als Fund dieses Sprints gezählt.

## Runde 241 — Re-Review / Abnahme

- **Export-Paket** (`Testpaket`, 17:24, Stempel `version 2026-12-12 17:24`, Export von Hand statt `smoke_export.sh`
  wegen B-1814): `smoke_screens` 0, `smoke_writing` 0, `smoke_level` 1 – „Wellen: während der Pause von 5 s kommt
  niemand" (allein aus dem Paket 2/2 rot, allein aus dem Projekt 1/2 rot → B-1816); alle drei Schilder-Prüfungen 0.
- **Sohn (Rolle des Sprint-Ziels):** im Smoke liegt kein Schild auf einem anderen, auf HUD, Knopf oder Held – im
  vollen Lager und am bereiten Turm. Ob jedes Wort am Handy lesbar ist und die Schilder beim Laufen nicht springen,
  sieht nur die **Runde des Vaters am Handy** → B-1811 und B-1626 bleiben `in-arbeit`,
  `wartet_auf: "Vater: Runde am Handy"`.
- **Vater / Creator:** Regressionszeugen – kein Pfad ihrer Ebene im Diff (nur `game/ui`, `game/level/level.gd`,
  `game/tests`); kein Backend, keine Migration.
- **APK:** `game/build/pugling-tower.apk` gebaut (siehe Schlussbericht), **nicht** installiert.

## Retrospektive Sprint 241

**Nachschau:** Sprint 240 (`4545412d`, B-1627/B-1810) nachgesehen – kein Durchschlupf, `nachgeschaut: 2026-12-12`.

- **Was die eigenen Tore durchgelassen haben:** (1) Der Brief stand erst nach dem ersten Edit im Log (Verstoß gegen
  Step 4, nachgetragen). (2) Die erste Smoke-Prüfung war tautologisch – erst die Sperr-Mutanten zeigten es. (3) Der
  Smoke misst geplante Flächen, nicht Gezeichnetes; zwei 🟡 des Reviewers lagen genau dort. (4) Zeitprüfungen im
  Smoke sind unter paralleler Last nicht aussagekräftig.
- **Vorgeschlagener Mechanismus (nur Vorschlag, Freigabe 10):** das Overlay meldet im Smoke jedes **gezeichnete**
  Rechteck (Tafel, Pille, Abzeichen inkl. Spitze) in eine Testliste, und `_check_signs_apart` prüft diese statt
  `plan().signs()` – dann wäre (3) mechanisch gedeckt. Zweitrangig: Smokes mit fester Bildzeit für (4), siehe B-1816.
- **Bewusst ungedeckt:** „getragene Wörter gesperrt" (keine Smoke-Szene erreicht die Kopfnähe), Lesbarkeit am Handy.

## Schlussbericht Nachtlauf d

- **Abgenommen:** B-1627 (alle Godot-Smokes zählen Engine-Fehler; `Models.tint` ohne „Parameter material is null"),
  B-1810 (LF für Godot-Quellen).
- **Wartet auf Handy** (`wartet_auf: "Vater: Runde am Handy"`): B-1811 (Schilder weichen einander, HUD, Knöpfen und
  Held aus), B-1626 (Lagerschild nicht auf der Tragkraft-Leiste). APK `game/build/pugling-tower.apk`
  (Debug-Schlüssel, 2026-12-12 17:39) gebaut, **nicht** installiert. Ein Release-Export scheitert: kein
  Release-Keystore auf dieser Maschine.
- **Angehalten (Frage an den Vater):** B-1812 – welches hat Vorrang, wenn Banner und Meldezeile zugleich stehen?
  B-1813 – in welche Ecke gehört der Zielstick, wenn die Burg unten rechts steht?
- **Verworfen durch Teilung:** B-1047 → B-1811, B-1812, B-1813.
- **Neu als `idee`:** B-1814 (Export-Smoke hängt an adb), B-1815 (Schilder-Layout: Rechenlast, Smoke misst nicht das
  Gezeichnete), B-1816 (Zeitprüfungen im Smoke rot unter paralleler Last).
- **Zähler:** Sprint 240: 1, Sprint 241: 5 – nie über 5; der Lauf endet, weil alle drei Stories bearbeitet sind.
- **Zahlen:** Regeln 162/0; Regel-Proben 12/12 rot; Projekt-Smokes `smoke_screens` 0, `smoke_writing` 0,
  `smoke_level` 0–3 (nur Zeitprüfungen, B-1816), Schilder-Prüfungen stets 0; Export-Paket 0 / 0 / 1 (Wellenpause).
- **Branch:** `claude/nachtlauf-2026-12-13-d-5b2e4f`, ungepusht, nicht gemergt; letzter Commit siehe `git log`.
- **Nicht committet:** die Reimport-Änderungen an `game/assets/**/*.import` (Godot-Werkzeug, nicht Teil des Laufs).
