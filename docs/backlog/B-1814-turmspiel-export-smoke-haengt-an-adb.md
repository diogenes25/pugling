---
tags: [typ/story, status/abgenommen, bereich/turmspiel, rolle/student]
aliases: []
status: abgenommen
prio: P3
art: Defekt
groesse: XS
wo: game
migration: nein
vertragsbruch: nein
quelle: Nachtlauf d 2026-12-13 (docs/pm-sitzung-2026-12-13-d.md), Rollengang Sprint 240
unverifiziert: false
grund: ""
ersetzt_durch: []
entgangen_bei: []
wartet_auf: ""
---

# B-1814 · Turmspiel: `smoke_export.sh` hängt, wenn der Export einen adb-Server startet

Im Nachtlauf d (2026-12-12, 16:18) schrieb `tests/smoke_export.sh` das Paket `build/testpaket/game.pck` (16:19:11),
kam aber nie zum ersten Smoke: der Konsolen-Starter von Godot blieb über fünf Minuten ohne CPU stehen. Zur selben
Sekunde (16:19:14) startete ein neuer `adb`-Prozess – vermutlich vom Android-Export-Plugin, das dabei die
Ausgabe-Pipe des Konsolen-Starters erbt, sodass dieser auf ihr Ende wartet. Im Export-Log steht als Letztes
`EditorSettings not instantiated yet when getting setting "export/android/shutdown_adb_on_exit"`. In Sprint 203 lief
das Skript durch (dort lief adb wohl schon). Umgangen durch Abbrechen und die drei Smokes direkt gegen das fertige
Paket. Bewusst nicht in Sprint 240: dessen Ziel (Smokes zählen Engine-Fehler) ist ohne das erreicht.

## Verlauf

- **2026-12-12** — angelegt im Nachtlauf d.

## Ist-Stand am Code

- `game/tests/smoke_export.sh:19` (vorher): `"$GODOT" --export-pack … > export.log 2>&1` läuft im Vordergrund; kehrt der
  Konsolen-Starter nicht zurück, steht das Skript, obwohl `game.pck` längst geschrieben ist (Prüfung auf die Datei erst danach).

## Entscheidungen

1. **Das Paket ist das Ergebnis, nicht der Rückkehrcode des Starters.** Der Export läuft im Hintergrund, das Skript wartet
   bis zu 300 s (`EXPORT_WAIT_SECONDS`) und gilt ihn als fertig, sobald die Größe von `game.pck` 5 s stillsteht – dann endet
   nur der **eigene** Exportprozess (`kill $!`), nie der adb-Server (er kann ein Gerät bedienen). *Kosten:* ein Export, der
   länger als 5 s nichts schreibt und danach weiterschreibt, würde als fertig gelten (Godot schreibt das Paket in einem Zug;
   die folgenden Smokes würden ein halbes Paket sofort entlarven).

## Akzeptanzkriterien

1. Hängt der Konsolen-Starter nach dem Schreiben des Pakets, läuft das Skript trotzdem in Sekunden weiter.
2. Ein fehlendes Paket meldet weiter „export failed".

## Verlauf (Fortsetzung)

- **2026-12-14** (Nachtlauf A) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten (Auftrag der Eltern-Sitzung `local_152e7a32…`, im Dialog des Nutzers am 2026-12-14 erteilt; Spur A, `art: Defekt` ist ohnehin autonom grillbar, Freigabe 1). Direkt bis `geschaetzt` gezogen (XS, `wo: game`, keine Migration).
- **2026-12-14** — Rote Probe mit Stand-in für den Godot-Starter (schreibt das Paket, schläft dann 120 s): altes Skript
  nach 30 s noch hängend (`timeout` Exit 124, erwartet 124), neues Skript fertig nach 11 s (erwartet < 30). Der echte
  Hänger war nicht erneut herstellbar (er trat einmal auf, 2026-12-12); belegt ist der Mechanismus am Stand-in, nicht am echten adb.
- **2026-12-14** — Rollengang: kein Spielverhalten betroffen (Testwerkzeug); Ersatz = der Stand-in-Lauf oben. Review: frischer Review-Agent über den Diff (beschriftet, kein Spezial-Agent für `game/`), siehe Sprintabschluss im Protokoll.
- **2026-12-14** — Review: frischer Review-Agent über den Spiel-Diff `b63b7a1d..HEAD` (**beschriftet: kein Spezial-Agent für `game/`**). Befunde 🟡 und ihre Behebung: (1) `smoke_export.sh`: `wait` ohne Kill nach Zeitablauf → Kill vor dem `wait`; (2) „Neuer Rekord!“ wäre hinter einem laufenden Banner nie erschienen → `announce(…, urgent)` leert die Warteschlange und ersetzt das laufende Banner (Smoke-Prüfung ergänzt; die rote Probe des Mutanten fiel nur über „Engine meldet Fehler (8)“, nicht über die Zielprüfung – schwacher Beleg, benannt); (3) Smoke-Prüfungen `_banners.has(…)` direkt nach dem Ereignis → `_banner_seen` wartet bis 9 s. Alle drei zählen (Fünfer-Zähler 6, siehe Protokoll). Regeltests 170/0 rot, Szenarien `_banner_queue`, `_carry_two`, `_upgrade_at_tower`, `_tower_ranks` mit `--fixed-fps 60` 0 Abweichungen; voller Smoke vor den Review-Fixes 0 Abweichungen (Projekt) und Export-Lauf `smoke_export.sh` grün.
- **2026-12-14** — Abnahme (Spur A): Rollengang = Level-Smoke/Export-Smoke headless, **kein Handy** (Grenze des Auftrags); `abgenommen` mit diesem benannten Ersatz. Commits: siehe Protokoll `docs/pm-sitzung-2026-12-14-a.md`.
- **2026-12-14** (Nachtlauf 2/A, Härtung) — „Waise unter Windows möglich“ gemessen: der Konsolen-Starter (`…_console.exe`) ist ein Wrapper mit dem eigentlichen `Godot_v4.7.2-stable_mono_win64.exe` als Kind (Prozessliste: Eltern-Id des Kindes = Id des Starters). `kill <pid>` auf den Starter aus Git Bash: Prozessliste danach **leer**, auch das Kind ist weg – keine Waise (ein Lauf, `smoke_level` statt Export als Stand-in; die Kill-Zeile in `smoke_export.sh` ist dieselbe). Messgrenze: eine Waise beim Export mit laufendem adb-Server ist damit nicht ausgeschlossen, nur nicht beobachtet.
