---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: [Bild-Smoke rot in frischem Worktree]
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: game
migration: nein
vertragsbruch: nein
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), Fund beim Reproduzieren von B-1627
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
nachgeschaut: "2026-12-12"
---

# B-1810 · Turmspiel: Der Bild-Smoke ist in einem frischen Windows-Checkout rot

## User Story

Als **Entwickler** möchte ich, dass die Godot-Smokes in jedem Checkout dasselbe sagen, damit ein Rot einen Fehler im
Spiel meint und nicht die Zeilenenden des Worktrees.

## Ist-Stand am Code (main `515597ff`)

- `.gitattributes:2` setzt `* text=auto`; Git für Windows hat systemweit `core.autocrlf=true`, das Repo `false` –
  ein neuer Worktree bekommt die `.gd` mit CRLF (`git ls-files --eol`: 329 `w/crlf` unter `game/`).
- `game/tests/smoke_screens.gd:80–81` (und `:154`, `:169` u. a.) erwarten mehrzeilige Knopftexte als
  String-Literal über zwei Zeilen; mit CRLF trägt das Literal `\r\n`, der Knopf `\n`.
- Gemessen in diesem Worktree auf `515597ff`: `smoke_screens` exit 1, „ABWEICHUNG: startseite zeigt „[Wörter …“ und
  „[Karte …“, Abbruch „vor der Zurück-Taste auf skins: 2 Abweichungen“. Nach LF-Checkout derselben Dateien: exit 0.
- Sprint 203 hatte dasselbe im eigenen Worktree von Hand auf LF umgestellt (Memory `sprint-203-turmspiel`) – nicht im
  Repo festgehalten.

## Die echte Lücke

Die Zeilenenden der Godot-Quellen hängen an der Git-Konfiguration des Rechners. Ein Smoke, der davon abhängt, ist
ein Tor, das ohne Spieländerung rot werden kann.

## Entscheidungen (autonom gegrillt, Nachtlauf d, Freigabe 1 – `Defekt`)

1. `game/.gitattributes` setzt `eol=lf` für `*.gd`, `*.tscn`, `*.tres`, `*.godot`, `*.cfg` – innerhalb des
   Spielordners, die Wurzel-`.gitattributes` bleibt unberührt. Godot liest LF auf allen Plattformen. Kosten: keine;
   im Index liegen die Dateien ohnehin mit LF (`i/lf`).
2. ~~Die Literale in `smoke_screens.gd` auf `"\n"` umschreiben~~ – verworfen: behebt nur diese Datei, nicht die
   nächste mehrzeilige Erwartung.

## Akzeptanzkriterien

1. Ein frischer Checkout von `game/` hat LF in `.gd`/`.tscn`/`.tres` (`git ls-files --eol`).
2. `smoke_screens` ist im frischen Checkout grün.

## Schätzung

- **Größe XS**, eine neue Datei `game/.gitattributes`. Keine Migration, kein Vertrag.
- **Testweg:** Dateien löschen, neu auschecken, `git ls-files --eol`, `smoke_screens`.

## Verlauf

- **2026-12-12** (Nachtlauf d) — angelegt beim Reproduzieren von B-1627 und im selben Sprint (240) bearbeitet
  (Freigabe 3). Fund außerhalb des Sprint-Diffs (Bestand) – **ohne Zählung**.
  **Rote Probe** (erwartet rot/2, gemessen): CRLF-Checkout → `smoke_screens` exit 1, 2 Abweichungen; mit
  `game/.gitattributes`, `.gd/.tscn/.tres/.godot/.cfg` gelöscht und neu ausgecheckt → alle 167 Dateien `w/lf`,
  `smoke_screens` exit 0, „0 Abweichungen“.
- **2026-12-12** (Nachtlauf d) — `in-arbeit` → `abgenommen` (Sprint 240). Rollengang als Maschinenlauf gegen das
  exportierte Testpaket (Stempel `16:19 · 515597ff+`): `smoke_screens` exit 0 / 0 Abweichungen, `smoke_writing`
  exit 0 / 0, `smoke_level` Engine-Fehler 0, zwei Last-Zeitmessungen einzeln nachgefahren grün (Protokoll,
  Runde 240). Regeltests 152/0. Review: `general-purpose`-Agent als GDScript-Reviewer. Commit siehe
  `git log --grep "Sprint 240"`.
- **2026-12-12** (Nachtlauf d, Retro 241) — nachgeschaut an `4545412d`: kein Durchschlupf; im vollen Smoke-Lauf
  von Sprint 241 meldet `smoke_screens`/`smoke_writing` 0 Engine-Fehler.
